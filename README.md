# ⚔️ SlashKBM v2.1.0 — Universal PC Hack & Slash Keyboard & Mouse Engine

> **[🇪🇸 Leer en Español](README.es.md)** | **[📘 Easy No-Code Guide](EASY_GUIDE.md)** | **[🧩 Add Any Old No-Mouse Game (.ini)](CREATING_PROFILES.md)**

**SlashKBM** (formerly *DMC KBM Mod*) is a lightweight, zero-injection, open-source **Keyboard & Mouse Engine for PC Hack & Slash games** — specially built to rescue **old PC ports with terrible or ZERO mouse support**, while giving every game its own dedicated, customizable `.ini` profile!

- **Never touches your game files or Steam directories** — just unzip anywhere and run.
- **1 dedicated `.ini` per game** inside `profiles/` — automatically switches actions, presets (`F2`), character rosters (`F4`), Toggle Hold, and camera rules when you launch each game!
- **Want to play another DMC or another classic Hack & Slash?** Just drop or click **`Import .ini`** — zero coding required!

---

## 🎮 14 Ready-to-Play Game Profiles Included (`profiles/*.ini`)

### 🔥 Devil May Cry Series (1 Dedicated `.ini` Per Game)
| Profile File | Game Detected | Roster (`F4`) | Tailored Features |
|---|---|---|---|
| `dmc4se.ini` | **Devil May Cry 4 / Special Edition** | Nero, Dante, Vergil, Lady, Trish | Full 360° mouse camera, Nero/Vergil Toggle Gun, Lady LMB Shoot swap, native 1–4 Dante Styles |
| `dmc3.ini` | **DMC3 (HD Collection & 2006 SE)** | Dante, Vergil | Horizontal mouse camera, Vergil Toggle Summoned Swords |
| `dmc1.ini` | **Devil May Cry 1 (HD Collection)** | Dante | Auto-Classic (`LMB` Sword / `RMB` Gun), `Examine` action, fixed-camera safe |
| `dmc2.ini` | **Devil May Cry 2 (HD Collection)** | Dante, Lucia | Dedicated `Dodge` action, fixed-camera safe |
| `dmc_2013.ini` | **DmC: Devil May Cry (2013)** | Dante, Vergil | Optional companion (native mouse look preserved; adds side buttons & Toggle Hold) |

### 🗡️ Classic PC Hack & Slash Ports With NO Mouse Support (Rescued!)
| Profile File | Game Detected | Roster (`F4`) | What SlashKBM Adds |
|---|---|---|---|
| `castlevania_los.ini` | **Castlevania: Lords of Shadow (UE)** | Gabriel Belmont | Full LMB/RMB Whip combat, Shift/RMB Dodge presets, Q/E Light & Shadow Magic |
| `onimusha_warlords.ini` | **Onimusha: Warlords (PC)** | Samanosuke, Kaede | Full mouse Sword/Guard/Issen + **Toggle Soul Absorb ON** for Samanosuke! |
| `dynasty_warriors_8.ini` | **Dynasty Warriors 8: Xtreme Legends** | General Officer | Full Mouse Combat + **Full 360° Mouse Camera** (zero mouse support in stock PC port!) |
| `chaos_legion.ini` | **Chaos Legion (2003 PC)** | Sieg, Arcia | Full Mouse Sword/Legion Summon + Mouse Camera for Capcom's 2003 classic! |
| `god_hand_pcsx2.ini` | **God Hand (PCSX2 Emulator)** | Gene | Play PS2's legendary brawler on PC with LMB/RMB combos, Shift Backflip & Q 180° turn |

### ⚡ Bonus Modern Action Profiles (Also Included)
- `ninja_gaiden.ini` (*Ninja Gaiden: Master Collection* — Sigma 1, Sigma 2 & 3RE with mouse camera)
- `bayonetta.ini` (*Bayonetta PC* — Bayonetta, Jeanne, Rosa)
- `mgr_revengeance.ini` (*Metal Gear Rising: Revengeance* — Raiden, Sam, Blade Wolf)
- `nier_automata.ini` (*NieR:Automata* — 2B, 9S, A2 with Toggle Pod Fire ON)
- `_TEMPLATE.ini` — Ready-to-copy blank template for **any other game**!

---

## 📦 Two Editions (Sharing the Exact Same `profiles/*.ini`)

1. **`SlashKBM_Standalone_v2.1.0.zip`** *(GitHub)* — Native Windows app (`SlashKBM.exe`), zero dependencies, includes built-in **Input Test** radar, visual **`+ New Game`** wizard, and shows as `SlashKBM` in Task Manager.
2. **`SlashKBM_AHK_v2.1.0.zip`** *(Nexus Mods & GitHub)* — 100% plain-text **AutoHotkey v2** script (`SlashKBM.ahk`), zero binaries, `Safe to use ✓` on Nexus Mods, shares the exact same `profiles/*.ini` combat/camera engine (streamlined UI; edits new templates in Notepad).

---

## 🛠️ Build & Test From Source (Windows, Zero External SDKs)

```powershell
# Compile SlashKBM.exe
powershell -ExecutionPolicy Bypass -File .\build.ps1

# Run full automated test suite + UI checks + Windows Defender scan
powershell -ExecutionPolicy Bypass -File .\tests\test_suite.ps1
```

---

## 📄 License
MIT License — free to use, modify, and share community `.ini` game profiles.
