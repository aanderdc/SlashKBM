$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$exe  = Join-Path $root "AnderDracoKBM.exe"
$ahk  = Join-Path $root "ahk\AnderDracoKBM.ahk"
$profilesDir = Join-Path $root "profiles"

$passed = 0
$failed = 0

function Assert-True($cond, $msg) {
    if ($cond) {
        Write-Host "  [PASS] $msg" -ForegroundColor Green
        $script:passed++
    } else {
        Write-Host "  [FAIL] $msg" -ForegroundColor Red
        $script:failed++
    }
}

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " AnderDracoKBM v2.1.0 — Automated Verification Suite" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# ----------------------------------------------------------------------------
# 1. Binary & Built-in --selftest
# ----------------------------------------------------------------------------
Write-Host "`n[1/7] Binary & Built-in --selftest..." -ForegroundColor Yellow
Assert-True (Test-Path $exe) "AnderDracoKBM.exe exists"
$stOutFile = Join-Path $env:TEMP "slashkbm_selftest_out.txt"
$stErrFile = Join-Path $env:TEMP "slashkbm_selftest_err.txt"
if (Test-Path $stOutFile) { Remove-Item $stOutFile -Force }
if (Test-Path $stErrFile) { Remove-Item $stErrFile -Force }
$stProc = Start-Process -FilePath $exe -ArgumentList "--selftest" -Wait -PassThru -RedirectStandardOutput $stOutFile -RedirectStandardError $stErrFile
$stOut = if (Test-Path $stOutFile) { Get-Content $stOutFile -Raw } else { "" }
$stErr = if (Test-Path $stErrFile) { Get-Content $stErrFile -Raw } else { "" }
if ($stErr) { Write-Host "  [STDERR] $stErr" -ForegroundColor DarkRed }
Assert-True ($stProc.ExitCode -eq 0) "AnderDracoKBM.exe --selftest exited with code 0"
Assert-True ($stOut -match "SELFTEST_OK") "Output contains SELFTEST_OK"
Remove-Item $stOutFile,$stErrFile -Force -ErrorAction SilentlyContinue

# ----------------------------------------------------------------------------
# 2. Shipped Community Profiles Validation (profiles/*.ini)
# ----------------------------------------------------------------------------
Write-Host "`n[2/7] Checking profiles/*.ini files..." -ForegroundColor Yellow
$expectedFiles = @(
    "dmc4se.ini", "dmc3.ini", "dmc1.ini", "dmc2.ini", "dmc_2013.ini",
    "castlevania_los.ini", "onimusha_warlords.ini", "dynasty_warriors_8.ini", "chaos_legion.ini", "god_hand_pcsx2.ini",
    "bayonetta.ini", "ninja_gaiden.ini", "mgr_revengeance.ini", "nier_automata.ini",
    "_TEMPLATE.ini"
)
foreach ($ef in $expectedFiles) {
    Assert-True (Test-Path (Join-Path $profilesDir $ef)) "Shipped profile exists: profiles/$ef"
}

# ----------------------------------------------------------------------------
# 3. Deep Engine & Profile Unit Tests (Child Process to Avoid Locking SlashKBM.exe)
# ----------------------------------------------------------------------------
Write-Host "`n[3/7] Deep Engine, Profiles, ToggleActions, SwapActions & Camera tests..." -ForegroundColor Yellow
$childScript = @'
$ErrorActionPreference = "Stop"
$root = $args[0]
$exe  = Join-Path $root "AnderDracoKBM.exe"
$profilesDir = Join-Path $root "profiles"
[void][System.Reflection.Assembly]::LoadFrom($exe)

$results = New-Object System.Collections.Generic.List[string]
function Check($cond, $name) {
    if ($cond) { $results.Add("PASS|$name") } else { $results.Add("FAIL|$name") }
}

$tmpSettings = Join-Path $env:TEMP "anderdracokbm_suite_settings.ini"
if (Test-Path $tmpSettings) { Remove-Item $tmpSettings -Force }

$cfg = [DmcKbmMod.ModConfig]::LoadOrCreate($tmpSettings, $profilesDir)
Check ($cfg.Games.Count -eq 14) "Exactly 14 active game profiles loaded (ignoring _TEMPLATE.ini)"
Check (-not ($cfg.Games | Where-Object { $_.Id -like "_*" })) "_TEMPLATE.ini excluded from active games"

# Check all 14 games loaded with unique actions & characters
[DmcKbmMod.GameProfile]$dmc4 = $cfg.FindGameById("dmc4se")
[DmcKbmMod.GameProfile]$dmc3 = $cfg.FindGameById("dmc3")
[DmcKbmMod.GameProfile]$dmc1 = $cfg.FindGameById("dmc1")
[DmcKbmMod.GameProfile]$dmc2 = $cfg.FindGameById("dmc2")
[DmcKbmMod.GameProfile]$dmcr = $cfg.FindGameById("dmc_2013")
[DmcKbmMod.GameProfile]$clos = $cfg.FindGameById("castlevania_los")
[DmcKbmMod.GameProfile]$onim = $cfg.FindGameById("onimusha_warlords")
[DmcKbmMod.GameProfile]$dw8  = $cfg.FindGameById("dynasty_warriors_8")
[DmcKbmMod.GameProfile]$cleg = $cfg.FindGameById("chaos_legion")
[DmcKbmMod.GameProfile]$gh   = $cfg.FindGameById("god_hand_pcsx2")
[DmcKbmMod.GameProfile]$bayo = $cfg.FindGameById("bayonetta")
[DmcKbmMod.GameProfile]$ng   = $cfg.FindGameById("ninja_gaiden")
[DmcKbmMod.GameProfile]$mgr  = $cfg.FindGameById("mgr_revengeance")
[DmcKbmMod.GameProfile]$nier = $cfg.FindGameById("nier_automata")

Check ($clos.FindAction("DirectAttack") -ne $null -and $clos.FindAction("LightMagic") -ne $null) "Castlevania LoS profile loaded with Whip & Light/Shadow Magic"
Check ($onim.FindCharacter("Samanosuke").ToggleActions.Contains("Absorb")) "Onimusha Samanosuke has ToggleActions=Absorb"
Check ($dw8.EnableMouseCamera -and $dw8.FindAction("Musou") -ne $null) "Dynasty Warriors 8 has Mouse Camera ON & Musou action"
Check ($cleg.EnableMouseCamera -and $cleg.Characters.Count -eq 2) "Chaos Legion (2003) has Mouse Camera ON & Sieg/Arcia"
Check ($gh.ProcessNames -contains "pcsx2-qt" -and $gh.FindAction("Roulette") -ne $null) "God Hand (PCSX2) profile loaded cleanly"

Check ($dmc4.Characters.Count -eq 5) "DMC4SE has 5 characters (Nero/Dante/Vergil/Lady/Trish)"
Check ($dmc3.Characters.Count -eq 2 -and ($dmc3.ProcessNames -contains "dmc3se")) "DMC3 covers both HDC (dmc3) & 2006 (dmc3se)"
Check ($dmc1.DefaultPresetId -eq "Classic" -and $dmc1.FindAction("Examine") -ne $null) "DMC1 defaults to Classic and has Examine action"
Check ($dmc2.Characters.Count -eq 2 -and $dmc2.FindAction("Dodge") -ne $null) "DMC2 has Dante & Lucia + dedicated Dodge action"
Check (-not $dmcr.EnableMouseCamera) "DmC (2013) keeps native mouse camera untouched"
Check ($bayo.FindAction("Punch") -ne $null -and $bayo.FindAction("Kick") -ne $null -and $bayo.Characters.Count -eq 3) "Bayonetta has Punch/Kick/Dodge + Bayonetta/Jeanne/Rosa"
Check ($ng.ProcessNames.Count -eq 3 -and $ng.EnableMouseCamera) "Ninja Gaiden covers all 3 Master Collection exes with mouse camera ON"
Check ($mgr.FindAction("BladeMode") -ne $null -and $mgr.Characters.Count -eq 3) "MGR: Revengeance has BladeMode + Raiden/Sam/BladeWolf"
Check ($nier.FindAction("PodFire") -ne $null -and $nier.Characters.Count -eq 3) "NieR:Automata has PodFire + 2B/9S/A2"

# Friendly input alias parsing
Check ([DmcKbmMod.ModConfig]::ParseInputCode("LMB") -eq [DmcKbmMod.InputCode]::MouseLeft) "Alias LMB -> MouseLeft"
Check ([DmcKbmMod.ModConfig]::ParseInputCode("RMB") -eq [DmcKbmMod.InputCode]::MouseRight) "Alias RMB -> MouseRight"
Check ([DmcKbmMod.ModConfig]::ParseInputCode("Mouse4") -eq [DmcKbmMod.InputCode]::MouseX1) "Alias Mouse4 -> MouseX1"
Check ([DmcKbmMod.ModConfig]::ParseInputCode("Shift") -eq [DmcKbmMod.InputCode]::LShift) "Alias Shift -> LShift"
Check ([DmcKbmMod.ModConfig]::ParseInputCode("WheelUp") -eq [DmcKbmMod.InputCode]::MouseWheelUp) "Alias WheelUp -> MouseWheelUp"

# Corrupt/edge-case INI resilience
Check ([DmcKbmMod.ModConfig]::ParseBool("yes", $false) -eq $true) "ParseBool accepts yes"
Check ([DmcKbmMod.ModConfig]::ParseBool("garbage", $true) -eq $true) "ParseBool falls back safely on garbage"
Check ([Math]::Abs([DmcKbmMod.ModConfig]::ParseDouble("1,75", 1.0, 0.1, 5.0) - 1.75) -lt 0.001) "ParseDouble supports comma decimals"
Check ([DmcKbmMod.ModConfig]::ParseDouble("999", 1.0, 0.1, 5.0) -eq 5.0) "ParseDouble clamps max"
Check ([DmcKbmMod.ModConfig]::ParseInt("-10", 5, 0, 50) -eq 0) "ParseInt clamps min"

# DirectInput ScanCodes check
$ext = $false
Check ([DmcKbmMod.NativeInput]::GetScanCode([uint16][DmcKbmMod.InputCode]::I, [ref]$ext) -eq 0x17) "ScanCode I = 0x17"
Check ([DmcKbmMod.NativeInput]::GetScanCode([uint16][DmcKbmMod.InputCode]::J, [ref]$ext) -eq 0x24) "ScanCode J = 0x24"
Check ([DmcKbmMod.NativeInput]::GetScanCode([uint16][DmcKbmMod.InputCode]::K, [ref]$ext) -eq 0x25) "ScanCode K = 0x25"
Check ([DmcKbmMod.NativeInput]::GetScanCode([uint16][DmcKbmMod.InputCode]::L, [ref]$ext) -eq 0x26) "ScanCode L = 0x26"
Check ([DmcKbmMod.NativeInput]::GetScanCode([uint16][DmcKbmMod.InputCode]::Up, [ref]$ext) -eq 0x48 -and $ext) "ScanCode Up = 0x48 EXT"

# Engine simulation tests (SwapActions, Dynamic ToggleActions + debounce + fail-safe release, Proportional Camera)
$eng = New-Object DmcKbmMod.InputEngine($cfg)
$eng.TestModeActive = $true
$eng.BypassForegroundCheckForTests = $true

# 1) DMC4 Lady SwapActions
$eng.SetPresetForGame($dmc4, "DMC5", $false)
$eng.SetCharacterForGame($dmc4, "Lady", $false)
$ladyMap = [DmcKbmMod.InputEngine]::BuildInputMapForGame($dmc4)
Check ($ladyMap[[DmcKbmMod.InputCode]::MouseLeft] -eq "Gun") "Lady SwapActions: MouseLeft maps to Gun"
Check ($ladyMap[[DmcKbmMod.InputCode]::MouseX1] -eq "Melee") "Lady SwapActions: MouseX1 maps to Melee"

# 2) Dynamic ToggleActions on NieR:Automata 2B (PodFire = MouseX1)
$eng.TestModeProfile = $nier
$eng.SetCharacterForGame($nier, "2B", $false)
$miRemap = $eng.GetType().GetMethod("HandleRemappedInput", [System.Reflection.BindingFlags]"NonPublic,Instance")
Check (-not $eng.IsActionToggledHeld("PodFire")) "NieR 2B PodFire initially NOT toggled"
[void]$miRemap.Invoke($eng, [object[]]@($nier, [DmcKbmMod.InputCode]::MouseX1, $true, $true))
Check ($eng.IsActionToggledHeld("PodFire")) "NieR 2B PodFire 1st press activates Toggle Hold"
[void]$miRemap.Invoke($eng, [object[]]@($nier, [DmcKbmMod.InputCode]::MouseX1, $true, $true))
Check ($eng.IsActionToggledHeld("PodFire")) "NieR 2B PodFire OS key-repeat ignored while held"
[void]$miRemap.Invoke($eng, [object[]]@($nier, [DmcKbmMod.InputCode]::MouseX1, $false, $true))
Check ($eng.IsActionToggledHeld("PodFire")) "NieR 2B PodFire remains held after physical release"
[void]$miRemap.Invoke($eng, [object[]]@($nier, [DmcKbmMod.InputCode]::MouseX1, $true, $true))
Check (-not $eng.IsActionToggledHeld("PodFire")) "NieR 2B PodFire 2nd tap releases Toggle Hold"
[void]$miRemap.Invoke($eng, [object[]]@($nier, [DmcKbmMod.InputCode]::MouseX1, $false, $true))

# 3) Fail-safe release on Mod Pause (F1)
[void]$miRemap.Invoke($eng, [object[]]@($nier, [DmcKbmMod.InputCode]::MouseX1, $true, $true))
Check ($eng.IsActionToggledHeld("PodFire")) "PodFire toggled ON before fail-safe test"
$eng.SetModEnabled($false, $false)
Check (-not $eng.IsActionToggledHeld("PodFire")) "Pausing mod (F1) releases all active Toggle Holds"
$eng.SetModEnabled($true, $false)

# 4) Bayonetta character cycle + Rosa ToggleActions=LockOn
$eng.SetCharacterForGame($bayo, "Bayonetta", $false)
$eng.CycleCharacterForGame($bayo, $false)
Check ($bayo.ActiveCharacterId -eq "Jeanne") "Bayonetta F4 cycle: Bayonetta -> Jeanne"
$eng.CycleCharacterForGame($bayo, $false)
Check ($bayo.ActiveCharacterId -eq "Rosa") "Bayonetta F4 cycle: Jeanne -> Rosa"
[void]$miRemap.Invoke($eng, [object[]]@($bayo, [DmcKbmMod.InputCode]::Tab, $true, $true))
Check ($eng.IsActionToggledHeld("LockOn")) "Bayonetta Rosa ToggleActions=LockOn works dynamically"
$eng.ReleaseAllHeldKeys()
Check (-not $eng.IsActionToggledHeld("LockOn")) "ReleaseAllHeldKeys clears Rosa LockOn"

# 5) Mouse Camera Continuous & Proportional + HorizontalOnly (DMC3)
$eng.TestModeProfile = $dmc4
$cfg.MouseCameraMasterEnabled = $true
$cfg.ProportionalCamera = $true
$eng.OnRawMouseDelta(25, -20)
Check ($eng.CameraDirX -eq 1 -and $eng.CameraDirY -eq -1) "DMC4 mouse camera responds to both X and Y"
$eng.ReleaseAllHeldKeys()

$eng.TestModeProfile = $dmc3
$eng.OnRawMouseDelta(-25, 25)
Check ($eng.CameraDirX -eq -1 -and $eng.CameraDirY -eq 0) "DMC3 HorizontalOnlyCamera ignores vertical Y"
$eng.ReleaseAllHeldKeys()

# 6) Custom runtime community .ini creation, save & hot-reload
$customDir = Join-Path $env:TEMP ("slashkbm_custom_prof_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $customDir | Out-Null
$customIni = Join-Path $customDir "god_hand.ini"
@"
[Game]
Id=god_hand
Name=God Hand (PCSX2)
Author=Tester
Processes=pcsx2-qt
EnableMouseCamera=false
DefaultPreset=Standard
DefaultCharacter=Gene

[Actions]
Punch=Punch Combo | Combo Puños | J
Dodge=Right Stick Dodge | Esquiva | LShift

[Preset.Standard]
Label=Standard | Estándar
Punch=LMB,None
Dodge=RMB,LShift

[Character.Gene]
Name=Gene
Hint=God Hand! | ¡Mano de Dios!
ToggleActions=
"@ | Set-Content -Path $customIni -Encoding UTF8

$customCfg = New-Object DmcKbmMod.ModConfig
$customCfg.ReloadProfilesFromDirectory($customDir)
Check ($customCfg.Games.Count -eq 1 -and $customCfg.Games[0].Name -eq "God Hand (PCSX2)") "Custom community .ini loaded dynamically from folder"
Check ($customCfg.Games[0].FindAction("Punch").TargetKey -eq [DmcKbmMod.InputCode]::J) "Custom .ini [Actions] target key parsed"
Check ($customCfg.Games[0].Presets[0].Bindings["Punch"].Primary -eq [DmcKbmMod.InputCode]::MouseLeft) "Custom .ini LMB alias parsed cleanly"

# SaveToIni round-trip
$roundTripPath = Join-Path $customDir "god_hand_rt.ini"
$customCfg.Games[0].SaveToIni($roundTripPath)
$rtLoaded = [DmcKbmMod.GameProfile]::LoadFromIni($roundTripPath)
Check ($rtLoaded.Name -eq "God Hand (PCSX2)" -and $rtLoaded.Actions.Count -eq 2 -and $rtLoaded.Characters[0].Name -eq "Gene") "GameProfile SaveToIni -> LoadFromIni round-trip exact"

# Version comparison helper
Check ([DmcKbmMod.MainForm]::IsNewerVersion("2.1.0", "2.0.0")) "IsNewerVersion 2.1.0 > 2.0.0"
Check (-not [DmcKbmMod.MainForm]::IsNewerVersion("2.0.0", "2.0.0")) "IsNewerVersion 2.0.0 == 2.0.0 false"

$eng.Dispose()
Remove-Item $tmpSettings -Force -ErrorAction SilentlyContinue
Remove-Item $customDir -Recurse -Force -ErrorAction SilentlyContinue

foreach ($r in $results) { Write-Output $r }
'@

$tmpChild1 = Join-Path $env:TEMP "slashkbm_child_unit.ps1"
Set-Content -Path $tmpChild1 -Value $childScript -Encoding UTF8
$childOut = powershell -NoProfile -ExecutionPolicy Bypass -File $tmpChild1 $root
Remove-Item $tmpChild1 -Force -ErrorAction SilentlyContinue
foreach ($line in $childOut) {
    if ($line -match "^PASS\|(.*)$") { Assert-True $true $Matches[1] }
    elseif ($line -match "^FAIL\|(.*)$") { Assert-True $false $Matches[1] }
}

# ----------------------------------------------------------------------------
# 4. Real GUI Process Launch & Clean Shutdown
# ----------------------------------------------------------------------------
Write-Host "`n[4/7] Real GUI Launch & Clean Exit..." -ForegroundColor Yellow
$proc = Start-Process -FilePath $exe -PassThru
Start-Sleep -Milliseconds 1400
$proc.Refresh()
Assert-True (-not $proc.HasExited) "AnderDracoKBM.exe GUI stayed running cleanly"
Assert-True ($proc.MainWindowTitle -like "*AnderDracoKBM*2.1.0*") "Main window title shows AnderDracoKBM v2.1.0"
$closed = $proc.CloseMainWindow()
$exited = $proc.WaitForExit(4000)
if (-not $exited) { $proc.Kill() }
Assert-True ($closed -and $exited) "AnderDracoKBM.exe closed gracefully on WM_CLOSE"

# ----------------------------------------------------------------------------
# 5. Visual UI Rendering & Screenshot Verification (DMC4SE vs Bayonetta vs Tabs)
# ----------------------------------------------------------------------------
Write-Host "`n[5/7] Visual UI Rendering across multiple game profiles..." -ForegroundColor Yellow
$shotDir = Join-Path $env:TEMP "slashkbm_ui_shots"
if (-not (Test-Path $shotDir)) { New-Item -ItemType Directory -Path $shotDir | Out-Null }

$renderScript = @'
$ErrorActionPreference = "Stop"
$root = $args[0]
$shotDir = $args[1]
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[void][System.Reflection.Assembly]::LoadFrom((Join-Path $root "AnderDracoKBM.exe"))

$tmpSet = Join-Path $shotDir "render_settings.ini"
$form = New-Object DmcKbmMod.MainForm($tmpSet, (Join-Path $root "profiles"))
$form.StartPosition = [System.Windows.Forms.FormStartPosition]::Manual
$form.Location = New-Object System.Drawing.Point(-2000, -2000)
$form.Show()
[System.Windows.Forms.Application]::DoEvents()

# Shot 1: DMC4SE Controls Tab
$form.SelectGameById("dmc4se", $true)
[System.Windows.Forms.Application]::DoEvents()
$bmp1 = New-Object System.Drawing.Bitmap($form.Width, $form.Height)
$form.DrawToBitmap($bmp1, (New-Object System.Drawing.Rectangle(0, 0, $form.Width, $form.Height)))
$bmp1.Save((Join-Path $shotDir "ui_dmc4se_controls.png"))
$bmp1.Dispose()

# Shot 2: Castlevania LoS Controls Tab (classic no-mouse Hack & Slash!)
$form.SelectGameById("castlevania_los", $true)
[System.Windows.Forms.Application]::DoEvents()
$bmp2 = New-Object System.Drawing.Bitmap($form.Width, $form.Height)
$form.DrawToBitmap($bmp2, (New-Object System.Drawing.Rectangle(0, 0, $form.Width, $form.Height)))
$bmp2.Save((Join-Path $shotDir "ui_castlevania_controls.png"))
$bmp2.Dispose()

# Shot 3: NieR:Automata Tab 3 (Toggle Hold & Hotkeys)
$form.SelectGameById("nier_automata", $true)
$tabsField = $form.GetType().GetField("_tabs", [System.Reflection.BindingFlags]"NonPublic,Instance")
$tabs = $tabsField.GetValue($form)
$tabs.SelectedIndex = 2
[System.Windows.Forms.Application]::DoEvents()
$bmp3 = New-Object System.Drawing.Bitmap($form.Width, $form.Height)
$form.DrawToBitmap($bmp3, (New-Object System.Drawing.Rectangle(0, 0, $form.Width, $form.Height)))
$bmp3.Save((Join-Path $shotDir "ui_nier_toggle_tab.png"))
$bmp3.Dispose()

# Shot 4: Tab 4 (Profile Editor & Community Tools)
$tabs.SelectedIndex = 3
[System.Windows.Forms.Application]::DoEvents()
$bmp4 = New-Object System.Drawing.Bitmap($form.Width, $form.Height)
$form.DrawToBitmap($bmp4, (New-Object System.Drawing.Rectangle(0, 0, $form.Width, $form.Height)))
$bmp4.Save((Join-Path $shotDir "ui_profile_editor_tab.png"))
$bmp4.Dispose()

$form.Close()
$form.Dispose()
Remove-Item $tmpSet -Force -ErrorAction SilentlyContinue
Write-Output "SHOTS_OK"
'@

$tmpChild2 = Join-Path $env:TEMP "slashkbm_child_render.ps1"
Set-Content -Path $tmpChild2 -Value $renderScript -Encoding UTF8
$shotOut = powershell -NoProfile -ExecutionPolicy Bypass -File $tmpChild2 $root $shotDir
Remove-Item $tmpChild2 -Force -ErrorAction SilentlyContinue
Assert-True (($shotOut -join "`n") -match "SHOTS_OK") "Captured all 4 multi-game UI verification screenshots"
foreach ($sf in @("ui_dmc4se_controls.png", "ui_castlevania_controls.png", "ui_nier_toggle_tab.png", "ui_profile_editor_tab.png")) {
    $fp = Join-Path $shotDir $sf
    Assert-True ((Test-Path $fp) -and ((Get-Item $fp).Length -gt 10000)) "Screenshot valid: $sf"
}

# ----------------------------------------------------------------------------
# 6. AutoHotkey v2 Script Static Validation (ahk/SlashKBM.ahk)
# ----------------------------------------------------------------------------
Write-Host "`n[6/7] AutoHotkey v2 (ahk/AnderDracoKBM.ahk) Static Validation..." -ForegroundColor Yellow
Assert-True (Test-Path $ahk) "ahk/AnderDracoKBM.ahk exists"
$ahkText = Get-Content -Path $ahk -Raw -Encoding UTF8
Assert-True ($ahkText -match "#Requires AutoHotkey v2\.0") "AHK declares #Requires AutoHotkey v2.0"
Assert-True ($ahkText -match "ProfilesDir") "AHK loads dynamic profiles/*.ini folder"
Assert-True ($ahkText -match 'SubStr\(A_LoopFileName, 1, 1\) = "_"') "AHK skips _TEMPLATE.ini files"
Assert-True ($ahkText -match "ToggleActions" -and $ahkText -match "SwapActions") "AHK supports dynamic ToggleActions & SwapActions"
Assert-True ($ahkText -match "GetRawInputData" -and $ahkText -match "ProportionalCamera") "AHK supports Raw Input Continuous + Proportional camera"
Assert-True ($ahkText -match "IsRemapActiveNoAlt") "AHK protects Alt+Tab / Alt+F4"

# Balanced braces / parens / brackets check (ignoring comments & strings)
$lines = Get-Content -Path $ahk -Encoding UTF8
$brace = 0; $paren = 0; $brack = 0; $inDq = $false; $inSq = $false
foreach ($ln in $lines) {
    $inDq = $false; $inSq = $false
    for ($i = 0; $i -lt $ln.Length; $i++) {
        $ch = $ln[$i]
        if (-not $inDq -and -not $inSq -and $ch -eq ';') { break }
        if ($ch -eq '"' -and -not $inSq) { $inDq = -not $inDq; continue }
        if ($ch -eq "'" -and -not $inDq) { $inSq = -not $inSq; continue }
        if ($inDq -or $inSq) { continue }
        if ($ch -eq '{') { $brace++ } elseif ($ch -eq '}') { $brace-- }
        elseif ($ch -eq '(') { $paren++ } elseif ($ch -eq ')') { $paren-- }
        elseif ($ch -eq '[') { $brack++ } elseif ($ch -eq ']') { $brack-- }
    }
}
Assert-True ($brace -eq 0) "AHK braces balanced (net=$brace)"
Assert-True ($paren -eq 0) "AHK parentheses balanced (net=$paren)"
Assert-True ($brack -eq 0) "AHK brackets balanced (net=$brack)"

# ----------------------------------------------------------------------------
# 7. Windows Defender Clean Scan
# ----------------------------------------------------------------------------
Write-Host "`n[7/7] Windows Defender Scan on AnderDracoKBM.exe..." -ForegroundColor Yellow
$mpCmd = "C:\Program Files\Windows Defender\MpCmdRun.exe"
if (Test-Path $mpCmd) {
    $defOut = & $mpCmd -Scan -ScanType 3 -File $exe 2>&1
    Assert-True ($LASTEXITCODE -eq 0) "Windows Defender scan passed (0 threats)"
} else {
    Write-Host "  [SKIP] MpCmdRun.exe not found" -ForegroundColor DarkYellow
}

Write-Host "`n==========================================================" -ForegroundColor Cyan
Write-Host " SUMMARY: $passed PASSED, $failed FAILED" -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })
Write-Host "==========================================================" -ForegroundColor Cyan
if ($failed -gt 0) { exit 1 } else { exit 0 }
