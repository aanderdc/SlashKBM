# DMC KBM Mod — Easy Beginner's Guide (Step by Step)

> 🌐 [Leer el tutorial fácil en Español](TUTORIAL_FACIL.md)

Want to play **Devil May Cry 4 / SE**, **DMC HD Collection (DMC1, DMC2, DMC3)**, or **DMC3 (2006)** with comfortable Keyboard & Mouse controls in 2 minutes? Follow these exact steps.

---

## Step 1: Pick Your Download

Go to **[GitHub Releases](https://github.com/aanderdc/dmc-kbm-mod/releases/latest)** and pick **ONE** of the two editions (both have the exact same features):

- **Option A — Easiest (Zero extra installs):**
  Download **`DMC_KBM_Mod_Standalone_EXE_v1.3.0.zip`** (or **`DMC_KBM_Mod.exe`**).
  - Extract anywhere (Desktop, Documents, etc. — do **NOT** need to put it in the Steam game folder).
  - Double-click **`DMC_KBM_Mod.exe`**. *(If Windows SmartScreen warns because it's a free unsigned open-source app, click **More info → Run anyway**).*

- **Option B — 100% Plain-Text Script (AutoHotkey v2):**
  1. Install official **AutoHotkey v2** from https://www.autohotkey.com/ *(make sure it is **v2**, not v1)*.
  2. Download **`DMC_KBM_Mod_AHK_v1.3.0.zip`** and extract anywhere.
  3. Double-click **`DMC_KBM_Mod.ahk`**.

---

## Step 2: Pick Your Control Style (1 Click)

At the top of the window:
1. Click the blue **`EN / ES`** button anytime to switch between English and Spanish.
2. Make sure the green button says **`MOD: ACTIVE (F1)`**.
3. Pick your base preset:
   - **DMC5 Style:** `LMB` = Sword · `RMB` = Style / Devil Bringer (Buster) · `Mouse Side 4 / MMB` = Gun.
   - **Classic Style:** `LMB` = Sword · `RMB` = Gun · `Mouse Side 4 / MMB` = Style / Devil Bringer.

> You can switch between DMC5 Style and Classic Style **mid-fight** by pressing **`F2`**.

---

## Step 3: Launch the Game & Play

1. Leave the mod running (minimize `—` to hide it in the system tray).
2. Launch your DMC game from Steam.
3. **Keep the game's default keyboard bindings** in the game's Options menu — the mod translates your mouse & keyboard automatically only while the game is focused.

---

## Step 4: The 4 In-Game Hotkeys (All Rebindable!)

- **`F1`** — Pause / Resume the mod.
- **`F2`** — Switch between **DMC5 Style** and **Classic Style**.
- **`F3`** — Toggle Mouse Camera On / Off.
- **`F4`** — Cycle **Game-Aware Character Profile** (automatically matches the active game's roster and remembers your last character per game!):
  - **DMC1 (`Dante`):** DMC1 has no Styles (`L` is Examine), so it automatically uses **Classic Style** (`LMB` Sword / `RMB` Gun) even if you use DMC5 Style in DMC3/DMC4!
  - **DMC2 (`Dante` / `Lucia`):** Dedicated Dodge (`L`) + Dante/Lucia roster.
  - **DMC3 (`Dante` / `Vergil`):** Cycles ONLY Dante & Vergil (Vergil enables Toggle Gun Hold for Summoned Swords).
  - **DMC4 / DMC4SE (`Nero` / `Dante` / `Vergil` / `Lady` / `Trish`):** Nero & Vergil enable **Toggle Gun Hold** (Blue Rose Charge Shot / Summoned Swords), Dante uses rapid gun + `1-4` native Styles, Lady swaps `LMB` to Shoot.

---

## Step 5: Customize Anything in 2 Clicks

- **Rebind any key/mouse button:** Open **Controls**, click any button, press your new key/mouse/wheel (`Del` clears, `Esc` cancels).
- **Camera speed / feel:** Open **Camera & Mouse** — try **Proportional variable-speed camera** for finer slow turns.
- **Toggle Lock-On (no finger fatigue):** Open **Characters, Toggle & Hotkeys** and enable **Toggle Lock-On**.
- **Using `dmc4_hook` / `DDMK` and `F1` conflicts?** Change `F1/F2/F3/F4` to any keys you want under **Characters, Toggle & Hotkeys → Configurable Global Hotkeys**.
- **Export / Import Profiles & Check Updates:** Buttons right at the bottom of **Characters, Toggle & Hotkeys**.

---

## Quick Troubleshooting

- **Game ignores clicks/keys:** Click **`Run as Admin`** in the top-right bar (needed if Steam/DMC4 runs elevated).
- **DMC4SE menus don't use mouse:** Use `W/S`, **`Space` / `Enter`** to confirm, and **`Esc`** to go back (or press `F1` to pause the mod).
- **Changed keys inside the game's own Options?** Match them under **Game Profiles** (or **In-Game Target Keys** in AHK).
