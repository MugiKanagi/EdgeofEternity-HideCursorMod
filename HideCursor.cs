using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HideCursorMod
{
    public enum FunctionKey
    {
        F1, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12
    }

    [BepInPlugin("com.user.hidecursor", "Hide Cursor Mod", "1.1.0")]
    public class Plugin : BasePlugin
    {
        public static ConfigEntry<FunctionKey> ToggleKey;
        public static bool IsHideEnabled = true;
        // カスタムカーソル（UI上のGraphic）を追跡するための辞書
        public static readonly Dictionary<int, Graphic> TrackedCursors = new Dictionary<int, Graphic>();
        // 元のカラーを保持し、非表示解除時に復元するため
        public static readonly Dictionary<int, Color> OriginalColors = new Dictionary<int, Color>();
        public static CursorLockMode GameRequestedLockState = CursorLockMode.None;
        private static ConfigFile customConfig;

        /// <summary>プラグインの初期化処理</summary>
        public override void Load()
        {
            string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? Paths.PluginPath;
            string iniPath = Path.Combine(pluginDir, "HideCursor.ini");

            bool isFirstCreate = !File.Exists(iniPath);
            customConfig = new ConfigFile(iniPath, true);
            customConfig.SaveOnConfigSet = false;

            ToggleKey = customConfig.Bind(
                "General",
                "ToggleKey",
                FunctionKey.F8,
                "Function key to toggle cursor hiding on/off."
            );

            if (isFirstCreate)
            {
                customConfig.Save();
            }

            var harmony = new Harmony("com.user.hidecursor.harmony");
            harmony.PatchAll();

            // IL2CPP環境での型登録と常駐オブジェクトの生成
            ClassInjector.RegisterTypeInIl2Cpp<CursorHider>();
            var go = new GameObject("CursorHiderObject");
            GameObject.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<CursorHider>();
        }

        /// <summary>現在のシーンがタイトル画面か判定</summary>
        public static bool IsTitleScene()
        {
            return SceneManager.GetActiveScene().name.Equals("MainMenu", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>アクティブなカスタムカーソルが存在するか判定</summary>
        public static bool HasActiveCustomCursor()
        {
            foreach (var kvp in TrackedCursors)
            {
                if (kvp.Value != null && kvp.Value.gameObject.activeInHierarchy)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>OS標準カーソルを表示すべきか判定</summary>
        public static bool ShouldShowOSCursor()
        {
            // 非表示モードでない、かつカスタムカーソルがない、かつタイトル画面の時のみOSカーソルを表示
            return !IsHideEnabled && !HasActiveCustomCursor() && IsTitleScene();
        }

        /// <summary>破棄されたカーソル情報のクリーンアップ</summary>
        public static void CleanupDeadCursors()
        {
            var deadIds = new List<int>();
            foreach (var kvp in TrackedCursors)
            {
                if (kvp.Value == null)
                {
                    deadIds.Add(kvp.Key);
                }
            }

            foreach (int id in deadIds)
            {
                TrackedCursors.Remove(id);
                OriginalColors.Remove(id);
            }
        }

        /// <summary>カスタムカーソルのGraphicを登録し、表示・非表示を適用</summary>
        public static void RegisterAndApplyGraphic(Graphic g)
        {
            if (g == null) return;
            int id = g.GetInstanceID();

            if (!TrackedCursors.ContainsKey(id))
            {
                TrackedCursors[id] = g;
                // アルファ値が微小な場合は透明とみなして元の色を保存しない
                if (g.color.a > 0.01f)
                {
                    OriginalColors[id] = g.color;
                }
            }

            if (IsHideEnabled)
            {
                // 非表示時は無効化し、アルファ値を完全に消す
                g.enabled = false;
                g.color = new Color(0f, 0f, 0f, 0f);
            }
            else
            {
                // 表示時は有効化し、元の色を復元
                g.enabled = true;
                if (OriginalColors.TryGetValue(id, out Color origColor))
                {
                    g.color = origColor;
                }
            }
        }

        /// <summary>カーソルの状態（Unity側およびGraphic側）を一括更新</summary>
        public static void ApplyCursorState()
        {
            CleanupDeadCursors();

            // シーン内のすべてのImageを走査してカスタムカーソルを特定
            var images = UnityEngine.Object.FindObjectsOfType<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                var img = images[i];
                if (IsCustomCursor(img))
                {
                    RegisterAndApplyGraphic(img);
                }
            }

            if (IsHideEnabled)
            {
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
            else
            {
                Cursor.lockState = GameRequestedLockState;
                bool showOS = ShouldShowOSCursor();
                if (showOS)
                {
                    // タイトル画面等でOSカーソルを明示的に表示
                    Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                }
                Cursor.visible = showOS;
            }
        }

        /// <summary>Graphicがカスタムカーソルか判定</summary>
        public static bool IsCustomCursor(Graphic g)
        {
            if (g == null) return false;
            // 名前またはスプライト名でカスタムカーソルを判定
            if (g.gameObject.name.Equals("cursor", StringComparison.OrdinalIgnoreCase)) return true;

            var img = g.TryCast<Image>();
            if (img != null && img.sprite != null && img.sprite.name.Equals("cursor", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(Cursor), nameof(Cursor.visible), MethodType.Setter)]
    public static class Patch_Cursor_Visible
    {
        /// <summary>Cursor.visible の変更をフックして表示条件を上書き</summary>
        public static void Prefix(ref bool value)
        {
            value = Plugin.ShouldShowOSCursor();
        }
    }

    [HarmonyPatch(typeof(Cursor), nameof(Cursor.lockState), MethodType.Setter)]
    public static class Patch_Cursor_LockState
    {
        /// <summary>Cursor.lockState の変更をフックしてゲーム側の要求を保存しつつ非表示モードを維持</summary>
        public static void Prefix(ref CursorLockMode value)
        {
            Plugin.GameRequestedLockState = value;
            if (Plugin.IsHideEnabled)
            {
                value = CursorLockMode.Locked;
            }
        }
    }

    [HarmonyPatch(typeof(Graphic), nameof(Graphic.OnEnable))]
    public static class Patch_Graphic_OnEnable
    {
        /// <summary>Graphicの有効化時にカスタムカーソルを登録・適用</summary>
        public static void Postfix(Graphic __instance)
        {
            if (Plugin.IsCustomCursor(__instance))
            {
                Plugin.RegisterAndApplyGraphic(__instance);
                if (!Plugin.IsHideEnabled)
                {
                    // 非表示モードでない場合、OSカーソルが隠れないように調整
                    Cursor.visible = false;
                }
            }
        }
    }

    public class CursorHider : MonoBehaviour
    {
        public CursorHider(IntPtr ptr) : base(ptr) { }

        [DllImport("user32.dll")]
        private static extern int ShowCursor(bool bShow);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern IntPtr LoadCursor(IntPtr hInstance, int lpCursorName);

        [DllImport("user32.dll")]
        private static extern IntPtr SetCursor(IntPtr hCursor);

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [DllImport("user32.dll", EntryPoint = "SetClassLongPtrW")]
        private static extern IntPtr SetClassLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")]
        private static extern IntPtr GetClassLongPtr(IntPtr hWnd, int nIndex);

        private const int IDC_ARROW = 32512;
        private const int GCLP_HCURSOR = -12;

        private IntPtr cachedArrowCursor = IntPtr.Zero;
        private IntPtr originalClassCursor = IntPtr.Zero;
        private bool hasOriginalClassCursor = false;
        private bool wasKeyPressed = false;
        private bool wasShowingOS = false;

        private UnityAction<Scene, LoadSceneMode> sceneLoadedHandler;

        /// <summary>初期化処理</summary>
        void Start()
        {
            cachedArrowCursor = LoadCursor(IntPtr.Zero, IDC_ARROW);

            // IL2CPP環境用のシーンロードイベント登録
            sceneLoadedHandler = (UnityAction<Scene, LoadSceneMode>)OnSceneLoaded;
            SceneManager.add_sceneLoaded(sceneLoadedHandler);

            ForceHideOSCursor(true);
        }

        /// <summary>破棄処理</summary>
        void OnDestroy()
        {
            // イベント解除
            if (sceneLoadedHandler != null)
            {
                SceneManager.remove_sceneLoaded(sceneLoadedHandler);
            }

            // ウィンドウクラスカーソルを可能な範囲で復元
            RestoreClassCursor();
        }

        /// <summary>シーンロード時の処理</summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Plugin.CleanupDeadCursors();
        }

        /// <summary>入力監視とトグル処理</summary>
        void Update()
        {
            int vk = FunctionKeyToVirtualKey(Plugin.ToggleKey.Value);
            bool isPressed = (GetAsyncKeyState(vk) & 0x8000) != 0;
            if (isPressed && !wasKeyPressed)
            {
                Plugin.IsHideEnabled = !Plugin.IsHideEnabled;
                Plugin.ApplyCursorState();
            }
            wasKeyPressed = isPressed;
        }

        /// <summary>毎フレームのカーソル状態強制適用</summary>
        void LateUpdate()
        {
            // 非表示モード時は常にLockedを維持
            if (Plugin.IsHideEnabled && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
            }

            bool showOS = Plugin.ShouldShowOSCursor();
            if (Cursor.visible != showOS)
            {
                Cursor.visible = showOS;
            }

            // OSカーソルの表示状態が変化した時のみWin32 APIを叩く（負荷軽減）
            bool stateChanged = (showOS != wasShowingOS);
            if (showOS)
            {
                ForceShowOSCursor(stateChanged);
            }
            else
            {
                ForceHideOSCursor(stateChanged);
            }
            wasShowingOS = showOS;
        }

        /// <summary>Win32 APIによるOSカーソルの強制非表示</summary>
        private void ForceHideOSCursor(bool updateWindowClass)
        {
            // 安全に -1 付近まで下げる（極端なマイナス値を防ぐ）
            int count = ShowCursor(false);
            if (count < -1)
            {
                ShowCursor(true);
            }

            if (updateWindowClass)
            {
                SetClassCursor(IntPtr.Zero);
            }
            SetCursor(IntPtr.Zero);
        }

        /// <summary>Win32 APIによるOSカーソルの強制表示</summary>
        private void ForceShowOSCursor(bool updateWindowClass)
        {
            // 安全に最大回数制限付きで調整
            int count = ShowCursor(true);
            int safety = 0;
            while (count < 0 && safety < 5)
            {
                count = ShowCursor(true);
                safety++;
            }
            if (cachedArrowCursor != IntPtr.Zero)
            {
                if (updateWindowClass)
                {
                    SetClassCursor(cachedArrowCursor);
                }
                SetCursor(cachedArrowCursor);
            }
        }

        /// <summary>ウィンドウクラスのカーソルを設定（初回に元ハンドルを退避）</summary>
        private void SetClassCursor(IntPtr hCursor)
        {
            IntPtr hwnd = GetActiveWindow();
            if (hwnd == IntPtr.Zero) return;
            // 初回のみ元のハンドルを退避
            if (!hasOriginalClassCursor)
            {
                originalClassCursor = GetClassLongPtr(hwnd, GCLP_HCURSOR);
                hasOriginalClassCursor = true;
            }
            SetClassLongPtr(hwnd, GCLP_HCURSOR, hCursor);
        }

        /// <summary>元のウィンドウクラスカーソルを復元</summary>
        private void RestoreClassCursor()
        {
            if (!hasOriginalClassCursor) return;
            IntPtr hwnd = GetActiveWindow();
            if (hwnd != IntPtr.Zero)
            {
                SetClassLongPtr(hwnd, GCLP_HCURSOR, originalClassCursor);
            }
        }

        /// <summary>FunctionKeyをVirtualKeyに変換</summary>
        private int FunctionKeyToVirtualKey(FunctionKey key)
        {
            if (key >= FunctionKey.F1 && key <= FunctionKey.F12)
            {
                // F1キーの仮想キーコードは 0x70。それ以降は順に加算。
                return 0x70 + (int)key;
            }
            // FallbackとしてF8キーの仮想キーコード (0x77) を返す
            return 0x77;
        }
    }
}
