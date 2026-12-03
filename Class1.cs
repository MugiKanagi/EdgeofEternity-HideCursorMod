using System;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UnityEngine.UI;

namespace HideCursorMod
{
    [BepInPlugin("com.user.hidecursor", "Hide Cursor Mod", "1.0.0")]
    public class Plugin : BasePlugin
    {
        public override void Load()
        {
            var harmony = new Harmony("com.user.hidecursor.harmony");
            harmony.PatchAll();

            ClassInjector.RegisterTypeInIl2Cpp<CursorHider>();
            var go = new GameObject("CursorHiderObject");
            GameObject.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<CursorHider>();
        }
    }

    [HarmonyPatch(typeof(Cursor), nameof(Cursor.visible), MethodType.Setter)]
    public static class Patch_Cursor_Visible
    {
        public static void Prefix(ref bool value) => value = false;
    }

    [HarmonyPatch(typeof(Cursor), nameof(Cursor.lockState), MethodType.Setter)]
    public static class Patch_Cursor_LockState
    {
        public static void Prefix(ref CursorLockMode value) => value = CursorLockMode.Locked;
    }

    // UIが有効化される瞬間（描画前）だけに割り込むため、毎フレームの検索負荷がゼロになる
    [HarmonyPatch(typeof(Graphic), nameof(Graphic.OnEnable))]
    public static class Patch_Graphic_OnEnable
    {
        public static void Postfix(Graphic __instance)
        {
            if (__instance == null) return;

            if (__instance.gameObject.name.Equals("cursor", StringComparison.OrdinalIgnoreCase))
            {
                __instance.enabled = false;
                __instance.color = new Color(0f, 0f, 0f, 0f);
                return;
            }

            var img = __instance.TryCast<Image>();
            if (img != null && img.sprite != null && img.sprite.name.Equals("cursor", StringComparison.OrdinalIgnoreCase))
            {
                img.enabled = false;
                img.color = new Color(0f, 0f, 0f, 0f);
            }
        }
    }

    public class CursorHider : MonoBehaviour
    {
        public CursorHider(IntPtr ptr) : base(ptr) { }

        [DllImport("user32.dll")]
        private static extern int ShowCursor(bool bShow);

        void Start()
        {
            ForceHideOSCursor();
        }

        void LateUpdate()
        {
            if (Cursor.visible) Cursor.visible = false;
            if (Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
            ForceHideOSCursor();
        }

        private void ForceHideOSCursor()
        {
            int count = ShowCursor(false);
            if (count < -1)
            {
                ShowCursor(true);
            }
        }
    }
}
