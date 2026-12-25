#Requires AutoHotkey v2.0
#SingleInstance Force
#UseHook true
SendMode("Event")
SetKeyDelay(-1, -1)
ProcessSetPriority("AboveNormal")
A_MaxHotkeysPerInterval := 400

; ============================================================================
; SlashKBM v2.1.0 — Universal Hack & Slash KBM Engine (AutoHotkey v2 Edition)
; 100% plain-text, open-source, zero-binary edition.
; Reads the EXACT SAME community profiles/*.ini files as SlashKBM.exe!
;
; Features:
; - Auto-detects any game listed in profiles/*.ini (ignoring _TEMPLATE.ini)
; - Dynamic per-game actions, presets (F2), characters (F4), & Toggle Hold
; - Character SwapActions & Override.* support (e.g. Lady, Nero, Vergil, 2B, Rosa)
; - Live key/mouse rebinding directly saved back to profiles/<game>.ini
; - Continuous & Proportional variable-speed mouse camera (WM_INPUT Raw Input)
; - Configurable global hotkeys (F1/F2/F3/F4) + Alt+Tab / Alt+F4 safety
; - Bilingual EN / ES dark GUI + System Tray + Floating HUD Toast
;
; GitHub: https://github.com/aanderdc/SlashKBM
; ============================================================================

global AppVersion := "2.1.0"
global SettingsPath := A_ScriptDir "\slashkbm_ahk_settings.ini"
global ProfilesDir := DirExist(A_ScriptDir "\profiles") ? (A_ScriptDir "\profiles") : (DirExist(A_ScriptDir "\..\profiles") ? (A_ScriptDir "\..\profiles") : (A_ScriptDir "\profiles"))

global Cfg := Map(
    "Language", "auto",
    "Enabled", 1,
    "MouseCameraMaster", 1,
    "ProportionalCamera", 0,
    "LockCursor", 1,
    "ShowToast", 1,
    "AutoPauseOnEsc", 0,
    "SelectedGameId", "dmc4se",
    "HkToggleMod", "F1",
    "HkSwitchPreset", "F2",
    "HkToggleCamera", "F3",
    "HkCycleChar", "F4",
    "SensX", 1.0,
    "SensY", 0.85,
    "Deadzone", 2,
    "ReleaseDelayMs", 45,
    "WheelPulseMs", 45,
    "InvertX", 0,
    "InvertY", 0
)

; --- Dynamic Profile Store ---
global Games := []              ; Array of GameProfile Maps
global GamesById := Map()       ; lower(id) -> GameProfile
global ProcessToGame := Map()   ; lower(proc.exe) -> GameProfile

; --- Runtime State ---
global CurLang := "en"
global ActiveGame := 0          ; Currently detected foreground GameProfile or 0
global BackgroundGame := 0      ; Open configured game detected in background
global BgScanCounter := 0
global ActiveHwnd := 0
global CursorClipped := false
global IsCapturing := false
global CaptureAllowReserved := false
global CaptureResult := ""
global CaptureCancelled := false
global CaptureDone := false
global CaptureGui := 0
global CaptureHook := 0

global RegisteredHotkeys := []
global RegisteredGlobalHotkeys := []
global SourceToTarget := Map()
global TargetRefCount := Map()
global ToggledHeldActions := Map()
global PhysDownToggleSources := Map()
global PulseExpiry := Map()

global CamHeldX := ""
global CamHeldY := ""
global CamWantedX := ""
global CamWantedY := ""
global CamDutyX := 1.0
global CamDutyY := 1.0
global CamHoldUntilX := 0
global CamHoldUntilY := 0

global MainGui := 0
global ToastGui := 0
global Ctrl := Map()
global RowControls := []        ; Dynamic binding rows on Controls tab
global ToggleCheckboxes := []   ; Dynamic Toggle Hold checkboxes

; ============================================================================
; Initialization
; ============================================================================
LoadAllProfiles()
if (A_Args.Length >= 1 && StrLower(A_Args[1]) = "--selftest") {
    RunAhkSelfTest()
    ExitApp(0)
}
LoadSettings(SettingsPath)
ResolveLanguage()
BuildMainGui()
BuildTrayMenu()
RegisterRawMouse(MainGui.Hwnd)
RebuildGlobalHotkeys()
RebuildDynamicHotkeys()
OnMessage(0x00FF, OnRawInputMessage)
OnExit(CleanupOnExit)
SetTimer(PollActiveWindow, 90)
SetTimer(UpdateTimers, 12)
RefreshAllUi()
MainGui.Show("w880 h670")
return

; ============================================================================
; Canonical Input Mapping (SlashKBM .ini <-> AutoHotkey v2)
; ============================================================================
IniKeyToAhk(raw) {
    s := Trim(raw)
    if (s = "" || StrLower(s) = "none")
        return ""
    low := StrLower(s)
    switch low {
        case "mouseleft", "lmb", "lbutton": return "LButton"
        case "mouseright", "rmb", "rbutton": return "RButton"
        case "mousemiddle", "mmb", "mbutton": return "MButton"
        case "mousex1", "mouse4", "xbutton1", "side4": return "XButton1"
        case "mousex2", "mouse5", "xbutton2", "side5": return "XButton2"
        case "mousewheelup", "wheelup": return "WheelUp"
        case "mousewheeldown", "wheeldown": return "WheelDown"
        case "lshift", "shift", "leftshift": return "LShift"
        case "rshift", "rightshift": return "RShift"
        case "lctrl", "ctrl", "lcontrol", "leftctrl": return "LControl"
        case "rctrl", "rcontrol", "rightctrl": return "RControl"
        case "lalt", "alt", "leftalt": return "LAlt"
        case "ralt", "rightalt": return "RAlt"
        case "esc", "escape": return "Escape"
        case "d0": return "0"
        case "d1": return "1"
        case "d2": return "2"
        case "d3": return "3"
        case "d4": return "4"
        case "d5": return "5"
        case "d6": return "6"
        case "d7": return "7"
        case "d8": return "8"
        case "d9": return "9"
    }
    if (StrLen(s) = 1 && RegExMatch(s, "^[A-Za-z]$"))
        return StrLower(s)
    return s
}

AhkKeyToIni(k) {
    s := Trim(k)
    if (s = "")
        return "None"
    low := StrLower(s)
    switch low {
        case "lbutton": return "MouseLeft"
        case "rbutton": return "MouseRight"
        case "mbutton": return "MouseMiddle"
        case "xbutton1": return "MouseX1"
        case "xbutton2": return "MouseX2"
        case "wheelup": return "MouseWheelUp"
        case "wheeldown": return "MouseWheelDown"
        case "lcontrol": return "LCtrl"
        case "rcontrol": return "RCtrl"
        case "0", "1", "2", "3", "4", "5", "6", "7", "8", "9": return "D" low
    }
    if (StrLen(s) = 1 && RegExMatch(s, "^[A-Za-z]$"))
        return StrUpper(s)
    return s
}

ParseBool(val, fallback := 0) {
    low := StrLower(Trim(val))
    if (low = "1" || low = "true" || low = "yes" || low = "on")
        return 1
    if (low = "0" || low = "false" || low = "no" || low = "off")
        return 0
    return fallback
}

SplitBilingual(raw) {
    parts := StrSplit(raw, "|")
    en := Trim(parts[1])
    es := (parts.Length >= 2 && Trim(parts[2]) != "") ? Trim(parts[2]) : en
    return [en, es]
}

; ============================================================================
; Dynamic profiles/*.ini Loader & Saver
; ============================================================================
LoadAllProfiles() {
    global Games, GamesById, ProcessToGame, ProfilesDir
    Games := []
    GamesById := Map()
    ProcessToGame := Map()

    if DirExist(ProfilesDir) {
        files := []
        Loop Files, ProfilesDir "\*.ini" {
            if (SubStr(A_LoopFileName, 1, 1) = "_")
                continue
            files.Push(A_LoopFileFullPath)
        }
        for filePath in files {
            try {
                gp := LoadGameProfileIni(filePath)
                if (IsObject(gp) && gp["Actions"].Length > 0) {
                    Games.Push(gp)
                    GamesById[StrLower(gp["Id"])] := gp
                    for proc in gp["Processes"] {
                        pNorm := StrLower(proc)
                        if (SubStr(pNorm, -4) != ".exe")
                            pNorm .= ".exe"
                        ProcessToGame[pNorm] := gp
                    }
                }
            }
        }
    }

    if (Games.Length = 0) {
        fb := CreateFallbackProfile()
        Games.Push(fb)
        GamesById[StrLower(fb["Id"])] := fb
        for proc in fb["Processes"] {
            ProcessToGame[StrLower(proc) ".exe"] := fb
        }
    }
}

CreateFallbackProfile() {
    gp := Map(
        "Id", "dmc4se",
        "Name", "Devil May Cry 4 / Special Edition",
        "Author", "Anderdraco",
        "NotesEn", "Starter fallback profile (put profiles/*.ini next to SlashKBM.ahk).",
        "NotesEs", "Perfil de respaldo (coloca profiles/*.ini junto a SlashKBM.ahk).",
        "FilePath", ProfilesDir "\dmc4se.ini",
        "Processes", ["DevilMayCry4SpecialEdition", "DevilMayCry4_DX9", "DevilMayCry4_DX10"],
        "EnableMouseCamera", 1,
        "HorizontalOnlyCamera", 0,
        "CamUp", "Up", "CamDown", "Down", "CamLeft", "Left", "CamRight", "Right",
        "DefaultPreset", "DMC5",
        "DefaultCharacter", "Nero",
        "ActivePreset", "DMC5",
        "ActiveCharacter", "Nero",
        "Actions", [
            Map("Id", "Melee", "En", "Sword / Melee", "Es", "Espada / Melee", "Target", "i"),
            Map("Id", "Style", "En", "Devil Bringer / Style", "Es", "Devil Bringer / Estilo", "Target", "l"),
            Map("Id", "Gun", "En", "Gun / Shoot", "Es", "Pistola / Disparo", "Target", "j"),
            Map("Id", "Jump", "En", "Jump", "Es", "Saltar", "Target", "k"),
            Map("Id", "LockOn", "En", "Lock-On", "Es", "Fijar Objetivo", "Target", "Space")
        ],
        "Presets", [
            Map("Id", "DMC5", "En", "DMC5 Style", "Es", "Estilo DMC5", "Bindings", Map(
                "Melee", ["LButton", ""], "Style", ["RButton", ""], "Gun", ["XButton1", "MButton"],
                "Jump", ["Space", ""], "LockOn", ["LShift", ""]
            ))
        ],
        "Characters", [
            Map("Id", "Nero", "Name", "Nero", "HintEn", "Toggle Gun ON", "HintEs", "Toggle Pistola ON",
                "ForcePreset", "", "ToggleActions", Map("gun", true), "SwapActions", [], "Overrides", Map())
        ]
    )
    return gp
}

LoadGameProfileIni(path) {
    SplitPath(path, , , , &nameNoExt)
    gp := Map(
        "Id", nameNoExt,
        "Name", nameNoExt,
        "Author", "Community",
        "NotesEn", "",
        "NotesEs", "",
        "FilePath", path,
        "Processes", [],
        "EnableMouseCamera", 1,
        "HorizontalOnlyCamera", 0,
        "CamUp", "Up", "CamDown", "Down", "CamLeft", "Left", "CamRight", "Right",
        "DefaultPreset", "",
        "DefaultCharacter", "",
        "ActivePreset", "",
        "ActiveCharacter", "",
        "Actions", [],
        "Presets", [],
        "Characters", []
    )

    content := FileRead(path, "UTF-8")
    sec := ""
    curPreset := 0
    curChar := 0

    for rawLine in StrSplit(content, "`n", "`r") {
        line := Trim(rawLine)
        if (line = "" || SubStr(line, 1, 1) = ";" || SubStr(line, 1, 1) = "#")
            continue

        if (SubStr(line, 1, 1) = "[" && SubStr(line, -1) = "]") {
            sec := Trim(SubStr(line, 2, StrLen(line) - 2))
            curPreset := 0
            curChar := 0

            if (StrLower(SubStr(sec, 1, 7)) = "preset.") {
                pid := Trim(SubStr(sec, 8))
                curPreset := Map("Id", pid, "En", pid, "Es", pid, "Bindings", Map())
                gp["Presets"].Push(curPreset)
            } else if (StrLower(SubStr(sec, 1, 10)) = "character.") {
                cid := Trim(SubStr(sec, 11))
                curChar := Map("Id", cid, "Name", cid, "HintEn", "", "HintEs", "",
                    "ForcePreset", "", "ToggleActions", Map(), "SwapActions", [], "Overrides", Map())
                gp["Characters"].Push(curChar)
            }
            continue
        }

        eq := InStr(line, "=")
        if (eq <= 1)
            continue
        key := Trim(SubStr(line, 1, eq - 1))
        val := Trim(SubStr(line, eq + 1))
        lowSec := StrLower(sec)
        lowKey := StrLower(key)

        if (lowSec = "game") {
            if (lowKey = "id")
                gp["Id"] := val
            else if (lowKey = "name")
                gp["Name"] := val
            else if (lowKey = "author")
                gp["Author"] := val
            else if (lowKey = "notes") {
                bi := SplitBilingual(val)
                gp["NotesEn"] := bi[1]
                gp["NotesEs"] := bi[2]
            } else if (lowKey = "processes") {
                gp["Processes"] := []
                for p in StrSplit(val, ",") {
                    c := Trim(p)
                    if (StrLower(SubStr(c, -4)) = ".exe")
                        c := SubStr(c, 1, StrLen(c) - 4)
                    if (c != "")
                        gp["Processes"].Push(c)
                }
            } else if (lowKey = "enablemousecamera")
                gp["EnableMouseCamera"] := ParseBool(val, 1)
            else if (lowKey = "horizontalonlycamera")
                gp["HorizontalOnlyCamera"] := ParseBool(val, 0)
            else if (lowKey = "defaultpreset")
                gp["DefaultPreset"] := val
            else if (lowKey = "defaultcharacter")
                gp["DefaultCharacter"] := val
            else if (lowKey = "camerakeys") {
                ck := StrSplit(val, ",")
                if (ck.Length >= 4) {
                    gp["CamUp"] := IniKeyToAhk(ck[1])
                    gp["CamDown"] := IniKeyToAhk(ck[2])
                    gp["CamLeft"] := IniKeyToAhk(ck[3])
                    gp["CamRight"] := IniKeyToAhk(ck[4])
                }
            }
        } else if (lowSec = "actions") {
            parts := StrSplit(val, "|")
            if (parts.Length >= 3) {
                gp["Actions"].Push(Map("Id", key, "En", Trim(parts[1]), "Es", Trim(parts[2]), "Target", IniKeyToAhk(parts[3])))
            } else if (parts.Length = 2) {
                gp["Actions"].Push(Map("Id", key, "En", Trim(parts[1]), "Es", Trim(parts[1]), "Target", IniKeyToAhk(parts[2])))
            }
        } else if IsObject(curPreset) {
            if (lowKey = "label") {
                bi := SplitBilingual(val)
                curPreset["En"] := bi[1]
                curPreset["Es"] := bi[2]
            } else {
                bp := StrSplit(val, ",")
                p1 := (bp.Length >= 1) ? IniKeyToAhk(bp[1]) : ""
                p2 := (bp.Length >= 2) ? IniKeyToAhk(bp[2]) : ""
                curPreset["Bindings"][key] := [p1, p2]
            }
        } else if IsObject(curChar) {
            if (lowKey = "name")
                curChar["Name"] := val
            else if (lowKey = "hint") {
                bi := SplitBilingual(val)
                curChar["HintEn"] := bi[1]
                curChar["HintEs"] := bi[2]
            } else if (lowKey = "forcepreset")
                curChar["ForcePreset"] := val
            else if (lowKey = "toggleactions") {
                curChar["ToggleActions"] := Map()
                for ta in StrSplit(val, ",") {
                    t := StrLower(Trim(ta))
                    if (t != "")
                        curChar["ToggleActions"][t] := true
                }
            } else if (lowKey = "swapactions") {
                curChar["SwapActions"] := []
                for sw in StrSplit(val, ",") {
                    ab := StrSplit(sw, ":")
                    if (ab.Length = 2 && Trim(ab[1]) != "" && Trim(ab[2]) != "")
                        curChar["SwapActions"].Push([Trim(ab[1]), Trim(ab[2])])
                }
            } else if (SubStr(lowKey, 1, 9) = "override.") {
                actId := Trim(SubStr(key, 10))
                if (actId != "") {
                    bp := StrSplit(val, ",")
                    p1 := (bp.Length >= 1) ? IniKeyToAhk(bp[1]) : ""
                    p2 := (bp.Length >= 2) ? IniKeyToAhk(bp[2]) : ""
                    curChar["Overrides"][actId] := [p1, p2]
                }
            }
        }
    }

    if (gp["Presets"].Length = 0)
        gp["Presets"].Push(Map("Id", "Default", "En", "Default Layout", "Es", "Esquema Predeterminado", "Bindings", Map()))
    if (gp["Characters"].Length = 0)
        gp["Characters"].Push(Map("Id", "Default", "Name", "Default", "HintEn", "", "HintEs", "",
            "ForcePreset", "", "ToggleActions", Map(), "SwapActions", [], "Overrides", Map()))

    if (gp["DefaultPreset"] = "")
        gp["DefaultPreset"] := gp["Presets"][1]["Id"]
    if (gp["DefaultCharacter"] = "")
        gp["DefaultCharacter"] := gp["Characters"][1]["Id"]
    gp["ActivePreset"] := gp["DefaultPreset"]
    gp["ActiveCharacter"] := gp["DefaultCharacter"]
    return gp
}

SaveGameProfileIni(gp) {
    if (!IsObject(gp) || gp["FilePath"] = "")
        return
    try {
        out := "; =============================================================================`r`n"
        out .= "; SlashKBM Game Profile: " gp["Name"] "`r`n"
        out .= "; Community-editable .ini profile. Shared by SlashKBM.exe & SlashKBM.ahk`r`n"
        out .= "; =============================================================================`r`n`r`n"

        out .= "[Game]`r`n"
        out .= "Id=" gp["Id"] "`r`n"
        out .= "Name=" gp["Name"] "`r`n"
        out .= "Author=" gp["Author"] "`r`n"
        if (gp["NotesEn"] != "" || gp["NotesEs"] != "")
            out .= "Notes=" gp["NotesEn"] " | " gp["NotesEs"] "`r`n"
        out .= "Processes=" JoinArr(gp["Processes"], ",") "`r`n"
        out .= "EnableMouseCamera=" (gp["EnableMouseCamera"] ? "true" : "false") "`r`n"
        out .= "HorizontalOnlyCamera=" (gp["HorizontalOnlyCamera"] ? "true" : "false") "`r`n"
        out .= "DefaultPreset=" gp["ActivePreset"] "`r`n"
        out .= "DefaultCharacter=" gp["ActiveCharacter"] "`r`n"
        out .= "CameraKeys=" AhkKeyToIni(gp["CamUp"]) "," AhkKeyToIni(gp["CamDown"]) "," AhkKeyToIni(gp["CamLeft"]) "," AhkKeyToIni(gp["CamRight"]) "`r`n`r`n"

        out .= "[Actions]`r`n"
        for a in gp["Actions"] {
            out .= a["Id"] "=" a["En"] " | " a["Es"] " | " AhkKeyToIni(a["Target"]) "`r`n"
        }
        out .= "`r`n"

        for p in gp["Presets"] {
            out .= "[Preset." p["Id"] "]`r`n"
            out .= "Label=" p["En"] " | " p["Es"] "`r`n"
            for a in gp["Actions"] {
                b := p["Bindings"].Has(a["Id"]) ? p["Bindings"][a["Id"]] : ["", ""]
                out .= a["Id"] "=" AhkKeyToIni(b[1]) "," AhkKeyToIni(b[2]) "`r`n"
            }
            out .= "`r`n"
        }

        for c in gp["Characters"] {
            out .= "[Character." c["Id"] "]`r`n"
            out .= "Name=" c["Name"] "`r`n"
            out .= "Hint=" c["HintEn"] " | " c["HintEs"] "`r`n"
            if (c["ForcePreset"] != "")
                out .= "ForcePreset=" c["ForcePreset"] "`r`n"
            tArr := []
            for a in gp["Actions"] {
                if c["ToggleActions"].Has(StrLower(a["Id"]))
                    tArr.Push(a["Id"])
            }
            out .= "ToggleActions=" JoinArr(tArr, ",") "`r`n"
            if (c["SwapActions"].Length > 0) {
                swArr := []
                for sw in c["SwapActions"]
                    swArr.Push(sw[1] ":" sw[2])
                out .= "SwapActions=" JoinArr(swArr, ",") "`r`n"
            }
            for ovKey, ovVal in c["Overrides"] {
                out .= "Override." ovKey "=" AhkKeyToIni(ovVal[1]) "," AhkKeyToIni(ovVal[2]) "`r`n"
            }
            out .= "`r`n"
        }

        f := FileOpen(gp["FilePath"], "w", "UTF-8-RAW")
        f.Write(out)
        f.Close()
    }
}

JoinArr(arr, sep) {
    s := ""
    for i, v in arr {
        if (i > 1)
            s .= sep
        s .= v
    }
    return s
}

; ============================================================================
; Profile Helpers
; ============================================================================
GetSelectedGame() {
    global Games, GamesById, Cfg
    k := StrLower(Cfg["SelectedGameId"])
    if GamesById.Has(k)
        return GamesById[k]
    return Games[1]
}

GetContextGame() {
    global ActiveGame
    return IsObject(ActiveGame) ? ActiveGame : GetSelectedGame()
}

FindActionDef(gp, actId) {
    low := StrLower(actId)
    for a in gp["Actions"] {
        if (StrLower(a["Id"]) = low)
            return a
    }
    return 0
}

FindPresetDef(gp, presetId) {
    low := StrLower(presetId)
    for p in gp["Presets"] {
        if (StrLower(p["Id"]) = low)
            return p
    }
    return gp["Presets"][1]
}

FindCharDef(gp, charId) {
    low := StrLower(charId)
    for c in gp["Characters"] {
        if (StrLower(c["Id"]) = low)
            return c
    }
    return gp["Characters"][1]
}

GetEffectivePreset(gp) {
    ch := FindCharDef(gp, gp["ActiveCharacter"])
    if (IsObject(ch) && ch["ForcePreset"] != "") {
        return FindPresetDef(gp, ch["ForcePreset"])
    }
    return FindPresetDef(gp, gp["ActivePreset"])
}

; ============================================================================
; Global Settings Load / Save
; ============================================================================
LoadSettings(path) {
    global Cfg, Games
    if !FileExist(path) {
        SaveSettings(path)
        return
    }
    try {
        Cfg["Language"] := IniRead(path, "General", "Language", Cfg["Language"])
        Cfg["Enabled"] := Integer(IniRead(path, "General", "Enabled", Cfg["Enabled"]))
        Cfg["MouseCameraMaster"] := Integer(IniRead(path, "General", "MouseCameraMaster", Cfg["MouseCameraMaster"]))
        Cfg["ProportionalCamera"] := Integer(IniRead(path, "General", "ProportionalCamera", Cfg["ProportionalCamera"]))
        Cfg["LockCursor"] := Integer(IniRead(path, "General", "LockCursor", Cfg["LockCursor"]))
        Cfg["ShowToast"] := Integer(IniRead(path, "General", "ShowToast", Cfg["ShowToast"]))
        Cfg["AutoPauseOnEsc"] := Integer(IniRead(path, "General", "AutoPauseOnEsc", Cfg["AutoPauseOnEsc"]))
        Cfg["SelectedGameId"] := IniRead(path, "General", "SelectedGameId", Cfg["SelectedGameId"])

        Cfg["HkToggleMod"] := IniRead(path, "Hotkeys", "HkToggleMod", Cfg["HkToggleMod"])
        Cfg["HkSwitchPreset"] := IniRead(path, "Hotkeys", "HkSwitchPreset", Cfg["HkSwitchPreset"])
        Cfg["HkToggleCamera"] := IniRead(path, "Hotkeys", "HkToggleCamera", Cfg["HkToggleCamera"])
        Cfg["HkCycleChar"] := IniRead(path, "Hotkeys", "HkCycleChar", Cfg["HkCycleChar"])

        Cfg["SensX"] := Float(StrReplace(IniRead(path, "Camera", "SensX", Cfg["SensX"]), ",", "."))
        Cfg["SensY"] := Float(StrReplace(IniRead(path, "Camera", "SensY", Cfg["SensY"]), ",", "."))
        Cfg["Deadzone"] := Integer(IniRead(path, "Camera", "Deadzone", Cfg["Deadzone"]))
        Cfg["ReleaseDelayMs"] := Integer(IniRead(path, "Camera", "ReleaseDelayMs", Cfg["ReleaseDelayMs"]))
        Cfg["WheelPulseMs"] := Integer(IniRead(path, "Camera", "WheelPulseMs", Cfg["WheelPulseMs"]))
        Cfg["InvertX"] := Integer(IniRead(path, "Camera", "InvertX", Cfg["InvertX"]))
        Cfg["InvertY"] := Integer(IniRead(path, "Camera", "InvertY", Cfg["InvertY"]))

        for g in Games {
            pr := IniRead(path, "LastSession", "Preset." g["Id"], "")
            if (pr != "")
                g["ActivePreset"] := pr
            ch := IniRead(path, "LastSession", "Character." g["Id"], "")
            if (ch != "")
                g["ActiveCharacter"] := ch
        }
    }
}

SaveSettings(path := "") {
    global SettingsPath, Cfg, Games
    if (path = "")
        path := SettingsPath
    try {
        IniWrite(Cfg["Language"], path, "General", "Language")
        IniWrite(Cfg["Enabled"], path, "General", "Enabled")
        IniWrite(Cfg["MouseCameraMaster"], path, "General", "MouseCameraMaster")
        IniWrite(Cfg["ProportionalCamera"], path, "General", "ProportionalCamera")
        IniWrite(Cfg["LockCursor"], path, "General", "LockCursor")
        IniWrite(Cfg["ShowToast"], path, "General", "ShowToast")
        IniWrite(Cfg["AutoPauseOnEsc"], path, "General", "AutoPauseOnEsc")
        IniWrite(Cfg["SelectedGameId"], path, "General", "SelectedGameId")

        IniWrite(Cfg["HkToggleMod"], path, "Hotkeys", "HkToggleMod")
        IniWrite(Cfg["HkSwitchPreset"], path, "Hotkeys", "HkSwitchPreset")
        IniWrite(Cfg["HkToggleCamera"], path, "Hotkeys", "HkToggleCamera")
        IniWrite(Cfg["HkCycleChar"], path, "Hotkeys", "HkCycleChar")

        IniWrite(Format("{:.2f}", Cfg["SensX"]), path, "Camera", "SensX")
        IniWrite(Format("{:.2f}", Cfg["SensY"]), path, "Camera", "SensY")
        IniWrite(Cfg["Deadzone"], path, "Camera", "Deadzone")
        IniWrite(Cfg["ReleaseDelayMs"], path, "Camera", "ReleaseDelayMs")
        IniWrite(Cfg["WheelPulseMs"], path, "Camera", "WheelPulseMs")
        IniWrite(Cfg["InvertX"], path, "Camera", "InvertX")
        IniWrite(Cfg["InvertY"], path, "Camera", "InvertY")

        for g in Games {
            IniWrite(g["ActivePreset"], path, "LastSession", "Preset." g["Id"])
            IniWrite(g["ActiveCharacter"], path, "LastSession", "Character." g["Id"])
        }
    }
}

; ============================================================================
; Localization (EN / ES)
; ============================================================================
ResolveLanguage() {
    global Cfg, CurLang
    lang := StrLower(Cfg["Language"])
    if (lang = "es" || lang = "en") {
        CurLang := lang
        return
    }
    CurLang := (SubStr(A_Language, -2) = "0a" || SubStr(A_Language, -2) = "0A") ? "es" : "en"
}

T(enText, esText) {
    global CurLang
    return (CurLang = "es") ? ((esText != "") ? esText : enText) : ((enText != "") ? enText : esText)
}

GetKeyDisplayLabel(k) {
    if (k = "")
        return T("(Unbound)", "(Vacío)")
    switch k {
        case "LButton": return T("Left Click (LMB)", "Clic Izq.")
        case "RButton": return T("Right Click (RMB)", "Clic Der.")
        case "MButton": return T("Middle Click (MMB)", "Clic Rueda")
        case "XButton1": return T("Mouse Side 4 (Back)", "Botón Lat. 4")
        case "XButton2": return T("Mouse Side 5 (Fwd)", "Botón Lat. 5")
        case "WheelUp": return T("Wheel Up", "Rueda Arriba")
        case "WheelDown": return T("Wheel Down", "Rueda Abajo")
        case "Space": return T("Space", "Espacio")
        case "LShift": return T("Left Shift", "Shift Izq.")
        case "RShift": return T("Right Shift", "Shift Der.")
        case "LControl": return T("Left Ctrl", "Ctrl Izq.")
        case "RControl": return T("Right Ctrl", "Ctrl Der.")
        case "LAlt": return T("Left Alt", "Alt Izq.")
        case "RAlt": return T("Right Alt", "Alt Der.")
        default: return StrUpper(k)
    }
}

; ============================================================================
; Dynamic Global & Combat Hotkeys (Driven by Active Game Profile)
; ============================================================================
IsGlobalHotkeyContext(*) {
    global IsCapturing, ActiveGame, MainGui
    return (!IsCapturing && (IsObject(ActiveGame) || (IsObject(MainGui) && WinActive("ahk_id " MainGui.Hwnd))))
}

IsAutoPauseEscContext(*) {
    global IsCapturing, ActiveGame, ActiveHwnd, Cfg
    return (!IsCapturing && Cfg["AutoPauseOnEsc"] = 1 && IsObject(ActiveGame) && ActiveHwnd && WinActive("ahk_id " ActiveHwnd) && !GetKeyState("Alt", "P"))
}

IsRemapActive(*) {
    global Cfg, ActiveGame, ActiveHwnd, IsCapturing
    return (!IsCapturing && Cfg["Enabled"] && IsObject(ActiveGame) && ActiveHwnd && WinActive("ahk_id " ActiveHwnd))
}

IsRemapActiveNoAlt(*) {
    return (IsRemapActive() && !GetKeyState("Alt", "P"))
}

RebuildGlobalHotkeys() {
    global RegisteredGlobalHotkeys, Cfg

    for entry in RegisteredGlobalHotkeys {
        HotIf(entry.cond)
        try Hotkey(entry.hk, "Off")
    }
    RegisteredGlobalHotkeys := []

    HotIf(IsGlobalHotkeyContext)
    RegisterOneGlobalHk(Cfg["HkToggleMod"], (*) => ToggleModEnabled(true))
    RegisterOneGlobalHk(Cfg["HkSwitchPreset"], (*) => CyclePreset(true))
    RegisterOneGlobalHk(Cfg["HkToggleCamera"], (*) => ToggleMouseCamera(true))
    RegisterOneGlobalHk(Cfg["HkCycleChar"], (*) => CycleCharacter(true))

    HotIf(IsAutoPauseEscContext)
    try {
        Hotkey("~Escape", (*) => ToggleModEnabled(true), "On")
        RegisteredGlobalHotkeys.Push({ cond: IsAutoPauseEscContext, hk: "~Escape" })
    }
    HotIf()
}

RegisterOneGlobalHk(keyName, fn) {
    global RegisteredGlobalHotkeys
    k := Trim(keyName)
    if (k = "")
        return
    try {
        Hotkey(k, fn, "On")
        RegisteredGlobalHotkeys.Push({ cond: IsGlobalHotkeyContext, hk: k })
    }
}

RebuildDynamicHotkeys() {
    global RegisteredHotkeys
    ReleaseAllHeldInputs()

    for entry in RegisteredHotkeys {
        HotIf(entry.cond)
        try Hotkey(entry.hk, "Off")
    }
    RegisteredHotkeys := []

    gp := GetContextGame()
    if !IsObject(gp)
        return

    preset := GetEffectivePreset(gp)
    ch := FindCharDef(gp, gp["ActiveCharacter"])

    effBindings := Map()
    for a in gp["Actions"] {
        if preset["Bindings"].Has(a["Id"]) {
            pair := preset["Bindings"][a["Id"]]
            effBindings[a["Id"]] := [pair[1], pair[2]]
        } else {
            effBindings[a["Id"]] := ["", ""]
        }
    }

    if IsObject(ch) {
        for ovKey, ovPair in ch["Overrides"] {
            effBindings[ovKey] := [ovPair[1], ovPair[2]]
        }
        for sw in ch["SwapActions"] {
            if (effBindings.Has(sw[1]) && effBindings.Has(sw[2])) {
                tmp := effBindings[sw[1]]
                effBindings[sw[1]] := effBindings[sw[2]]
                effBindings[sw[2]] := tmp
            }
        }
    }

    seenSources := Map()
    for a in gp["Actions"] {
        actId := a["Id"]
        pair := effBindings[actId]
        for idx in [1, 2] {
            src := Trim(pair[idx])
            if (src = "")
                continue
            srcNorm := StrLower(src)
            if seenSources.Has(srcNorm)
                continue
            seenSources[srcNorm] := true

            condFn := (srcNorm = "tab" || srcNorm = "f4" || srcNorm = "escape") ? IsRemapActiveNoAlt : IsRemapActive
            HotIf(condFn)

            if (src = "WheelUp" || src = "WheelDown") {
                hkPulse := "*" src
                try {
                    Hotkey(hkPulse, MakePulseCallback(actId), "On")
                    RegisteredHotkeys.Push({ cond: condFn, hk: hkPulse })
                }
            } else {
                hkDown := "*" src
                hkUp := "*" src " up"
                try {
                    Hotkey(hkDown, MakeDownCallback(src, actId), "On")
                    RegisteredHotkeys.Push({ cond: condFn, hk: hkDown })
                    Hotkey(hkUp, MakeUpCallback(src, actId), "On")
                    RegisteredHotkeys.Push({ cond: condFn, hk: hkUp })
                }
            }
        }
    }
    HotIf()
}

MakeDownCallback(src, actId) {
    return (*) => HandleActionDown(src, actId)
}

MakeUpCallback(src, actId) {
    return (*) => HandleActionUp(src, actId)
}

MakePulseCallback(actId) {
    return (*) => HandleActionPulse(actId)
}

; ============================================================================
; Foreground Game Detection & Cursor Confinement
; ============================================================================
DetectForegroundGame() {
    global ProcessToGame
    try {
        proc := StrLower(WinGetProcessName("A"))
        if ProcessToGame.Has(proc)
            return ProcessToGame[proc]
    }
    return 0
}

PollActiveWindow() {
    global ActiveGame, ActiveHwnd, Cfg, IsCapturing
    prevGame := ActiveGame
    newGame := DetectForegroundGame()
    newHwnd := 0
    if IsObject(newGame) {
        try newHwnd := WinGetID("A")
    }

    if (IsObject(prevGame) && !IsObject(newGame)) {
        ReleaseAllHeldInputs()
        UnclipCursor()
    }

    ActiveGame := newGame
    ActiveHwnd := newHwnd

    switched := (IsObject(prevGame) != IsObject(newGame)) || (IsObject(prevGame) && IsObject(newGame) && prevGame["Id"] != newGame["Id"])
    if switched {
        if IsObject(newGame) {
            Cfg["SelectedGameId"] := newGame["Id"]
            RebuildDynamicHotkeys()
            RefreshAllUi()
            if Cfg["ShowToast"] {
                pr := GetEffectivePreset(newGame)
                ch := FindCharDef(newGame, newGame["ActiveCharacter"])
                ShowToast(T("GAME DETECTED: ", "JUEGO DETECTADO: ") newGame["Name"], T(pr["En"], pr["Es"]) " · " ch["Name"])
            }
        } else {
            RefreshStatusOnly()
        }
    }

    if (!IsCapturing && Cfg["Enabled"] && IsObject(ActiveGame) && ActiveHwnd && Cfg["LockCursor"] && Cfg["MouseCameraMaster"] && ActiveGame["EnableMouseCamera"])
        ClipCursorToHwnd(ActiveHwnd)
    else
        UnclipCursor()

    ; Background game check so Alt+Tabbing to SlashKBM shows "DETECTED: <Game>"
    global BackgroundGame, BgScanCounter, ProcessToGame
    if IsObject(ActiveGame) {
        if (!IsObject(BackgroundGame) || BackgroundGame["Id"] != ActiveGame["Id"]) {
            BackgroundGame := ActiveGame
            RefreshStatusOnly()
        }
    } else {
        BgScanCounter += 1
        if (BgScanCounter >= 10) {
            BgScanCounter := 0
            foundBg := 0
            for procExe, gpObj in ProcessToGame {
                if ProcessExist(procExe) {
                    foundBg := gpObj
                    break
                }
            }
            bgChanged := (IsObject(BackgroundGame) != IsObject(foundBg)) || (IsObject(BackgroundGame) && IsObject(foundBg) && BackgroundGame["Id"] != foundBg["Id"])
            if bgChanged {
                BackgroundGame := foundBg
                RefreshStatusOnly()
            }
        }
    }
}

ClipCursorToHwnd(hwnd) {
    global CursorClipped
    rc := Buffer(16, 0)
    if !DllCall("GetClientRect", "Ptr", hwnd, "Ptr", rc)
        return
    w := NumGet(rc, 8, "Int")
    h := NumGet(rc, 12, "Int")
    if (w < 60 || h < 60)
        return
    ptTL := Buffer(8, 0)
    ptBR := Buffer(8, 0)
    NumPut("Int", 4, "Int", 4, ptTL, 0)
    NumPut("Int", w - 4, "Int", h - 4, ptBR, 0)
    DllCall("ClientToScreen", "Ptr", hwnd, "Ptr", ptTL)
    DllCall("ClientToScreen", "Ptr", hwnd, "Ptr", ptBR)
    clip := Buffer(16, 0)
    NumPut("Int", NumGet(ptTL, 0, "Int"), "Int", NumGet(ptTL, 4, "Int"),
           "Int", NumGet(ptBR, 0, "Int"), "Int", NumGet(ptBR, 4, "Int"), clip, 0)
    DllCall("ClipCursor", "Ptr", clip)
    CursorClipped := true
}

UnclipCursor() {
    global CursorClipped
    if CursorClipped {
        DllCall("ClipCursor", "Ptr", 0)
        CursorClipped := false
    }
}

; ============================================================================
; DirectInput-Safe Input Engine (Dynamic Toggle Hold + Ref Counting)
; ============================================================================
IsMouseButtonName(keyName) {
    return (keyName = "LButton" || keyName = "RButton" || keyName = "MButton"
        || keyName = "XButton1" || keyName = "XButton2" || keyName = "WheelUp" || keyName = "WheelDown")
}

SendTargetEvent(target, isDown) {
    if (target = "")
        return
    state := isDown ? " down" : " up"
    if IsMouseButtonName(target) {
        Send("{Blind}{" target state "}")
        return
    }
    sc := GetKeySC(target)
    if (sc > 0)
        Send("{Blind}{" Format("sc{:03X}", sc) state "}")
    else
        Send("{Blind}{" target state "}")
}

PressTarget(target) {
    global TargetRefCount
    cnt := TargetRefCount.Has(target) ? TargetRefCount[target] : 0
    TargetRefCount[target] := cnt + 1
    if (cnt = 0)
        SendTargetEvent(target, true)
}

ReleaseTarget(target) {
    global TargetRefCount
    if !TargetRefCount.Has(target)
        return
    cnt := TargetRefCount[target] - 1
    if (cnt <= 0) {
        TargetRefCount.Delete(target)
        SendTargetEvent(target, false)
    } else {
        TargetRefCount[target] := cnt
    }
}

HandleActionDown(sourceKey, actId) {
    global ActiveGame, SourceToTarget, ToggledHeldActions, PhysDownToggleSources
    if !IsRemapActive()
        return
    actDef := FindActionDef(ActiveGame, actId)
    if (!IsObject(actDef) || actDef["Target"] = "")
        return
    target := actDef["Target"]

    ch := FindCharDef(ActiveGame, ActiveGame["ActiveCharacter"])
    isToggle := IsObject(ch) && ch["ToggleActions"].Has(StrLower(actId))

    if isToggle {
        if PhysDownToggleSources.Has(sourceKey)
            return
        PhysDownToggleSources[sourceKey] := true
        lowId := StrLower(actId)
        if ToggledHeldActions.Has(lowId) {
            prevTarget := ToggledHeldActions[lowId]
            ToggledHeldActions.Delete(lowId)
            ReleaseTarget(prevTarget)
        } else {
            ToggledHeldActions[lowId] := target
            PressTarget(target)
        }
        return
    }

    if !SourceToTarget.Has(sourceKey) {
        SourceToTarget[sourceKey] := target
        PressTarget(target)
    }
}

HandleActionUp(sourceKey, actId) {
    global SourceToTarget, PhysDownToggleSources
    if PhysDownToggleSources.Has(sourceKey)
        PhysDownToggleSources.Delete(sourceKey)
    if SourceToTarget.Has(sourceKey) {
        target := SourceToTarget[sourceKey]
        SourceToTarget.Delete(sourceKey)
        ReleaseTarget(target)
    }
}

HandleActionPulse(actId) {
    global ActiveGame, PulseExpiry, Cfg
    if !IsRemapActive()
        return
    actDef := FindActionDef(ActiveGame, actId)
    if (!IsObject(actDef) || actDef["Target"] = "")
        return
    target := actDef["Target"]
    if !PulseExpiry.Has(target)
        PressTarget(target)
    PulseExpiry[target] := A_TickCount + Cfg["WheelPulseMs"]
}

ReleaseAllHeldInputs() {
    global TargetRefCount, SourceToTarget, ToggledHeldActions, PhysDownToggleSources, PulseExpiry
    global CamHeldX, CamHeldY, CamWantedX, CamWantedY
    for target, _ in TargetRefCount.Clone() {
        SendTargetEvent(target, false)
    }
    TargetRefCount.Clear()
    SourceToTarget.Clear()
    ToggledHeldActions.Clear()
    PhysDownToggleSources.Clear()
    PulseExpiry.Clear()
    CamHeldX := ""
    CamHeldY := ""
    CamWantedX := ""
    CamWantedY := ""
}

; ============================================================================
; Raw Input Mouse Camera (Continuous + Proportional Variable-Speed Mode)
; ============================================================================
RegisterRawMouse(hwnd) {
    rid := Buffer(8 + A_PtrSize, 0)
    NumPut("UShort", 0x01, rid, 0)
    NumPut("UShort", 0x02, rid, 2)
    NumPut("UInt", 0x00000100, rid, 4)
    NumPut("Ptr", hwnd, rid, 8)
    DllCall("RegisterRawInputDevices", "Ptr", rid, "UInt", 1, "UInt", 8 + A_PtrSize)
}

OnRawInputMessage(wParam, lParam, msg, hwnd) {
    global ActiveGame, Cfg
    global CamHeldX, CamHeldY, CamWantedX, CamWantedY, CamDutyX, CamDutyY, CamHoldUntilX, CamHoldUntilY
    if (!IsRemapActive() || !Cfg["MouseCameraMaster"] || !ActiveGame["EnableMouseCamera"])
        return

    hdrSize := 8 + A_PtrSize * 2
    pcbSize := 0
    DllCall("GetRawInputData", "Ptr", lParam, "UInt", 0x10000003, "Ptr", 0, "UInt*", &pcbSize, "UInt", hdrSize)
    if (pcbSize = 0 || pcbSize > 1024)
        return

    buf := Buffer(pcbSize, 0)
    if (DllCall("GetRawInputData", "Ptr", lParam, "UInt", 0x10000003, "Ptr", buf, "UInt*", &pcbSize, "UInt", hdrSize) != pcbSize)
        return
    if (NumGet(buf, 0, "UInt") != 0)
        return

    usFlags := NumGet(buf, hdrSize, "UShort")
    if (usFlags & 1)
        return

    dx := NumGet(buf, hdrSize + 12, "Int")
    dy := NumGet(buf, hdrSize + 16, "Int")
    dz := Cfg["Deadzone"]
    now := A_TickCount

    effX := (Abs(dx) > dz) ? (dx * Cfg["SensX"]) : 0.0
    effY := (!ActiveGame["HorizontalOnlyCamera"] && Abs(dy) > dz) ? (dy * Cfg["SensY"]) : 0.0
    if Cfg["InvertX"]
        effX := -effX
    if Cfg["InvertY"]
        effY := -effY

    if (Abs(effX) >= 1.5) {
        target := (effX > 0) ? ActiveGame["CamRight"] : ActiveGame["CamLeft"]
        holdMs := Cfg["ReleaseDelayMs"] + Min(25, Integer(Abs(effX) * 0.5))
        CamHoldUntilX := now + holdMs
        CamWantedX := target
        CamDutyX := Cfg["ProportionalCamera"] ? Max(0.28, Min(1.0, Abs(effX) / 14.0)) : 1.0
        if (CamHeldX != target) {
            if (CamHeldX != "")
                ReleaseTarget(CamHeldX)
            CamHeldX := target
            if (CamHeldX != "")
                PressTarget(CamHeldX)
        }
    }

    if (Abs(effY) >= 1.5) {
        target := (effY > 0) ? ActiveGame["CamDown"] : ActiveGame["CamUp"]
        holdMs := Cfg["ReleaseDelayMs"] + Min(25, Integer(Abs(effY) * 0.5))
        CamHoldUntilY := now + holdMs
        CamWantedY := target
        CamDutyY := Cfg["ProportionalCamera"] ? Max(0.28, Min(1.0, Abs(effY) / 14.0)) : 1.0
        if (CamHeldY != target) {
            if (CamHeldY != "")
                ReleaseTarget(CamHeldY)
            CamHeldY := target
            if (CamHeldY != "")
                PressTarget(CamHeldY)
        }
    }
}

UpdateTimers() {
    global CamHeldX, CamHeldY, CamWantedX, CamWantedY, CamDutyX, CamDutyY, CamHoldUntilX, CamHoldUntilY, PulseExpiry, Cfg
    now := A_TickCount
    cyclePhase := Mod(now, 36) / 36.0

    if (now >= CamHoldUntilX) {
        if (CamHeldX != "") {
            ReleaseTarget(CamHeldX)
            CamHeldX := ""
        }
        CamWantedX := ""
    } else if (Cfg["ProportionalCamera"] && CamWantedX != "") {
        shouldHold := (cyclePhase < CamDutyX)
        if (shouldHold && CamHeldX = "") {
            CamHeldX := CamWantedX
            PressTarget(CamHeldX)
        } else if (!shouldHold && CamHeldX != "") {
            ReleaseTarget(CamHeldX)
            CamHeldX := ""
        }
    }

    if (now >= CamHoldUntilY) {
        if (CamHeldY != "") {
            ReleaseTarget(CamHeldY)
            CamHeldY := ""
        }
        CamWantedY := ""
    } else if (Cfg["ProportionalCamera"] && CamWantedY != "") {
        shouldHold := (cyclePhase < CamDutyY)
        if (shouldHold && CamHeldY = "") {
            CamHeldY := CamWantedY
            PressTarget(CamHeldY)
        } else if (!shouldHold && CamHeldY != "") {
            ReleaseTarget(CamHeldY)
            CamHeldY := ""
        }
    }

    if (PulseExpiry.Count > 0) {
        expired := []
        for target, expMs in PulseExpiry {
            if (now >= expMs)
                expired.Push(target)
        }
        for target in expired {
            PulseExpiry.Delete(target)
            ReleaseTarget(target)
        }
    }
}

; ============================================================================
; Actions (Mod Toggle, Cycle Preset, Cycle Character, Camera Toggle)
; ============================================================================
ToggleModEnabled(showHud := true) {
    global Cfg
    Cfg["Enabled"] := Cfg["Enabled"] ? 0 : 1
    if !Cfg["Enabled"] {
        ReleaseAllHeldInputs()
        UnclipCursor()
    }
    SaveSettings()
    if (showHud && Cfg["ShowToast"]) {
        gp := GetContextGame()
        ShowToast(
            Cfg["Enabled"] ? T("SLASHKBM: ENABLED", "SLASHKBM: ACTIVADO") : T("SLASHKBM: PAUSED", "SLASHKBM: PAUSADO"),
            Cfg["Enabled"] ? gp["Name"] : T("Press ", "Pulsa ") Cfg["HkToggleMod"] T(" to resume", " para reactivar")
        )
    }
    RefreshAllUi()
}

CyclePreset(showHud := true) {
    global Cfg
    gp := GetContextGame()
    ch := FindCharDef(gp, gp["ActiveCharacter"])
    if IsObject(ch)
        ch["ForcePreset"] := ""
    curIdx := 1
    for i, p in gp["Presets"] {
        if (StrLower(p["Id"]) = StrLower(gp["ActivePreset"])) {
            curIdx := i
            break
        }
    }
    nextIdx := Mod(curIdx, gp["Presets"].Length) + 1
    nextP := gp["Presets"][nextIdx]
    gp["ActivePreset"] := nextP["Id"]
    RebuildDynamicHotkeys()
    SaveGameProfileIni(gp)
    SaveSettings()
    if (showHud && Cfg["ShowToast"])
        ShowToast(T("PRESET: ", "ESQUEMA: ") T(nextP["En"], nextP["Es"]), gp["Name"])
    RefreshAllUi()
}

CycleCharacter(showHud := true) {
    global Cfg
    gp := GetContextGame()
    curIdx := 1
    for i, c in gp["Characters"] {
        if (StrLower(c["Id"]) = StrLower(gp["ActiveCharacter"])) {
            curIdx := i
            break
        }
    }
    nextIdx := Mod(curIdx, gp["Characters"].Length) + 1
    nextC := gp["Characters"][nextIdx]
    gp["ActiveCharacter"] := nextC["Id"]
    RebuildDynamicHotkeys()
    SaveGameProfileIni(gp)
    SaveSettings()
    if (showHud && Cfg["ShowToast"])
        ShowToast(T("CHARACTER: ", "PERSONAJE: ") nextC["Name"], T(nextC["HintEn"], nextC["HintEs"]))
    RefreshAllUi()
}

ToggleMouseCamera(showHud := true) {
    global Cfg
    Cfg["MouseCameraMaster"] := Cfg["MouseCameraMaster"] ? 0 : 1
    if !Cfg["MouseCameraMaster"] {
        ReleaseAllHeldInputs()
        UnclipCursor()
    }
    SaveSettings()
    if (showHud && Cfg["ShowToast"]) {
        ShowToast(
            Cfg["MouseCameraMaster"] ? T("MOUSE CAMERA: ON", "CÁMARA RATÓN: ON") : T("MOUSE CAMERA: OFF", "CÁMARA RATÓN: OFF"),
            Cfg["MouseCameraMaster"] ? T("Active for enabled game profiles", "Activa en los perfiles con cámara ON") : T("Mouse buttons still active", "Botones del ratón siguen activos")
        )
    }
    RefreshAllUi()
}

; ============================================================================
; Floating HUD Toast
; ============================================================================
ShowToast(title, subtitle := "") {
    global ToastGui
    if IsObject(ToastGui) {
        try ToastGui.Destroy()
    }
    ToastGui := Gui("+AlwaysOnTop -Caption +ToolWindow +E0x20")
    ToastGui.BackColor := "181820"
    ToastGui.SetFont("s11 Bold cF2F4FA", "Segoe UI")
    ToastGui.AddText("x14 y8 w340", title)
    if (subtitle != "") {
        ToastGui.SetFont("s8.5 Norm cA4AABC", "Segoe UI")
        ToastGui.AddText("x14 y32 w340", subtitle)
    }
    ToastGui.Show("x24 y24 w368 h60 NoActivate")
    SetTimer(HideToast, -1700)
}

HideToast() {
    global ToastGui
    if IsObject(ToastGui) {
        try ToastGui.Hide()
    }
}

; ============================================================================
; Input Capture Modal (Mouse, Wheel, or Keyboard)
; ============================================================================
CaptureInputModal(promptText, allowMouse := true) {
    global IsCapturing, CaptureResult, CaptureCancelled, CaptureDone, CaptureGui, CaptureHook
    ReleaseAllHeldInputs()
    UnclipCursor()

    IsCapturing := true
    CaptureResult := ""
    CaptureCancelled := false
    CaptureDone := false

    CaptureGui := Gui("+AlwaysOnTop -SysMenu +Owner" MainGui.Hwnd, "SlashKBM")
    CaptureGui.BackColor := "1C1C26"
    CaptureGui.SetFont("s10 Bold cF2F4FA", "Segoe UI")
    CaptureGui.AddText("x18 y16 w390 Center", promptText)
    CaptureGui.SetFont("s8.5 Norm cE6A22E", "Segoe UI")
    CaptureGui.AddText("x18 y52 w390 Center", T("Esc: Cancel   |   Delete: Clear bind", "Esc: Cancelar   |   Supr: Borrar tecla"))
    CaptureGui.Show("w426 h92")

    mouseKeys := ["LButton", "RButton", "MButton", "XButton1", "XButton2", "WheelUp", "WheelDown"]
    if allowMouse {
        for mk in mouseKeys {
            try Hotkey("*" mk, MakeCaptureMouseCb(mk), "On")
        }
    }

    CaptureHook := InputHook("L0")
    CaptureHook.KeyOpt("{All}", "N")
    CaptureHook.OnKeyDown := OnCaptureKeyDown
    CaptureHook.Start()

    while (!CaptureDone)
        Sleep(15)

    try CaptureHook.Stop()
    if allowMouse {
        for mk in mouseKeys {
            try Hotkey("*" mk, "Off")
        }
    }
    try CaptureGui.Destroy()
    IsCapturing := false
    return { cancelled: CaptureCancelled, key: CaptureResult }
}

MakeCaptureMouseCb(mk) {
    return (*) => OnCaptureMousePress(mk)
}

OnCaptureMousePress(mk) {
    global CaptureResult, CaptureDone
    CaptureResult := mk
    CaptureDone := true
}

OnCaptureKeyDown(ih, vk, sc) {
    global CaptureResult, CaptureCancelled, CaptureDone
    keyName := GetKeyName(Format("vk{:x}sc{:x}", vk, sc))
    if (keyName = "")
        return
    if (keyName = "Escape") {
        CaptureCancelled := true
        CaptureDone := true
        return
    }
    if (keyName = "Delete") {
        CaptureResult := ""
        CaptureDone := true
        return
    }
    CaptureResult := keyName
    CaptureDone := true
}

; ============================================================================
; Dark EN / ES Graphical Interface (Dynamic per Game Profile!)
; ============================================================================
BuildMainGui() {
    global MainGui, Ctrl, AppVersion
    MainGui := Gui("+Resize", "SlashKBM v" AppVersion " — Universal Hack & Slash KBM Engine (AHK v2)")
    MainGui.BackColor := "121218"

    ; Header
    MainGui.SetFont("s12 Bold cF2F4FA", "Segoe UI")
    MainGui.AddText("x16 y10 w510", "SLASHKBM v" AppVersion " — HACK && SLASH ENGINE (AHK v2)")
    MainGui.SetFont("s9 Norm cE6A22E", "Segoe UI")
    Ctrl["LblStatus"] := MainGui.AddText("x16 y36 w510", "")

    MainGui.SetFont("s8.5 Bold cFFFFFF", "Segoe UI")
    Ctrl["BtnLang"] := MainGui.AddButton("x548 y16 w76 h30", "EN / ES")
    Ctrl["BtnLang"].OnEvent("Click", OnToggleLangClick)
    Ctrl["BtnAdmin"] := MainGui.AddButton("x630 y16 w92 h30", "Run Admin")
    Ctrl["BtnAdmin"].OnEvent("Click", RestartAsAdmin)
    Ctrl["BtnToggle"] := MainGui.AddButton("x728 y16 w136 h30", "MOD: ON (F1)")
    Ctrl["BtnToggle"].OnEvent("Click", (*) => ToggleModEnabled(false))

    ; Game + Preset + Character Switch Bar
    MainGui.SetFont("s8 Bold cA4AABC", "Segoe UI")
    Ctrl["LblGameTop"] := MainGui.AddText("x16 y66 w300", "")
    Ctrl["LblPresetTop"] := MainGui.AddText("x340 y66 w230", "")
    Ctrl["LblCharTop"] := MainGui.AddText("x586 y66 w200", "")

    MainGui.SetFont("s9.5 Bold c121218", "Segoe UI")
    Ctrl["DdlGame"] := MainGui.AddDropDownList("x16 y84 w312", [])
    Ctrl["DdlGame"].OnEvent("Change", OnGameSelected)

    Ctrl["DdlPreset"] := MainGui.AddDropDownList("x340 y84 w234", [])
    Ctrl["DdlPreset"].OnEvent("Change", OnPresetSelected)

    Ctrl["DdlChar"] := MainGui.AddDropDownList("x586 y84 w160", [])
    Ctrl["DdlChar"].OnEvent("Change", OnCharSelected)

    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnReload"] := MainGui.AddButton("x756 y83 w108 h26", "Reload .ini")
    Ctrl["BtnReload"].OnEvent("Click", OnReloadProfilesClick)

    MainGui.SetFont("s8 Italic cE6A22E", "Segoe UI")
    Ctrl["LblCharHint"] := MainGui.AddText("x16 y114 w848 h18", "")

    ; Tabs
    MainGui.SetFont("s9 Bold cF2F4FA", "Segoe UI")
    Ctrl["Tabs"] := MainGui.AddTab3("x12 y136 w856 h500", ["Controls", "Camera && Mouse", "Toggle && Hotkeys", "Profiles (.ini)"])

    ; --- Tab 1: Controls (12 dynamic slots updated per game) ---
    Ctrl["Tabs"].UseTab(1)
    MainGui.SetFont("s8.5 Norm cA5D2FF", "Segoe UI")
    Ctrl["LblGameNotes"] := MainGui.AddText("x26 y170 w826 h20", "")
    MainGui.SetFont("s8 Bold cA4AABC", "Segoe UI")
    Ctrl["LblColAct"] := MainGui.AddText("x26 y196 w290", "GAME ACTION")
    Ctrl["LblColPri"] := MainGui.AddText("x330 y196 w190", "PRIMARY INPUT")
    Ctrl["LblColSec"] := MainGui.AddText("x535 y196 w190", "SECONDARY INPUT")
    Ctrl["LblColTgt"] := MainGui.AddText("x740 y196 w110", "IN-GAME KEY")

    y := 216
    Loop 12 {
        i := A_Index
        MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
        lbl := MainGui.AddText("x26 y" (y + 4) " w295 h22", "")
        MainGui.SetFont("s8.5 Bold", "Segoe UI")
        b1 := MainGui.AddButton("x330 y" y " w190 h26", "")
        b2 := MainGui.AddButton("x535 y" y " w190 h26", "")
        MainGui.SetFont("s8.5 Norm cA4AABC", "Consolas")
        bt := MainGui.AddButton("x740 y" y " w110 h26", "")
        b1.OnEvent("Click", MakeSlotRebindCb(i, 1))
        b2.OnEvent("Click", MakeSlotRebindCb(i, 2))
        bt.OnEvent("Click", MakeSlotTargetCb(i))
        RowControls.Push({ lbl: lbl, b1: b1, b2: b2, bt: bt, actId: "" })
        y += 33
    }

    ; --- Tab 2: Camera & Mouse ---
    Ctrl["Tabs"].UseTab(2)
    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["ChkCamMaster"] := MainGui.AddCheckbox("x28 y176 w420", "")
    Ctrl["ChkPropCam"] := MainGui.AddCheckbox("x28 y204 w450", "")
    Ctrl["ChkLockCursor"] := MainGui.AddCheckbox("x28 y232 w420", "")
    Ctrl["ChkShowToast"] := MainGui.AddCheckbox("x28 y260 w420", "")
    Ctrl["ChkInvertX"] := MainGui.AddCheckbox("x510 y176 w150", "")
    Ctrl["ChkInvertY"] := MainGui.AddCheckbox("x670 y176 w150", "")

    Ctrl["ChkGameCam"] := MainGui.AddCheckbox("x28 y296 w560", "")
    Ctrl["ChkGameHoriz"] := MainGui.AddCheckbox("x28 y324 w560", "")

    for name in ["ChkCamMaster", "ChkPropCam", "ChkLockCursor", "ChkShowToast", "ChkInvertX", "ChkInvertY", "ChkGameCam", "ChkGameHoriz"]
        Ctrl[name].OnEvent("Click", OnCameraSettingsChanged)

    Ctrl["LblSensX"] := MainGui.AddText("x28 y368 w240", "")
    Ctrl["SldSensX"] := MainGui.AddSlider("x278 y364 w430 Range10-400 NoTicks", Integer(Cfg["SensX"] * 100))
    Ctrl["ValSensX"] := MainGui.AddText("x720 y368 w100 cE43448", "")

    Ctrl["LblSensY"] := MainGui.AddText("x28 y408 w240", "")
    Ctrl["SldSensY"] := MainGui.AddSlider("x278 y404 w430 Range10-400 NoTicks", Integer(Cfg["SensY"] * 100))
    Ctrl["ValSensY"] := MainGui.AddText("x720 y408 w100 cE43448", "")

    Ctrl["LblDeadzone"] := MainGui.AddText("x28 y448 w240", "")
    Ctrl["SldDeadzone"] := MainGui.AddSlider("x278 y444 w430 Range0-20 NoTicks", Cfg["Deadzone"])
    Ctrl["ValDeadzone"] := MainGui.AddText("x720 y448 w100 cE43448", "")

    Ctrl["LblDelay"] := MainGui.AddText("x28 y488 w240", "")
    Ctrl["SldDelay"] := MainGui.AddSlider("x278 y484 w430 Range20-150 NoTicks", Cfg["ReleaseDelayMs"])
    Ctrl["ValDelay"] := MainGui.AddText("x720 y488 w100 cE43448", "")

    Ctrl["LblWheel"] := MainGui.AddText("x28 y528 w240", "")
    Ctrl["SldWheel"] := MainGui.AddSlider("x278 y524 w430 Range25-120 NoTicks", Cfg["WheelPulseMs"])
    Ctrl["ValWheel"] := MainGui.AddText("x720 y528 w100 cE43448", "")

    for sld in ["SldSensX", "SldSensY", "SldDeadzone", "SldDelay", "SldWheel"]
        Ctrl[sld].OnEvent("Change", OnCameraSettingsChanged)

    ; --- Tab 3: Dynamic Toggle Hold & Global Hotkeys ---
    Ctrl["Tabs"].UseTab(3)
    MainGui.SetFont("s9 Bold cE43448", "Segoe UI")
    Ctrl["LblToggleHdr"] := MainGui.AddText("x28 y176 w800", "")
    MainGui.SetFont("s8.5 Norm cF2F4FA", "Segoe UI")

    Loop 12 {
        i := A_Index
        col := Mod(i - 1, 3)
        row := (i - 1) // 3
        chk := MainGui.AddCheckbox("x" (28 + col * 270) " y" (206 + row * 28) " w258", "")
        chk.OnEvent("Click", MakeToggleActionCb(i))
        ToggleCheckboxes.Push({ chk: chk, actId: "" })
    }

    Ctrl["ChkAutoEsc"] := MainGui.AddCheckbox("x28 y334 w680", "")
    Ctrl["ChkAutoEsc"].OnEvent("Click", OnQolChanged)

    MainGui.SetFont("s9 Bold cE43448", "Segoe UI")
    Ctrl["LblHkHdr"] := MainGui.AddText("x28 y378 w620", "")
    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnResetHks"] := MainGui.AddButton("x706 y374 w140 h26", "Reset hotkeys")
    Ctrl["BtnResetHks"].OnEvent("Click", OnResetHotkeysClick)

    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["LblHkMod"] := MainGui.AddText("x28 y418 w190", "")
    Ctrl["BtnHkMod"] := MainGui.AddButton("x224 y413 w160 h28", "F1")
    Ctrl["BtnHkMod"].OnEvent("Click", (*) => RebindGlobalHk("HkToggleMod"))

    Ctrl["LblHkPreset"] := MainGui.AddText("x430 y418 w190", "")
    Ctrl["BtnHkPreset"] := MainGui.AddButton("x626 y413 w160 h28", "F2")
    Ctrl["BtnHkPreset"].OnEvent("Click", (*) => RebindGlobalHk("HkSwitchPreset"))

    Ctrl["LblHkCam"] := MainGui.AddText("x28 y460 w190", "")
    Ctrl["BtnHkCam"] := MainGui.AddButton("x224 y455 w160 h28", "F3")
    Ctrl["BtnHkCam"].OnEvent("Click", (*) => RebindGlobalHk("HkToggleCamera"))

    Ctrl["LblHkChar"] := MainGui.AddText("x430 y460 w190", "")
    Ctrl["BtnHkChar"] := MainGui.AddButton("x626 y455 w160 h28", "F4")
    Ctrl["BtnHkChar"].OnEvent("Click", (*) => RebindGlobalHk("HkCycleChar"))

    ; --- Tab 4: Community Profiles (.ini) ---
    Ctrl["Tabs"].UseTab(4)
    MainGui.SetFont("s9 Bold cE43448", "Segoe UI")
    Ctrl["LblProfHdr"] := MainGui.AddText("x28 y178 w800", "")
    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["LblProfInfo"] := MainGui.AddText("x28 y206 w810 h54", "")

    MainGui.SetFont("s9 Bold", "Segoe UI")
    Ctrl["BtnOpenProfiles"] := MainGui.AddButton("x28 y272 w200 h34", "")
    Ctrl["BtnOpenProfiles"].OnEvent("Click", (*) => Run(ProfilesDir))

    Ctrl["BtnEditIni"] := MainGui.AddButton("x240 y272 w200 h34", "")
    Ctrl["BtnEditIni"].OnEvent("Click", OnEditCurrentIniClick)

    Ctrl["BtnImportIni"] := MainGui.AddButton("x452 y272 w190 h34", "")
    Ctrl["BtnImportIni"].OnEvent("Click", OnImportProfileClick)

    Ctrl["BtnUpdates"] := MainGui.AddButton("x654 y272 w190 h34", "")
    Ctrl["BtnUpdates"].OnEvent("Click", (*) => Run("https://github.com/aanderdc/SlashKBM/releases/latest"))

    MainGui.SetFont("s8.5 Norm cD8E0F0", "Consolas")
    Ctrl["EdtProfileList"] := MainGui.AddEdit("x28 y324 w816 h290 ReadOnly Multi VScroll Background181822")

    Ctrl["Tabs"].UseTab()
    MainGui.SetFont("s8.5 Italic cA4AABC", "Segoe UI")
    Ctrl["LblFooter"] := MainGui.AddText("x16 y642 w848", "")

    MainGui.OnEvent("Close", (*) => ExitApp())
}

OnToggleLangClick(*) {
    global Cfg, CurLang
    CurLang := (CurLang = "es") ? "en" : "es"
    Cfg["Language"] := CurLang
    SaveSettings()
    BuildTrayMenu()
    RefreshAllUi()
}

OnGameSelected(*) {
    global Ctrl, Games, Cfg
    v := Ctrl["DdlGame"].Value
    if (v >= 1 && v <= Games.Length) {
        Cfg["SelectedGameId"] := Games[v]["Id"]
        SaveSettings()
        RebuildDynamicHotkeys()
        RefreshAllUi()
    }
}

OnPresetSelected(*) {
    global Ctrl
    gp := GetSelectedGame()
    v := Ctrl["DdlPreset"].Value
    if (v >= 1 && v <= gp["Presets"].Length) {
        ch := FindCharDef(gp, gp["ActiveCharacter"])
        if IsObject(ch)
            ch["ForcePreset"] := ""
        gp["ActivePreset"] := gp["Presets"][v]["Id"]
        SaveGameProfileIni(gp)
        SaveSettings()
        RebuildDynamicHotkeys()
        RefreshAllUi()
    }
}

OnCharSelected(*) {
    global Ctrl
    gp := GetSelectedGame()
    v := Ctrl["DdlChar"].Value
    if (v >= 1 && v <= gp["Characters"].Length) {
        gp["ActiveCharacter"] := gp["Characters"][v]["Id"]
        SaveGameProfileIni(gp)
        SaveSettings()
        RebuildDynamicHotkeys()
        RefreshAllUi()
    }
}

OnReloadProfilesClick(*) {
    LoadAllProfiles()
    RebuildDynamicHotkeys()
    RefreshAllUi()
}

MakeSlotRebindCb(slotIdx, bindCol) {
    return (*) => OnSlotRebind(slotIdx, bindCol)
}

MakeSlotTargetCb(slotIdx) {
    return (*) => OnSlotTargetRebind(slotIdx)
}

OnSlotRebind(slotIdx, bindCol) {
    global RowControls
    actId := RowControls[slotIdx].actId
    if (actId = "")
        return
    gp := GetSelectedGame()
    actDef := FindActionDef(gp, actId)
    pr := GetEffectivePreset(gp)
    res := CaptureInputModal(T("Press key or mouse for: ", "Pulsa tecla o ratón para: ") T(actDef["En"], actDef["Es"]), true)
    if res.cancelled
        return
    if (res.key != "") {
        for kId, pair in pr["Bindings"] {
            if (StrLower(pair[1]) = StrLower(res.key))
                pair[1] := ""
            if (StrLower(pair[2]) = StrLower(res.key))
                pair[2] := ""
        }
    }
    if !pr["Bindings"].Has(actId)
        pr["Bindings"][actId] := ["", ""]
    pr["Bindings"][actId][bindCol] := res.key
    SaveGameProfileIni(gp)
    RebuildDynamicHotkeys()
    RefreshAllUi()
}

OnSlotTargetRebind(slotIdx) {
    global RowControls
    actId := RowControls[slotIdx].actId
    if (actId = "")
        return
    gp := GetSelectedGame()
    actDef := FindActionDef(gp, actId)
    res := CaptureInputModal(T("In-game key for: ", "Tecla en juego para: ") T(actDef["En"], actDef["Es"]), true)
    if res.cancelled
        return
    actDef["Target"] := res.key
    SaveGameProfileIni(gp)
    RebuildDynamicHotkeys()
    RefreshAllUi()
}

MakeToggleActionCb(slotIdx) {
    return (*) => OnToggleActionClick(slotIdx)
}

OnToggleActionClick(slotIdx) {
    global ToggleCheckboxes
    actId := ToggleCheckboxes[slotIdx].actId
    if (actId = "")
        return
    gp := GetSelectedGame()
    ch := FindCharDef(gp, gp["ActiveCharacter"])
    lowId := StrLower(actId)
    if ToggleCheckboxes[slotIdx].chk.Value
        ch["ToggleActions"][lowId] := true
    else if ch["ToggleActions"].Has(lowId)
        ch["ToggleActions"].Delete(lowId)
    ReleaseAllHeldInputs()
    SaveGameProfileIni(gp)
    RefreshAllUi()
}

OnCameraSettingsChanged(*) {
    global Cfg, Ctrl
    gp := GetSelectedGame()
    Cfg["MouseCameraMaster"] := Ctrl["ChkCamMaster"].Value
    Cfg["ProportionalCamera"] := Ctrl["ChkPropCam"].Value
    Cfg["LockCursor"] := Ctrl["ChkLockCursor"].Value
    Cfg["ShowToast"] := Ctrl["ChkShowToast"].Value
    Cfg["InvertX"] := Ctrl["ChkInvertX"].Value
    Cfg["InvertY"] := Ctrl["ChkInvertY"].Value
    Cfg["SensX"] := Ctrl["SldSensX"].Value / 100.0
    Cfg["SensY"] := Ctrl["SldSensY"].Value / 100.0
    Cfg["Deadzone"] := Ctrl["SldDeadzone"].Value
    Cfg["ReleaseDelayMs"] := Ctrl["SldDelay"].Value
    Cfg["WheelPulseMs"] := Ctrl["SldWheel"].Value
    gp["EnableMouseCamera"] := Ctrl["ChkGameCam"].Value
    gp["HorizontalOnlyCamera"] := Ctrl["ChkGameHoriz"].Value
    SaveGameProfileIni(gp)
    SaveSettings()
    RefreshCameraValuesOnly()
}

OnQolChanged(*) {
    global Cfg, Ctrl
    Cfg["AutoPauseOnEsc"] := Ctrl["ChkAutoEsc"].Value
    SaveSettings()
    RebuildGlobalHotkeys()
}

RebindGlobalHk(hkKey) {
    global Cfg
    res := CaptureInputModal(T("Press new global hotkey", "Pulsa nuevo atajo global"), false)
    if (!res.cancelled && res.key != "") {
        Cfg[hkKey] := res.key
        SaveSettings()
        RebuildGlobalHotkeys()
        BuildTrayMenu()
        RefreshAllUi()
    }
}

OnResetHotkeysClick(*) {
    global Cfg
    Cfg["HkToggleMod"] := "F1"
    Cfg["HkSwitchPreset"] := "F2"
    Cfg["HkToggleCamera"] := "F3"
    Cfg["HkCycleChar"] := "F4"
    SaveSettings()
    RebuildGlobalHotkeys()
    BuildTrayMenu()
    RefreshAllUi()
}

OnEditCurrentIniClick(*) {
    gp := GetSelectedGame()
    if (IsObject(gp) && FileExist(gp["FilePath"]))
        Run('notepad.exe "' gp["FilePath"] '"')
}

OnImportProfileClick(*) {
    global ProfilesDir
    src := FileSelect(3, A_ScriptDir, T("Import Community Game Profile (.ini)", "Importar Perfil de Juego (.ini)"), "INI Files (*.ini)")
    if (src != "" && FileExist(src)) {
        SplitPath(src, &fname)
        if (SubStr(fname, 1, 1) = "_")
            fname := LTrim(fname, "_")
        if !DirExist(ProfilesDir)
            DirCreate(ProfilesDir)
        FileCopy(src, ProfilesDir "\" fname, 1)
        LoadAllProfiles()
        RebuildDynamicHotkeys()
        RefreshAllUi()
        MsgBox(T("Profile imported and loaded!", "¡Perfil importado y cargado!"), "SlashKBM", 64)
    }
}

RefreshStatusOnly() {
    global Cfg, Ctrl, ActiveGame, BackgroundGame, Games
    if !Cfg["Enabled"]
        Ctrl["LblStatus"].Text := T("● PAUSED — Press ", "● PAUSADO — Pulsa ") Cfg["HkToggleMod"] T(" to resume", " para reactivar")
    else if IsObject(ActiveGame)
        Ctrl["LblStatus"].Text := T("● ACTIVE in: ", "● ACTIVO en: ") ActiveGame["Name"]
    else if IsObject(BackgroundGame)
        Ctrl["LblStatus"].Text := T("● DETECTED: ", "● DETECTADO: ") BackgroundGame["Name"] T(" (switch back to game)", " (vuelve al juego para activar)")
    else
        Ctrl["LblStatus"].Text := T("● Ready — Waiting for a game (", "● En espera — Abre cualquier juego (") Games.Length T(" profiles ready)", " perfiles listos)")
}

RefreshCameraValuesOnly() {
    global Cfg, Ctrl
    Ctrl["ValSensX"].Text := Format("{:.2f}x", Cfg["SensX"])
    Ctrl["ValSensY"].Text := Format("{:.2f}x", Cfg["SensY"])
    Ctrl["ValDeadzone"].Text := Cfg["Deadzone"] " px"
    Ctrl["ValDelay"].Text := Cfg["ReleaseDelayMs"] " ms"
    Ctrl["ValWheel"].Text := Cfg["WheelPulseMs"] " ms"
}

RefreshAllUi() {
    global Cfg, Ctrl, CurLang, Games, RowControls, ToggleCheckboxes
    gp := GetSelectedGame()
    pr := GetEffectivePreset(gp)
    ch := FindCharDef(gp, gp["ActiveCharacter"])

    Ctrl["BtnLang"].Text := (CurLang = "es") ? "ES / EN" : "EN / ES"
    Ctrl["BtnAdmin"].Text := T("Run Admin", "Modo Admin")
    Ctrl["BtnToggle"].Text := (Cfg["Enabled"] ? "MOD: ON" : "MOD: OFF") " (" Cfg["HkToggleMod"] ")"
    Ctrl["BtnReload"].Text := T("Reload .ini", "Recargar .ini")

    Ctrl["LblGameTop"].Text := T("ACTIVE GAME (Auto-detects)", "JUEGO ACTIVO (Se detecta solo)")
    Ctrl["LblPresetTop"].Text := T("PRESET (", "PRESET (") Cfg["HkSwitchPreset"] ")"
    Ctrl["LblCharTop"].Text := T("CHARACTER (", "PERSONAJE (") Cfg["HkCycleChar"] ")"

    ; Populate dropdowns
    gameNames := []
    selG := 1
    for i, g in Games {
        gameNames.Push(g["Name"])
        if (StrLower(g["Id"]) = StrLower(gp["Id"]))
            selG := i
    }
    Ctrl["DdlGame"].Delete()
    Ctrl["DdlGame"].Add(gameNames)
    Ctrl["DdlGame"].Value := selG

    presetNames := []
    selP := 1
    for i, p in gp["Presets"] {
        presetNames.Push(T(p["En"], p["Es"]))
        if (StrLower(p["Id"]) = StrLower(pr["Id"]))
            selP := i
    }
    Ctrl["DdlPreset"].Delete()
    Ctrl["DdlPreset"].Add(presetNames)
    Ctrl["DdlPreset"].Value := selP

    charNames := []
    selC := 1
    for i, c in gp["Characters"] {
        charNames.Push(c["Name"])
        if (StrLower(c["Id"]) = StrLower(ch["Id"]))
            selC := i
    }
    Ctrl["DdlChar"].Delete()
    Ctrl["DdlChar"].Add(charNames)
    Ctrl["DdlChar"].Value := selC

    Ctrl["LblCharHint"].Text := "[" gp["Name"] " · " ch["Name"] "]  " T(ch["HintEn"], ch["HintEs"])

    ; Tab 1: Dynamic Bindings
    Ctrl["LblGameNotes"].Text := "ℹ  " T(gp["NotesEn"], gp["NotesEs"])
    Ctrl["LblColAct"].Text := T("ACTION", "ACCIÓN")
    Ctrl["LblColPri"].Text := T("PRIMARY", "BOTÓN PRINCIPAL")
    Ctrl["LblColSec"].Text := T("SECONDARY", "BOTÓN SECUNDARIO")
    Ctrl["LblColTgt"].Text := T("IN-GAME KEY", "TECLA JUEGO")

    Loop 12 {
        i := A_Index
        row := RowControls[i]
        if (i <= gp["Actions"].Length) {
            a := gp["Actions"][i]
            row.actId := a["Id"]
            badge := ch["ToggleActions"].Has(StrLower(a["Id"])) ? " [TOGGLE]" : ""
            row.lbl.Text := T(a["En"], a["Es"]) badge
            pair := pr["Bindings"].Has(a["Id"]) ? pr["Bindings"][a["Id"]] : ["", ""]
            row.b1.Text := GetKeyDisplayLabel(pair[1])
            row.b2.Text := GetKeyDisplayLabel(pair[2])
            row.bt.Text := GetKeyDisplayLabel(a["Target"])
            row.lbl.Visible := true
            row.b1.Visible := true
            row.b2.Visible := true
            row.bt.Visible := true
        } else {
            row.actId := ""
            row.lbl.Visible := false
            row.b1.Visible := false
            row.b2.Visible := false
            row.bt.Visible := false
        }
    }

    ; Tab 2: Camera
    Ctrl["ChkCamMaster"].Text := T("Enable Mouse Camera (", "Activar Cámara con Ratón (") Cfg["HkToggleCamera"] ")"
    Ctrl["ChkPropCam"].Text := T("Smooth variable-speed camera (finer slow turns)", "Cámara suave (gira más lento si mueves poco el ratón)")
    Ctrl["ChkLockCursor"].Text := T("Lock cursor inside game window", "Bloquear ratón dentro del juego (2 monitores)")
    Ctrl["ChkShowToast"].Text := T("Show on-screen notice when switching", "Mostrar aviso en pantalla al cambiar")
    Ctrl["ChkInvertX"].Text := T("Invert X", "Invertir X")
    Ctrl["ChkInvertY"].Text := T("Invert Y", "Invertir Y")
    Ctrl["ChkGameCam"].Text := T("Enable mouse camera for ", "Activar cámara ratón en ") gp["Name"]
    Ctrl["ChkGameHoriz"].Text := T("Horizontal camera only for ", "Solo cámara horizontal en ") gp["Name"]

    Ctrl["ChkCamMaster"].Value := Cfg["MouseCameraMaster"]
    Ctrl["ChkPropCam"].Value := Cfg["ProportionalCamera"]
    Ctrl["ChkLockCursor"].Value := Cfg["LockCursor"]
    Ctrl["ChkShowToast"].Value := Cfg["ShowToast"]
    Ctrl["ChkInvertX"].Value := Cfg["InvertX"]
    Ctrl["ChkInvertY"].Value := Cfg["InvertY"]
    Ctrl["ChkGameCam"].Value := gp["EnableMouseCamera"]
    Ctrl["ChkGameHoriz"].Value := gp["HorizontalOnlyCamera"]

    Ctrl["LblSensX"].Text := T("Horizontal Sensitivity (X):", "Sensibilidad Horizontal (X):")
    Ctrl["LblSensY"].Text := T("Vertical Sensitivity (Y):", "Sensibilidad Vertical (Y):")
    Ctrl["LblDeadzone"].Text := T("Mouse Deadzone:", "Zona Muerta (deadzone):")
    Ctrl["LblDelay"].Text := T("Camera Turn Smoothing (ms):", "Suavizado de Giro (ms):")
    Ctrl["LblWheel"].Text := T("Mouse Wheel Tap (ms):", "Duración Rueda Ratón (ms):")
    RefreshCameraValuesOnly()

    ; Tab 3: Dynamic Toggle Hold & Global Hotkeys
    Ctrl["LblToggleHdr"].Text := T("TOGGLE HOLD FOR: ", "TOGGLE HOLD PARA: ") gp["Name"] " — " ch["Name"]
    Loop 12 {
        i := A_Index
        tc := ToggleCheckboxes[i]
        if (i <= gp["Actions"].Length) {
            a := gp["Actions"][i]
            tc.actId := a["Id"]
            tc.chk.Text := T(a["En"], a["Es"])
            tc.chk.Value := ch["ToggleActions"].Has(StrLower(a["Id"])) ? 1 : 0
            tc.chk.Visible := true
        } else {
            tc.actId := ""
            tc.chk.Visible := false
        }
    }

    Ctrl["ChkAutoEsc"].Text := T("Auto-pause / resume SlashKBM when pressing Esc in-game", "Auto-pausar / reanudar SlashKBM al pulsar Esc en partida")
    Ctrl["ChkAutoEsc"].Value := Cfg["AutoPauseOnEsc"]

    Ctrl["LblHkHdr"].Text := T("GLOBAL HOTKEYS (Rebindable)", "ATAJOS GLOBALES (Reasignables)")
    Ctrl["BtnResetHks"].Text := T("Reset hotkeys", "Restaurar atajos")
    Ctrl["LblHkMod"].Text := T("Enable / Pause SlashKBM:", "Activar / Pausar:")
    Ctrl["LblHkPreset"].Text := T("Switch Preset:", "Cambiar Preset:")
    Ctrl["LblHkCam"].Text := T("Toggle Mouse Camera:", "Cámara Ratón:")
    Ctrl["LblHkChar"].Text := T("Switch Character:", "Cambiar Personaje:")
    Ctrl["BtnHkMod"].Text := GetKeyDisplayLabel(Cfg["HkToggleMod"])
    Ctrl["BtnHkPreset"].Text := GetKeyDisplayLabel(Cfg["HkSwitchPreset"])
    Ctrl["BtnHkCam"].Text := GetKeyDisplayLabel(Cfg["HkToggleCamera"])
    Ctrl["BtnHkChar"].Text := GetKeyDisplayLabel(Cfg["HkCycleChar"])

    ; Tab 4: Profiles (.ini)
    Ctrl["LblProfHdr"].Text := T("COMMUNITY PROFILES FOLDER (profiles/*.ini)", "CARPETA DE PERFILES COMUNITARIOS (profiles/*.ini)")
    Ctrl["LblProfInfo"].Text := T(
        "Drop any game's .ini file inside profiles/ and click 'Reload .ini' to support ANY PC hack & slash game!`nCopy profiles/_TEMPLATE.ini to create your own game template in 2 minutes.",
        "Suelta cualquier archivo .ini de un juego dentro de profiles/ y pulsa 'Recargar .ini' para soportar CUALQUIER hack & slash de PC.`nCopia profiles/_TEMPLATE.ini para crear tu propia plantilla en 2 minutos."
    )
    Ctrl["BtnOpenProfiles"].Text := T("Open profiles/ Folder", "Abrir Carpeta profiles/")
    Ctrl["BtnEditIni"].Text := T("Edit Current .ini", "Editar .ini Actual")
    Ctrl["BtnImportIni"].Text := T("Import .ini", "Importar .ini")
    Ctrl["BtnUpdates"].Text := T("GitHub Releases", "Releases GitHub")

    summary := ""
    for g in Games {
        summary .= "• " g["Name"] "  [" g["Id"] ".ini]`r`n"
        summary .= "   Processes: " JoinArr(g["Processes"], ", ") "  |  Actions: " g["Actions"].Length "  |  Characters: " g["Characters"].Length "  |  Camera: " (g["EnableMouseCamera"] ? "ON" : "OFF") "`r`n"
    }
    Ctrl["EdtProfileList"].Value := summary

    Ctrl["LblFooter"].Text := T(
        "Always visible on Taskbar · Close window (X) to exit cleanly  |  github.com/aanderdc/SlashKBM",
        "Siempre visible en la barra de tareas · Cierra la ventana (X) para salir  |  github.com/aanderdc/SlashKBM"
    )
    RefreshStatusOnly()
}

BuildTrayMenu() {
    global MainGui, Cfg, AppVersion
    A_TrayMenu.Delete()
    A_TrayMenu.Add(T("Open Window", "Abrir Ventana"), (*) => MainGui.Show())
    A_TrayMenu.Add()
    A_TrayMenu.Add(T("Enable / Pause (", "Activar / Pausar (") Cfg["HkToggleMod"] ")", (*) => ToggleModEnabled(true))
    A_TrayMenu.Add(T("Cycle Preset (", "Cambiar Esquema (") Cfg["HkSwitchPreset"] ")", (*) => CyclePreset(true))
    A_TrayMenu.Add(T("Cycle Character (", "Cambiar Personaje (") Cfg["HkCycleChar"] ")", (*) => CycleCharacter(true))
    A_TrayMenu.Add(T("Toggle Mouse Camera (", "Cámara Ratón (") Cfg["HkToggleCamera"] ")", (*) => ToggleMouseCamera(true))
    A_TrayMenu.Add()
    A_TrayMenu.Add(T("Exit", "Salir"), (*) => ExitApp())
    A_TrayMenu.Default := T("Open Window", "Abrir Ventana")
    A_IconTip := "SlashKBM v" AppVersion " (AHK v2)"
}

RestartAsAdmin(*) {
    if !A_IsAdmin {
        try {
            Run('*RunAs "' A_AhkPath '" "' A_ScriptFullPath '"')
            ExitApp()
        }
    }
}

CleanupOnExit(*) {
    ReleaseAllHeldInputs()
    UnclipCursor()
}

RunAhkSelfTest() {
    global Games, GamesById, ProcessToGame
    fails := []
    Assert(cond, msg) {
        if !cond
            fails.Push(msg)
    }

    Assert(Games.Length = 14, "Expected 14 profiles, got " Games.Length)
    Assert(!GamesById.Has("_template"), "_TEMPLATE.ini must be excluded")
    Assert(ProcessToGame.Has("devilmaycry4specialedition.exe"), "DMC4SE process mapping missing")
    Assert(ProcessToGame.Has("castlevanialosue.exe"), "Castlevania LoS process mapping missing")
    Assert(ProcessToGame.Has("onimusha.exe"), "Onimusha process mapping missing")
    Assert(ProcessToGame.Has("launch.exe"), "DW8 process mapping missing")
    Assert(ProcessToGame.Has("chaoslegion.exe"), "Chaos Legion process mapping missing")
    Assert(ProcessToGame.Has("pcsx2-qt.exe"), "God Hand PCSX2 process mapping missing")

    ; Key canonical round-trips
    Assert(IniKeyToAhk("LMB") = "LButton", "LMB -> LButton")
    Assert(IniKeyToAhk("RMB") = "RButton", "RMB -> RButton")
    Assert(IniKeyToAhk("Mouse4") = "XButton1", "Mouse4 -> XButton1")
    Assert(IniKeyToAhk("Shift") = "LShift", "Shift -> LShift")
    Assert(IniKeyToAhk("D1") = "1", "D1 -> 1")
    Assert(AhkKeyToIni("LButton") = "MouseLeft", "LButton -> MouseLeft")
    Assert(AhkKeyToIni("XButton1") = "MouseX1", "XButton1 -> MouseX1")
    Assert(AhkKeyToIni("LControl") = "LCtrl", "LControl -> LCtrl")

    ; DirectInput ScanCodes via GetKeySC
    Assert(GetKeySC("i") = 0x17, "ScanCode i != 0x17")
    Assert(GetKeySC("j") = 0x24, "ScanCode j != 0x24")
    Assert(GetKeySC("k") = 0x25, "ScanCode k != 0x25")
    Assert(GetKeySC("l") = 0x26, "ScanCode l != 0x26")
    Assert(GetKeySC("Space") = 0x39, "ScanCode Space != 0x39")
    Assert(GetKeySC("Up") > 0, "ScanCode Up missing")

    ; Profile-specific behavior checks
    dmc4 := GamesById["dmc4se"]
    nero := FindCharDef(dmc4, "Nero")
    lady := FindCharDef(dmc4, "Lady")
    Assert(nero["ToggleActions"].Has("gun"), "DMC4 Nero ToggleActions=Gun missing")
    Assert(lady["SwapActions"].Length = 1 && lady["SwapActions"][1][1] = "Melee" && lady["SwapActions"][1][2] = "Gun", "DMC4 Lady SwapActions missing")

    dmc1 := GamesById["dmc1"]
    Assert(StrLower(dmc1["DefaultPreset"]) = "classic", "DMC1 default preset must be Classic")
    Assert(IsObject(FindActionDef(dmc1, "Examine")), "DMC1 Examine action missing")

    onim := GamesById["onimusha_warlords"]
    sama := FindCharDef(onim, "Samanosuke")
    Assert(sama["ToggleActions"].Has("absorb"), "Onimusha Samanosuke ToggleActions=Absorb missing")

    nier := GamesById["nier_automata"]
    c2b := FindCharDef(nier, "2B")
    Assert(c2b["ToggleActions"].Has("podfire"), "NieR 2B ToggleActions=PodFire missing")

    ; Save & reload round-trip on temp file
    tmpIni := A_Temp "\slashkbm_ahk_rt_test.ini"
    origPath := dmc4["FilePath"]
    dmc4["FilePath"] := tmpIni
    SaveGameProfileIni(dmc4)
    dmc4["FilePath"] := origPath
    rt := LoadGameProfileIni(tmpIni)
    try FileDelete(tmpIni)
    Assert(rt["Name"] = dmc4["Name"] && rt["Actions"].Length = dmc4["Actions"].Length && rt["Characters"].Length = 5, "AHK Save/Load INI round-trip failed")

    if (fails.Length > 0) {
        out := "AHK_SELFTEST_FAIL`n"
        for f in fails
            out .= " - " f "`n"
        FileAppend(out, "*")
        ExitApp(1)
    }
    FileAppend("AHK_SELFTEST_OK (24 assertions passed)`n", "*")
}

