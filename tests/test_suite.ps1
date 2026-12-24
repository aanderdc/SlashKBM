$ErrorActionPreference = "Stop"
$repoDir = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$exe = Join-Path $repoDir "DMC_KBM_Mod.exe"

if (-not (Test-Path $exe)) {
    throw "No se encontro $exe. Ejecuta build.ps1 primero."
}

[System.Reflection.Assembly]::LoadFrom($exe) | Out-Null
$script:PassCount = 0

function Assert($cond, $msg) {
    if (-not $cond) { throw "ASSERT FAILED: $msg" }
    $script:PassCount++
    Write-Host "  [PASS] $msg" -ForegroundColor Green
}

Write-Host "=== 1. Self-Test CLI ===" -ForegroundColor Cyan
$st = Start-Process -FilePath $exe -ArgumentList "--selftest" -Wait -PassThru
Assert ($st.ExitCode -eq 0) "CLI --selftest exited with code 0"

Write-Host "=== 2. Process Detection & Profile Mapping (All 7 Exes) ===" -ForegroundColor Cyan
$cfg = New-Object DmcKbmMod.ModConfig
$engine = New-Object DmcKbmMod.InputEngine($cfg)
$flags = [System.Reflection.BindingFlags]"NonPublic,Instance"
$procLookup = $engine.GetType().GetField("_processLookup", $flags).GetValue($engine)

Assert ($procLookup.ContainsKey("DevilMayCry4SpecialEdition") -and $procLookup["DevilMayCry4SpecialEdition"].Id -eq "DMC4") "DMC4SE exe detected -> DMC4"
Assert ($procLookup.ContainsKey("DevilMayCry4_DX9") -and $procLookup["DevilMayCry4_DX9"].Id -eq "DMC4") "DMC4 DX9 exe detected -> DMC4"
Assert ($procLookup.ContainsKey("DevilMayCry4_DX10") -and $procLookup["DevilMayCry4_DX10"].Id -eq "DMC4") "DMC4 DX10 exe detected -> DMC4"
Assert ($procLookup.ContainsKey("dmc1") -and $procLookup["dmc1"].Id -eq "DMC1") "dmc1.exe detected -> DMC1"
Assert ($procLookup.ContainsKey("dmc2") -and $procLookup["dmc2"].Id -eq "DMC2") "dmc2.exe detected -> DMC2"
Assert ($procLookup.ContainsKey("dmc3") -and $procLookup["dmc3"].Id -eq "DMC3") "dmc3.exe detected -> DMC3"
Assert ($procLookup.ContainsKey("dmc3se") -and $procLookup["dmc3se"].Id -eq "DMC3_2006") "dmc3se.exe (2006) detected -> DMC3_2006"
Assert ($procLookup.ContainsKey("DMC-DevilMayCry") -and $procLookup["DMC-DevilMayCry"].Id -eq "DmC") "DMC-DevilMayCry.exe detected -> DmC (2013)"
Assert (-not $procLookup.ContainsKey("dmcLauncher")) "dmcLauncher.exe intentionally excluded"

Write-Host "=== 3. Preset Switch & Remap Telemetry ===" -ForegroundColor Cyan
$events = New-Object System.Collections.Generic.List[DmcKbmMod.LiveInputTelemetry]
$handler = [System.Action[DmcKbmMod.LiveInputTelemetry]]{ param($ev) $events.Add($ev) }
$engine.add_TelemetryLogged($handler)

$handleRemap = $engine.GetType().GetMethod("HandleRemappedInput", $flags)
$handlePulse = $engine.GetType().GetMethod("HandlePulseInput", $flags)

[DmcKbmMod.GameProfile]$dmc4 = $cfg.Games[0]
[DmcKbmMod.GameProfile]$dmc3 = $cfg.Games[1]
[DmcKbmMod.GameProfile]$dmc1 = $cfg.Games[3]
[DmcKbmMod.GameProfile]$dmcReboot = $cfg.Games[5]

$engine.SetPreset([DmcKbmMod.PresetType]::Dmc5Style, $false)
$engine.SetCharacter([DmcKbmMod.CharacterType]::Default, $false)
$events.Clear()
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseRight, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseRight, $false, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseX1, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseX1, $false, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::Space, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::LShift, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::F, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseX2, $true, $true)) | Out-Null
$handlePulse.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseWheelDown, $true)) | Out-Null

Assert ($events[0].TargetKey -eq "L" -and $events[0].ScanCodeHex -eq "0x26") "DMC5 preset: RMB -> Style/Buster (L / 0x26)"
Assert ($events[2].TargetKey -eq "J" -and $events[2].ScanCodeHex -eq "0x24") "DMC5 preset: Mouse4 -> Gun (J / 0x24)"
Assert ($events[4].TargetKey -eq "K" -and $events[4].ScanCodeHex -eq "0x25") "Space -> Jump (K / 0x25)"
Assert (($events[5].TargetKey -eq "Space" -or $events[5].TargetKey -eq "Espacio") -and $events[5].ScanCodeHex -eq "0x39") "LShift -> Lock-On (Space / 0x39)"
Assert ($events[6].TargetKey -eq "N" -and $events[6].ScanCodeHex -eq "0x31") "DMC4: F -> DevilTrigger (N / 0x31)"
Assert ($events[7].TargetKey -eq "P" -and $events[7].ScanCodeHex -eq "0x19") "DMC4: Mouse5 -> CameraReset (P / 0x19)"
Assert ($events[8].TargetKey -eq "E" -and $events[8].ScanCodeHex -eq "0x12") "WheelDown -> ChangeSword (E / 0x12)"

$engine.TogglePreset($false)
Assert ($cfg.ActivePreset -eq [DmcKbmMod.PresetType]::ClassicStyle) "TogglePreset switched to ClassicStyle"
$events.Clear()
$handleRemap.Invoke($engine, [object[]]@($dmc3, [DmcKbmMod.InputCode]::MouseRight, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc3, [DmcKbmMod.InputCode]::MouseX1, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc3, [DmcKbmMod.InputCode]::F, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc3, [DmcKbmMod.InputCode]::MouseX2, $true, $true)) | Out-Null

Assert ($events[0].TargetKey -eq "J" -and $events[0].ScanCodeHex -eq "0x24") "Classic preset: RMB -> Gun (J / 0x24)"
Assert ($events[1].TargetKey -eq "L" -and $events[1].ScanCodeHex -eq "0x26") "Classic preset: Mouse4 -> Style/Buster (L / 0x26)"
Assert ($events[2].TargetKey -eq "F" -and $events[2].ScanCodeHex -eq "0x21") "DMC3: F -> DevilTrigger (F / 0x21)"
Assert ($events[3].TargetKey -eq "C" -and $events[3].ScanCodeHex -eq "0x2E") "DMC3: Mouse5 -> CameraReset (C / 0x2E)"

$engine.SetPreset([DmcKbmMod.PresetType]::Dmc5Style, $false)
$events.Clear()
$handleRemap.Invoke($engine, [object[]]@($dmcReboot, [DmcKbmMod.InputCode]::MouseRight, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmcReboot, [DmcKbmMod.InputCode]::MouseX1, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmcReboot, [DmcKbmMod.InputCode]::F, $true, $true)) | Out-Null
Assert ($events[0].TargetKey -eq "F" -and $events[0].ScanCodeHex -eq "0x21") "DmC (DMC5 preset): RMB -> Special/Launch (F / 0x21)"
Assert ($events[1].ScanCodeHex -eq "MOUSE") "DmC (DMC5 preset): Mouse4 -> Gun (RMB / MOUSE)"
Assert ($events[2].TargetKey -eq "V" -and $events[2].ScanCodeHex -eq "0x2F") "DmC: F -> DevilTrigger (V / 0x2F)"
Assert (-not $dmcReboot.EnableMouseCamera) "DmC keeps native PC mouse camera enabled"

Write-Host "=== 4. Character Profiles & Toggle Hold Mode (v1.3.0) ===" -ForegroundColor Cyan
$engine.SetCharacter([DmcKbmMod.CharacterType]::Default, $false)
$engine.CycleCharacter($false)
Assert ($cfg.ActiveCharacter -eq [DmcKbmMod.CharacterType]::Nero) "CycleCharacter: Default -> Nero"
Assert ($cfg.GetEffectiveToggleGunHold()) "Nero enables Toggle Gun Hold (Blue Rose Charge Shot) by default"

# Toggle Gun Hold + OS auto-repeat debounce test on Nero
$events.Clear()
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseX1, $true, $true)) | Out-Null
Assert ($engine.IsGunToggledHeld) "Nero Toggle Gun Hold: 1st press latches Gun ON"
# Simulated OS auto-repeat while key still physically down -> must NOT toggle OFF!
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseX1, $true, $true)) | Out-Null
Assert ($engine.IsGunToggledHeld) "Nero Toggle Gun Hold: repeated keydown ignored while physically held"
# Release physical key -> must STAY held!
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseX1, $false, $true)) | Out-Null
Assert ($engine.IsGunToggledHeld) "Nero Toggle Gun Hold: releasing button keeps Gun latched"
# 2nd fresh press -> toggles OFF!
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseX1, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseX1, $false, $true)) | Out-Null
Assert (-not $engine.IsGunToggledHeld) "Nero Toggle Gun Hold: 2nd tap releases Gun (fires Charge Shot)"

# Global Toggle Lock-On + fail-safe release on Alt+Tab/Pause
$cfg.ToggleLockOn = $true
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::LShift, $true, $true)) | Out-Null
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::LShift, $false, $true)) | Out-Null
Assert ($engine.IsLockOnToggledHeld) "Global Toggle Lock-On latches ON after 1 tap"
$engine.ReleaseAllHeldKeys()
Assert (-not $engine.IsLockOnToggledHeld) "ReleaseAllHeldKeys clears latched Toggle Lock-On cleanly"
$cfg.ToggleLockOn = $false

# Lady SwapLmbGunAndMelee test
$engine.SetCharacter([DmcKbmMod.CharacterType]::Lady, $false)
$events.Clear()
$handleRemap.Invoke($engine, [object[]]@($dmc4, [DmcKbmMod.InputCode]::MouseLeft, $true, $true)) | Out-Null
Assert ($events[0].TargetKey -eq "J" -and $events[0].ScanCodeHex -eq "0x24") "Lady profile: LMB fires Gun (J / 0x24)"

# Game-aware roster & DMC1 Auto-Classic tests (v1.4.0)
$engine.SetPreset([DmcKbmMod.PresetType]::Dmc5Style, $false)
$engine.SetCharacter([DmcKbmMod.CharacterType]::Dante, $false)
$events.Clear()
$handleRemap.Invoke($engine, [object[]]@($dmc1, [DmcKbmMod.InputCode]::MouseRight, $true, $true)) | Out-Null
Assert ($events[0].TargetKey -eq "J" -and $events[0].ScanCodeHex -eq "0x24") "DMC1 Dante auto-uses Classic (RMB -> Gun J / 0x24) even when global preset is DMC5"

# DMC3 F4 CycleCharacter cycles ONLY DMC3 roster (Default -> Dante -> Vergil -> Default)
$engine.TestModeActive = $true
$engine.TestModeProfile = $dmc3
$engine.SetCharacter([DmcKbmMod.CharacterType]::Default, $false)
$engine.CycleCharacter($false)
Assert ($cfg.ActiveCharacter -eq [DmcKbmMod.CharacterType]::Dante) "DMC3 roster F4: Default -> Dante"
$engine.CycleCharacter($false)
Assert ($cfg.ActiveCharacter -eq [DmcKbmMod.CharacterType]::Vergil) "DMC3 roster F4: Dante -> Vergil"
$engine.CycleCharacter($false)
Assert ($cfg.ActiveCharacter -eq [DmcKbmMod.CharacterType]::Default) "DMC3 roster F4: Vergil -> Default (skips Nero/Lady/Trish!)"

# DMC2 F4 CycleCharacter cycles ONLY Dante <-> Lucia
[DmcKbmMod.GameProfile]$dmc2 = $cfg.Games[4]
$engine.TestModeProfile = $dmc2
$engine.SetCharacter([DmcKbmMod.CharacterType]::Dante, $false)
$engine.CycleCharacter($false)
Assert ($cfg.ActiveCharacter -eq [DmcKbmMod.CharacterType]::Lucia) "DMC2 roster F4: Dante -> Lucia"
$engine.CycleCharacter($false)
Assert ($cfg.ActiveCharacter -eq [DmcKbmMod.CharacterType]::Dante) "DMC2 roster F4: Lucia -> Dante"
$engine.TestModeActive = $false
$engine.TestModeProfile = $dmc4

# Configurable Global Hotkey reservation test
$cfg.HotkeyToggleMod = [DmcKbmMod.InputCode]::F9
Assert ($cfg.IsReservedGlobalHotkey([DmcKbmMod.InputCode]::F9)) "Rebound global hotkey F9 is reserved"
Assert (-not $cfg.IsReservedGlobalHotkey([DmcKbmMod.InputCode]::F1)) "Old F1 is freed after rebinding to F9"
$cfg.HotkeyToggleMod = [DmcKbmMod.InputCode]::F1

Write-Host "=== 5. Mouse Camera Engine (Continuous + Proportional Mode) ===" -ForegroundColor Cyan
$engine.SetCharacter([DmcKbmMod.CharacterType]::Default, $false)
$engine.BypassForegroundCheckForTests = $true
$engine.TestModeActive = $true
$engine.TestModeProfile = $dmc4

$engine.OnRawMouseDelta(1, -1)
Assert ($engine.CameraDirX -eq 0 -and $engine.CameraDirY -eq 0) "Camera deadzone filters micro-jitter"

$engine.OnRawMouseDelta(18, -14)
Assert ($engine.CameraDirX -eq 1 -and $engine.CameraDirY -eq -1) "DMC4 camera moves Right (+1) and Up (-1)"

$cfg.InvertCameraX = $true; $cfg.InvertCameraY = $true
$engine.OnRawMouseDelta(18, -14)
Assert ($engine.CameraDirX -eq -1 -and $engine.CameraDirY -eq 1) "Camera InvertX & InvertY flip directions"
$cfg.InvertCameraX = $false; $cfg.InvertCameraY = $false

# Proportional mode duty check
$cfg.ProportionalCamera = $true
$engine.OnRawMouseDelta(5, 0)
$dutyX = $engine.GetType().GetField("_camDutyX", $flags).GetValue($engine)
Assert ($dutyX -gt 0.25 -and $dutyX -lt 0.8) "Proportional camera scales duty cycle smoothly for slow motion ($dutyX)"
$cfg.ProportionalCamera = $false

Start-Sleep -Milliseconds 110
$engine.UpdateTimers()
Assert ($engine.CameraDirX -eq 0 -and $engine.CameraDirY -eq 0) "Camera releases smoothly after delay"

$engine.TestModeProfile = $dmc3
$engine.OnRawMouseDelta(15, 25)
Assert ($engine.CameraDirX -eq 1 -and $engine.CameraDirY -eq 0) "DMC3 HorizontalOnlyCamera ignores Y axis"
Start-Sleep -Milliseconds 110
$engine.UpdateTimers()

$engine.TestModeProfile = $dmc1
$engine.OnRawMouseDelta(25, 25)
Assert ($engine.CameraDirX -eq 0 -and $engine.CameraDirY -eq 0) "DMC1 camera disabled by default"

Write-Host "=== 6. Resilient INI Parsing & Version Checker ===" -ForegroundColor Cyan
$badIni = Join-Path $env:TEMP "dmc_kbm_bad_test.ini"
@"
[General]
ToggleLockOn=yes
ActiveCharacter=Vergil
HotkeyCycleCharacter=F8
[Camera]
MouseSensitivityX=1,50
MouseDeadzone=999
"@ | Set-Content -Path $badIni -Encoding UTF8
$parsed = [DmcKbmMod.ModConfig]::LoadOrCreate($badIni)
Remove-Item $badIni -Force -ErrorAction SilentlyContinue
Assert ($parsed.ToggleLockOn -eq $true) "INI parses 'yes' as true safely"
Assert ($parsed.ActiveCharacter -eq [DmcKbmMod.CharacterType]::Vergil) "INI parses Character=Vergil"
Assert ($parsed.HotkeyCycleCharacter -eq [DmcKbmMod.InputCode]::F8) "INI parses HotkeyCycleCharacter=F8"
Assert ([Math]::Abs($parsed.MouseSensitivityX - 1.50) -lt 0.01) "INI parses European comma decimal '1,50' safely"
Assert ($parsed.MouseDeadzone -eq 50) "INI clamps out-of-range Deadzone=999 to 50"

Assert ([DmcKbmMod.MainForm]::IsNewerVersion("1.5.0", "1.4.0")) "Version checker detects 1.5.0 > 1.4.0"
Assert (-not [DmcKbmMod.MainForm]::IsNewerVersion("1.4.0", "1.4.0")) "Version checker reports 1.4.0 == 1.4.0 up-to-date"

Write-Host "=== 7. Bilingual Localization (EN / ES) ===" -ForegroundColor Cyan
[DmcKbmMod.Localization]::SetLanguage("en")
Assert ([DmcKbmMod.ModConfig]::GetActionLabel([DmcKbmMod.GameAction]::Melee) -eq "Sword / Melee Attack") "EN action label verified"
Assert ([DmcKbmMod.Localization]::CharacterName([DmcKbmMod.CharacterType]::Default) -eq "General (All)") "EN character label verified"
[DmcKbmMod.Localization]::SetLanguage("es")
Assert ([DmcKbmMod.ModConfig]::GetActionLabel([DmcKbmMod.GameAction]::Melee) -eq "Espada / Ataque Melee") "ES action label verified"
Assert ([DmcKbmMod.Localization]::CharacterName([DmcKbmMod.CharacterType]::Default) -eq "General (Todos)") "ES character label verified"

$engine.Dispose()

Write-Host "=== 8. Real GUI Launch & Clean Exit Smoke Test ===" -ForegroundColor Cyan
$proc = Start-Process -FilePath $exe -PassThru
Start-Sleep -Milliseconds 1500
$proc.Refresh()
Assert (-not $proc.HasExited) "DMC_KBM_Mod.exe GUI running stably"
Assert ($proc.MainWindowHandle -ne [IntPtr]::Zero) "Main window created successfully"
Assert ($proc.MainWindowTitle -like "*v1.4.0*") "Main window title verified: $($proc.MainWindowTitle)"
Assert ($proc.Responding) "GUI message loop responding"

$closed = $proc.CloseMainWindow()
$exited = $proc.WaitForExit(4000)
if (-not $exited) { $proc.Kill() }
Assert ($closed -and $exited -and $proc.ExitCode -eq 0) "GUI closed cleanly with ExitCode 0"

Write-Host "`nALL $($script:PassCount) TESTS PASSED!" -ForegroundColor Green
