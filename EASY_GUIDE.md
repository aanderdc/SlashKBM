# 📘 Easy Beginner's Guide — SlashKBM v2.0.0

**SlashKBM** turns **any PC Hack & Slash game** into a comfortable, modern **Keyboard & Mouse** experience — without modifying a single game file (100% portable, zero DLL injection).

It ships with **9 ready-to-play game profiles** (*DMC4/SE*, *DMC3*, *DMC1*, *DMC2*, *DmC*, *Bayonetta*, *Ninja Gaiden Master Collection*, *Metal Gear Rising: Revengeance*, and *NieR:Automata*) and supports **any other PC action game** via drop-in `.ini` templates.

---

## 🚀 Step 1: Download & Launch (30 Seconds)

1. Download **`SlashKBM_Standalone_v2.0.0.zip`** from [GitHub Releases](https://github.com/aanderdc/dmc-kbm-mod/releases/latest) (or the plain-text **AutoHotkey v2** edition).
2. **Extract the entire ZIP** — make sure the **`profiles/`** folder stays next to `SlashKBM.exe`.
3. Double-click **`SlashKBM.exe`**.
   - If Windows SmartScreen appears on an unsigned indie tool, click **More info → Run anyway** (full open-source code is in this repo).
   - If your game runs elevated, click **`Run as Admin`** in the top-right header.

---

## 🎮 Step 2: Launch Your Game (Auto-Detection)

1. Leave `SlashKBM` running in the background (minimizing sends it cleanly to the system tray).
2. Open your game (*DMC4SE*, *Bayonetta*, *NieR:Automata*, *Ninja Gaiden*, *MGR*, etc.).
3. **SlashKBM automatically detects the running game**, switches to that game's exact actions, presets, character roster, and camera rules, and shows a brief HUD toast.
   - Pressing **`Alt + Tab`** automatically releases all keys and frees your cursor.

---

## ⌨️ Step 3: The 4 Essential In-Game Hotkeys

| Key (Rebindable) | What it does |
|---|---|
| **`F1`** | **Enable / Pause** SlashKBM instantly (handy for menus). |
| **`F2`** | **Cycle Presets** for the active game (e.g., DMC4 *DMC5 Style* ↔ *Classic*; Bayonetta *Standard* ↔ *Dodge RMB*). |
| **`F3`** | **Toggle Mouse Camera ON / OFF**. |
| **`F4`** | **Cycle Characters** for the active game (e.g., DMC4 *Nero → Dante → Vergil → Lady → Trish*; NieR *2B → 9S → A2*). |

> 💡 Using trainers like `dmc4_hook` or `DDMK`? Rebind `F1–F4` inside **Character, Toggle & Hotkeys**.

---

## 🖱️ Step 4: Customize Controls & Dynamic Toggle Hold

1. **Rebind any action**: Open the **Controls** tab, click any primary/secondary button, and press your desired key, mouse button, or scroll wheel (`Del` clears, `Esc` cancels). Changes save directly into `profiles/<game>.ini`.
2. **Enable Toggle Hold**: Open **Character, Toggle & Hotkeys** and check any action to turn it into **1-tap Hold / 2nd-tap Release** (pre-enabled for *Nero/Vergil Gun*, *NieR 2B Pod Fire*, and *Bayonetta Rosa Lock-On*).

---

## 🧩 Step 5: Add Any Other Hack & Slash Game

- Click **`+ New Game`** in the top bar, or follow the step-by-step template guide with copy-paste examples in [CREATING_PROFILES.md](CREATING_PROFILES.md).
