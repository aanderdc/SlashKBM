# 🧩 How to Create or Edit Game Profiles (`.ini`) in SlashKBM

With **SlashKBM v2.0.0**, anyone can add support for **any PC Hack & Slash or action game** (*God Hand*, *Darksiders*, *Hi-Fi RUSH*, *Soulstice*, *Castlevania: Lords of Shadow*, *Sifu*, emulators like PCSX2/RPCS3, etc.) without writing a single line of code.

Everything is driven by plain-text `.ini` files inside the **`profiles/`** folder. Both `SlashKBM.exe` and `SlashKBM.ahk` read the exact same files!

---

## ⚡ Quick Start (2 Minutes)

### Option A: Inside the SlashKBM App
1. Open `SlashKBM.exe` and click the purple **`+ New Game`** button.
2. Enter the Game Name, `.exe` Process Name, and Character names (comma-separated).
3. Done! SlashKBM generates `profiles/<game>.ini` and lets you rebind controls and add actions visually.

### Option B: Copy-Paste Template in Notepad
1. Open the **`profiles/`** folder.
2. Duplicate **`_TEMPLATE.ini`** and rename it (e.g., `darksiders.ini`).
   - ⚠️ **Important:** Remove the leading underscore `_`. Files starting with `_` are ignored by the auto-loader.
3. Edit the game name, process name, actions, presets, and characters in Notepad.
4. Click **`Reload .ini`** inside SlashKBM — your new game loads live with zero restart!

---

## 🔍 Step 1: Find Your Game's Process Name (`Processes=`)

1. Launch your game, then press **`Ctrl + Shift + Esc`** to open **Task Manager**.
2. Switch to the **Details** tab and locate your game's `.exe` (e.g., `Hi-Fi-RUSH.exe`).
3. Strip `.exe` and add it to `[Game]` (comma-separated if a game has multiple executables):
   ```ini
   Processes=Hi-Fi-RUSH
   ```

---

## 📖 Step 2: Profile `.ini` Anatomy

Every profile has 4 clean sections:

### 1. `[Game]` — Game Metadata & Camera Flags
```ini
[Game]
Id=darksiders
Name=Darksiders: Warmastered Edition
Author=YourName
Notes=Controls tuned for War | Controles ajustados para Guerra
Processes=darksiders1
EnableMouseCamera=false
HorizontalOnlyCamera=false
DefaultPreset=ActionKBM
DefaultCharacter=War
CameraKeys=Up,Down,Left,Right
```
- `Notes`: Bilingual `English | Spanish` (or single language without `|`).
- `EnableMouseCamera`: `true` for arrow-key camera ports (DMC4, DMC3, Ninja Gaiden); `false` if the game already has native mouse look (Bayonetta, NieR, MGR, DmC).

### 2. `[Actions]` — Unique Actions for This Game
```ini
; Format: ActionId = English Label | Spanish Label | InGameTargetKey
[Actions]
Light=Light Attack | Ataque Ligero | MouseLeft
Heavy=Heavy Attack | Ataque Fuerte | MouseRight
Dodge=Dodge / Dash | Esquivar | LShift
Jump=Jump | Saltar | Space
```

### 3. `[Preset.<Name>]` — Layouts Cycled with `F2`
Add 1, 2, or as many presets as you want:
```ini
[Preset.ActionKBM]
Label=Modern Action KBM | Acción KBM Moderna
Light=LMB,None
Heavy=RMB,None
Dodge=Shift,Mouse5
Jump=Space,None
```

### 4. `[Character.<Name>]` — Characters Cycled with `F4`
```ini
[Character.Nero]
Name=Nero
Hint=Blue Rose Charge Shot (Toggle Gun ON) | Charge Shot (Toggle Pistola ON)
ToggleActions=Gun
```
Optional per-character powers:
- **`ToggleActions=Gun,LockOn`**: Turns listed actions into **Toggle Hold** (1 tap holds, 2nd tap releases — great for Nero Charge Shot, Vergil Summoned Swords, or NieR Pod Fire).
- **`SwapActions=Melee:Gun`**: Swaps two action bindings automatically for that character (like **Lady** in DMC4SE).
- **`ForcePreset=Classic`**: Forces a specific preset for this character.
- **`Override.Dodge=RMB,Shift`**: Overrides a single action binding only for this character.

---

## ⌨️ Supported Friendly Key Names

| Input | Valid `.ini` Names |
|---|---|
| Left / Right / Middle Click | `LMB` (`MouseLeft`), `RMB` (`MouseRight`), `MMB` (`MouseMiddle`) |
| Side Mouse Buttons | `Mouse4` (`Side4`, `MouseX1`), `Mouse5` (`Side5`, `MouseX2`) |
| Mouse Wheel | `WheelUp` (`MouseWheelUp`), `WheelDown` (`MouseWheelDown`) |
| Modifiers | `Shift` (`LShift`, `RShift`), `Ctrl` (`LCtrl`, `RCtrl`), `Alt` (`LAlt`, `RAlt`) |
| Keys | `A`-`Z`, `0`-`9` (`D0`-`D9`), `Num0`-`Num9`, `F1`-`F12`, `Space`, `Tab`, `Enter`, `Up`, `Down`, `Left`, `Right` |
| Empty | `None` |

---

## 🎮 Ready-to-Use Example: *Hi-Fi RUSH* (`profiles/hifi_rush.ini`)

```ini
[Game]
Id=hifi_rush
Name=Hi-Fi RUSH
Author=SlashKBM Community
Notes=Rhythm action layout with Side4 Parry | Esquema rítmico con Parry en botón lateral
Processes=Hi-Fi-RUSH
EnableMouseCamera=false
HorizontalOnlyCamera=false
DefaultPreset=RhythmKBM
DefaultCharacter=Chai

[Actions]
Light=Light Attack | Ataque Ligero | MouseLeft
Heavy=Heavy Attack | Ataque Fuerte | MouseRight
Jump=Jump | Saltar | Space
Dash=Dash / Dodge | Esquivar | LShift
Parry=Parry | Parry | R
Magnet=Magnet Grapple | Gancho Magnético | Q
Partner=Call Partner | Llamar Compañero | E
Special=Special Attack | Ataque Especial | F

[Preset.RhythmKBM]
Label=Rhythm Pro (Side4 Parry) | Ritmo Pro (Lat4 Parry)
Light=LMB,None
Heavy=RMB,None
Jump=Space,None
Dash=Shift,None
Parry=Mouse4,R
Magnet=Q,Mouse5
Partner=E,MMB
Special=F,None

[Character.Chai]
Name=Chai
Hint=Parry on Mouse4 for crisp beat timing | Parry en Lat.4 para clavar el ritmo
ToggleActions=
```

---

## 🤝 Share Your Profiles!
Use **Profile Editor (.ini) → Export .ini** and submit a Pull Request or Issue on [github.com/aanderdc/dmc-kbm-mod](https://github.com/aanderdc/dmc-kbm-mod) so other PC hack & slash players can enjoy your profile!
