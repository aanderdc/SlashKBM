# ⚔️ SlashKBM v2.0.0 — Universal PC Hack & Slash Keyboard & Mouse Engine

> **[🇪🇸 Leer en Español](README.es.md)** | **[📘 Easy Beginner's Guide](EASY_GUIDE.md)** | **[🧩 Create Community Game Templates (.ini)](CREATING_PROFILES.md)**

**SlashKBM** (formerly *DMC KBM Mod*) is a lightweight, zero-injection, open-source **Keyboard & Mouse Engine for PC Hack & Slash and Character Action games**.

Instead of hardcoding controls for one game, **SlashKBM v2.0.0** is **100% profile-driven** via plain-text `.ini` files inside `profiles/`. It **automatically detects which game is running**, dynamically displays **that game's exact actions, presets, characters, Toggle Hold options, and camera rules**, and lets anyone in the community create or share profiles for **any PC action game** in 2 minutes!

---

## 🎮 9 Ready-to-Play Game Profiles Included (`profiles/*.ini`)

| Profile File | Game(s) Detected | Dynamic Roster (`F4`) | Special Built-In Features |
|---|---|---|---|
| `dmc4se.ini` | **Devil May Cry 4 / Special Edition** | Nero, Dante, Vergil, Lady, Trish | Full 360° mouse camera, Nero/Vergil Toggle Gun Hold, Lady LMB Shoot swap, native 1–4 Dante Styles |
| `dmc3.ini` | **DMC3 (HD Collection & 2006 SE)** | Dante, Vergil | Horizontal mouse camera, Vergil Toggle Summoned Swords |
| `dmc1.ini` | **Devil May Cry 1 (HD Collection)** | Dante | Auto-Classic (`LMB` Sword / `RMB` Gun), dedicated `Examine` action, fixed camera safe |
| `dmc2.ini` | **Devil May Cry 2 (HD Collection)** | Dante, Lucia | Dedicated `Dodge` action, fixed camera safe |
| `dmc_2013.ini` | **DmC: Devil May Cry (2013)** | Dante, Vergil | Optional companion (native mouse look untouched; adds Angel/Demon side buttons & Toggle Hold) |
| `bayonetta.ini` | **Bayonetta (PC)** | Bayonetta, Jeanne, Rosa | Punch/Kick/Witch Time Dodge presets, Rosa Toggle Lock-On, native mouse look preserved |
| `ninja_gaiden.ini` | **Ninja Gaiden: Master Collection** (Sigma 1, 2 & 3RE) | Ryu Hayabusa, Rachel, Ayane, Momiji | Mouse-to-arrow camera for all 3 games, Shuriken/Bow side-button bindings |
| `mgr_revengeance.ini` | **Metal Gear Rising: Revengeance** | Raiden, Jetstream Sam, Blade Wolf | Blade Mode, Ninja Run, Ripper Mode, Zandatsu & Side-button Sub-Weapon |
| `nier_automata.ini` | **NieR:Automata** | 2B, 9S, A2 | **Toggle Pod Fire ON** for 2B (tap once to keep firing Pod effortlessly during melee combos!) |
| `_TEMPLATE.ini` | **Your Own Game!** | Custom | Copy, remove `_`, edit in Notepad, hit **Reload .ini**! |

---

## ✨ Key Features

- **Automatic Per-Game Detection:** Launch any configured game and SlashKBM instantly adapts its bindings, actions, presets (`F2`), character roster (`F4`), and camera settings to that exact game.
- **100% Community-Extensible `.ini` Engine:** Add *God Hand*, *Darksiders*, *Hi-Fi RUSH*, *Soulstice*, *Castlevania: Lords of Shadow*, *Sifu*, or emulator configs (`PCSX2`, `RPCS3`) using the in-app **`+ New Game`** wizard or Notepad. See **[CREATING_PROFILES.md](CREATING_PROFILES.md)**.
- **DirectInput Hardware ScanCodes (`KEYEVENTF_SCANCODE`):** Works reliably with older DirectInput PC ports (*DMC4/SE*, *DMC HDC*, *Ninja Gaiden*) without injecting DLLs or touching game files.
- **Dynamic Per-Character Toggle Hold & Action Swaps:** Turn ANY action of ANY game into 1-tap Toggle Hold (with OS key-repeat debounce & fail-safe release on `Alt+Tab`/Pause), or swap inputs per character (`SwapActions=Melee:Gun`).
- **Continuous & Proportional Mouse Camera (Raw Input `WM_INPUT`):** Smooth mouse camera for arrow-key camera ports, automatically disabled for games with native mouse look.
- **Two Identical Editions — Same `profiles/*.ini`:**
  1. **`SlashKBM_Standalone_v2.0.0.zip`** — Native Windows `.NET` app (`SlashKBM.exe`), zero dependencies, includes built-in **Live Input Tester** & **Profile Editor**.
  2. **`SlashKBM_AHK_v2.0.0.zip`** — 100% plain-text **AutoHotkey v2** script (`SlashKBM.ahk`), zero binaries, reads the exact same `profiles/*.ini` folder!
- **Hardened Safety:** `Alt+Tab` / `Alt+F4` / `Alt+Esc` always release held inputs & cursor clip; single-instance lock; configurable global hotkeys (`F1–F4`) so it never conflicts with `dmc4_hook` / `DDMK`; bilingual **EN / ES** live toggle.

---

## 📥 Download & Quick Start

1. Download from **[GitHub Releases](https://github.com/aanderdc/dmc-kbm-mod/releases/latest)**.
2. Extract the ZIP (keep the **`profiles/`** folder next to `SlashKBM.exe` or `SlashKBM.ahk`).
3. Run `SlashKBM.exe` (or `SlashKBM.ahk` with AutoHotkey v2) and launch your game!

---

## 🛠️ Build & Test From Source (Windows, Zero External SDKs)

SlashKBM compiles natively with Windows' built-in `.NET Framework 4.x` C# compiler (`csc.exe`):

```powershell
# Compile SlashKBM.exe
powershell -ExecutionPolicy Bypass -File .\build.ps1

# Run all 79 automated tests + UI verification + Windows Defender scan
powershell -ExecutionPolicy Bypass -File .\tests\test_suite.ps1
```

---

## 📄 License
MIT License — free to use, modify, and share community `.ini` game profiles.
