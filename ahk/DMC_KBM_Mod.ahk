#Requires AutoHotkey v2.0
#SingleInstance Force
#UseHook true
SendMode("Event")
SetKeyDelay(-1, -1)
ProcessSetPriority("AboveNormal")
A_MaxHotkeysPerInterval := 400

; ============================================================================
; DMC KBM Mod (AutoHotkey v2 Edition — v1.2.0)
; Hardened: Live Key/Mouse Rebinding + Conflict Dedup + Alt+Tab Safety +
; Safe INI Parsing + Instant Focus Guard + Mouse Camera + DMC5/Classic Switch
; Supports: DMC4 / DMC4SE, DMC HD Collection (DMC1/2/3), and DmC (2013)
; 100% plain-text, open source: https://github.com/aanderdc/dmc-kbm-mod
; Compatible with dinput8.dll mods (DDMK, DMC3 Crimson, dmc4_hook, LauncherFix)
; ============================================================================

global ConfigPath := A_ScriptDir "\dmc_kbm_ahk.ini"

; --- General & Camera Configuration ---
global Cfg := Map(
    "Language", "auto",
    "Preset", "DMC5",            ; "DMC5" or "Classic"
    "Enabled", 1,
    "MouseCameraMaster", 1,
    "LockCursor", 1,
    "ShowToast", 1,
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

; --- Ordered Action Lists ---
global PlayerActions := [
    "Melee", "Style", "Gun", "Jump", "LockOn",
    "DT", "ChangeGun", "ChangeSword", "CamReset", "ChangeTarget", "Taunt"
]

global AllGameKeyActions := [
    "Melee", "Gun", "Jump", "Style", "LockOn",
    "DT", "ChangeGun", "ChangeSword", "CamReset", "ChangeTarget", "Taunt",
    "CamUp", "CamDown", "CamLeft", "CamRight"
]

; --- Editable Presets: Map[action] -> [PrimaryKey, SecondaryKey] ---
global Presets := Map("DMC5", Map(), "Classic", Map())

; --- Editable Per-Game Target Keys ---
global GameTargets := Map()

; --- Runtime State ---
global CurLang := "en"
global ActiveGameId := ""
global ActiveHwnd := 0
global CursorClipped := false
global IsCapturing := false
global CaptureResult := ""
global CaptureCancelled := false
global CaptureDone := false
global CaptureGui := 0
global CaptureHook := 0
global SelectedGameProfile := "DMC4"

global RegisteredHotkeys := []
global SourceToTarget := Map()
global TargetRefCount := Map()
global PulseExpiry := Map()
global CamHeldX := ""
global CamHeldY := ""
global CamHoldUntilX := 0
global CamHoldUntilY := 0

; --- Supported Game Processes (dmcLauncher.exe intentionally excluded) ---
global ProcessToGame := Map(
    "devilmaycry4specialedition.exe", "DMC4",
    "devilmaycry4_dx9.exe", "DMC4",
    "devilmaycry4_dx10.exe", "DMC4",
    "dmc3.exe", "DMC3",
    "dmc1.exe", "DMC1",
    "dmc2.exe", "DMC2",
    "dmc-devilmaycry.exe", "DmC"
)

; --- UI Globals ---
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
ResetAllGameTargetsToDefault()
LoadConfig()
ResolveLanguage()
BuildMainGui()
BuildTrayMenu()
RegisterRawMouse(MainGui.Hwnd)
RebuildDynamicHotkeys()
OnMessage(0x00FF, OnRawInputMessage)
OnExit(CleanupOnExit)
SetTimer(PollActiveWindow, 80)
SetTimer(UpdateTimers, 15)
RefreshUi()
MainGui.Show("w820 h620")
return

; ============================================================================
; Default Presets & Game Target Profiles
; ============================================================================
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
; Safe INI Parsing Helpers (prevents crashes on manual edits or locale commas)
; ============================================================================
SafeInt(rawVal, fallback, minVal := -999999, maxVal := 999999) {
    s := StrLower(Trim(String(rawVal)))
    if (s = "true" || s = "yes" || s = "on")
        return ClampNum(1, minVal, maxVal)
    if (s = "false" || s = "no" || s = "off")
        return ClampNum(0, minVal, maxVal)
    try {
        n := Integer(s)
        return ClampNum(n, minVal, maxVal)
    } catch {
        return fallback
    }
}

SafeFloat(rawVal, fallback, minVal := 0.1, maxVal := 5.0) {
    s := StrReplace(Trim(String(rawVal)), ",", ".")
    try {
        f := Float(s)
        return ClampNum(f, minVal, maxVal)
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
; Configuration Load / Save (dmc_kbm_ahk.ini)
; ============================================================================
LoadConfig() {
    global Cfg, ConfigPath, Presets, PlayerActions, GameTargets, AllGameKeyActions
    if !FileExist(ConfigPath) {
        SaveConfig()
        return
    }
    Cfg["Language"] := Trim(IniRead(ConfigPath, "General", "Language", Cfg["Language"]))
    presetVal := Trim(IniRead(ConfigPath, "General", "Preset", Cfg["Preset"]))
    Cfg["Preset"] := (presetVal = "Classic") ? "Classic" : "DMC5"
    Cfg["Enabled"] := SafeInt(IniRead(ConfigPath, "General", "Enabled", Cfg["Enabled"]), Cfg["Enabled"], 0, 1)
    Cfg["MouseCameraMaster"] := SafeInt(IniRead(ConfigPath, "General", "MouseCameraMaster", Cfg["MouseCameraMaster"]), Cfg["MouseCameraMaster"], 0, 1)
    Cfg["LockCursor"] := SafeInt(IniRead(ConfigPath, "General", "LockCursor", Cfg["LockCursor"]), Cfg["LockCursor"], 0, 1)
    Cfg["ShowToast"] := SafeInt(IniRead(ConfigPath, "General", "ShowToast", Cfg["ShowToast"]), Cfg["ShowToast"], 0, 1)

    Cfg["SensX"] := SafeFloat(IniRead(ConfigPath, "Camera", "SensX", Cfg["SensX"]), Cfg["SensX"], 0.1, 4.0)
    Cfg["SensY"] := SafeFloat(IniRead(ConfigPath, "Camera", "SensY", Cfg["SensY"]), Cfg["SensY"], 0.1, 4.0)
    Cfg["Deadzone"] := SafeInt(IniRead(ConfigPath, "Camera", "Deadzone", Cfg["Deadzone"]), Cfg["Deadzone"], 0, 20)
    Cfg["ReleaseDelayMs"] := SafeInt(IniRead(ConfigPath, "Camera", "ReleaseDelayMs", Cfg["ReleaseDelayMs"]), Cfg["ReleaseDelayMs"], 20, 150)
    Cfg["WheelPulseMs"] := SafeInt(IniRead(ConfigPath, "Camera", "WheelPulseMs", Cfg["WheelPulseMs"]), Cfg["WheelPulseMs"], 25, 120)
    Cfg["InvertX"] := SafeInt(IniRead(ConfigPath, "Camera", "InvertX", Cfg["InvertX"]), Cfg["InvertX"], 0, 1)
    Cfg["InvertY"] := SafeInt(IniRead(ConfigPath, "Camera", "InvertY", Cfg["InvertY"]), Cfg["InvertY"], 0, 1)

    Cfg["CamDMC4"] := SafeInt(IniRead(ConfigPath, "Games", "CamDMC4", Cfg["CamDMC4"]), Cfg["CamDMC4"], 0, 1)
    Cfg["CamDMC3"] := SafeInt(IniRead(ConfigPath, "Games", "CamDMC3", Cfg["CamDMC3"]), Cfg["CamDMC3"], 0, 1)
    Cfg["CamDMC3HorizOnly"] := SafeInt(IniRead(ConfigPath, "Games", "CamDMC3HorizOnly", Cfg["CamDMC3HorizOnly"]), Cfg["CamDMC3HorizOnly"], 0, 1)
    Cfg["CamDMC1"] := SafeInt(IniRead(ConfigPath, "Games", "CamDMC1", Cfg["CamDMC1"]), Cfg["CamDMC1"], 0, 1)
    Cfg["CamDMC2"] := SafeInt(IniRead(ConfigPath, "Games", "CamDMC2", Cfg["CamDMC2"]), Cfg["CamDMC2"], 0, 1)
    Cfg["CamDmC"] := SafeInt(IniRead(ConfigPath, "Games", "CamDmC", Cfg["CamDmC"]), Cfg["CamDmC"], 0, 1)

    ; Load custom presets
    for presetName in ["DMC5", "Classic"] {
        sec := "Preset." presetName
        for act in PlayerActions {
            defPair := Presets[presetName][act]
            defStr := defPair[1] "," defPair[2]
            raw := IniRead(ConfigPath, sec, act, defStr)
            parts := StrSplit(raw, ",")
            p1 := (parts.Length >= 1) ? Trim(parts[1]) : ""
            p2 := (parts.Length >= 2) ? Trim(parts[2]) : ""
            Presets[presetName][act] := [p1, p2]
        }
    }

    ; Load custom per-game target keys
    for gameId in ["DMC4", "DMC3", "DMC1", "DMC2", "DmC"] {
        sec := "GameKeys." gameId
        for act in AllGameKeyActions {
            defKey := GameTargets[gameId][act]
            val := Trim(IniRead(ConfigPath, sec, act, defKey))
            GameTargets[gameId][act] := val
        }
    }
}

SaveConfig() {
    global Cfg, ConfigPath, Presets, PlayerActions, GameTargets, AllGameKeyActions
    try {
        IniWrite(Cfg["Language"], ConfigPath, "General", "Language")
        IniWrite(Cfg["Preset"], ConfigPath, "General", "Preset")
        IniWrite(Cfg["Enabled"], ConfigPath, "General", "Enabled")
        IniWrite(Cfg["MouseCameraMaster"], ConfigPath, "General", "MouseCameraMaster")
        IniWrite(Cfg["LockCursor"], ConfigPath, "General", "LockCursor")
        IniWrite(Cfg["ShowToast"], ConfigPath, "General", "ShowToast")

        IniWrite(Format("{:.2f}", Cfg["SensX"]), ConfigPath, "Camera", "SensX")
        IniWrite(Format("{:.2f}", Cfg["SensY"]), ConfigPath, "Camera", "SensY")
        IniWrite(Cfg["Deadzone"], ConfigPath, "Camera", "Deadzone")
        IniWrite(Cfg["ReleaseDelayMs"], ConfigPath, "Camera", "ReleaseDelayMs")
        IniWrite(Cfg["WheelPulseMs"], ConfigPath, "Camera", "WheelPulseMs")
        IniWrite(Cfg["InvertX"], ConfigPath, "Camera", "InvertX")
        IniWrite(Cfg["InvertY"], ConfigPath, "Camera", "InvertY")

        IniWrite(Cfg["CamDMC4"], ConfigPath, "Games", "CamDMC4")
        IniWrite(Cfg["CamDMC3"], ConfigPath, "Games", "CamDMC3")
        IniWrite(Cfg["CamDMC3HorizOnly"], ConfigPath, "Games", "CamDMC3HorizOnly")
        IniWrite(Cfg["CamDMC1"], ConfigPath, "Games", "CamDMC1")
        IniWrite(Cfg["CamDMC2"], ConfigPath, "Games", "CamDMC2")
        IniWrite(Cfg["CamDmC"], ConfigPath, "Games", "CamDmC")

        for presetName in ["DMC5", "Classic"] {
            sec := "Preset." presetName
            for act in PlayerActions {
                pair := Presets[presetName][act]
                IniWrite(pair[1] "," pair[2], ConfigPath, sec, act)
            }
        }

        for gameId in ["DMC4", "DMC3", "DMC1", "DMC2", "DmC"] {
            sec := "GameKeys." gameId
            for act in AllGameKeyActions {
                IniWrite(GameTargets[gameId][act], ConfigPath, sec, act)
            }
        }
    }
}

; ============================================================================
; Dynamic Hotkey Registration (Instant Focus Guard + Alt+Tab Safety)
; ============================================================================
IsRemapActive(*) {
    global Cfg, ActiveGameId, ActiveHwnd, IsCapturing
    return (!IsCapturing && Cfg["Enabled"] && ActiveGameId != "" && ActiveHwnd && WinActive("ahk_id " ActiveHwnd))
}

IsRemapActiveNoAlt(*) {
    return (IsRemapActive() && !GetKeyState("Alt", "P"))
}

RebuildDynamicHotkeys() {
    global RegisteredHotkeys, Presets, Cfg, PlayerActions

    ReleaseAllHeldInputs()

    ; Disable all previously registered dynamic hotkeys across both HotIf contexts
    for entry in RegisteredHotkeys {
        HotIf(entry.cond)
        try Hotkey(entry.hk, "Off")
    }
    RegisteredHotkeys := []

    ; Register current preset bindings cleanly
    activePreset := Presets[Cfg["Preset"]]
    seenSources := Map()

    for act in PlayerActions {
        pair := activePreset[act]
        for idx in [1, 2] {
            src := Trim(pair[idx])
            if (src = "")
                continue
            srcNorm := StrLower(src)
            if seenSources.Has(srcNorm)
                continue
            seenSources[srcNorm] := true

            ; Never intercept Tab / F4 / Escape while Alt is held (keeps Alt+Tab / Alt+F4 native)
            condFn := (srcNorm = "tab" || srcNorm = "f4" || srcNorm = "escape") ? IsRemapActiveNoAlt : IsRemapActive
            HotIf(condFn)

            if (src = "WheelUp" || src = "WheelDown") {
                hkPulse := "*" src
                try {
                    Hotkey(hkPulse, MakePulseCallback(act), "On")
                    RegisteredHotkeys.Push({ cond: condFn, hk: hkPulse })
                }
            } else {
                hkDown := "*" src
                hkUp := "*" src " up"
                try {
                    Hotkey(hkDown, MakeDownCallback(src, act), "On")
                    RegisteredHotkeys.Push({ cond: condFn, hk: hkDown })
                    Hotkey(hkUp, MakeUpCallback(src), "On")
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

MakeUpCallback(src) {
    return (*) => HandleActionUp(src)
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
    global Cfg, ActiveGameId, IsCapturing
    return (!IsCapturing && Cfg["Enabled"] && ActiveGameId != "")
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
    global ActiveGameId, ActiveHwnd, Cfg, IsCapturing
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

    if (prevGame != newGame)
        RefreshStatusOnly()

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
; DirectInput-Safe Input Engine (Dynamic GetKeySC Scan Codes + Ref Counting)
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

HandleActionDown(sourceKey, actionName) {
    global ActiveGameId, GameTargets, SourceToTarget
    if !IsModActiveInGame() || !GameTargets.Has(ActiveGameId)
        return
    target := GameTargets[ActiveGameId][actionName]
    if (target = "")
        return
    if !SourceToTarget.Has(sourceKey) {
        SourceToTarget[sourceKey] := target
        PressTarget(target)
    }
}

HandleActionUp(sourceKey) {
    global SourceToTarget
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
    global TargetRefCount, SourceToTarget, PulseExpiry, CamHeldX, CamHeldY
    for target, _ in TargetRefCount.Clone() {
        SendTargetEvent(target, false)
    }
    TargetRefCount.Clear()
    SourceToTarget.Clear()
    PulseExpiry.Clear()
    CamHeldX := ""
    CamHeldY := ""
}

; ============================================================================
; Raw Input Mouse Camera (WM_INPUT)
; ============================================================================
RegisterRawMouse(hwnd) {
    rid := Buffer(8 + A_PtrSize, 0)
    NumPut("UShort", 0x01, rid, 0)          ; Generic Desktop
    NumPut("UShort", 0x02, rid, 2)          ; Mouse
    NumPut("UInt", 0x00000100, rid, 4)      ; RIDEV_INPUTSINK
    NumPut("Ptr", hwnd, rid, 8)
    DllCall("RegisterRawInputDevices", "Ptr", rid, "UInt", 1, "UInt", 8 + A_PtrSize)
}

OnRawInputMessage(wParam, lParam, msg, hwnd) {
    global ActiveGameId, Cfg, GameTargets, CamHeldX, CamHeldY, CamHoldUntilX, CamHoldUntilY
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
    global CamHeldX, CamHeldY, CamHoldUntilX, CamHoldUntilY, PulseExpiry
    now := A_TickCount
    if (CamHeldX != "" && now >= CamHoldUntilX) {
        ReleaseTarget(CamHeldX)
        CamHeldX := ""
    }
    if (CamHeldY != "" && now >= CamHoldUntilY) {
        ReleaseTarget(CamHeldY)
        CamHeldY := ""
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
; Interactive Live Key / Mouse Rebind Capture Dialog
; ============================================================================
IsCaptureActive(*) {
    global IsCapturing
    return IsCapturing
}

CaptureInputModal(promptTitle, allowMouse := true) {
    global IsCapturing, CaptureResult, CaptureCancelled, CaptureDone, CaptureGui, CaptureHook, MainGui

    if IsCapturing
        return { cancelled: true, key: "" }

    ReleaseAllHeldInputs()
    UnclipCursor()

    IsCapturing := true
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

    ; Small delay so the click that opened the dialog is released first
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
    keyName := GetKeyName(Format("vk{:x}sc{:x}", vk, sc))
    if (keyName = "")
        return
    ; Ignore reserved global mod hotkeys and Windows keys so users don't break controls
    if (keyName = "F1" || keyName = "F2" || keyName = "F3" || keyName = "LWin" || keyName = "RWin")
        return
    if (keyName = "Escape") {
        FinishCapture("", true)
        return
    }
    if (keyName = "Delete") {
        FinishCapture("", false)
        return
    }
    ; Normalize single letters to lowercase for consistent AHK hotkey names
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
    label := GetActionLabel(act)
    res := CaptureInputModal(T("Rebind: ", "Reasignar: ") label, true)
    if res.cancelled
        return
    ; Deduplicate: clear this key from any other slot in the active preset to prevent silent conflicts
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
    label := GetActionLabel(act)
    allowMouse := (SelectedGameProfile = "DmC")
    res := CaptureInputModal(SelectedGameProfile " — " label, allowMouse)
    if res.cancelled
        return
    GameTargets[SelectedGameProfile][act] := res.key
    SaveConfig()
    RefreshGameKeysUi()
}

; ============================================================================
; Actions & Mode Toggles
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
            Cfg["Enabled"] ? GetPresetLabel() : T("Press F1 to resume", "Pulsa F1 para reactivar")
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

ToggleMouseCamera(showToast := true) {
    global Cfg, CamHeldX, CamHeldY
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
; In-Game Global Hotkeys (F1 / F2 / F3)
; ============================================================================
#HotIf (!IsCapturing && (ActiveGameId != "" || (IsObject(MainGui) && WinActive("ahk_id " MainGui.Hwnd))))
F1::ToggleModEnabled(true)
F2::TogglePreset(true)
F3::ToggleMouseCamera(true)
#HotIf

; ============================================================================
; Floating Non-Focus-Stealing HUD Toast
; ============================================================================
ShowHudToast(title, subtitle) {
    global ToastGui
    if IsObject(ToastGui) {
        try ToastGui.Destroy()
    }
    ToastGui := Gui("+AlwaysOnTop -Caption +ToolWindow +E0x20 +E0x08000000")
    ToastGui.BackColor := "181820"
    ToastGui.SetFont("s10 Bold cF5F5FA", "Segoe UI")
    ToastGui.AddText("x14 y10 w320", title)
    ToastGui.SetFont("s8.5 Norm cB4B9C8", "Segoe UI")
    ToastGui.AddText("x14 y32 w320", subtitle)
    xPos := A_ScreenWidth - 365
    ToastGui.Show("x" xPos " y22 w345 h58 NoActivate")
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
; Dark-Themed Tabbed GUI (Controls Rebinding + Camera + Game Profiles)
; ============================================================================
BuildMainGui() {
    global MainGui, Ctrl, Cfg, PlayerActions, BindBtns, ActionLbls, AllGameKeyActions, GameKeyBtns, GameKeyLbls

    MainGui := Gui("+MinSize800x600", "DMC KBM Mod v1.2.0 (AHK v2) — DMC4 / DMC4SE & DMC HD Collection")
    MainGui.BackColor := "121218"
    MainGui.SetFont("s9.5 cF2F4FA", "Segoe UI")

    ; --- Header ---
    MainGui.SetFont("s13 Bold cF2F4FA", "Segoe UI")
    MainGui.AddText("x18 y12 w410", "DEVIL MAY CRY — KBM MOD v1.2.0")

    MainGui.SetFont("s9 Bold", "Segoe UI")
    Ctrl["BtnLang"] := MainGui.AddButton("x480 y12 w86 h32", "EN / ES")
    Ctrl["BtnLang"].OnEvent("Click", ToggleLanguage)

    Ctrl["BtnAdmin"] := MainGui.AddButton("x574 y12 w106 h32", "Run Admin")
    Ctrl["BtnAdmin"].OnEvent("Click", RestartAsAdmin)
    if A_IsAdmin
        Ctrl["BtnAdmin"].Visible := false

    Ctrl["BtnToggle"] := MainGui.AddButton("x688 y12 w114 h32", "MOD: ON (F1)")
    Ctrl["BtnToggle"].OnEvent("Click", (*) => ToggleModEnabled(false))

    MainGui.SetFont("s9 Norm cA4AABC", "Segoe UI")
    Ctrl["LblStatus"] := MainGui.AddText("x18 y44 w780", "")

    ; --- Preset Switch Bar ---
    MainGui.SetFont("s8.5 Bold cA4AABC", "Segoe UI")
    Ctrl["LblSwitch"] := MainGui.AddText("x18 y72 w780", "")

    MainGui.SetFont("s9.5 Bold", "Segoe UI")
    Ctrl["BtnDmc5"] := MainGui.AddButton("x18 y94 w384 h34", "")
    Ctrl["BtnDmc5"].OnEvent("Click", (*) => SetPreset("DMC5", false))

    Ctrl["BtnClassic"] := MainGui.AddButton("x414 y94 w388 h34", "")
    Ctrl["BtnClassic"].OnEvent("Click", (*) => SetPreset("Classic", false))

    ; --- Tabs ---
    MainGui.SetFont("s9.5 Bold cF2F4FA", "Segoe UI")
    Ctrl["Tabs"] := MainGui.AddTab3("x18 y140 w784 h444", [
        T("Controls (Rebind)", "Controles (Reasignar)"),
        T("Camera & Mouse", "Cámara y Ratón"),
        T("In-Game Target Keys", "Teclas del Juego")
    ])

    ; ================= TAB 1: CONTROLS (REBIND) =================
    Ctrl["Tabs"].UseTab(1)
    MainGui.SetFont("s8.5 Norm cA4AABC", "Segoe UI")
    Ctrl["LblBindHint"] := MainGui.AddText("x32 y176 w580", "")
    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnResetPreset"] := MainGui.AddButton("x646 y170 w140 h26", "")
    Ctrl["BtnResetPreset"].OnEvent("Click", OnResetPresetClick)

    MainGui.SetFont("s8.5 Bold cE43448", "Segoe UI")
    Ctrl["LblColAct"] := MainGui.AddText("x32 y204 w250", "")
    Ctrl["LblColPri"] := MainGui.AddText("x300 y204 w220", "")
    Ctrl["LblColSec"] := MainGui.AddText("x540 y204 w220", "")

    yPos := 226
    for act in PlayerActions {
        MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
        ActionLbls[act] := MainGui.AddText("x32 y" (yPos + 4) " w258", "")

        MainGui.SetFont("s8.5 Bold", "Segoe UI")
        b1 := MainGui.AddButton("x300 y" yPos " w224 h26", "")
        b2 := MainGui.AddButton("x540 y" yPos " w224 h26", "")
        b1.OnEvent("Click", MakeRebindPresetCb(act, 1))
        b2.OnEvent("Click", MakeRebindPresetCb(act, 2))
        BindBtns[act] := [b1, b2]
        yPos += 30
    }

    MainGui.SetFont("s8.5 Italic cA4AABC", "Segoe UI")
    Ctrl["LblBindNote"] := MainGui.AddText("x32 y558 w740", "")

    ; ================= TAB 2: CAMERA & MOUSE =================
    Ctrl["Tabs"].UseTab(2)
    MainGui.SetFont("s9.5 Norm cF2F4FA", "Segoe UI")
    Ctrl["ChkCamMaster"] := MainGui.AddCheckBox("x36 y184 w340 cF2F4FA", "")
    Ctrl["ChkLockCursor"] := MainGui.AddCheckBox("x396 y184 w380 cF2F4FA", "")
    Ctrl["ChkShowToast"] := MainGui.AddCheckBox("x36 y214 w340 cF2F4FA", "")
    Ctrl["ChkInvertX"] := MainGui.AddCheckBox("x396 y214 w165 cF2F4FA", "")
    Ctrl["ChkInvertY"] := MainGui.AddCheckBox("x576 y214 w185 cF2F4FA", "")

    Ctrl["LblSensX"] := MainGui.AddText("x36 y262 w220", "")
    Ctrl["SldSensX"] := MainGui.AddSlider("x264 y258 w390 Range10-400 NoTicks", Round(Cfg["SensX"] * 100))
    Ctrl["ValSensX"] := MainGui.AddText("x668 y262 w90 cE43448", "")

    Ctrl["LblSensY"] := MainGui.AddText("x36 y304 w220", "")
    Ctrl["SldSensY"] := MainGui.AddSlider("x264 y300 w390 Range10-400 NoTicks", Round(Cfg["SensY"] * 100))
    Ctrl["ValSensY"] := MainGui.AddText("x668 y304 w90 cE43448", "")

    Ctrl["LblDeadzone"] := MainGui.AddText("x36 y346 w220", "")
    Ctrl["SldDeadzone"] := MainGui.AddSlider("x264 y342 w390 Range0-20 NoTicks", Cfg["Deadzone"])
    Ctrl["ValDeadzone"] := MainGui.AddText("x668 y346 w90 cE43448", "")

    Ctrl["LblDelay"] := MainGui.AddText("x36 y388 w220", "")
    Ctrl["SldDelay"] := MainGui.AddSlider("x264 y384 w390 Range20-150 NoTicks", Cfg["ReleaseDelayMs"])
    Ctrl["ValDelay"] := MainGui.AddText("x668 y388 w90 cE43448", "")

    Ctrl["LblWheel"] := MainGui.AddText("x36 y430 w220", "")
    Ctrl["SldWheel"] := MainGui.AddSlider("x264 y426 w390 Range25-120 NoTicks", Cfg["WheelPulseMs"])
    Ctrl["ValWheel"] := MainGui.AddText("x668 y430 w90 cE43448", "")

    MainGui.SetFont("s9 Bold cE43448", "Segoe UI")
    Ctrl["LblPerGameCam"] := MainGui.AddText("x36 y474 w720", "")
    MainGui.SetFont("s9 Norm cF2F4FA", "Segoe UI")
    Ctrl["ChkCamDMC4"] := MainGui.AddCheckBox("x36 y500 w170 cF2F4FA", "DMC4 / DMC4SE")
    Ctrl["ChkCamDMC3"] := MainGui.AddCheckBox("x216 y500 w135 cF2F4FA", "DMC3 (HDC)")
    Ctrl["ChkCamDMC3H"] := MainGui.AddCheckBox("x360 y500 w195 cF2F4FA", "")
    Ctrl["ChkCamDMC12"] := MainGui.AddCheckBox("x565 y500 w190 cF2F4FA", "DMC1 / DMC2 (HDC)")

    MainGui.SetFont("s8.5 Italic cA4AABC", "Segoe UI")
    Ctrl["LblCamTip"] := MainGui.AddText("x36 y536 w730", "")

    for k in ["ChkCamMaster", "ChkLockCursor", "ChkShowToast", "ChkInvertX", "ChkInvertY",
              "ChkCamDMC4", "ChkCamDMC3", "ChkCamDMC3H", "ChkCamDMC12"] {
        Ctrl[k].OnEvent("Click", OnSettingsChanged)
    }
    for k in ["SldSensX", "SldSensY", "SldDeadzone", "SldDelay", "SldWheel"] {
        Ctrl[k].OnEvent("Change", OnSettingsChanged)
    }

    ; ================= TAB 3: IN-GAME TARGET KEYS =================
    Ctrl["Tabs"].UseTab(3)
    MainGui.SetFont("s9 Norm cA4AABC", "Segoe UI")
    Ctrl["LblGameSel"] := MainGui.AddText("x34 y178 w65", "")
    Ctrl["DdlGame"] := MainGui.AddDropDownList("x104 y174 w280 Choose1", [
        "DMC4 / DMC4SE",
        "DMC3 (HD Collection)",
        "DMC1 (HD Collection)",
        "DMC2 (HD Collection)",
        "DmC: Devil May Cry (2013)"
    ])
    Ctrl["DdlGame"].OnEvent("Change", OnGameProfileChanged)

    MainGui.SetFont("s8.5 Bold", "Segoe UI")
    Ctrl["BtnResetGames"] := MainGui.AddButton("x626 y173 w160 h26", "")
    Ctrl["BtnResetGames"].OnEvent("Click", OnResetGamesClick)

    MainGui.SetFont("s8.5 Italic cA4AABC", "Segoe UI")
    Ctrl["LblGameHint"] := MainGui.AddText("x34 y206 w750", "")

    ; Two-column layout for all 15 in-game target keys
    idx := 0
    for act in AllGameKeyActions {
        col := (idx < 8) ? 0 : 1
        row := (idx < 8) ? idx : (idx - 8)
        xBase := (col = 0) ? 34 : 418
        yRow := 234 + (row * 38)

        MainGui.SetFont("s8.8 Norm cF2F4FA", "Segoe UI")
        GameKeyLbls[act] := MainGui.AddText("x" xBase " y" (yRow + 5) " w180", "")
        MainGui.SetFont("s8.5 Bold", "Segoe UI")
        gb := MainGui.AddButton("x" (xBase + 186) " y" yRow " w172 h28", "")
        gb.OnEvent("Click", MakeRebindGameKeyCb(act))
        GameKeyBtns[act] := gb
        idx += 1
    }

    Ctrl["Tabs"].UseTab()

    MainGui.SetFont("s8.5 Italic cA4AABC", "Segoe UI")
    Ctrl["LblFooter"] := MainGui.AddText("x18 y592 w784", "")

    MainGui.OnEvent("Close", (*) => ExitApp())
    MainGui.OnEvent("Size", OnMainGuiSize)
}

MakeRebindPresetCb(act, slotIdx) {
    return (*) => OnRebindPresetClick(act, slotIdx)
}

MakeRebindGameKeyCb(act) {
    return (*) => OnRebindGameKeyClick(act)
}

OnResetPresetClick(*) {
    global Cfg
    ResetPresetToDefault(Cfg["Preset"])
    RebuildDynamicHotkeys()
    SaveConfig()
    RefreshBindingsUi()
}

OnResetGamesClick(*) {
    ResetAllGameTargetsToDefault()
    SaveConfig()
    RefreshGameKeysUi()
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

RefreshStatusOnly() {
    global Cfg, Ctrl, ActiveGameId
    if !Cfg["Enabled"] {
        Ctrl["LblStatus"].Text := T("● PAUSED — Press F1 to resume", "● PAUSADO — Pulsa F1 para reactivar")
    } else if (ActiveGameId != "") {
        Ctrl["LblStatus"].Text := T("● ACTIVE in game profile: ", "● ACTIVO en perfil: ") ActiveGameId
    } else {
        Ctrl["LblStatus"].Text := T(
            "● Waiting — Launch DMC4/SE, DMC HD Collection (DMC1/2/3) or DmC (2013)",
            "● En espera — Abre DMC4/SE, DMC HD Collection (DMC1/2/3) o DmC (2013)"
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
    global Cfg, Ctrl, CurLang
    Ctrl["BtnLang"].Text := (CurLang = "es") ? "ES / EN" : "EN / ES"
    Ctrl["BtnAdmin"].Text := T("Run Admin", "Modo Admin")
    Ctrl["BtnToggle"].Text := Cfg["Enabled"] ? "MOD: ON (F1)" : "MOD: OFF (F1)"

    Ctrl["LblSwitch"].Text := T(
        "CONTROL PRESET (In-game hotkeys: F1 Enable/Pause | F2 Switch Preset | F3 Mouse Camera)",
        "ESQUEMA DE CONTROLES (Atajos en juego: F1 Activar/Pausar | F2 Cambiar Esquema | F3 Cámara Ratón)"
    )

    markDmc5 := (Cfg["Preset"] = "DMC5") ? "✓ " : ""
    markClassic := (Cfg["Preset"] = "Classic") ? "✓ " : ""
    Ctrl["BtnDmc5"].Text := markDmc5 T("DMC5 Style (LMB Sword · RMB Style)", "Estilo DMC5 (LMB Espada · RMB Estilo)")
    Ctrl["BtnClassic"].Text := markClassic T("Classic Style (LMB Sword · RMB Gun)", "Estilo Clásico (LMB Espada · RMB Pistola)")

    Ctrl["LblBindHint"].Text := T(
        "Click any button below to rebind (mouse, wheel, or keyboard). Changes apply immediately.",
        "Haz clic en cualquier botón para reasignar (ratón, rueda o teclado). Se aplica al instante."
    )
    Ctrl["BtnResetPreset"].Text := T("Reset preset", "Restaurar preset")
    Ctrl["LblColAct"].Text := T("ACTION", "ACCIÓN")
    Ctrl["LblColPri"].Text := T("PRIMARY INPUT", "ENTRADA PRINCIPAL")
    Ctrl["LblColSec"].Text := T("SECONDARY INPUT", "ENTRADA SECUNDARIA")
    Ctrl["LblBindNote"].Text := T(
        "Movement (W, A, S, D) and Dante Styles (1-4) pass natively to the game. All edits save to dmc_kbm_ahk.ini.",
        "Movimiento (W, A, S, D) y Estilos de Dante (1-4) pasan nativamente al juego. Todo se guarda en dmc_kbm_ahk.ini."
    )

    Ctrl["ChkCamMaster"].Text := T("Enable Mouse Camera (F3)", "Activar Cámara Ratón (F3)")
    Ctrl["ChkLockCursor"].Text := T("Confine cursor inside game window", "Confinar cursor en la ventana del juego")
    Ctrl["ChkShowToast"].Text := T("Show floating HUD toast on toggle", "Mostrar aviso flotante al cambiar")
    Ctrl["ChkInvertX"].Text := T("Invert X axis", "Invertir eje X")
    Ctrl["ChkInvertY"].Text := T("Invert Y axis", "Invertir eje Y")
    Ctrl["LblSensX"].Text := T("Horizontal Sensitivity (X):", "Sensibilidad Horizontal (X):")
    Ctrl["LblSensY"].Text := T("Vertical Sensitivity (Y):", "Sensibilidad Vertical (Y):")
    Ctrl["LblDeadzone"].Text := T("Mouse Deadzone:", "Zona Muerta del Ratón:")
    Ctrl["LblDelay"].Text := T("Camera Hold Smoothing (ms):", "Suavizado de Cámara (ms):")
    Ctrl["LblWheel"].Text := T("Mouse Wheel Pulse (ms):", "Pulso Rueda Ratón (ms):")
    Ctrl["LblPerGameCam"].Text := T("PER-GAME MOUSE CAMERA", "CÁMARA POR RATÓN SEGÚN JUEGO")
    Ctrl["ChkCamDMC3H"].Text := T("DMC3 Horizontal-Only", "DMC3 Solo Horizontal")
    Ctrl["LblCamTip"].Text := T(
        "Note: DmC (2013) already has native PC mouse camera, so mod camera stays off for it by default.",
        "Nota: DmC (2013) ya tiene cámara nativa por ratón en PC, por eso la cámara del mod está desactivada ahí por defecto."
    )

    Ctrl["ChkCamMaster"].Value := Cfg["MouseCameraMaster"]
    Ctrl["ChkLockCursor"].Value := Cfg["LockCursor"]
    Ctrl["ChkShowToast"].Value := Cfg["ShowToast"]
    Ctrl["ChkInvertX"].Value := Cfg["InvertX"]
    Ctrl["ChkInvertY"].Value := Cfg["InvertY"]
    Ctrl["ChkCamDMC4"].Value := Cfg["CamDMC4"]
    Ctrl["ChkCamDMC3"].Value := Cfg["CamDMC3"]
    Ctrl["ChkCamDMC3H"].Value := Cfg["CamDMC3HorizOnly"]
    Ctrl["ChkCamDMC12"].Value := Cfg["CamDMC1"]

    Ctrl["LblGameSel"].Text := T("Game:", "Juego:")
    Ctrl["BtnResetGames"].Text := T("Reset game keys", "Restaurar teclas")
    Ctrl["LblGameHint"].Text := T(
        "Only change these if you modified the keyboard controls inside the game's own Options menu:",
        "Solo cambia estas teclas si modificaste los controles dentro del propio menú de Opciones del juego:"
    )

    Ctrl["LblFooter"].Text := T(
        "Minimize to send to System Tray. Config file: dmc_kbm_ahk.ini  |  github.com/aanderdc/dmc-kbm-mod",
        "Minimiza para enviar a la bandeja del sistema. Config: dmc_kbm_ahk.ini  |  github.com/aanderdc/dmc-kbm-mod"
    )

    RefreshBindingsUi()
    RefreshGameKeysUi()
    RefreshCameraValuesOnly()
    RefreshStatusOnly()
}

BuildTrayMenu() {
    global MainGui
    A_TrayMenu.Delete()
    A_TrayMenu.Add(T("Open Window", "Abrir Ventana"), (*) => MainGui.Show())
    A_TrayMenu.Add()
    A_TrayMenu.Add(T("Enable / Pause Mod (F1)", "Activar / Pausar Mod (F1)"), (*) => ToggleModEnabled(true))
    A_TrayMenu.Add(T("Switch Preset DMC5 / Classic (F2)", "Cambiar Estilo DMC5 / Clásico (F2)"), (*) => TogglePreset(true))
    A_TrayMenu.Add(T("Toggle Mouse Camera (F3)", "Activar / Desactivar Cámara Ratón (F3)"), (*) => ToggleMouseCamera(true))
    A_TrayMenu.Add()
    A_TrayMenu.Add(T("Exit", "Salir"), (*) => ExitApp())
    A_TrayMenu.Default := T("Open Window", "Abrir Ventana")
    A_IconTip := "DMC KBM Mod v1.2.0 (AHK v2)"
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
