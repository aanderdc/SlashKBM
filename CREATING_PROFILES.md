# 🧩 How to Add Any Old No-Mouse Hack & Slash Game (Zero Programming!)

Have an old PC Hack & Slash game (*Ninja Blade*, *X-Blades*, *Samurai Warriors*, *Knights Contract*, *Castlevania*, *Onimusha*, or a PS2/PS3 emulator game) that **only lets you play on keyboard (`J/K/L/I` + Arrows)** and completely ignores your mouse?

With **AnderDracoKBM**, you can give it full **Mouse Combat + Mouse Camera** in **3 simple steps** — no programming and no hunting for Steam mod directories!

---

## 🤔 First: What is an `.ini` file?
An `.ini` file is just a **plain text file** that opens in Windows **Notepad**.
- Every game has its own `.ini` inside the **`profiles/`** folder (right next to `AnderDracoKBM.exe` or `AnderDracoKBM.ahk`).
- When you launch that game, AnderDracoKBM reads its text file and translates your mouse clicks and mouse movement into the keyboard keys the old game expects.

---

## 🚀 Step-by-Step Example: Adding *Ninja Blade* (2009 Keyboard-Only PC Port)

### Step 1: Check the game's keyboard keys
Open the old game's **Options → Keyboard Controls** and write down the keys it uses:
- Fast Sword = `J`
- Heavy Sword = `I`
- Ninjutsu = `L`
- Jump = `K`
- Guard / Dodge = `LShift`
- Camera = Arrow Keys (`Up, Down, Left, Right`)

### Step 2: Find the game's `.exe` name (30 seconds)
1. While the game is running, press **`Ctrl + Shift + Esc`** to open **Task Manager**.
2. Click the **Details** tab and find the game (e.g. `NinjaBlade.exe`).
3. Remove `.exe` → **`NinjaBlade`**.

### Step 3: Create your `.ini` file

- **Easiest way (`AnderDracoKBM.exe`):** Click **`+ New Game`**, type the Game Name + Process Name (`NinjaBlade`), check *"Enable mouse-to-arrow camera"*, and click the buttons in **Controls** & **Profile Editor**!
- **Notepad way (works for both `AnderDracoKBM.ahk` and `.exe`):**
  1. Open the **`profiles/`** folder.
  2. Copy **`_TEMPLATE.ini`** and rename the copy to **`ninja_blade.ini`** (**remove the leading `_`**, otherwise it's ignored).
  3. Open `ninja_blade.ini` in **Notepad** and paste:

```ini
[Game]
Id=ninja_blade
Name=Ninja Blade (2009 PC)
Author=YourName
Notes=Old PC port with mouse combat & camera added! | Hack & Slash antiguo con ratón y cámara
Processes=NinjaBlade
EnableMouseCamera=true
HorizontalOnlyCamera=false
DefaultPreset=ModernKBM
DefaultCharacter=Ken
CameraKeys=Up,Down,Left,Right

[Actions]
; Format: ActionId = English Name | Spanish Name | InGameKeyboardKey
LightAttack=Fast Sword | Espada Rápida | J
HeavyAttack=Heavy Sword | Espada Fuerte | I
Ninjutsu=Shuriken / Ninjutsu | Shuriken / Ninjutsu | L
Jump=Jump | Saltar | K
Guard=Block / Dodge | Bloquear / Esquivar | LShift

[Preset.ModernKBM]
Label=Modern KBM | KBM Moderno
; Format: ActionId = YourPrimaryMouseOrKey, YourSecondaryOrNone
LightAttack=LMB,None
HeavyAttack=RMB,None
Ninjutsu=Mouse4,F
Jump=Space,None
Guard=Shift,Mouse5

[Character.Ken]
Name=Ken Ogawa
Hint=LMB Sword · RMB Heavy · Side4 Ninjutsu · Mouse moves camera!
ToggleActions=
```

  4. Save (`Ctrl + S`) and click **`Reload .ini`** inside AnderDracoKBM!

---

## ⌨️ Key Name Cheat Sheet

| Physical Button | Write in `.ini` |
|---|---|
| Left / Right / Middle Click | `LMB`, `RMB`, `MMB` |
| Side Mouse Buttons | `Mouse4`, `Mouse5` |
| Mouse Scroll Wheel | `WheelUp`, `WheelDown` |
| Modifiers | `Shift`, `Ctrl`, `Alt` |
| Letters / Numbers / Arrows | `A`-`Z`, `0`-`9`, `Space`, `Tab`, `Up`, `Down`, `Left`, `Right` |
| Unbound | `None` |

---

## 📤 Sharing With Friends
Send them just your small `.ini` file — they click **`Import .ini`** inside AnderDracoKBM and play immediately!
