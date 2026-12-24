# 📘 Easy Step-by-Step Guide — SlashKBM v2.1.0 (Zero Coding Needed)

Never installed a PC mod before or confused by Steam mod folders? **No worries: SlashKBM NEVER touches or modifies your game folders.**

**SlashKBM** is an external tool powered by **separate `.ini` game profiles** — every Devil May Cry game and every classic no-mouse Hack & Slash port has its own dedicated `.ini` file!

---

## 📦 Step 1: Unzip Everything Together (Important!)

1. **Right-click** the `.zip` file you downloaded → **Extract All...**
2. Put the extracted folder anywhere you like (Desktop, Documents, etc.). Inside you will see:
   - **`SlashKBM.ahk`** (Nexus Mods edition) or **`SlashKBM.exe`** (GitHub Standalone edition).
   - The **`profiles/`** folder (holds one `.ini` file per game).
   - ⚠️ **Do NOT drag the script/exe out of that folder.** The `profiles/` folder must stay right next to it.

---

## ▶️ Step 2: Launch It

### Nexus Mods Edition (AutoHotkey v2 — 100% Plain Text)
1. Install **AutoHotkey v2** (free, official): https://www.autohotkey.com/ *(click Download v2.0 → Install, takes 10 seconds)*.
2. Double-click **`SlashKBM.ahk`**. Done!

### GitHub Standalone Edition (`.exe`)
1. Double-click **`SlashKBM.exe`** (no extra install needed).
   - If Windows SmartScreen appears on an unsigned indie tool, click **More info → Run anyway**.

> 💡 **Game ignoring clicks?** Click **`Run Admin`** in the top-right corner of SlashKBM.

---

## 🎮 Step 3: Each Game Has Its Own `.ini` (Auto-Detection!)

Inside `profiles/`, you already have dedicated `.ini` files ready to go:
- **Devil May Cry Series (1 dedicated `.ini` per game):**
  - `dmc4se.ini`, `dmc3.ini`, `dmc1.ini`, `dmc2.ini`, `dmc_2013.ini`
- **Classic PC Hack & Slash Ports with NO Native Mouse Support:**
  - `castlevania_los.ini` (*Castlevania: Lords of Shadow*)
  - `onimusha_warlords.ini` (*Onimusha: Warlords*)
  - `dynasty_warriors_8.ini` (*Dynasty Warriors 8: Xtreme Legends*)
  - `chaos_legion.ini` (*Chaos Legion 2003*)
  - `god_hand_pcsx2.ini` (*God Hand via PCSX2*)
- **Bonus Modern Action:** `ninja_gaiden.ini`, `bayonetta.ini`, `mgr_revengeance.ini`, `nier_automata.ini`.

**Want to play another DMC or another Hack & Slash game?**
- Just leave SlashKBM open (it always stays visible on your Windows taskbar and in Task Manager as `SlashKBM`; closing the window `X` exits cleanly) and launch your game — **it automatically detects the game and loads that game's `.ini`!**
- If a friend shares a new `.ini` file with you, click **`Import .ini`** inside the app — you don't even have to look for folders!

---

## ⌨️ Step 4: The 4 In-Game Hotkeys

| Key (Rebindable) | Action |
|---|---|
| **`F1`** | **Enable / Pause** SlashKBM (handy for menus). |
| **`F2`** | **Cycle Presets** for the active game (e.g. DMC4 *DMC5 Style* ↔ *Classic*). |
| **`F3`** | **Toggle Mouse Camera ON / OFF**. |
| **`F4`** | **Cycle Characters** for the active game (e.g. *Nero → Dante → Vergil → Lady → Trish*). |

---

## 🧩 Want to Add an Old No-Mouse Hack & Slash Game?
Read our super-simple, zero-programming guide in **[CREATING_PROFILES.md](CREATING_PROFILES.md)** — you can add **any old keyboard-only PC game** in 2 minutes using Notepad!
