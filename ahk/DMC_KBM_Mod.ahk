#Requires AutoHotkey v2.0
#SingleInstance Force
#UseHook true
SendMode("Event")
SetKeyDelay(-1, -1)
ProcessSetPriority("AboveNormal")
A_MaxHotkeysPerInterval := 400

; ============================================================================
; DMC KBM Mod (AutoHotkey v2 Edition — v1.3.0)
; Features:
; - Live Key/Mouse Rebinding + Auto Conflict Deduplication
; - Character Profiles (General / Nero / Dante / Vergil / Lady / Trish) + F4 Cycle
; - Toggle Hold Mode (Toggle Lock-On & Auto-Charge Gun / Summoned Swords)
; - Configurable Global Hotkeys (avoids conflicts with dmc4_hook / DDMK / Crimson)
; - Proportional Variable-Speed & Continuous Mouse Camera (WM_INPUT)
; - Optional Auto-Pause on Escape + Export/Import INI + Native Alt+Tab Safety
; - Supports: DMC4 / DMC4SE, DMC HD Collection (DMC1/2/3), DMC3 (2006), & DmC
; 100% plain-text, open source: https://github.com/aanderdc/dmc-kbm-mod
; ============================================================================

global AppVersion := "1.4.0"
global ConfigPath := A_ScriptDir "\dmc_kbm_ahk.ini"

global Cfg := Map(
    "Language", "auto",
    "Preset", "DMC5",
    "Character", "Default",
    "Enabled", 1,
    "MouseCameraMaster", 1,
    "ProportionalCamera", 0,
    "LockCursor", 1,
    "ShowToast", 1,
    "ToggleLockOn", 0,
    "ToggleGunHold", 0,
    "AutoPauseOnEsc", 0,
    "DMC1ForceClassic", 1,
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
    "InvertY", 0,
    "CamDMC4", 1,
    "CamDMC3", 1,
    "CamDMC3HorizOnly", 1,
    "CamDMC1", 0,
    "CamDMC2", 0,
    "CamDmC", 0
)

global CharacterList := ["Default", "Nero", "Dante", "Vergil", "Lady", "Trish", "Lucia"]
global CharProfiles := Map()
global GameRosters := Map(
    "DMC4", ["Default", "Nero", "Dante", "Vergil", "Lady", "Trish"],
    "DMC3", ["Default", "Dante", "Vergil"],
    "DMC1", ["Dante"],
    "DMC2", ["Dante", "Lucia"],
    "DmC",  ["Dante", "Vergil"]
)
global GameLastChar := Map("DMC4", "Nero", "DMC3", "Dante", "DMC1", "Dante", "DMC2", "Dante", "DmC", "Dante")

global PlayerActions := [
    "Melee", "Style", "Gun", "Jump", "LockOn",
    "DT", "ChangeGun", "ChangeSword", "CamReset", "ChangeTarget", "Taunt"
]

global AllGameKeyActions := [
    "Melee", "Gun", "Jump", "Style", "LockOn",
    "DT", "ChangeGun", "ChangeSword", "CamReset", "ChangeTarget", "Taunt",
    "CamUp", "CamDown", "CamLeft", "CamRight"
]

global Presets := Map("DMC5", Map(), "Classic", Map())
global GameTargets := Map()

; --- Runtime State ---
global CurLang := "en"
global ActiveGameId := ""
global ActiveHwnd := 0
global CursorClipped := false
global IsCapturing := false
global CaptureAllowReserved := false
global CaptureResult := ""
global CaptureCancelled := false
global CaptureDone := false
global CaptureGui := 0
global CaptureHook := 0
global SelectedGameProfile := "DMC4"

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

global ProcessToGame := Map(
    "devilmaycry4specialedition.exe", "DMC4",
    "devilmaycry4_dx9.exe", "DMC4",
    "devilmaycry4_dx10.exe", "DMC4",
    "dmc3.exe", "DMC3",
    "dmc3se.exe", "DMC3",
    "dmc1.exe", "DMC1",
    "dmc2.exe", "DMC2",
    "dmc-devilmaycry.exe", "DmC"
)

global MainGui := 0
global ToastGui := 0
global Ctrl := Map()
global BindBtns := Map()
global ActionLbls := Map()
global GameKeyBtns := Map()
global GameKeyLbls := Map()

; ============================================================================
; Initialization
; ============================================================================
ResetPresetToDefault("DMC5")
ResetPresetToDefault("Classic")
ResetCharactersToDefault()
ResetAllGameTargetsToDefault()
LoadConfig(ConfigPath)
ResolveLanguage()
BuildMainGui()
BuildTrayMenu()
RegisterRawMouse(MainGui.Hwnd)
RebuildGlobalHotkeys()
RebuildDynamicHotkeys()
OnMessage(0x00FF, OnRawInputMessage)
OnExit(CleanupOnExit)
SetTimer(PollActiveWindow, 80)
SetTimer(UpdateTimers, 12)
RefreshUi()
MainGui.Show("w860 h650")
return

; ============================================================================
; Defaults
; ============================================================================
ResetCharactersToDefault() {
    global CharProfiles
    CharProfiles := Map(
        "Default", Map("OvrLock", 0, "LockVal", 0, "OvrGun", 0, "GunVal", 0, "SwapLmb", 0),
        "Nero",    Map("OvrLock", 0, "LockVal", 0, "OvrGun", 1, "GunVal", 1, "SwapLmb", 0),
        "Dante",   Map("OvrLock", 0, "LockVal", 0, "OvrGun", 1, "GunVal", 0, "SwapLmb", 0),
        "Vergil",  Map("OvrLock", 0, "LockVal", 0, "OvrGun", 1, "GunVal", 1, "SwapLmb", 0),
        "Lady",    Map("OvrLock", 0, "LockVal", 0, "OvrGun", 0, "GunVal", 0, "SwapLmb", 1),
        "Trish",   Map("OvrLock", 0, "LockVal", 0, "OvrGun", 0, "GunVal", 0, "SwapLmb", 0),
        "Lucia",   Map("OvrLock", 0, "LockVal", 0, "OvrGun", 0, "GunVal", 0, "SwapLmb", 0)
    )
}

ResetPresetToDefault(presetName) {
    global Presets
    if (presetName = "DMC5") {
        Presets["DMC5"] := Map(
            "Melee",        ["LButton", ""],
            "Style",        ["RButton", ""],
            "Gun",          ["XButton1", "MButton"],
            "Jump",         ["Space", ""],
            "LockOn",       ["LShift", ""],
            "DT",           ["f", ""],
            "ChangeGun",    ["q", "WheelUp"],
            "ChangeSword",  ["e", "WheelDown"],
            "CamReset",     ["XButton2", "r"],
            "ChangeTarget", ["Tab", "c"],
            "Taunt",        ["v", ""]
        )
    } else {
        Presets["Classic"] := Map(
            "Melee",        ["LButton", ""],
            "Style",        ["XButton1", "MButton"],
            "Gun",          ["RButton", ""],
            "Jump",         ["Space", ""],
            "LockOn",       ["LShift", ""],
            "DT",           ["f", ""],
            "ChangeGun",    ["q", "WheelUp"],
            "ChangeSword",  ["e", "WheelDown"],
            "CamReset",     ["XButton2", "r"],
            "ChangeTarget", ["Tab", "c"],
            "Taunt",        ["v", ""]
        )
    }
}

ResetAllGameTargetsToDefault() {
    global GameTargets
    GameTargets := Map(
        "DMC4", Map(
            "Melee", "i", "Gun", "j", "Jump", "k", "Style", "l",
            "LockOn", "Space", "DT", "n", "ChangeGun", "q", "ChangeSword", "e",
            "CamReset", "p", "ChangeTarget", "o", "Taunt", "m",
            "CamUp", "Up", "CamDown", "Down", "CamLeft", "Left", "CamRight", "Right"
        ),
        "DMC3", Map(
            "Melee", "i", "Gun", "j", "Jump", "k", "Style", "l",
            "LockOn", "Space", "DT", "f", "ChangeGun", "q", "ChangeSword", "e",
            "CamReset", "c", "ChangeTarget", "o", "Taunt", "m",
            "CamUp", "Up", "CamDown", "Down", "CamLeft", "Left", "CamRight", "Right"
        ),
        "DMC1", Map(
            "Melee", "i", "Gun", "j", "Jump", "k", "Style", "l",
            "LockOn", "Space", "DT", "f", "ChangeGun", "q", "ChangeSword", "e",
            "CamReset", "c", "ChangeTarget", "o", "Taunt", "m",
            "CamUp", "Up", "CamDown", "Down", "CamLeft", "Left", "CamRight", "Right"
        ),
        "DMC2", Map(
            "Melee", "i", "Gun", "j", "Jump", "k", "Style", "l",
            "LockOn", "Space", "DT", "f", "ChangeGun", "q", "ChangeSword", "e",
            "CamReset", "c", "ChangeTarget", "o", "Taunt", "m",
            "CamUp", "Up", "CamDown", "Down", "CamLeft", "Left", "CamRight", "Right"
        ),
        "DmC", Map(
            "Melee", "LButton", "Gun", "RButton", "Jump", "Space", "Style", "f",
            "LockOn", "LShift", "DT", "v", "ChangeGun", "q", "ChangeSword", "e",
            "CamReset", "c", "ChangeTarget", "Tab", "Taunt", "t",
            "CamUp", "Up", "CamDown", "Down", "CamLeft", "Left", "CamRight", "Right"
        )
    )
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
    return (CurLang = "es") ? esText : enText
}

GetCharLabel(ch) {
    return (ch = "Default") ? T("General (All)", "General (Todos)") : ch
}

GetCharHint(ch, gameId := "") {
    global ActiveGameId
    g := (gameId != "") ? gameId : ((ActiveGameId != "") ? ActiveGameId : "DMC4")
    if (g = "DMC1")
        return T("DMC1 Dante: No Styles — auto Classic (LMB Sword / RMB Gun)", "Dante (DMC1): Sin Estilos — Clásico auto (LMB Espada / RMB Pistola)")
    if (g = "DMC2")
        return (ch = "Lucia")
            ? T("DMC2 Lucia: Dedicated Dodge + Throwing Knives", "Lucia (DMC2): Esquiva dedicada + Cuchillos")
            : T("DMC2 Dante: Dedicated Dodge (RMB in DMC5 / Side4 in Classic)", "Dante (DMC2): Esquiva dedicada (RMB DMC5 / Lat4 Clásico)")
    if (g = "DMC3") {
        if (ch = "Vergil")
            return T("DMC3 Vergil: Dark Slayer Trick + Toggle Gun for Summoned Swords", "Vergil (DMC3): Trick + Toggle Pistola Espadas Invocadas")
        if (ch = "Dante")
            return T("DMC3 Dante: 1 active Style (RMB) + Q/E Weapons", "Dante (DMC3): 1 Estilo activo (RMB) + Q/E Armas")
    }
    if (g = "DmC")
        return T("DmC: Native mouse look + Angel (Q) / Demon (E)", "DmC: Ratón nativo + Ángel (Q) / Demonio (E)")

    switch ch {
        case "Default": return T("Uses global Toggle Hold settings", "Usa los ajustes globales")
        case "Nero":    return T("DMC4 Nero: Blue Rose Charge Shot (Toggle Gun ON) + Exceed (Q)", "Nero (DMC4): Charge Shot (Toggle Pistola ON) + Exceed (Q)")
        case "Dante":   return T("DMC4 Dante: Live 4-Style switching (1-4 native) + Q/E Weapons", "Dante (DMC4): 4 Estilos al vuelo (1-4) + Q/E Armas")
        case "Vergil":  return T("DMC4SE Vergil: Summoned Swords (Toggle Gun ON) + Grim Trick", "Vergil (DMC4SE): Espadas Invocadas (Toggle Pistola ON)")
        case "Lady":    return T("DMC4SE Lady: Firearm-focused (LMB Shoot / Side4 Bayonet)", "Lady (DMC4SE): Enfocada en disparos (LMB Pistola)")
        case "Trish":   return T("DMC4SE Trish: Round Trip (RMB) & Bare Knuckle", "Trish (DMC4SE): Round Trip (RMB) y Bare Knuckle")
        default:        return ""
    }
}

GetActionLabel(act) {
    switch act {
        case "Melee":        return T("Sword / Melee Attack", "Espada / Ataque Melee")
        case "Style":        return T("Style / Devil Bringer / Buster", "Estilo / Devil Bringer / Buster")
        case "Gun":          return T("Gun / Shoot", "Pistola / Disparo")
        case "Jump":         return T("Jump", "Saltar")
        case "LockOn":       return T("Lock-On", "Fijar Objetivo (Lock-On)")
        case "DT":           return "Devil Trigger"
        case "ChangeGun":    return T("Switch Gun / Exceed", "Cambiar Pistola / Exceed")
        case "ChangeSword":  return T("Switch Melee Weapon", "Cambiar Arma Melee")
        case "CamReset":     return T("Center Camera", "Centrar Cámara")
        case "ChangeTarget": return T("Switch Target", "Cambiar Objetivo")
        case "Taunt":        return T("Taunt", "Burla (Taunt)")
        case "CamUp":        return T("Camera Up", "Cámara Arriba")
        case "CamDown":      return T("Camera Down", "Cámara Abajo")
        case "CamLeft":      return T("Camera Left", "Cámara Izquierda")
        case "CamRight":     return T("Camera Right", "Cámara Derecha")
        default:             return act
    }
}

GetKeyDisplayLabel(k) {
    if (k = "")
        return T("(Unbound)", "(Sin asignar)")
    switch k {
        case "LButton":   return T("Left Click (LMB)", "Clic Izq (LMB)")
        case "RButton":   return T("Right Click (RMB)", "Clic Der (RMB)")
        case "MButton":   return T("Middle Click (MMB)", "Clic Medio (MMB)")
        case "XButton1":  return T("Mouse Side 4 (Back)", "Ratón Lat. 4 (Atrás)")
        case "XButton2":  return T("Mouse Side 5 (Forward)", "Ratón Lat. 5 (Adelante)")
        case "WheelUp":   return T("Wheel Up", "Rueda Arriba")
        case "WheelDown": return T("Wheel Down", "Rueda Abajo")
        case "Space":     return T("Space", "Espacio")
        case "LShift":    return T("Left Shift", "Shift Izq")
        case "RShift":    return T("Right Shift", "Shift Der")
        case "LControl":  return T("Left Ctrl", "Ctrl Izq")
        case "RControl":  return T("Right Ctrl", "Ctrl Der")
        case "LAlt":      return T("Left Alt", "Alt Izq")
        case "RAlt":      return T("Right Alt", "Alt Der")
        case "Up":        return T("Up Arrow", "Flecha Arriba")
        case "Down":      return T("Down Arrow", "Flecha Abajo")
        case "Left":      return T("Left Arrow", "Flecha Izquierda")
        case "Right":     return T("Right Arrow", "Flecha Derecha")
        default:          return (StrLen(k) = 1) ? StrUpper(k) : k
    }
}

; ============================================================================
; Safe INI Parsing Helpers
; ============================================================================
SafeInt(rawVal, fallback, minVal := -999999, maxVal := 999999) {
    s := StrLower(Trim(String(rawVal)))
    if (s = "true" || s = "yes" || s = "on")
        return ClampNum(1, minVal, maxVal)
    if (s = "false" || s = "no" || s = "off")
        return ClampNum(0, minVal, maxVal)
    try {
        return ClampNum(Integer(s), minVal, maxVal)
    } catch {
        return fallback
    }
}

SafeFloat(rawVal, fallback, minVal := 0.1, maxVal := 5.0) {
    s := StrReplace(Trim(String(rawVal)), ",", ".")
    try {
        return ClampNum(Float(s), minVal, maxVal)
    } catch {
        return fallback
    }
}

ClampNum(v, lo, hi) {
    if (v < lo)
        return lo
    if (v > hi)
        return hi
    return v
}

; ============================================================================
; Configuration Load / Save
; ============================================================================
LoadConfig(path) {
    global Cfg, Presets, PlayerActions, GameTargets, AllGameKeyActions, CharacterList, CharProfiles
    if !FileExist(path) {
        SaveConfig(path)
        return
    }
    Cfg["Language"] := Trim(IniRead(path, "General", "Language", Cfg["Language"]))
    presetVal := Trim(IniRead(path, "General", "Preset", Cfg["Preset"]))
    Cfg["Preset"] := (presetVal = "Classic") ? "Classic" : "DMC5"
    chVal := Trim(IniRead(path, "General", "Character", Cfg["Character"]))
    Cfg["Character"] := CharProfiles.Has(chVal) ? chVal : "Default"

    Cfg["Enabled"] := SafeInt(IniRead(path, "General", "Enabled", Cfg["Enabled"]), Cfg["Enabled"], 0, 1)
    Cfg["MouseCameraMaster"] := SafeInt(IniRead(path, "General", "MouseCameraMaster", Cfg["MouseCameraMaster"]), Cfg["MouseCameraMaster"], 0, 1)
    Cfg["ProportionalCamera"] := SafeInt(IniRead(path, "General", "ProportionalCamera", Cfg["ProportionalCamera"]), Cfg["ProportionalCamera"], 0, 1)
    Cfg["LockCursor"] := SafeInt(IniRead(path, "General", "LockCursor", Cfg["LockCursor"]), Cfg["LockCursor"], 0, 1)
    Cfg["ShowToast"] := SafeInt(IniRead(path, "General", "ShowToast", Cfg["ShowToast"]), Cfg["ShowToast"], 0, 1)
    Cfg["ToggleLockOn"] := SafeInt(IniRead(path, "General", "ToggleLockOn", Cfg["ToggleLockOn"]), Cfg["ToggleLockOn"], 0, 1)
    Cfg["ToggleGunHold"] := SafeInt(IniRead(path, "General", "ToggleGunHold", Cfg["ToggleGunHold"]), Cfg["ToggleGunHold"], 0, 1)
    Cfg["AutoPauseOnEsc"] := SafeInt(IniRead(path, "General", "AutoPauseOnEsc", Cfg["AutoPauseOnEsc"]), Cfg["AutoPauseOnEsc"], 0, 1)
    Cfg["DMC1ForceClassic"] := SafeInt(IniRead(path, "General", "DMC1ForceClassic", Cfg["DMC1ForceClassic"]), Cfg["DMC1ForceClassic"], 0, 1)

    Cfg["HkToggleMod"] := Trim(IniRead(path, "Hotkeys", "HkToggleMod", Cfg["HkToggleMod"]))
    Cfg["HkSwitchPreset"] := Trim(IniRead(path, "Hotkeys", "HkSwitchPreset", Cfg["HkSwitchPreset"]))
    Cfg["HkToggleCamera"] := Trim(IniRead(path, "Hotkeys", "HkToggleCamera", Cfg["HkToggleCamera"]))
    Cfg["HkCycleChar"] := Trim(IniRead(path, "Hotkeys", "HkCycleChar", Cfg["HkCycleChar"]))

    Cfg["SensX"] := SafeFloat(IniRead(path, "Camera", "SensX", Cfg["SensX"]), Cfg["SensX"], 0.1, 4.0)
    Cfg["SensY"] := SafeFloat(IniRead(path, "Camera", "SensY", Cfg["SensY"]), Cfg["SensY"], 0.1, 4.0)
    Cfg["Deadzone"] := SafeInt(IniRead(path, "Camera", "Deadzone", Cfg["Deadzone"]), Cfg["Deadzone"], 0, 20)
    Cfg["ReleaseDelayMs"] := SafeInt(IniRead(path, "Camera", "ReleaseDelayMs", Cfg["ReleaseDelayMs"]), Cfg["ReleaseDelayMs"], 20, 150)
    Cfg["WheelPulseMs"] := SafeInt(IniRead(path, "Camera", "WheelPulseMs", Cfg["WheelPulseMs"]), Cfg["WheelPulseMs"], 25, 120)
    Cfg["InvertX"] := SafeInt(IniRead(path, "Camera", "InvertX", Cfg["InvertX"]), Cfg["InvertX"], 0, 1)
    Cfg["InvertY"] := SafeInt(IniRead(path, "Camera", "InvertY", Cfg["InvertY"]), Cfg["InvertY"], 0, 1)

    Cfg["CamDMC4"] := SafeInt(IniRead(path, "Games", "CamDMC4", Cfg["CamDMC4"]), Cfg["CamDMC4"], 0, 1)
    Cfg["CamDMC3"] := SafeInt(IniRead(path, "Games", "CamDMC3", Cfg["CamDMC3"]), Cfg["CamDMC3"], 0, 1)
    Cfg["CamDMC3HorizOnly"] := SafeInt(IniRead(path, "Games", "CamDMC3HorizOnly", Cfg["CamDMC3HorizOnly"]), Cfg["CamDMC3HorizOnly"], 0, 1)
    Cfg["CamDMC1"] := SafeInt(IniRead(path, "Games", "CamDMC1", Cfg["CamDMC1"]), Cfg["CamDMC1"], 0, 1)
    Cfg["CamDMC2"] := SafeInt(IniRead(path, "Games", "CamDMC2", Cfg["CamDMC2"]), Cfg["CamDMC2"], 0, 1)
    Cfg["CamDmC"] := SafeInt(IniRead(path, "Games", "CamDmC", Cfg["CamDmC"]), Cfg["CamDmC"], 0, 1)

    for presetName in ["DMC5", "Classic"] {
        sec := "Preset." presetName
        for act in PlayerActions {
            defPair := Presets[presetName][act]
            raw := IniRead(path, sec, act, defPair[1] "," defPair[2])
            parts := StrSplit(raw, ",")
            p1 := (parts.Length >= 1) ? Trim(parts[1]) : ""
            p2 := (parts.Length >= 2) ? Trim(parts[2]) : ""
            Presets[presetName][act] := [p1, p2]
        }
    }

    for ch in CharacterList {
        sec := "Character." ch
        cp := CharProfiles[ch]
        cp["OvrLock"] := SafeInt(IniRead(path, sec, "OvrLock", cp["OvrLock"]), cp["OvrLock"], 0, 1)
        cp["LockVal"] := SafeInt(IniRead(path, sec, "LockVal", cp["LockVal"]), cp["LockVal"], 0, 1)
        cp["OvrGun"] := SafeInt(IniRead(path, sec, "OvrGun", cp["OvrGun"]), cp["OvrGun"], 0, 1)
        cp["GunVal"] := SafeInt(IniRead(path, sec, "GunVal", cp["GunVal"]), cp["GunVal"], 0, 1)
        cp["SwapLmb"] := SafeInt(IniRead(path, sec, "SwapLmb", cp["SwapLmb"]), cp["SwapLmb"], 0, 1)
    }

    for gameId in ["DMC4", "DMC3", "DMC1", "DMC2", "DmC"] {
        sec := "GameKeys." gameId
        for act in AllGameKeyActions {
            GameTargets[gameId][act] := Trim(IniRead(path, sec, act, GameTargets[gameId][act]))
        }
    }
}

SaveConfig(path := "") {
    global Cfg, ConfigPath, Presets, PlayerActions, GameTargets, AllGameKeyActions, CharacterList, CharProfiles
    if (path = "")
        path := ConfigPath
    try {
        IniWrite(Cfg["Language"], path, "General", "Language")
        IniWrite(Cfg["Preset"], path, "General", "Preset")
        IniWrite(Cfg["Character"], path, "General", "Character")
        IniWrite(Cfg["Enabled"], path, "General", "Enabled")
        IniWrite(Cfg["MouseCameraMaster"], path, "General", "MouseCameraMaster")
        IniWrite(Cfg["ProportionalCamera"], path, "General", "ProportionalCamera")
        IniWrite(Cfg["LockCursor"], path, "General", "LockCursor")
        IniWrite(Cfg["ShowToast"], path, "General", "ShowToast")
        IniWrite(Cfg["ToggleLockOn"], path, "General", "ToggleLockOn")
        IniWrite(Cfg["ToggleGunHold"], path, "General", "ToggleGunHold")
        IniWrite(Cfg["AutoPauseOnEsc"], path, "General", "AutoPauseOnEsc")
        IniWrite(Cfg["DMC1ForceClassic"], path, "General", "DMC1ForceClassic")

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

        IniWrite(Cfg["CamDMC4"], path, "Games", "CamDMC4")
        IniWrite(Cfg["CamDMC3"], path, "Games", "CamDMC3")
        IniWrite(Cfg["CamDMC3HorizOnly"], path, "Games", "CamDMC3HorizOnly")
        IniWrite(Cfg["CamDMC1"], path, "Games", "CamDMC1")
        IniWrite(Cfg["CamDMC2"], path, "Games", "CamDMC2")
        IniWrite(Cfg["CamDmC"], path, "Games", "CamDmC")

        for presetName in ["DMC5", "Classic"] {
            sec := "Preset." presetName
            for act in PlayerActions {
                pair := Presets[presetName][act]
                IniWrite(pair[1] "," pair[2], path, sec, act)
            }
        }

        for ch in CharacterList {
            sec := "Character." ch
            cp := CharProfiles[ch]
            IniWrite(cp["OvrLock"], path, sec, "OvrLock")
            IniWrite(cp["LockVal"], path, sec, "LockVal")
            IniWrite(cp["OvrGun"], path, sec, "OvrGun")
            IniWrite(cp["GunVal"], path, sec, "GunVal")
            IniWrite(cp["SwapLmb"], path, sec, "SwapLmb")
        }

        for gameId in ["DMC4", "DMC3", "DMC1", "DMC2", "DmC"] {
            sec := "GameKeys." gameId
            for act in AllGameKeyActions {
                IniWrite(GameTargets[gameId][act], path, sec, act)
            }
        }
    }
}

; ============================================================================
; Effective Character Helpers
; ============================================================================
GetEffectiveToggleLockOn() {
    global Cfg, CharProfiles
    cp := CharProfiles[Cfg["Character"]]
    return cp["OvrLock"] ? (cp["LockVal"] = 1) : (Cfg["ToggleLockOn"] = 1)
}

GetEffectiveToggleGunHold() {
    global Cfg, CharProfiles
    cp := CharProfiles[Cfg["Character"]]
    return cp["OvrGun"] ? (cp["GunVal"] = 1) : (Cfg["ToggleGunHold"] = 1)
}

GetEffectiveSwapLmb() {
    global Cfg, CharProfiles
    return CharProfiles[Cfg["Character"]]["SwapLmb"] = 1
}

IsReservedGlobalKey(keyName) {
    global Cfg
    k := StrLower(Trim(keyName))
    if (k = "")
        return false
    for hkName in ["HkToggleMod", "HkSwitchPreset", "HkToggleCamera", "HkCycleChar"] {
        if (StrLower(Trim(Cfg[hkName])) = k)
            return true
    }
    return false
}

; ============================================================================
; Dynamic Global Hotkeys & Combat Remap Hotkeys
; ============================================================================
IsGlobalHotkeyContext(*) {
    global IsCapturing, ActiveGameId, MainGui
    return (!IsCapturing && (ActiveGameId != "" || (IsObject(MainGui) && WinActive("ahk_id " MainGui.Hwnd))))
}

IsAutoPauseEscContext(*) {
    global IsCapturing, ActiveGameId, ActiveHwnd, Cfg
    return (!IsCapturing && Cfg["AutoPauseOnEsc"] = 1 && ActiveGameId != "" && ActiveHwnd && WinActive("ahk_id " ActiveHwnd) && !GetKeyState("Alt", "P"))
}

IsRemapActive(*) {
    global Cfg, ActiveGameId, ActiveHwnd, IsCapturing
    return (!IsCapturing && Cfg["Enabled"] && ActiveGameId != "" && ActiveHwnd && WinActive("ahk_id " ActiveHwnd))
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
    RegisterOneGlobalHk(Cfg["HkSwitchPreset"], (*) => TogglePreset(true))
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
    global RegisteredHotkeys, Presets, Cfg, PlayerActions, ActiveGameId

    ReleaseAllHeldInputs()

    for entry in RegisteredHotkeys {
        HotIf(entry.cond)
        try Hotkey(entry.hk, "Off")
    }
    RegisteredHotkeys := []

    effectivePresetName := (ActiveGameId = "DMC1" && Cfg["DMC1ForceClassic"] = 1) ? "Classic" : Cfg["Preset"]
    activePreset := Presets[effectivePresetName]
    swapLmb := GetEffectiveSwapLmb()
    seenSources := Map()

    for act in PlayerActions {
        effectiveAct := act
        if swapLmb {
            if (act = "Melee")
                effectiveAct := "Gun"
            else if (act = "Gun")
                effectiveAct := "Melee"
        }

        pair := activePreset[act]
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
                    Hotkey(hkPulse, MakePulseCallback(effectiveAct), "On")
                    RegisteredHotkeys.Push({ cond: condFn, hk: hkPulse })
                }
            } else {
                hkDown := "*" src
                hkUp := "*" src " up"
                try {
                    Hotkey(hkDown, MakeDownCallback(src, effectiveAct), "On")
                    RegisteredHotkeys.Push({ cond: condFn, hk: hkDown })
                    Hotkey(hkUp, MakeUpCallback(src, effectiveAct), "On")
                    RegisteredHotkeys.Push({ cond: condFn, hk: hkUp })
                }
            }
        }
    }
    HotIf()
}

MakeDownCallback(src, act) {
    return (*) => HandleActionDown(src, act)
}

MakeUpCallback(src, act) {
    return (*) => HandleActionUp(src, act)
}

MakePulseCallback(act) {
    return (*) => HandleActionPulse(act)
}

; ============================================================================
; Game Window Detection & Cursor Confinement
; ============================================================================
GetCurrentGameId() {
    global ProcessToGame
    try {
        proc := StrLower(WinGetProcessName("A"))
        if ProcessToGame.Has(proc)
            return ProcessToGame[proc]
    }
    return ""
}

IsModActiveInGame() {
    global Cfg, ActiveGameId, ActiveHwnd, IsCapturing
    return (!IsCapturing && Cfg["Enabled"] && ActiveGameId != "" && ActiveHwnd && WinActive("ahk_id " ActiveHwnd))
}

IsCameraEnabledForGame(gameId) {
    global Cfg
    if !Cfg["MouseCameraMaster"]
        return false
    switch gameId {
        case "DMC4": return Cfg["CamDMC4"] = 1
        case "DMC3": return Cfg["CamDMC3"] = 1
        case "DMC1": return Cfg["CamDMC1"] = 1
        case "DMC2": return Cfg["CamDMC2"] = 1
        case "DmC":  return Cfg["CamDmC"] = 1
        default:     return false
    }
}

IsHorizontalOnlyForGame(gameId) {
    global Cfg
    return (gameId = "DMC3" && Cfg["CamDMC3HorizOnly"] = 1) || gameId = "DMC1" || gameId = "DMC2"
}

PollActiveWindow() {
    global ActiveGameId, ActiveHwnd, Cfg, IsCapturing, GameLastChar
    prevGame := ActiveGameId
    newGame := GetCurrentGameId()
    newHwnd := 0
    if (newGame != "") {
        try newHwnd := WinGetID("A")
    }

    if (prevGame != "" && newGame = "") {
        ReleaseAllHeldInputs()
        UnclipCursor()
    }

    ActiveGameId := newGame
    ActiveHwnd := newHwnd

    if (prevGame != newGame) {
        if (newGame != "" && GameLastChar.Has(newGame)) {
            Cfg["Character"] := GameLastChar[newGame]
            RebuildDynamicHotkeys()
            RefreshUi()
        } else {
            RefreshStatusOnly()
        }
    }

    if (!IsCapturing && Cfg["Enabled"] && ActiveGameId != "" && ActiveHwnd && Cfg["LockCursor"] && IsCameraEnabledForGame(ActiveGameId))
        ClipCursorToHwnd(ActiveHwnd)
    else
        UnclipCursor()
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
; DirectInput-Safe Input Engine (Toggle Hold + Ref Counting + Dynamic ScanCode)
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
    if (sc > 0) {
        Send("{Blind}{" Format("sc{:03X}", sc) state "}")
    } else {
        Send("{Blind}{" target state "}")
    }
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

IsToggleHoldForAction(actionName) {
    if (actionName = "LockOn")
        return GetEffectiveToggleLockOn()
    if (actionName = "Gun")
        return GetEffectiveToggleGunHold()
    return false
}

HandleActionDown(sourceKey, actionName) {
    global ActiveGameId, GameTargets, SourceToTarget, ToggledHeldActions, PhysDownToggleSources
    if !IsModActiveInGame() || !GameTargets.Has(ActiveGameId)
        return
    target := GameTargets[ActiveGameId][actionName]
    if (target = "")
        return

    if IsToggleHoldForAction(actionName) {
        if PhysDownToggleSources.Has(sourceKey)
            return ; Ignore OS key repeat while key stays physically down
        PhysDownToggleSources[sourceKey] := true
        if ToggledHeldActions.Has(actionName) {
            prevTarget := ToggledHeldActions[actionName]
            ToggledHeldActions.Delete(actionName)
            ReleaseTarget(prevTarget)
        } else {
            ToggledHeldActions[actionName] := target
            PressTarget(target)
        }
        return
    }

    if !SourceToTarget.Has(sourceKey) {
        SourceToTarget[sourceKey] := target
        PressTarget(target)
    }
}

HandleActionUp(sourceKey, actionName) {
    global SourceToTarget, PhysDownToggleSources
    if PhysDownToggleSources.Has(sourceKey)
        PhysDownToggleSources.Delete(sourceKey)
    if SourceToTarget.Has(sourceKey) {
        target := SourceToTarget[sourceKey]
        SourceToTarget.Delete(sourceKey)
        ReleaseTarget(target)
    }
}

HandleActionPulse(actionName) {
    global ActiveGameId, GameTargets, PulseExpiry, Cfg
    if !IsModActiveInGame() || !GameTargets.Has(ActiveGameId)
        return
    target := GameTargets[ActiveGameId][actionName]
    if (target = "")
        return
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
    global ActiveGameId, Cfg, GameTargets
    global CamHeldX, CamHeldY, CamWantedX, CamWantedY, CamDutyX, CamDutyY, CamHoldUntilX, CamHoldUntilY
    if !IsModActiveInGame() || !IsCameraEnabledForGame(ActiveGameId)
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
    if (NumGet(buf, hdrSize, "UShort") & 0x01)
        return

    dx := NumGet(buf, hdrSize + 12, "Int")
    dy := NumGet(buf, hdrSize + 16, "Int")
    if (dx = 0 && dy = 0)
        return

    dz := Cfg["Deadzone"]
    horizOnly := IsHorizontalOnlyForGame(ActiveGameId)
    effX := (Abs(dx) > dz) ? (dx * Cfg["SensX"]) : 0.0
    effY := (!horizOnly && Abs(dy) > dz) ? (dy * Cfg["SensY"]) : 0.0
    if Cfg["InvertX"]
        effX := -effX
    if Cfg["InvertY"]
        effY := -effY

    now := A_TickCount
    targets := GameTargets[ActiveGameId]

    if (Abs(effX) >= 1.5) {
        newKeyX := (effX > 0) ? targets["CamRight"] : targets["CamLeft"]
        CamHoldUntilX := now + Cfg["ReleaseDelayMs"] + Min(25, Integer(Abs(effX) * 0.5))
        CamWantedX := newKeyX
        CamDutyX := Cfg["ProportionalCamera"] ? ClampNum(Abs(effX) / 14.0, 0.28, 1.0) : 1.0
        if (CamHeldX != newKeyX) {
            if (CamHeldX != "")
                ReleaseTarget(CamHeldX)
            CamHeldX := newKeyX
            if (CamHeldX != "")
                PressTarget(CamHeldX)
        }
    }

    if (Abs(effY) >= 1.5) {
        newKeyY := (effY > 0) ? targets["CamDown"] : targets["CamUp"]
        CamHoldUntilY := now + Cfg["ReleaseDelayMs"] + Min(25, Integer(Abs(effY) * 0.5))
        CamWantedY := newKeyY
        CamDutyY := Cfg["ProportionalCamera"] ? ClampNum(Abs(effY) / 14.0, 0.28, 1.0) : 1.0
        if (CamHeldY != newKeyY) {
            if (CamHeldY != "")
                ReleaseTarget(CamHeldY)
            CamHeldY := newKeyY
            if (CamHeldY != "")
                PressTarget(CamHeldY)
        }
    }
}

UpdateTimers() {
    global Cfg, CamHeldX, CamHeldY, CamWantedX, CamWantedY, CamDutyX, CamDutyY, CamHoldUntilX, CamHoldUntilY, PulseExpiry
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
        for target, expAt in PulseExpiry {
            if (now >= expAt)
                expired.Push(target)
        }
        for target in expired {
            PulseExpiry.Delete(target)
            ReleaseTarget(target)
        }
    }
}

; ============================================================================
; Live Capture Dialog
; ============================================================================
IsCaptureActive(*) {
    global IsCapturing
    return IsCapturing
}

CaptureInputModal(promptTitle, allowMouse := true, allowReserved := false) {
    global IsCapturing, CaptureAllowReserved, CaptureResult, CaptureCancelled, CaptureDone, CaptureGui, CaptureHook, MainGui

    if IsCapturing
        return { cancelled: true, key: "" }

    ReleaseAllHeldInputs()
    UnclipCursor()

    IsCapturing := true
    CaptureAllowReserved := allowReserved
    CaptureResult := ""
    CaptureCancelled := false
    CaptureDone := false

    CaptureGui := Gui("+AlwaysOnTop -MinimizeBox -MaximizeBox +Owner" MainGui.Hwnd, T("Press a key...", "Pulsa una tecla..."))
    CaptureGui.BackColor := "1C1C26"
    CaptureGui.SetFont("s10 Bold cF2F4FA", "Segoe UI")
    CaptureGui.AddText("x18 y16 w340 Center", promptTitle)
    CaptureGui.SetFont("s9 Norm cA4AABC", "Segoe UI")
    subText := allowMouse
        ? T("Press any keyboard key, mouse button, or scroll wheel.`nPress Del to clear  |  Press Esc to cancel", "Pulsa cualquier tecla, botón del ratón o rueda.`nPulsa Supr para borrar  |  Pulsa Esc para cancelar")
        : T("Press any keyboard key.`nPress Del to clear  |  Press Esc to cancel", "Pulsa cualquier tecla del teclado.`nPulsa Supr para borrar  |  Pulsa Esc para cancelar")
    CaptureGui.AddText("x18 y46 w340 Center", subText)
    CaptureGui.OnEvent("Close", (*) => FinishCapture("", true))
    CaptureGui.Show("w376 h104")

    KeyWait("LButton")
    Sleep(40)

    mouseCaptureKeys := ["LButton", "RButton", "MButton", "XButton1", "XButton2", "WheelUp", "WheelDown"]
    if allowMouse {
        HotIf(IsCaptureActive)
        for mk in mouseCaptureKeys {
            try Hotkey("*" mk, MakeMouseCaptureCb(mk), "On")
        }
        HotIf()
    }

    CaptureHook := InputHook("L0")
    CaptureHook.KeyOpt("{All}", "NS")
    CaptureHook.OnKeyDown := OnCaptureKeyDown
    CaptureHook.Start()

    while !CaptureDone {
        Sleep(15)
    }

    try CaptureHook.Stop()
    if allowMouse {
        HotIf(IsCaptureActive)
        for mk in mouseCaptureKeys {
            try Hotkey("*" mk, "Off")
        }
        HotIf()
    }

    if IsObject(CaptureGui) {
        try CaptureGui.Destroy()
        CaptureGui := 0
    }
    IsCapturing := false

    return { cancelled: CaptureCancelled, key: CaptureResult }
}

MakeMouseCaptureCb(mouseKey) {
    return (*) => FinishCapture(mouseKey, false)
}

OnCaptureKeyDown(ih, vk, sc) {
    global CaptureAllowReserved
    keyName := GetKeyName(Format("vk{:x}sc{:x}", vk, sc))
    if (keyName = "")
        return
    if (keyName = "LWin" || keyName = "RWin")
        return
    if (!CaptureAllowReserved && IsReservedGlobalKey(keyName))
        return
    if (keyName = "Escape") {
        FinishCapture("", true)
        return
    }
    if (keyName = "Delete") {
        FinishCapture("", false)
        return
    }
    if (StrLen(keyName) = 1)
        keyName := StrLower(keyName)
    FinishCapture(keyName, false)
}

FinishCapture(keyVal, wasCancelled) {
    global CaptureResult, CaptureCancelled, CaptureDone
    if CaptureDone
        return
    CaptureResult := keyVal
    CaptureCancelled := wasCancelled
    CaptureDone := true
}

OnRebindPresetClick(act, slotIdx, *) {
    global Presets, Cfg, PlayerActions
    res := CaptureInputModal(T("Rebind: ", "Reasignar: ") GetActionLabel(act), true, false)
    if res.cancelled
        return
    if (res.key != "") {
        newNorm := StrLower(res.key)
        activePreset := Presets[Cfg["Preset"]]
        for otherAct in PlayerActions {
            if (StrLower(activePreset[otherAct][1]) = newNorm)
                activePreset[otherAct][1] := ""
            if (StrLower(activePreset[otherAct][2]) = newNorm)
                activePreset[otherAct][2] := ""
        }
    }
    Presets[Cfg["Preset"]][act][slotIdx] := res.key
    RebuildDynamicHotkeys()
    SaveConfig()
    RefreshBindingsUi()
}

OnRebindGameKeyClick(act, *) {
    global GameTargets, SelectedGameProfile
    allowMouse := (SelectedGameProfile = "DmC")
    res := CaptureInputModal(SelectedGameProfile " — " GetActionLabel(act), allowMouse, false)
    if res.cancelled
        return
    GameTargets[SelectedGameProfile][act] := res.key
    SaveConfig()
    RefreshGameKeysUi()
}

OnRebindGlobalHkClick(cfgKey, labelText, *) {
    global Cfg
    res := CaptureInputModal(labelText, false, true)
    if res.cancelled
        return
    Cfg[cfgKey] := res.key
    RebuildGlobalHotkeys()
    SaveConfig()
    BuildTrayMenu()
    RefreshUi()
}

; ============================================================================
; Mode & Character Toggles
; ============================================================================
ToggleModEnabled(showToast := true) {
    global Cfg
    Cfg["Enabled"] := Cfg["Enabled"] ? 0 : 1
    if !Cfg["Enabled"] {
        ReleaseAllHeldInputs()
        UnclipCursor()
    }
    SaveConfig()
    RefreshUi()
    if (showToast && Cfg["ShowToast"]) {
        ShowHudToast(
            Cfg["Enabled"] ? T("DMC KBM MOD: ENABLED", "DMC KBM MOD: ACTIVADO") : T("DMC KBM MOD: PAUSED", "DMC KBM MOD: PAUSADO"),
            Cfg["Enabled"] ? (GetPresetLabel() " · " GetCharLabel(Cfg["Character"])) : (T("Press ", "Pulsa ") Cfg["HkToggleMod"] T(" to resume", " para reactivar"))
        )
    }
}

SetPreset(presetName, showToast := false) {
    global Cfg
    if (Cfg["Preset"] = presetName)
        return
    Cfg["Preset"] := presetName
    RebuildDynamicHotkeys()
    SaveConfig()
    RefreshUi()
    if (showToast && Cfg["ShowToast"]) {
        detail := (presetName = "DMC5")
            ? T("LMB: Sword | RMB: Style/Buster | Side4/MMB: Gun", "LMB: Espada | RMB: Estilo/Buster | Lat4/MMB: Pistola")
            : T("LMB: Sword | RMB: Gun | Side4/MMB: Style/Buster", "LMB: Espada | RMB: Pistola | Lat4/MMB: Estilo/Buster")
        ShowHudToast(T("PRESET: ", "PERFIL: ") GetPresetLabel(), detail)
    }
}

TogglePreset(showToast := true) {
    global Cfg
    SetPreset(Cfg["Preset"] = "DMC5" ? "Classic" : "DMC5", showToast)
}

SetCharacter(chName, showToast := false) {
    global Cfg, CharProfiles, ActiveGameId, GameLastChar
    if !CharProfiles.Has(chName) || (Cfg["Character"] = chName)
        return
    Cfg["Character"] := chName
    if (ActiveGameId != "" && GameLastChar.Has(ActiveGameId))
        GameLastChar[ActiveGameId] := chName
    RebuildDynamicHotkeys()
    SaveConfig()
    RefreshUi()
    if (showToast && Cfg["ShowToast"]) {
        gLabel := (ActiveGameId != "") ? (" (" ActiveGameId ")") : ""
        ShowHudToast(T("CHARACTER: ", "PERSONAJE: ") GetCharLabel(chName) gLabel, GetCharHint(chName))
    }
}

CycleCharacter(showToast := true) {
    global Cfg, CharacterList, ActiveGameId, GameRosters
    roster := (ActiveGameId != "" && GameRosters.Has(ActiveGameId)) ? GameRosters[ActiveGameId] : CharacterList
    curIdx := 0
    for i, ch in roster {
        if (ch = Cfg["Character"]) {
            curIdx := i
            break
        }
    }
    nextIdx := (curIdx = 0 || curIdx >= roster.Length) ? 1 : (curIdx + 1)
    nextChar := roster[nextIdx]
    if (nextChar = Cfg["Character"] && showToast && Cfg["ShowToast"]) {
        ShowHudToast(T("CHARACTER: ", "PERSONAJE: ") GetCharLabel(nextChar) " (" ActiveGameId ")", GetCharHint(nextChar))
        return
    }
    SetCharacter(nextChar, showToast)
}

ToggleMouseCamera(showToast := true) {
    global Cfg, CamHeldX, CamHeldY, CamWantedX, CamWantedY
    Cfg["MouseCameraMaster"] := Cfg["MouseCameraMaster"] ? 0 : 1
    if !Cfg["MouseCameraMaster"] {
        if (CamHeldX != "") {
            ReleaseTarget(CamHeldX)
            CamHeldX := ""
        }
        if (CamHeldY != "") {
            ReleaseTarget(CamHeldY)
            CamHeldY := ""
        }
        CamWantedX := ""
        CamWantedY := ""
        UnclipCursor()
    }
    SaveConfig()
    RefreshUi()
    if (showToast && Cfg["ShowToast"]) {
        ShowHudToast(
            Cfg["MouseCameraMaster"] ? T("MOUSE CAMERA: ON", "CAMARA RATON: ON") : T("MOUSE CAMERA: OFF", "CAMARA RATON: OFF"),
            Cfg["MouseCameraMaster"] ? T("Mouse movement -> Camera", "Movimiento de raton -> Camara") : T("Mouse buttons still active", "Solo botones del raton activos")
        )
    }
}

ToggleLanguage(*) {
    global Cfg, CurLang
    CurLang := (CurLang = "es") ? "en" : "es"
    Cfg["Language"] := CurLang
    SaveConfig()
    BuildTrayMenu()
    RefreshUi()
}

GetPresetLabel() {
    global Cfg
    return (Cfg["Preset"] = "DMC5") ? T("DMC5 Style", "Estilo DMC5") : T("Classic Style", "Estilo Clásico")
}

; ============================================================================
; Floating HUD Toast
; ============================================================================
ShowHudToast(title, subtitle) {
    global ToastGui
    if IsObject(ToastGui) {
        try ToastGui.Destroy()
    }
    ToastGui := Gui("+AlwaysOnTop -Caption +ToolWindow +E0x20 +E0x08000000")
    ToastGui.BackColor := "181820"
    ToastGui.SetFont("s10 Bold cF5F5FA", "Segoe UI")
    ToastGui.AddText("x14 y10 w330", title)
    ToastGui.SetFont("s8.5 Norm cB4B9C8", "Segoe UI")
    ToastGui.AddText("x14 y32 w330", subtitle)
    xPos := A_ScreenWidth - 375
    ToastGui.Show("x" xPos " y22 w355 h58 NoActivate")
    WinSetTransparent(235, ToastGui)
    SetTimer(HideHudToast, -1800)
}

HideHudToast() {
    global ToastGui
    if IsObject(ToastGui) {
        try ToastGui.Hide()
    }
}

; ============================================================================
; Dark Tabbed GUI (Controls + Camera + Characters/Toggle/Hotkeys + Games)
; ============================================================================
BuildMainGui() {
    global MainGui, Ctrl, Cfg, AppVersion, PlayerActions, BindBtns, ActionLbls, AllGameKeyActions, GameKeyBtns, GameKeyLbls

    MainGui := Gui("+MinSize840x630", "DMC KBM Mod v" AppVersion " (AHK v2) — DMC4 / DMC4SE & DMC HD Collection")
    MainGui.BackColor := "121218"
    MainGui.SetFont("s9.5 cF2F4FA", "Segoe UI")

    ; Header
    MainGui.SetFont("s13 Bold cF2F4FA", "Segoe UI")
    MainGui.AddText("x18 y12 w420", "DEVIL MAY CRY — KBM MOD v" AppVersion)

    MainGui.SetFont("s9 Bold", "Segoe UI")
    Ctrl["BtnLang"] := MainGui.AddButton("x514 y12 w86 h32", "EN / ES")
    Ctrl["BtnLang"].OnEvent("Click", ToggleLanguage)

    Ctrl["BtnAdmin"] := MainGui.AddButton("x608 y12 w106 h32", "Run Admin")
    Ctrl["BtnAdmin"].OnEvent("Click", RestartAsAdmin)
    if A_IsAdmin
        Ctrl["BtnAdmin"].Visible := false

    Ctrl["BtnToggle"] := MainGui.AddButton("x722 y12 w120 h32", "MOD: ON")
    Ctrl["BtnToggle"].OnEvent("Click", (*) => ToggleModEnabled(false))

    MainGui.SetFont("s9 Norm cA4AABC", "Segoe UI")
    Ctrl["LblStatus"] := MainGui.AddText("x18 y44 w820", "")

    ; Preset + Character Bar
    MainGui.SetFont("s8.5 Bold cA4AABC", "Segoe UI")
    Ctrl["LblSwitch"] := MainGui.AddText("x18 y72 w510", "")
    Ctrl["LblCharTop"] := MainGui.AddText("x548 y72 w290", "")

    MainGui.SetFont("s9 Bold", "Segoe UI")
    Ctrl["BtnDmc5"] := MainGui.AddButton("x18 y94 w254 h34", "")
    Ctrl["BtnDmc5"].OnEvent("Click", (*) => SetPreset("DMC5", false))

    Ctrl["BtnClassic"] := MainGui.AddButton("x280 y94 w254 h34", "")
    Ctrl["BtnClassic"].OnEvent("Click", (*) => SetPreset("Classic", false))

    Ctrl["DdlChar"] := MainGui.AddDropDownList("x548 y96 w155 Choose1", ["General (All)", "Nero", "Dante", "Vergil", "Lady", "Trish", "Lucia"])
    Ctrl["DdlChar"].OnEvent("Change", OnCharDropdownChanged)

    MainGui.SetFont("s8 Italic cE6A22E", "Segoe UI")
    Ctrl["LblCharHintTop"] := MainGui.AddText("x710 y93 w138 h40", "")

    ; Tabs
    MainGui.SetFont("s9.2 Bold cF2F4FA", "Segoe UI")
    Ctrl["Tabs"] := MainGui.AddTab3("x18 y140 w824 h472", [
        T("Controls (Rebind)", "Controles (Reasignar)"),
        T("Camera & Mouse", "Cámara y Ratón"),
        T("Characters, Toggle & Hotkeys", "Personajes, Toggle y Atajos"),
        T("In-Game Target Keys", "Teclas del Juego")
    ])

    ; ================= TAB 1: CONTROLS =================
    Ctrl["Tabs"].UseTab(1)
    MainGui.SetFont("s8.5 Norm cA4AABC", "Segoe UI")
    Ctrl["LblBindHint"] := MainGui.AddText("x32 y178 w600", "")
    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnResetPreset"] := MainGui.AddButton("x686 y172 w140 h26", "")
    Ctrl["BtnResetPreset"].OnEvent("Click", OnResetPresetClick)

    MainGui.SetFont("s8.5 Bold cE43448", "Segoe UI")
    Ctrl["LblColAct"] := MainGui.AddText("x32 y206 w250", "")
    Ctrl["LblColPri"] := MainGui.AddText("x310 y206 w220", "")
    Ctrl["LblColSec"] := MainGui.AddText("x560 y206 w220", "")

    yPos := 228
    for act in PlayerActions {
        MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
        ActionLbls[act] := MainGui.AddText("x32 y" (yPos + 4) " w268", "")
        MainGui.SetFont("s8.5 Bold", "Segoe UI")
        b1 := MainGui.AddButton("x310 y" yPos " w232 h26", "")
        b2 := MainGui.AddButton("x560 y" yPos " w232 h26", "")
        b1.OnEvent("Click", MakeRebindPresetCb(act, 1))
        b2.OnEvent("Click", MakeRebindPresetCb(act, 2))
        BindBtns[act] := [b1, b2]
        yPos += 31
    }

    MainGui.SetFont("s8.5 Italic cA4AABC", "Segoe UI")
    Ctrl["LblBindNote"] := MainGui.AddText("x32 y574 w780", "")

    ; ================= TAB 2: CAMERA & MOUSE =================
    Ctrl["Tabs"].UseTab(2)
    MainGui.SetFont("s9.5 Norm cF2F4FA", "Segoe UI")
    Ctrl["ChkCamMaster"] := MainGui.AddCheckBox("x36 y184 w360 cF2F4FA", "")
    Ctrl["ChkPropCam"] := MainGui.AddCheckBox("x36 y212 w420 cF2F4FA", "")
    Ctrl["ChkLockCursor"] := MainGui.AddCheckBox("x36 y240 w420 cF2F4FA", "")
    Ctrl["ChkShowToast"] := MainGui.AddCheckBox("x36 y268 w420 cF2F4FA", "")
    Ctrl["ChkInvertX"] := MainGui.AddCheckBox("x500 y184 w155 cF2F4FA", "")
    Ctrl["ChkInvertY"] := MainGui.AddCheckBox("x665 y184 w160 cF2F4FA", "")

    Ctrl["LblSensX"] := MainGui.AddText("x36 y308 w220", "")
    Ctrl["SldSensX"] := MainGui.AddSlider("x264 y304 w430 Range10-400 NoTicks", Round(Cfg["SensX"] * 100))
    Ctrl["ValSensX"] := MainGui.AddText("x706 y308 w90 cE43448", "")

    Ctrl["LblSensY"] := MainGui.AddText("x36 y346 w220", "")
    Ctrl["SldSensY"] := MainGui.AddSlider("x264 y342 w430 Range10-400 NoTicks", Round(Cfg["SensY"] * 100))
    Ctrl["ValSensY"] := MainGui.AddText("x706 y346 w90 cE43448", "")

    Ctrl["LblDeadzone"] := MainGui.AddText("x36 y384 w220", "")
    Ctrl["SldDeadzone"] := MainGui.AddSlider("x264 y380 w430 Range0-20 NoTicks", Cfg["Deadzone"])
    Ctrl["ValDeadzone"] := MainGui.AddText("x706 y384 w90 cE43448", "")

    Ctrl["LblDelay"] := MainGui.AddText("x36 y422 w220", "")
    Ctrl["SldDelay"] := MainGui.AddSlider("x264 y418 w430 Range20-150 NoTicks", Cfg["ReleaseDelayMs"])
    Ctrl["ValDelay"] := MainGui.AddText("x706 y422 w90 cE43448", "")

    Ctrl["LblWheel"] := MainGui.AddText("x36 y460 w220", "")
    Ctrl["SldWheel"] := MainGui.AddSlider("x264 y456 w430 Range25-120 NoTicks", Cfg["WheelPulseMs"])
    Ctrl["ValWheel"] := MainGui.AddText("x706 y460 w90 cE43448", "")

    MainGui.SetFont("s9 Bold cE43448", "Segoe UI")
    Ctrl["LblPerGameCam"] := MainGui.AddText("x36 y502 w740", "")
    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["ChkCamDMC4"] := MainGui.AddCheckBox("x36 y528 w170 cF2F4FA", "DMC4 / DMC4SE")
    Ctrl["ChkCamDMC3"] := MainGui.AddCheckBox("x216 y528 w155 cF2F4FA", "DMC3 (HDC/2006)")
    Ctrl["ChkCamDMC3H"] := MainGui.AddCheckBox("x380 y528 w195 cF2F4FA", "")
    Ctrl["ChkCamDMC12"] := MainGui.AddCheckBox("x585 y528 w200 cF2F4FA", "DMC1 / DMC2 (HDC)")

    MainGui.SetFont("s8.5 Italic cA4AABC", "Segoe UI")
    Ctrl["LblCamTip"] := MainGui.AddText("x36 y564 w760", "")

    for k in ["ChkCamMaster", "ChkPropCam", "ChkLockCursor", "ChkShowToast", "ChkInvertX", "ChkInvertY",
              "ChkCamDMC4", "ChkCamDMC3", "ChkCamDMC3H", "ChkCamDMC12"] {
        Ctrl[k].OnEvent("Click", OnSettingsChanged)
    }
    for k in ["SldSensX", "SldSensY", "SldDeadzone", "SldDelay", "SldWheel"] {
        Ctrl[k].OnEvent("Change", OnSettingsChanged)
    }

    ; ================= TAB 3: CHARACTERS, TOGGLE HOLD & HOTKEYS =================
    Ctrl["Tabs"].UseTab(3)
    MainGui.SetFont("s9 Bold cE43448", "Segoe UI")
    Ctrl["LblAssistHdr"] := MainGui.AddText("x36 y180 w760", "")
    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["ChkTglLock"] := MainGui.AddCheckBox("x36 y204 w760 cF2F4FA", "")
    Ctrl["ChkTglGun"] := MainGui.AddCheckBox("x36 y230 w760 cF2F4FA", "")
    Ctrl["ChkAutoEsc"] := MainGui.AddCheckBox("x36 y256 w760 cF2F4FA", "")

    MainGui.SetFont("s9 Bold cE43448", "Segoe UI")
    Ctrl["LblCharHdr"] := MainGui.AddText("x36 y292 w580", "")
    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnResetChars"] := MainGui.AddButton("x670 y286 w150 h26", "")
    Ctrl["BtnResetChars"].OnEvent("Click", OnResetCharsClick)

    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["ChkCharOvrLock"] := MainGui.AddCheckBox("x36 y318 w340 cF2F4FA", "")
    Ctrl["ChkCharLockVal"] := MainGui.AddCheckBox("x396 y318 w160 cF2F4FA", "")
    Ctrl["ChkCharOvrGun"] := MainGui.AddCheckBox("x36 y344 w340 cF2F4FA", "")
    Ctrl["ChkCharGunVal"] := MainGui.AddCheckBox("x396 y344 w160 cF2F4FA", "")
    Ctrl["ChkCharSwapLmb"] := MainGui.AddCheckBox("x36 y370 w760 cF2F4FA", "")

    for k in ["ChkTglLock", "ChkTglGun", "ChkAutoEsc", "ChkCharOvrLock", "ChkCharLockVal", "ChkCharOvrGun", "ChkCharGunVal", "ChkCharSwapLmb"] {
        Ctrl[k].OnEvent("Click", OnAssistOrCharChanged)
    }

    MainGui.SetFont("s9 Bold cE43448", "Segoe UI")
    Ctrl["LblHkHdr"] := MainGui.AddText("x36 y412 w600", "")
    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnResetHks"] := MainGui.AddButton("x670 y406 w150 h26", "")
    Ctrl["BtnResetHks"].OnEvent("Click", OnResetHotkeysClick)

    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["LblHkMod"] := MainGui.AddText("x36 y444 w175", "")
    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnHkMod"] := MainGui.AddButton("x216 y440 w120 h26", "")
    Ctrl["BtnHkMod"].OnEvent("Click", (*) => OnRebindGlobalHkClick("HkToggleMod", T("Enable / Pause Mod", "Activar / Pausar Mod")))

    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["LblHkPreset"] := MainGui.AddText("x376 y444 w175", "")
    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnHkPreset"] := MainGui.AddButton("x556 y440 w120 h26", "")
    Ctrl["BtnHkPreset"].OnEvent("Click", (*) => OnRebindGlobalHkClick("HkSwitchPreset", T("Switch Preset", "Cambiar Preset")))

    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["LblHkCam"] := MainGui.AddText("x36 y478 w175", "")
    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnHkCam"] := MainGui.AddButton("x216 y474 w120 h26", "")
    Ctrl["BtnHkCam"].OnEvent("Click", (*) => OnRebindGlobalHkClick("HkToggleCamera", T("Toggle Mouse Camera", "Cámara Ratón")))

    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["LblHkChar"] := MainGui.AddText("x376 y478 w175", "")
    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnHkChar"] := MainGui.AddButton("x556 y474 w120 h26", "")
    Ctrl["BtnHkChar"].OnEvent("Click", (*) => OnRebindGlobalHkClick("HkCycleChar", T("Cycle Character", "Cambiar Personaje")))

    ; Export / Import & GitHub Update Check
    MainGui.SetFont("s9 Bold cE43448", "Segoe UI")
    Ctrl["LblToolsHdr"] := MainGui.AddText("x36 y520 w760", "")
    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnExport"] := MainGui.AddButton("x36 y546 w175 h30", "")
    Ctrl["BtnExport"].OnEvent("Click", OnExportIniClick)
    Ctrl["BtnImport"] := MainGui.AddButton("x222 y546 w175 h30", "")
    Ctrl["BtnImport"].OnEvent("Click", OnImportIniClick)
    Ctrl["BtnUpdates"] := MainGui.AddButton("x408 y546 w185 h30", "")
    Ctrl["BtnUpdates"].OnEvent("Click", OnCheckUpdatesClick)

    ; ================= TAB 4: IN-GAME TARGET KEYS =================
    Ctrl["Tabs"].UseTab(4)
    MainGui.SetFont("s9 Norm cA4AABC", "Segoe UI")
    Ctrl["LblGameSel"] := MainGui.AddText("x34 y180 w65", "")
    Ctrl["DdlGame"] := MainGui.AddDropDownList("x104 y176 w290 Choose1", [
        "DMC4 / DMC4SE",
        "DMC3 (HD Collection & 2006)",
        "DMC1 (HD Collection)",
        "DMC2 (HD Collection)",
        "DmC: Devil May Cry (2013)"
    ])
    Ctrl["DdlGame"].OnEvent("Change", OnGameProfileChanged)

    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnResetGames"] := MainGui.AddButton("x666 y175 w160 h26", "")
    Ctrl["BtnResetGames"].OnEvent("Click", OnResetGamesClick)

    MainGui.SetFont("s8.5 Italic cA4AABC", "Segoe UI")
    Ctrl["LblGameHint"] := MainGui.AddText("x34 y208 w780", "")

    idx := 0
    for act in AllGameKeyActions {
        col := (idx < 8) ? 0 : 1
        row := (idx < 8) ? idx : (idx - 8)
        xBase := (col = 0) ? 34 : 434
        yRow := 236 + (row * 38)

        MainGui.SetFont("s8.8 Norm cF2F4FA", "Segoe UI")
        GameKeyLbls[act] := MainGui.AddText("x" xBase " y" (yRow + 5) " w190", "")
        MainGui.SetFont("s8.5 Bold", "Segoe UI")
        gb := MainGui.AddButton("x" (xBase + 196) " y" yRow " w180 h28", "")
        gb.OnEvent("Click", MakeRebindGameKeyCb(act))
        GameKeyBtns[act] := gb
        idx += 1
    }

    Ctrl["Tabs"].UseTab()
    MainGui.SetFont("s8.5 Italic cA4AABC", "Segoe UI")
    Ctrl["LblFooter"] := MainGui.AddText("x18 y620 w824", "")

    MainGui.OnEvent("Close", (*) => ExitApp())
    MainGui.OnEvent("Size", OnMainGuiSize)
}

MakeRebindPresetCb(act, slotIdx) {
    return (*) => OnRebindPresetClick(act, slotIdx)
}

MakeRebindGameKeyCb(act) {
    return (*) => OnRebindGameKeyClick(act)
}

OnCharDropdownChanged(*) {
    global Ctrl, CharacterList
    v := Ctrl["DdlChar"].Value
    if (v >= 1 && v <= CharacterList.Length)
        SetCharacter(CharacterList[v], false)
}

OnResetPresetClick(*) {
    global Cfg
    ResetPresetToDefault(Cfg["Preset"])
    RebuildDynamicHotkeys()
    SaveConfig()
    RefreshBindingsUi()
}

OnResetCharsClick(*) {
    ResetCharactersToDefault()
    RebuildDynamicHotkeys()
    SaveConfig()
    RefreshUi()
}

OnResetHotkeysClick(*) {
    global Cfg
    Cfg["HkToggleMod"] := "F1"
    Cfg["HkSwitchPreset"] := "F2"
    Cfg["HkToggleCamera"] := "F3"
    Cfg["HkCycleChar"] := "F4"
    RebuildGlobalHotkeys()
    SaveConfig()
    BuildTrayMenu()
    RefreshUi()
}

OnResetGamesClick(*) {
    ResetAllGameTargetsToDefault()
    SaveConfig()
    RefreshGameKeysUi()
}

OnExportIniClick(*) {
    dest := FileSelect("S16", A_ScriptDir "\dmc_kbm_profile.ini", T("Export Profile (.ini)", "Exportar Perfil (.ini)"), "INI Files (*.ini)")
    if (dest != "") {
        SaveConfig(dest)
        MsgBox(T("Profile exported to:`n", "Perfil exportado en:`n") dest, "DMC KBM Mod", 64)
    }
}

OnImportIniClick(*) {
    src := FileSelect(3, A_ScriptDir, T("Import Profile (.ini)", "Importar Perfil (.ini)"), "INI Files (*.ini)")
    if (src != "" && FileExist(src)) {
        LoadConfig(src)
        ResolveLanguage()
        RebuildGlobalHotkeys()
        RebuildDynamicHotkeys()
        SaveConfig()
        BuildTrayMenu()
        RefreshUi()
        MsgBox(T("Profile imported successfully!", "¡Perfil importado correctamente!"), "DMC KBM Mod", 64)
    }
}

OnCheckUpdatesClick(*) {
    Run("https://github.com/aanderdc/dmc-kbm-mod/releases/latest")
}

OnGameProfileChanged(*) {
    global Ctrl, SelectedGameProfile
    ids := ["DMC4", "DMC3", "DMC1", "DMC2", "DmC"]
    v := Ctrl["DdlGame"].Value
    if (v >= 1 && v <= ids.Length)
        SelectedGameProfile := ids[v]
    RefreshGameKeysUi()
}

OnMainGuiSize(guiObj, minMax, w, h) {
    if (minMax = -1)
        guiObj.Hide()
}

OnSettingsChanged(*) {
    global Cfg, Ctrl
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
    Cfg["CamDMC4"] := Ctrl["ChkCamDMC4"].Value
    Cfg["CamDMC3"] := Ctrl["ChkCamDMC3"].Value
    Cfg["CamDMC3HorizOnly"] := Ctrl["ChkCamDMC3H"].Value
    Cfg["CamDMC1"] := Ctrl["ChkCamDMC12"].Value
    Cfg["CamDMC2"] := Ctrl["ChkCamDMC12"].Value
    SaveConfig()
    RefreshCameraValuesOnly()
}

OnAssistOrCharChanged(*) {
    global Cfg, Ctrl, CharProfiles
    Cfg["ToggleLockOn"] := Ctrl["ChkTglLock"].Value
    Cfg["ToggleGunHold"] := Ctrl["ChkTglGun"].Value
    Cfg["AutoPauseOnEsc"] := Ctrl["ChkAutoEsc"].Value

    cp := CharProfiles[Cfg["Character"]]
    cp["OvrLock"] := Ctrl["ChkCharOvrLock"].Value
    cp["LockVal"] := Ctrl["ChkCharLockVal"].Value
    cp["OvrGun"] := Ctrl["ChkCharOvrGun"].Value
    cp["GunVal"] := Ctrl["ChkCharGunVal"].Value
    cp["SwapLmb"] := Ctrl["ChkCharSwapLmb"].Value

    Ctrl["ChkCharLockVal"].Enabled := (cp["OvrLock"] = 1)
    Ctrl["ChkCharGunVal"].Enabled := (cp["OvrGun"] = 1)

    RebuildGlobalHotkeys()
    RebuildDynamicHotkeys()
    SaveConfig()
}

RefreshStatusOnly() {
    global Cfg, Ctrl, ActiveGameId
    if !Cfg["Enabled"] {
        Ctrl["LblStatus"].Text := T("● PAUSED — Press ", "● PAUSADO — Pulsa ") Cfg["HkToggleMod"] T(" to resume", " para reactivar")
    } else if (ActiveGameId != "") {
        Ctrl["LblStatus"].Text := T("● ACTIVE in game profile: ", "● ACTIVO en perfil: ") ActiveGameId
    } else {
        Ctrl["LblStatus"].Text := T(
            "● Waiting — Launch DMC4/SE, DMC HD Collection (DMC1/2/3), DMC3 (2006) or DmC",
            "● En espera — Abre DMC4/SE, DMC HD Collection (DMC1/2/3), DMC3 (2006) o DmC"
        )
    }
}

RefreshCameraValuesOnly() {
    global Cfg, Ctrl
    Ctrl["ValSensX"].Text := Format("{:.2f}x", Cfg["SensX"])
    Ctrl["ValSensY"].Text := Format("{:.2f}x", Cfg["SensY"])
    Ctrl["ValDeadzone"].Text := Cfg["Deadzone"] " px"
    Ctrl["ValDelay"].Text := Cfg["ReleaseDelayMs"] " ms"
    Ctrl["ValWheel"].Text := Cfg["WheelPulseMs"] " ms"
}

RefreshBindingsUi() {
    global Presets, Cfg, PlayerActions, BindBtns, ActionLbls
    active := Presets[Cfg["Preset"]]
    for act in PlayerActions {
        ActionLbls[act].Text := GetActionLabel(act)
        pair := active[act]
        BindBtns[act][1].Text := GetKeyDisplayLabel(pair[1])
        BindBtns[act][2].Text := GetKeyDisplayLabel(pair[2])
    }
}

RefreshGameKeysUi() {
    global GameTargets, SelectedGameProfile, AllGameKeyActions, GameKeyBtns, GameKeyLbls
    keysMap := GameTargets[SelectedGameProfile]
    for act in AllGameKeyActions {
        GameKeyLbls[act].Text := GetActionLabel(act)
        GameKeyBtns[act].Text := GetKeyDisplayLabel(keysMap[act])
    }
}

RefreshUi() {
    global Cfg, Ctrl, CurLang, CharacterList, CharProfiles
    Ctrl["BtnLang"].Text := (CurLang = "es") ? "ES / EN" : "EN / ES"
    Ctrl["BtnAdmin"].Text := T("Run Admin", "Modo Admin")
    Ctrl["BtnToggle"].Text := (Cfg["Enabled"] ? "MOD: ON" : "MOD: OFF") " (" Cfg["HkToggleMod"] ")"

    Ctrl["LblSwitch"].Text := T("CONTROL PRESET (", "ESQUEMA DE CONTROLES (") Cfg["HkSwitchPreset"] ")"
    Ctrl["LblCharTop"].Text := T("CHARACTER (", "PERSONAJE (") Cfg["HkCycleChar"] ")"

    markDmc5 := (Cfg["Preset"] = "DMC5") ? "✓ " : ""
    markClassic := (Cfg["Preset"] = "Classic") ? "✓ " : ""
    Ctrl["BtnDmc5"].Text := markDmc5 T("DMC5 (LMB Sword · RMB Style)", "DMC5 (LMB Espada · RMB Estilo)")
    Ctrl["BtnClassic"].Text := markClassic T("Classic (LMB Sword · RMB Gun)", "Clásico (LMB Espada · RMB Pistola)")

    for i, ch in CharacterList {
        if (ch = Cfg["Character"]) {
            Ctrl["DdlChar"].Value := i
            break
        }
    }
    Ctrl["LblCharHintTop"].Text := GetCharHint(Cfg["Character"])

    Ctrl["LblBindHint"].Text := T(
        "Click any button to rebind (mouse, wheel, or keyboard). Duplicate keys clear automatically.",
        "Haz clic en un botón para reasignar (ratón, rueda o teclado). Los duplicados se limpian solos."
    )
    Ctrl["BtnResetPreset"].Text := T("Reset preset", "Restaurar preset")
    Ctrl["LblColAct"].Text := T("ACTION", "ACCIÓN")
    Ctrl["LblColPri"].Text := T("PRIMARY INPUT", "ENTRADA PRINCIPAL")
    Ctrl["LblColSec"].Text := T("SECONDARY INPUT", "ENTRADA SECUNDARIA")
    Ctrl["LblBindNote"].Text := T(
        "Movement (W, A, S, D) and Dante Styles (1-4) pass natively. Alt+Tab / Alt+F4 are always protected.",
        "Movimiento (W, A, S, D) y Estilos de Dante (1-4) pasan nativamente. Alt+Tab / Alt+F4 siempre protegidos."
    )

    Ctrl["ChkCamMaster"].Text := T("Enable Mouse Camera (", "Activar Cámara Ratón (") Cfg["HkToggleCamera"] ")"
    Ctrl["ChkPropCam"].Text := T("Proportional variable-speed camera (finer slow turns)", "Cámara proporcional velocidad variable (giro fino)")
    Ctrl["ChkLockCursor"].Text := T("Confine cursor inside game window", "Confinar cursor dentro de la ventana del juego")
    Ctrl["ChkShowToast"].Text := T("Show floating HUD toast on toggle/switch", "Mostrar aviso flotante al cambiar")
    Ctrl["ChkInvertX"].Text := T("Invert X", "Invertir X")
    Ctrl["ChkInvertY"].Text := T("Invert Y", "Invertir Y")
    Ctrl["LblSensX"].Text := T("Horizontal Sensitivity (X):", "Sensibilidad Horizontal (X):")
    Ctrl["LblSensY"].Text := T("Vertical Sensitivity (Y):", "Sensibilidad Vertical (Y):")
    Ctrl["LblDeadzone"].Text := T("Mouse Deadzone:", "Zona Muerta del Ratón:")
    Ctrl["LblDelay"].Text := T("Camera Hold Smoothing (ms):", "Suavizado de Cámara (ms):")
    Ctrl["LblWheel"].Text := T("Mouse Wheel Pulse (ms):", "Pulso Rueda Ratón (ms):")
    Ctrl["LblPerGameCam"].Text := T("PER-GAME MOUSE CAMERA", "CÁMARA POR RATÓN SEGÚN JUEGO")
    Ctrl["ChkCamDMC3H"].Text := T("DMC3 Horizontal-Only", "DMC3 Solo Horizontal")
    Ctrl["LblCamTip"].Text := T(
        "Tip: DmC (2013) already has native PC mouse camera, so mod camera is off for it by default.",
        "Consejo: DmC (2013) ya tiene cámara nativa por ratón, por eso la cámara del mod está apagada ahí."
    )

    Ctrl["ChkCamMaster"].Value := Cfg["MouseCameraMaster"]
    Ctrl["ChkPropCam"].Value := Cfg["ProportionalCamera"]
    Ctrl["ChkLockCursor"].Value := Cfg["LockCursor"]
    Ctrl["ChkShowToast"].Value := Cfg["ShowToast"]
    Ctrl["ChkInvertX"].Value := Cfg["InvertX"]
    Ctrl["ChkInvertY"].Value := Cfg["InvertY"]
    Ctrl["ChkCamDMC4"].Value := Cfg["CamDMC4"]
    Ctrl["ChkCamDMC3"].Value := Cfg["CamDMC3"]
    Ctrl["ChkCamDMC3H"].Value := Cfg["CamDMC3HorizOnly"]
    Ctrl["ChkCamDMC12"].Value := Cfg["CamDMC1"]

    Ctrl["LblAssistHdr"].Text := T("GLOBAL TOGGLE HOLD & QUALITY OF LIFE", "MODO TOGGLE HOLD Y COMODIDAD (GLOBAL)")
    Ctrl["ChkTglLock"].Text := T("Toggle Lock-On (tap once to hold Lock-On, tap again to release)", "Toggle Lock-On (un toque mantiene Lock-On, otro lo suelta)")
    Ctrl["ChkTglGun"].Text := T("Toggle Gun Hold (tap once to charge Blue Rose / Summoned Swords, tap again to fire)", "Toggle Pistola (un toque carga Blue Rose / Espadas Invocadas, otro dispara)")
    Ctrl["ChkAutoEsc"].Text := T("Auto-pause / resume mod when pressing Esc in-game", "Auto-pausar / reanudar el mod al pulsar Esc en partida")

    Ctrl["ChkTglLock"].Value := Cfg["ToggleLockOn"]
    Ctrl["ChkTglGun"].Value := Cfg["ToggleGunHold"]
    Ctrl["ChkAutoEsc"].Value := Cfg["AutoPauseOnEsc"]

    cp := CharProfiles[Cfg["Character"]]
    Ctrl["LblCharHdr"].Text := T("ACTIVE CHARACTER OVERRIDES — ", "AJUSTES DEL PERSONAJE ACTIVO — ") GetCharLabel(Cfg["Character"])
    Ctrl["BtnResetChars"].Text := T("Reset characters", "Restaurar personajes")
    Ctrl["ChkCharOvrLock"].Text := T("Override Toggle Lock-On:", "Anular Toggle Lock-On:")
    Ctrl["ChkCharLockVal"].Text := T("Enabled", "Activado")
    Ctrl["ChkCharOvrGun"].Text := T("Override Toggle Gun Hold:", "Anular Toggle Pistola:")
    Ctrl["ChkCharGunVal"].Text := T("Enabled", "Activado")
    Ctrl["ChkCharSwapLmb"].Text := T("Swap Melee & Gun inputs (ideal for Lady)", "Intercambiar Espada y Pistola (ideal para Lady)")

    Ctrl["ChkCharOvrLock"].Value := cp["OvrLock"]
    Ctrl["ChkCharLockVal"].Value := cp["LockVal"]
    Ctrl["ChkCharLockVal"].Enabled := (cp["OvrLock"] = 1)
    Ctrl["ChkCharOvrGun"].Value := cp["OvrGun"]
    Ctrl["ChkCharGunVal"].Value := cp["GunVal"]
    Ctrl["ChkCharGunVal"].Enabled := (cp["OvrGun"] = 1)
    Ctrl["ChkCharSwapLmb"].Value := cp["SwapLmb"]

    Ctrl["LblHkHdr"].Text := T("GLOBAL HOTKEYS (Avoid conflicts with dmc4_hook / DDMK)", "ATAJOS GLOBALES (Evita conflictos con dmc4_hook / DDMK)")
    Ctrl["BtnResetHks"].Text := T("Reset hotkeys", "Restaurar atajos")
    Ctrl["LblHkMod"].Text := T("Enable / Pause Mod:", "Activar / Pausar Mod:")
    Ctrl["LblHkPreset"].Text := T("Switch DMC5 / Classic:", "Cambiar DMC5 / Clásico:")
    Ctrl["LblHkCam"].Text := T("Toggle Mouse Camera:", "Cámara Ratón:")
    Ctrl["LblHkChar"].Text := T("Cycle Character:", "Cambiar Personaje:")

    Ctrl["BtnHkMod"].Text := GetKeyDisplayLabel(Cfg["HkToggleMod"])
    Ctrl["BtnHkPreset"].Text := GetKeyDisplayLabel(Cfg["HkSwitchPreset"])
    Ctrl["BtnHkCam"].Text := GetKeyDisplayLabel(Cfg["HkToggleCamera"])
    Ctrl["BtnHkChar"].Text := GetKeyDisplayLabel(Cfg["HkCycleChar"])

    Ctrl["LblToolsHdr"].Text := T("PROFILES & UPDATES", "PERFILES Y ACTUALIZACIONES")
    Ctrl["BtnExport"].Text := T("Export Profile (.ini)", "Exportar Perfil (.ini)")
    Ctrl["BtnImport"].Text := T("Import Profile (.ini)", "Importar Perfil (.ini)")
    Ctrl["BtnUpdates"].Text := T("Check GitHub Releases", "Ver Releases en GitHub")

    Ctrl["LblGameSel"].Text := T("Game:", "Juego:")
    Ctrl["BtnResetGames"].Text := T("Reset game keys", "Restaurar teclas")
    Ctrl["LblGameHint"].Text := T(
        "Only change these if you modified keyboard controls inside the game's own Options menu:",
        "Solo cambia estas teclas si modificaste los controles dentro de Opciones del juego:"
    )

    Ctrl["LblFooter"].Text := T(
        "Minimize to send to System Tray. Config: dmc_kbm_ahk.ini  |  github.com/aanderdc/dmc-kbm-mod",
        "Minimiza para ocultar en la bandeja del sistema. Config: dmc_kbm_ahk.ini  |  github.com/aanderdc/dmc-kbm-mod"
    )

    RefreshBindingsUi()
    RefreshGameKeysUi()
    RefreshCameraValuesOnly()
    RefreshStatusOnly()
}

BuildTrayMenu() {
    global MainGui, Cfg, AppVersion
    A_TrayMenu.Delete()
    A_TrayMenu.Add(T("Open Window", "Abrir Ventana"), (*) => MainGui.Show())
    A_TrayMenu.Add()
    A_TrayMenu.Add(T("Enable / Pause Mod (", "Activar / Pausar Mod (") Cfg["HkToggleMod"] ")", (*) => ToggleModEnabled(true))
    A_TrayMenu.Add(T("Switch Preset (", "Cambiar Estilo (") Cfg["HkSwitchPreset"] ")", (*) => TogglePreset(true))
    A_TrayMenu.Add(T("Cycle Character (", "Cambiar Personaje (") Cfg["HkCycleChar"] ")", (*) => CycleCharacter(true))
    A_TrayMenu.Add(T("Toggle Mouse Camera (", "Cámara Ratón (") Cfg["HkToggleCamera"] ")", (*) => ToggleMouseCamera(true))
    A_TrayMenu.Add()
    A_TrayMenu.Add(T("Exit", "Salir"), (*) => ExitApp())
    A_TrayMenu.Default := T("Open Window", "Abrir Ventana")
    A_IconTip := "DMC KBM Mod v" AppVersion " (AHK v2)"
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
