# Edge of Eternity - Hide Cursor Mod (IL2CPP)

[English](#overview) | [日本語](#概要)

---

## Overview

A lightweight BepInEx 6 (IL2CPP) plugin for **Edge of Eternity** (PC / Steam) that completely hides both the Windows OS cursor and the in-game custom software cursor when opening menus. Designed specifically for gamepad/controller players.

### Features
- Completely hides both the custom cursor UI (`cursor`) and the Windows OS cursor that are forced to appear when opening menus.
- Locks and hides the Windows OS cursor via Unity Harmony patches and Windows API (`ShowCursor`).
- Event-driven (`Graphic.OnEnable`) design with zero per-frame object searching, ensuring **no FPS drops**.
- Toggle cursor hiding on/off anytime with `F8` (customizable to `F1`–`F12` via `HideCursor.ini`).

### Requirements
- **Edge of Eternity** (Steam / PC IL2CPP version)
- **BepInEx 6 (Unity.IL2CPP win-x64)**

### Installation
1. Install **BepInEx 6 (IL2CPP)** into your *Edge of Eternity* game directory and run the game once to generate the `BepInEx\plugins` folder.
2. Download `HideCursor.dll` from the Releases page.
3. Place `HideCursor.dll` into `Edge Of Eternity\BepInEx\plugins\`.
4. Launch the game.

### Configuration & Uninstallation
- **Toggle Key (`HideCursor.ini`):** Press `F8` in-game to toggle cursor hiding on/off. On first launch, `HideCursor.ini` is automatically generated in `BepInEx\plugins\` (same folder as the DLL), where you can change `ToggleKey` to any function key (`F1`–`F12`).
- **Uninstallation:** Simply delete `HideCursor.dll` (and `HideCursor.ini`) from `BepInEx\plugins\`.

### Source Code & Transparency
- For transparency and security verification, the complete source code is included in this repository (`HideCursor.cs`). Feel free to inspect or build it yourself.

### Disclaimer
Use at your own risk. This is an unofficial fan-made mod and is not affiliated with Midgar Studio or Dear Villagers.

---

## 概要

PC（Steam）版 **Edge of Eternity** 向けの軽量 BepInEx 6 (IL2CPP) プラグインです。コントローラープレイ時にメニューを開いた際、画面中央に強制表示されるゲーム独自の黄色いカーソルUIおよびWindows標準カーソルを完全に非表示にします。

### 特徴
- メニューを開いた際に強制的に表示される独自カーソルUI（`cursor`）とOS標準カーソルの両方を完全に消去します。
- UnityのHarmonyフックとWindows API（`ShowCursor`）により、OSカーソルの表示・移動をロックします。
- 毎フレームの重いオブジェクト検索を行わないイベント駆動設計（`Graphic.OnEnable`）のため、**フレームレート（FPS）への負荷がありません**。
- `F8` キーでいつでも機能のオン/オフを切り替え可能（`HideCursor.ini` で `F1`〜`F12` の任意のファンクションキーに変更できます）。

### 動作環境
- **Edge of Eternity**（Steam / PC IL2CPP版）
- **BepInEx 6 (Unity.IL2CPP win-x64)**

### 導入方法
1. ゲームフォルダに **BepInEx 6（IL2CPP版）** を導入し、一度ゲームを起動して `BepInEx\plugins` フォルダを生成します。
2. Releasesページから `HideCursor.dll` をダウンロードします。
3. `Edge Of Eternity\BepInEx\plugins\` フォルダ内に `HideCursor.dll` を配置します。
4. ゲームを起動すれば自動的に有効になります。

### キー設定とアンインストール
- **トグルキー設定（`HideCursor.ini`）:** ゲーム中に `F8` キーを押すとカーソル非表示のオン/オフを切り替えられます。初回起動時に `BepInEx\plugins\`（DLLと同じフォルダ）へ `HideCursor.ini` が自動生成され、このファイル内で `ToggleKey` の値を `F1`〜`F12` の任意のファンクションキーに変更できます。
- **アンインストール:** `BepInEx\plugins\` から `HideCursor.dll`（および `HideCursor.ini`）を削除するだけで元に戻ります。

### ソースコードと安全性について
- プラグインの透明性と安全性を確認できるよう、ソースコードの全文（`HideCursor.cs`）を本リポジトリ内に公開しています。中身を確認したい方やご自身でビルドしたい方は自由にご参照ください。

### 免責事項
本プラグインの使用は自己責任でお願いいたします。公式（Midgar Studio / Dear Villagers）とは一切関係のない非公式Modです。
