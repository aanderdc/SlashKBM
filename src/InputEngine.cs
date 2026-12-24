using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DmcKbmMod
{
    public class LiveInputTelemetry
    {
        public string Timestamp;
        public string PhysicalInput;
        public string ActionName;
        public string TargetKey;
        public string ScanCodeHex;
        public bool IsDown;
    }

    public class InputEngine : IDisposable
    {
        public ModConfig Config { get; private set; }
        public bool ModEnabled { get; private set; }
        public bool TestModeActive { get; set; }
        public bool BypassForegroundCheckForTests { get; set; }
        public GameProfile TestModeProfile { get; set; }
        public IntPtr AppWindowHandle { get; set; }
        public NativeInput.RECT TestCanvasScreenRect { get; set; }

        public GameProfile ActiveGame { get; private set; }
        public string ActiveProcessName { get; private set; }
        public bool ActiveGameIsElevatedMismatch { get; private set; }

        // Active Toggle Hold indicators
        public bool IsLockOnToggledHeld { get { lock (_stateLock) return _toggledHeldActions.ContainsKey(GameAction.LockOn); } }
        public bool IsGunToggledHeld { get { lock (_stateLock) return _toggledHeldActions.ContainsKey(GameAction.Gun); } }

        // Camera visualizer state for Live Tester (-1, 0, +1)
        public int CameraDirX { get; private set; }
        public int CameraDirY { get; private set; }
        public double CameraImpulseX { get; private set; }
        public double CameraImpulseY { get; private set; }

        public event Action StateChanged;
        public event Action ConfigAutoSaveRequested;
        public event Action<string, string> ToastRequested;
        public event Action<LiveInputTelemetry> TelemetryLogged;

        private IntPtr _kbHook = IntPtr.Zero;
        private IntPtr _mouseHook = IntPtr.Zero;
        private NativeInput.LowLevelHookProc _kbProc;
        private NativeInput.LowLevelHookProc _mouseProc;

        private IntPtr _activeGameHwnd = IntPtr.Zero;
        private NativeInput.RECT _activeClientRect;
        private bool _hasValidClientRect = false;
        private bool _cursorClipped = false;

        private Dictionary<InputCode, GameAction> _dmc5InputMap = new Dictionary<InputCode, GameAction>();
        private Dictionary<InputCode, GameAction> _classicInputMap = new Dictionary<InputCode, GameAction>();
        private Dictionary<string, GameProfile> _processLookup = new Dictionary<string, GameProfile>(StringComparer.OrdinalIgnoreCase);

        // Held state tracking (prevents stuck keys/buttons & preserves hold across dual bindings)
        private readonly Dictionary<InputCode, InputCode> _activeSourceToTarget = new Dictionary<InputCode, InputCode>();
        private readonly Dictionary<InputCode, int> _heldTargetRefCount = new Dictionary<InputCode, int>();

        // Toggle Hold tracking (Lock-On / Gun Charge Shot) + physical debounce (ignores OS key repeat)
        private readonly Dictionary<GameAction, InputCode> _toggledHeldActions = new Dictionary<GameAction, InputCode>();
        private readonly HashSet<InputCode> _physicallyDownToggleSources = new HashSet<InputCode>();

        // Timed pulse releases (e.g. MouseWheelUp / MouseWheelDown)
        private readonly Dictionary<InputCode, long> _pulseReleaseAtMs = new Dictionary<InputCode, long>();

        // Camera state (supports both Continuous and Proportional variable-speed modes)
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private long _camHoldUntilX = 0;
        private long _camHoldUntilY = 0;
        private InputCode _camHeldX = InputCode.None;
        private InputCode _camHeldY = InputCode.None;
        private InputCode _camWantedX = InputCode.None;
        private InputCode _camWantedY = InputCode.None;
        private double _camDutyX = 1.0;
        private double _camDutyY = 1.0;

        // Bind capture mode
        private volatile bool _isCapturingBind = false;
        private bool _captureAllowMouse = true;
        private bool _captureAllowReservedHotkeys = false;
        private Action<InputCode, bool> _captureCallback;

        // Track hotkey debounce (prevent auto-repeat firing global hotkeys rapidly)
        private readonly HashSet<InputCode> _heldHotkeys = new HashSet<InputCode>();

        private readonly object _stateLock = new object();

        public InputEngine(ModConfig config)
        {
            Config = config;
            ModEnabled = config.StartEnabled;
            TestModeProfile = config.Games.Count > 0 ? config.Games[0] : null;
            RebuildLookupTables();
        }

        public void ReplaceConfig(ModConfig newConfig)
        {
            ReleaseAllHeldKeys();
            UnclipCursorIfNeeded();
            Config = newConfig;
            ModEnabled = newConfig.StartEnabled;
            TestModeProfile = newConfig.Games.Count > 0 ? newConfig.Games[0] : null;
            RebuildLookupTables();
            RaiseStateChanged();
        }

        public void InstallHooks()
        {
            if (_kbHook != IntPtr.Zero || _mouseHook != IntPtr.Zero) return;

            _kbProc = KeyboardHookCallback;
            _mouseProc = MouseHookCallback;

            IntPtr hMod;
            using (Process cur = Process.GetCurrentProcess())
            using (ProcessModule mod = cur.MainModule)
            {
                hMod = NativeInput.GetModuleHandle(mod != null ? mod.ModuleName : null);
            }

            _kbHook = NativeInput.SetWindowsHookEx(NativeInput.WH_KEYBOARD_LL, _kbProc, hMod, 0);
            _mouseHook = NativeInput.SetWindowsHookEx(NativeInput.WH_MOUSE_LL, _mouseProc, hMod, 0);
        }

        public void UninstallHooks()
        {
            ReleaseAllHeldKeys();
            UnclipCursorIfNeeded();

            if (_kbHook != IntPtr.Zero)
            {
                NativeInput.UnhookWindowsHookEx(_kbHook);
                _kbHook = IntPtr.Zero;
            }
            if (_mouseHook != IntPtr.Zero)
            {
                NativeInput.UnhookWindowsHookEx(_mouseHook);
                _mouseHook = IntPtr.Zero;
            }
        }

        public void RebuildLookupTables()
        {
            lock (_stateLock)
            {
                ReleaseAllHeldKeysLocked();

                bool swapGunMelee = Config.GetEffectiveSwapGunMelee();
                _dmc5InputMap = BuildInputMap(Config.Dmc5Preset, swapGunMelee);
                _classicInputMap = BuildInputMap(Config.ClassicPreset, swapGunMelee);

                var procMap = new Dictionary<string, GameProfile>(StringComparer.OrdinalIgnoreCase);
                foreach (var g in Config.Games)
                {
                    foreach (var p in g.ProcessNames)
                    {
                        if (!string.IsNullOrWhiteSpace(p))
                            procMap[p.Trim()] = g;
                    }
                }
                _processLookup = procMap;
            }
        }

        private static Dictionary<InputCode, GameAction> BuildInputMap(Dictionary<GameAction, ActionBinding> preset, bool swapGunMelee)
        {
            var map = new Dictionary<InputCode, GameAction>();
            foreach (var kv in preset)
            {
                GameAction effectiveAction = kv.Key;
                if (swapGunMelee)
                {
                    if (kv.Key == GameAction.Melee) effectiveAction = GameAction.Gun;
                    else if (kv.Key == GameAction.Gun) effectiveAction = GameAction.Melee;
                }

                if (kv.Value.Primary != InputCode.None && !map.ContainsKey(kv.Value.Primary))
                    map[kv.Value.Primary] = effectiveAction;
                if (kv.Value.Secondary != InputCode.None && !map.ContainsKey(kv.Value.Secondary))
                    map[kv.Value.Secondary] = effectiveAction;
            }
            return map;
        }

        private Dictionary<InputCode, GameAction> GetInputMapForProfile(GameProfile prof)
        {
            PresetType effective = Config.GetEffectivePresetForGame(prof);
            return effective == PresetType.Dmc5Style ? _dmc5InputMap : _classicInputMap;
        }

        public void SetModEnabled(bool enabled, bool showToast = false)
        {
            if (ModEnabled == enabled) return;
            ModEnabled = enabled;
            if (!ModEnabled)
            {
                ReleaseAllHeldKeys();
                UnclipCursorIfNeeded();
            }
            if (showToast && Config.ShowOverlayToast)
            {
                RaiseToast(
                    ModEnabled
                        ? Localization.T("DMC KBM MOD: ENABLED", "DMC KBM MOD: ACTIVADO")
                        : Localization.T("DMC KBM MOD: PAUSED", "DMC KBM MOD: PAUSADO"),
                    ModEnabled
                        ? GetPresetDisplayName(Config.ActivePreset) + " · " + Localization.CharacterName(Config.ActiveCharacter)
                        : Localization.T("Press ", "Pulsa ") + ModConfig.GetInputLabel(Config.HotkeyToggleMod) + Localization.T(" to resume", " para reactivar")
                );
            }
            RaiseStateChanged();
        }

        public void SetPreset(PresetType preset, bool showToast = false)
        {
            if (Config.ActivePreset == preset) return;
            Config.ActivePreset = preset;
            RebuildLookupTables();
            RaiseAutoSave();
            if (showToast && Config.ShowOverlayToast)
            {
                string detail = preset == PresetType.Dmc5Style
                    ? Localization.T("LMB: Sword | RMB: Style/Buster | Side4/MMB: Gun", "LMB: Espada | RMB: Estilo/Buster | Lat4/MMB: Pistola")
                    : Localization.T("LMB: Sword | RMB: Gun | Side4/MMB: Style/Buster", "LMB: Espada | RMB: Pistola | Lat4/MMB: Estilo/Buster");
                RaiseToast(Localization.T("PRESET: ", "PERFIL: ") + GetPresetDisplayName(preset), detail);
            }
            RaiseStateChanged();
        }

        public void TogglePreset(bool showToast = true)
        {
            PresetType next = Config.ActivePreset == PresetType.Dmc5Style
                ? PresetType.ClassicStyle
                : PresetType.Dmc5Style;
            SetPreset(next, showToast);
        }

        public void SetCharacter(CharacterType ch, bool showToast = false)
        {
            if (Config.ActiveCharacter == ch) return;
            Config.ActiveCharacter = ch;
            GameProfile currentGame = ActiveGame ?? TestModeProfile;
            if (currentGame != null && currentGame.Roster != null && currentGame.Roster.Contains(ch))
            {
                currentGame.LastCharacter = ch;
            }
            RebuildLookupTables();
            RaiseAutoSave();
            if (showToast && Config.ShowOverlayToast)
            {
                string gameId = currentGame != null ? currentGame.Id : "DMC4";
                RaiseToast(
                    Localization.T("CHARACTER: ", "PERSONAJE: ") + Localization.CharacterName(ch) + " (" + gameId + ")",
                    Localization.CharacterHintForGame(gameId, ch)
                );
            }
            RaiseStateChanged();
        }

        public void CycleCharacter(bool showToast = true)
        {
            GameProfile currentGame = ActiveGame ?? (TestModeActive ? TestModeProfile : null);
            IList<CharacterType> roster = (currentGame != null && currentGame.Roster != null && currentGame.Roster.Count > 0)
                ? (IList<CharacterType>)currentGame.Roster
                : ModConfig.AllCharacters;

            int curIdx = roster.IndexOf(Config.ActiveCharacter);
            int nextIdx = (curIdx < 0) ? 0 : ((curIdx + 1) % roster.Count);
            CharacterType nextChar = roster[nextIdx];

            if (nextChar == Config.ActiveCharacter && showToast && Config.ShowOverlayToast)
            {
                string gameId = currentGame != null ? currentGame.Id : "DMC4";
                RaiseToast(
                    Localization.T("CHARACTER: ", "PERSONAJE: ") + Localization.CharacterName(nextChar) + " (" + gameId + ")",
                    Localization.CharacterHintForGame(gameId, nextChar)
                );
                return;
            }
            SetCharacter(nextChar, showToast);
        }

        public void ToggleMouseCamera(bool showToast = true)
        {
            Config.MouseCameraMasterEnabled = !Config.MouseCameraMasterEnabled;
            if (!Config.MouseCameraMasterEnabled)
            {
                ReleaseCameraKeys();
                UnclipCursorIfNeeded();
            }
            RaiseAutoSave();
            if (showToast && Config.ShowOverlayToast)
            {
                RaiseToast(
                    Config.MouseCameraMasterEnabled
                        ? Localization.T("MOUSE CAMERA: ON", "CAMARA RATON: ON")
                        : Localization.T("MOUSE CAMERA: OFF", "CAMARA RATON: OFF"),
                    Config.MouseCameraMasterEnabled
                        ? (Config.ProportionalCamera ? Localization.T("Proportional variable-speed camera", "Camara proporcional velocidad variable") : Localization.T("Smooth continuous mouse camera", "Camara continua por raton"))
                        : Localization.T("Mouse buttons still active", "Solo botones del raton activos")
                );
            }
            RaiseStateChanged();
        }

        public static string GetPresetDisplayName(PresetType preset)
        {
            return Localization.PresetName(preset);
        }

        public void StartBindCapture(bool allowMouse, Action<InputCode, bool> callback, bool allowReservedHotkeys = false)
        {
            ReleaseAllHeldKeys();
            UnclipCursorIfNeeded();
            _captureAllowMouse = allowMouse;
            _captureAllowReservedHotkeys = allowReservedHotkeys;
            _captureCallback = callback;
            _isCapturingBind = true;
        }

        public void CancelBindCapture()
        {
            _isCapturingBind = false;
            _captureCallback = null;
        }

        public void PollForegroundWindow()
        {
            IntPtr hwnd = NativeInput.GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
            {
                SetActiveGame(null, null, IntPtr.Zero, false);
                return;
            }

            if (TestModeActive && AppWindowHandle != IntPtr.Zero && hwnd == AppWindowHandle)
            {
                if (ActiveGame != null)
                {
                    SetActiveGame(null, null, IntPtr.Zero, false);
                }
                UnclipCursorIfNeeded();
                return;
            }

            uint pid;
            NativeInput.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0)
            {
                SetActiveGame(null, null, IntPtr.Zero, false);
                return;
            }

            string procName = null;
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    procName = p.ProcessName;
                }
            }
            catch { }

            GameProfile matched = null;
            if (!string.IsNullOrEmpty(procName))
            {
                _processLookup.TryGetValue(procName, out matched);
            }

            if (matched != null)
            {
                NativeInput.RECT rc;
                _hasValidClientRect = NativeInput.GetWindowClientScreenRect(hwnd, out rc);
                if (_hasValidClientRect) _activeClientRect = rc;
            }
            else
            {
                _hasValidClientRect = false;
            }

            SetActiveGame(matched, procName, matched != null ? hwnd : IntPtr.Zero, false);
            UpdateCursorClip();
        }

        private void SetActiveGame(GameProfile profile, string procName, IntPtr hwnd, bool elevMismatch)
        {
            bool gameSwitched = !ReferenceEquals(ActiveGame, profile);
            bool changed = gameSwitched ||
                           ActiveGameIsElevatedMismatch != elevMismatch ||
                           _activeGameHwnd != hwnd;

            if (ActiveGame != null && profile == null)
            {
                ReleaseAllHeldKeys();
                UnclipCursorIfNeeded();
            }

            ActiveGame = profile;
            ActiveProcessName = profile != null ? procName : null;
            _activeGameHwnd = hwnd;
            ActiveGameIsElevatedMismatch = elevMismatch;

            // Auto-restore this game's last-used character from its own roster (e.g., DMC1 Dante vs DMC4 Nero vs DMC3 Vergil)
            if (gameSwitched && profile != null)
            {
                CharacterType targetChar = profile.LastCharacter;
                if (profile.Roster != null && profile.Roster.Count > 0 && !profile.Roster.Contains(targetChar))
                    targetChar = profile.Roster[0];
                if (Config.ActiveCharacter != targetChar)
                {
                    Config.ActiveCharacter = targetChar;
                    RebuildLookupTables();
                }
            }

            if (changed) RaiseStateChanged();
        }

        private void UpdateCursorClip()
        {
            bool shouldClip = ModEnabled &&
                              !_isCapturingBind &&
                              !TestModeActive &&
                              ActiveGame != null &&
                              Config.LockCursorToGame &&
                              Config.MouseCameraMasterEnabled &&
                              ActiveGame.EnableMouseCamera &&
                              _hasValidClientRect;

            if (shouldClip)
            {
                NativeInput.RECT clip = _activeClientRect;
                if (clip.Width > 40 && clip.Height > 40)
                {
                    clip.Left += 4;
                    clip.Top += 4;
                    clip.Right -= 4;
                    clip.Bottom -= 4;
                }
                NativeInput.ClipCursor(ref clip);
                _cursorClipped = true;
            }
            else
            {
                UnclipCursorIfNeeded();
            }
        }

        private void UnclipCursorIfNeeded()
        {
            if (_cursorClipped)
            {
                NativeInput.ClipCursor(IntPtr.Zero);
                _cursorClipped = false;
            }
        }

        private bool IsTestModeEngaged()
        {
            if (!TestModeActive || !ModEnabled || _isCapturingBind) return false;
            if (BypassForegroundCheckForTests) return true;
            if (AppWindowHandle == IntPtr.Zero) return false;
            return NativeInput.GetForegroundWindow() == AppWindowHandle;
        }

        private GameProfile GetEffectiveProfile(out bool isSimulated)
        {
            if (ActiveGame != null && ModEnabled && !_isCapturingBind)
            {
                if (_activeGameHwnd == IntPtr.Zero || NativeInput.GetForegroundWindow() == _activeGameHwnd)
                {
                    isSimulated = false;
                    return ActiveGame;
                }
            }
            if (IsTestModeEngaged())
            {
                isSimulated = true;
                return TestModeProfile ?? (Config.Games.Count > 0 ? Config.Games[0] : null);
            }
            isSimulated = false;
            return null;
        }

        public void OnRawMouseDelta(int dx, int dy)
        {
            bool isSimulated;
            GameProfile prof = GetEffectiveProfile(out isSimulated);
            if (prof == null) return;
            if (!Config.MouseCameraMasterEnabled || !prof.EnableMouseCamera) return;

            int deadzone = Config.MouseDeadzone;
            long now = _clock.ElapsedMilliseconds;

            double effX = Math.Abs(dx) > deadzone ? dx * Config.MouseSensitivityX : 0;
            double effY = (!prof.HorizontalOnlyCamera && Math.Abs(dy) > deadzone) ? dy * Config.MouseSensitivityY : 0;

            if (Config.InvertCameraX) effX = -effX;
            if (Config.InvertCameraY) effY = -effY;

            lock (_stateLock)
            {
                if (Math.Abs(effX) >= 1.5)
                {
                    GameAction actX = effX > 0 ? GameAction.CameraRight : GameAction.CameraLeft;
                    InputCode target = GetGameTargetInput(prof, actX);
                    int holdMs = Config.CameraReleaseDelayMs + Math.Min(25, (int)(Math.Abs(effX) * 0.5));
                    _camHoldUntilX = now + holdMs;
                    _camWantedX = target;
                    _camDutyX = Config.ProportionalCamera ? Math.Max(0.28, Math.Min(1.0, Math.Abs(effX) / 14.0)) : 1.0;
                    CameraDirX = effX > 0 ? 1 : -1;
                    CameraImpulseX = Math.Max(-1.0, Math.Min(1.0, effX / 25.0));

                    if (_camHeldX != target)
                    {
                        if (_camHeldX != InputCode.None && !isSimulated) ReleaseTargetInputLocked(_camHeldX);
                        _camHeldX = target;
                        if (_camHeldX != InputCode.None && !isSimulated) PressTargetInputLocked(_camHeldX);
                        if (isSimulated) EmitTelemetry(Localization.T("Mouse ", "Ratón ") + (effX > 0 ? "→" : "←"), actX, _camHeldX, true);
                    }
                }

                if (Math.Abs(effY) >= 1.5)
                {
                    GameAction actY = effY > 0 ? GameAction.CameraDown : GameAction.CameraUp;
                    InputCode target = GetGameTargetInput(prof, actY);
                    int holdMs = Config.CameraReleaseDelayMs + Math.Min(25, (int)(Math.Abs(effY) * 0.5));
                    _camHoldUntilY = now + holdMs;
                    _camWantedY = target;
                    _camDutyY = Config.ProportionalCamera ? Math.Max(0.28, Math.Min(1.0, Math.Abs(effY) / 14.0)) : 1.0;
                    CameraDirY = effY > 0 ? 1 : -1;
                    CameraImpulseY = Math.Max(-1.0, Math.Min(1.0, effY / 25.0));

                    if (_camHeldY != target)
                    {
                        if (_camHeldY != InputCode.None && !isSimulated) ReleaseTargetInputLocked(_camHeldY);
                        _camHeldY = target;
                        if (_camHeldY != InputCode.None && !isSimulated) PressTargetInputLocked(_camHeldY);
                        if (isSimulated) EmitTelemetry(Localization.T("Mouse ", "Ratón ") + (effY > 0 ? "↓" : "↑"), actY, _camHeldY, true);
                    }
                }
            }
        }

        public void UpdateTimers()
        {
            long now = _clock.ElapsedMilliseconds;
            bool isSimulated = IsTestModeEngaged() && ActiveGame == null;
            double cyclePhase = (now % 36) / 36.0; // 36ms PWM period for Proportional camera mode

            lock (_stateLock)
            {
                // X axis camera expiry or proportional modulation
                if (now >= _camHoldUntilX)
                {
                    if (_camHeldX != InputCode.None)
                    {
                        if (!isSimulated) ReleaseTargetInputLocked(_camHeldX);
                        _camHeldX = InputCode.None;
                    }
                    _camWantedX = InputCode.None;
                    CameraDirX = 0;
                    CameraImpulseX = 0;
                }
                else if (Config.ProportionalCamera && _camWantedX != InputCode.None && !isSimulated)
                {
                    bool shouldHold = cyclePhase < _camDutyX;
                    if (shouldHold && _camHeldX == InputCode.None)
                    {
                        _camHeldX = _camWantedX;
                        PressTargetInputLocked(_camHeldX);
                    }
                    else if (!shouldHold && _camHeldX != InputCode.None)
                    {
                        ReleaseTargetInputLocked(_camHeldX);
                        _camHeldX = InputCode.None;
                    }
                }

                // Y axis camera expiry or proportional modulation
                if (now >= _camHoldUntilY)
                {
                    if (_camHeldY != InputCode.None)
                    {
                        if (!isSimulated) ReleaseTargetInputLocked(_camHeldY);
                        _camHeldY = InputCode.None;
                    }
                    _camWantedY = InputCode.None;
                    CameraDirY = 0;
                    CameraImpulseY = 0;
                }
                else if (Config.ProportionalCamera && _camWantedY != InputCode.None && !isSimulated)
                {
                    bool shouldHold = cyclePhase < _camDutyY;
                    if (shouldHold && _camHeldY == InputCode.None)
                    {
                        _camHeldY = _camWantedY;
                        PressTargetInputLocked(_camHeldY);
                    }
                    else if (!shouldHold && _camHeldY != InputCode.None)
                    {
                        ReleaseTargetInputLocked(_camHeldY);
                        _camHeldY = InputCode.None;
                    }
                }

                // Wheel pulse expiry
                if (_pulseReleaseAtMs.Count > 0)
                {
                    List<InputCode> expired = null;
                    foreach (var kv in _pulseReleaseAtMs)
                    {
                        if (now >= kv.Value)
                        {
                            if (expired == null) expired = new List<InputCode>();
                            expired.Add(kv.Key);
                        }
                    }
                    if (expired != null)
                    {
                        foreach (InputCode target in expired)
                        {
                            _pulseReleaseAtMs.Remove(target);
                            if (!isSimulated) ReleaseTargetInputLocked(target);
                        }
                    }
                }
            }
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                var info = (NativeInput.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeInput.KBDLLHOOKSTRUCT));

                if (info.dwExtraInfo == NativeInput.INJECTED_SIGNATURE)
                    return NativeInput.CallNextHookEx(_kbHook, nCode, wParam, lParam);

                int msg = wParam.ToInt32();
                bool isDown = (msg == NativeInput.WM_KEYDOWN || msg == NativeInput.WM_SYSKEYDOWN);
                bool isUp = (msg == NativeInput.WM_KEYUP || msg == NativeInput.WM_SYSKEYUP);

                if (isDown || isUp)
                {
                    InputCode code = ModConfig.FromVirtualKey(info.vkCode);
                    if (code != InputCode.None)
                    {
                        if (_isCapturingBind)
                        {
                            if (isDown)
                            {
                                // Protect global hotkeys unless we are specifically capturing a global hotkey
                                if (!_captureAllowReservedHotkeys && Config.IsReservedGlobalHotkey(code))
                                    return (IntPtr)1;

                                var cb = _captureCallback;
                                _isCapturingBind = false;
                                _captureCallback = null;
                                if (cb != null)
                                {
                                    if (code == InputCode.Escape) cb(InputCode.None, true);
                                    else if (code == InputCode.Delete) cb(InputCode.None, false);
                                    else cb(code, false);
                                }
                            }
                            return (IntPtr)1;
                        }

                        if (TryHandleHotkey(code, isDown))
                            return (IntPtr)1;

                        // Never block Alt+Tab / Alt+F4 / Alt+Esc
                        if ((code == InputCode.Tab || code == InputCode.F4 || code == InputCode.Escape) && NativeInput.IsAltPhysicallyHeld())
                        {
                            ReleaseAllHeldKeys();
                            UnclipCursorIfNeeded();
                            return NativeInput.CallNextHookEx(_kbHook, nCode, wParam, lParam);
                        }

                        // Optional Auto-Pause on Escape when in a real game
                        if (isDown && code == InputCode.Escape && Config.AutoPauseOnEsc && ActiveGame != null && !TestModeActive)
                        {
                            SetModEnabled(!ModEnabled, true);
                            return NativeInput.CallNextHookEx(_kbHook, nCode, wParam, lParam);
                        }

                        bool isSimulated;
                        GameProfile prof = GetEffectiveProfile(out isSimulated);
                        if (prof != null)
                        {
                            bool swallow = HandleRemappedInput(prof, code, isDown, isSimulated);
                            if (swallow) return (IntPtr)1;
                        }
                    }
                }
            }
            return NativeInput.CallNextHookEx(_kbHook, nCode, wParam, lParam);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeInput.WM_MOUSEMOVE)
                    return NativeInput.CallNextHookEx(_mouseHook, nCode, wParam, lParam);

                var info = (NativeInput.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeInput.MSLLHOOKSTRUCT));
                if (info.dwExtraInfo == NativeInput.INJECTED_SIGNATURE)
                    return NativeInput.CallNextHookEx(_mouseHook, nCode, wParam, lParam);

                InputCode code = InputCode.None;
                bool isDown = false;
                bool isPulse = false;

                switch (msg)
                {
                    case NativeInput.WM_LBUTTONDOWN: code = InputCode.MouseLeft; isDown = true; break;
                    case NativeInput.WM_LBUTTONUP: code = InputCode.MouseLeft; isDown = false; break;
                    case NativeInput.WM_RBUTTONDOWN: code = InputCode.MouseRight; isDown = true; break;
                    case NativeInput.WM_RBUTTONUP: code = InputCode.MouseRight; isDown = false; break;
                    case NativeInput.WM_MBUTTONDOWN: code = InputCode.MouseMiddle; isDown = true; break;
                    case NativeInput.WM_MBUTTONUP: code = InputCode.MouseMiddle; isDown = false; break;
                    case NativeInput.WM_XBUTTONDOWN:
                        int xbDown = (int)((info.mouseData >> 16) & 0xFFFF);
                        code = xbDown == NativeInput.XBUTTON1 ? InputCode.MouseX1 : (xbDown == NativeInput.XBUTTON2 ? InputCode.MouseX2 : InputCode.None);
                        isDown = true;
                        break;
                    case NativeInput.WM_XBUTTONUP:
                        int xbUp = (int)((info.mouseData >> 16) & 0xFFFF);
                        code = xbUp == NativeInput.XBUTTON1 ? InputCode.MouseX1 : (xbUp == NativeInput.XBUTTON2 ? InputCode.MouseX2 : InputCode.None);
                        isDown = false;
                        break;
                    case NativeInput.WM_MOUSEWHEEL:
                        short delta = (short)((info.mouseData >> 16) & 0xFFFF);
                        if (delta > 0) { code = InputCode.MouseWheelUp; isDown = true; isPulse = true; }
                        else if (delta < 0) { code = InputCode.MouseWheelDown; isDown = true; isPulse = true; }
                        break;
                }

                if (code != InputCode.None)
                {
                    if (_isCapturingBind && _captureAllowMouse)
                    {
                        if (isDown)
                        {
                            var cb = _captureCallback;
                            _isCapturingBind = false;
                            _captureCallback = null;
                            if (cb != null) cb(code, false);
                        }
                        return (IntPtr)1;
                    }

                    bool isSimulated;
                    GameProfile prof = GetEffectiveProfile(out isSimulated);
                    if (prof != null)
                    {
                        if (isSimulated && !IsPointInsideRect(info.pt, TestCanvasScreenRect))
                        {
                            return NativeInput.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
                        }

                        if (isPulse)
                        {
                            bool swallow = HandlePulseInput(prof, code, isSimulated);
                            if (swallow) return (IntPtr)1;
                        }
                        else
                        {
                            bool swallow = HandleRemappedInput(prof, code, isDown, isSimulated);
                            if (swallow) return (IntPtr)1;
                        }
                    }
                }
            }
            return NativeInput.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private bool TryHandleHotkey(InputCode code, bool isDown)
        {
            IntPtr fg = NativeInput.GetForegroundWindow();
            bool relevantWindow = ActiveGame != null || (AppWindowHandle != IntPtr.Zero && fg == AppWindowHandle);
            if (!relevantWindow) return false;

            bool isToggle = code != InputCode.None && code == Config.HotkeyToggleMod;
            bool isSwitch = code != InputCode.None && code == Config.HotkeySwitchPreset;
            bool isCam = code != InputCode.None && code == Config.HotkeyToggleCamera;
            bool isChar = code != InputCode.None && code == Config.HotkeyCycleCharacter;
            if (!isToggle && !isSwitch && !isCam && !isChar) return false;

            if (isDown)
            {
                if (_heldHotkeys.Contains(code)) return true;
                _heldHotkeys.Add(code);

                if (isToggle) SetModEnabled(!ModEnabled, true);
                else if (isSwitch) TogglePreset(true);
                else if (isCam) ToggleMouseCamera(true);
                else if (isChar) CycleCharacter(true);
            }
            else
            {
                _heldHotkeys.Remove(code);
            }
            return true;
        }

        private bool IsActionToggleHoldEnabled(GameAction action)
        {
            if (action == GameAction.LockOn) return Config.GetEffectiveToggleLockOn();
            if (action == GameAction.Gun) return Config.GetEffectiveToggleGunHold();
            return false;
        }

        private bool HandleRemappedInput(GameProfile prof, InputCode source, bool isDown, bool isSimulated)
        {
            GameAction action;
            InputCode target;

            lock (_stateLock)
            {
                var inputMap = GetInputMapForProfile(prof);
                if (!inputMap.TryGetValue(source, out action))
                    return false;

                target = GetGameTargetInput(prof, action);
                if (target == InputCode.None)
                    return false;

                // Toggle Hold Mode (Lock-On / Gun Charge Shot)
                if (IsActionToggleHoldEnabled(action))
                {
                    if (isDown)
                    {
                        if (_physicallyDownToggleSources.Contains(source))
                            return true; // Ignore OS key auto-repeat while physically held
                        _physicallyDownToggleSources.Add(source);

                        InputCode currentlyHeldTarget;
                        if (_toggledHeldActions.TryGetValue(action, out currentlyHeldTarget))
                        {
                            // Toggle OFF
                            _toggledHeldActions.Remove(action);
                            if (!isSimulated) ReleaseTargetInputLocked(currentlyHeldTarget);
                            if (isSimulated) EmitTelemetry(ModConfig.GetInputLabel(source) + " [TOGGLE OFF]", action, currentlyHeldTarget, false);
                        }
                        else
                        {
                            // Toggle ON
                            _toggledHeldActions[action] = target;
                            if (!isSimulated) PressTargetInputLocked(target);
                            if (isSimulated) EmitTelemetry(ModConfig.GetInputLabel(source) + " [TOGGLE ON]", action, target, true);
                        }
                    }
                    else
                    {
                        _physicallyDownToggleSources.Remove(source);
                    }
                    return true;
                }

                // Optimization: direct passthrough when physical input == game target input (e.g. Q->Q, LMB->LMB in DmC)
                if (!isSimulated && source == target)
                {
                    return false;
                }

                if (isDown)
                {
                    if (!_activeSourceToTarget.ContainsKey(source))
                    {
                        _activeSourceToTarget[source] = target;
                        if (!isSimulated) PressTargetInputLocked(target);
                        if (isSimulated) EmitTelemetry(ModConfig.GetInputLabel(source), action, target, true);
                    }
                }
                else
                {
                    InputCode prevTarget;
                    if (_activeSourceToTarget.TryGetValue(source, out prevTarget))
                    {
                        _activeSourceToTarget.Remove(source);
                        if (!isSimulated) ReleaseTargetInputLocked(prevTarget);
                        if (isSimulated) EmitTelemetry(ModConfig.GetInputLabel(source), action, prevTarget, false);
                    }
                    else
                    {
                        if (ModConfig.IsMouseCode(source)) return true;
                        return false;
                    }
                }
            }

            return true;
        }

        private bool HandlePulseInput(GameProfile prof, InputCode source, bool isSimulated)
        {
            lock (_stateLock)
            {
                GameAction action;
                var inputMap = GetInputMapForProfile(prof);
                if (!inputMap.TryGetValue(source, out action))
                    return false;

                InputCode target = GetGameTargetInput(prof, action);
                if (target == InputCode.None)
                    return false;

                long releaseAt = _clock.ElapsedMilliseconds + Config.WheelPulseMs;
                if (!_pulseReleaseAtMs.ContainsKey(target))
                {
                    if (!isSimulated) PressTargetInputLocked(target);
                }
                _pulseReleaseAtMs[target] = releaseAt;

                if (isSimulated)
                    EmitTelemetry(ModConfig.GetInputLabel(source), action, target, true);
            }
            return true;
        }

        private static InputCode GetGameTargetInput(GameProfile prof, GameAction action)
        {
            InputCode target;
            if (!prof.GameKeys.TryGetValue(action, out target)) return InputCode.None;
            if (ModConfig.IsKeyboardCode(target) || ModConfig.IsMouseCode(target))
                return target;
            return InputCode.None;
        }

        private void PressTargetInputLocked(InputCode target)
        {
            int count;
            _heldTargetRefCount.TryGetValue(target, out count);
            _heldTargetRefCount[target] = count + 1;
            if (count == 0)
            {
                NativeInput.SendTargetInput(target, true);
            }
        }

        private void ReleaseTargetInputLocked(InputCode target)
        {
            int count;
            if (!_heldTargetRefCount.TryGetValue(target, out count) || count <= 0)
                return;

            count--;
            if (count <= 0)
            {
                _heldTargetRefCount.Remove(target);
                NativeInput.SendTargetInput(target, false);
            }
            else
            {
                _heldTargetRefCount[target] = count;
            }
        }

        private void ReleaseCameraKeys()
        {
            lock (_stateLock)
            {
                if (_camHeldX != InputCode.None)
                {
                    ReleaseTargetInputLocked(_camHeldX);
                    _camHeldX = InputCode.None;
                }
                if (_camHeldY != InputCode.None)
                {
                    ReleaseTargetInputLocked(_camHeldY);
                    _camHeldY = InputCode.None;
                }
                _camWantedX = InputCode.None;
                _camWantedY = InputCode.None;
                CameraDirX = 0;
                CameraDirY = 0;
                CameraImpulseX = 0;
                CameraImpulseY = 0;
            }
        }

        public void ReleaseAllHeldKeys()
        {
            lock (_stateLock)
            {
                ReleaseAllHeldKeysLocked();
            }
        }

        private void ReleaseAllHeldKeysLocked()
        {
            foreach (InputCode target in new List<InputCode>(_heldTargetRefCount.Keys))
            {
                NativeInput.SendTargetInput(target, false);
            }
            _heldTargetRefCount.Clear();
            _activeSourceToTarget.Clear();
            _toggledHeldActions.Clear();
            _physicallyDownToggleSources.Clear();
            _pulseReleaseAtMs.Clear();
            _camHeldX = InputCode.None;
            _camHeldY = InputCode.None;
            _camWantedX = InputCode.None;
            _camWantedY = InputCode.None;
            CameraDirX = 0;
            CameraDirY = 0;
            CameraImpulseX = 0;
            CameraImpulseY = 0;
        }

        private static bool IsPointInsideRect(NativeInput.POINT pt, NativeInput.RECT rc)
        {
            return pt.X >= rc.Left && pt.X <= rc.Right && pt.Y >= rc.Top && pt.Y <= rc.Bottom;
        }

        private void EmitTelemetry(string physicalLabel, GameAction action, InputCode targetCode, bool isDown)
        {
            var handler = TelemetryLogged;
            if (handler == null) return;

            string scanStr;
            if (ModConfig.IsKeyboardCode(targetCode))
            {
                bool ext;
                ushort scan = NativeInput.GetScanCode((ushort)targetCode, out ext);
                scanStr = string.Format("0x{0:X2}{1}", scan, ext ? " (EXT)" : "");
            }
            else
            {
                scanStr = "MOUSE";
            }

            handler(new LiveInputTelemetry
            {
                Timestamp = DateTime.Now.ToString("HH:mm:ss.fff"),
                PhysicalInput = physicalLabel,
                ActionName = ModConfig.GetActionLabel(action),
                TargetKey = ModConfig.GetInputLabel(targetCode),
                ScanCodeHex = scanStr,
                IsDown = isDown
            });
        }

        private void RaiseStateChanged()
        {
            var handler = StateChanged;
            if (handler != null) handler();
        }

        private void RaiseAutoSave()
        {
            var handler = ConfigAutoSaveRequested;
            if (handler != null) handler();
        }

        private void RaiseToast(string title, string subtitle)
        {
            var handler = ToastRequested;
            if (handler != null) handler(title, subtitle);
        }

        public void Dispose()
        {
            UninstallHooks();
        }
    }
}
