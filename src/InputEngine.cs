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
        public GameProfile BackgroundGame { get; private set; }
        public string ActiveProcessName { get; private set; }
        private int _bgScanCounter = 0;

        public int CameraDirX { get; private set; }
        public int CameraDirY { get; private set; }
        public double CameraImpulseX { get; private set; }
        public double CameraImpulseY { get; private set; }

        public event Action StateChanged;
        public event Action ConfigAutoSaveRequested;
        public event Action<GameProfile> ActiveGameAutoDetected;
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

        // Fast per-game lookup maps rebuilt when profiles/presets/characters change
        private Dictionary<string, GameProfile> _processLookup = new Dictionary<string, GameProfile>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Dictionary<InputCode, string>> _gameInputMaps = new Dictionary<string, Dictionary<InputCode, string>>(StringComparer.OrdinalIgnoreCase);

        // Held state tracking
        private readonly Dictionary<InputCode, InputCode> _activeSourceToTarget = new Dictionary<InputCode, InputCode>();
        private readonly Dictionary<InputCode, int> _heldTargetRefCount = new Dictionary<InputCode, int>();

        // Dynamic Toggle Hold tracking (keyed by ActionId!)
        private readonly Dictionary<string, InputCode> _toggledHeldActions = new Dictionary<string, InputCode>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<InputCode> _physicallyDownToggleSources = new HashSet<InputCode>();

        // Timed wheel pulses
        private readonly Dictionary<InputCode, long> _pulseReleaseAtMs = new Dictionary<InputCode, long>();

        // Camera state (Continuous & Proportional modes)
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private long _camHoldUntilX = 0;
        private long _camHoldUntilY = 0;
        private InputCode _camHeldX = InputCode.None;
        private InputCode _camHeldY = InputCode.None;
        private InputCode _camWantedX = InputCode.None;
        private InputCode _camWantedY = InputCode.None;
        private double _camDutyX = 1.0;
        private double _camDutyY = 1.0;

        // Bind capture
        private volatile bool _isCapturingBind = false;
        private bool _captureAllowMouse = true;
        private bool _captureAllowReservedHotkeys = false;
        private Action<InputCode, bool> _captureCallback;

        private readonly HashSet<InputCode> _heldHotkeys = new HashSet<InputCode>();
        private readonly object _stateLock = new object();

        public InputEngine(ModConfig config)
        {
            Config = config;
            ModEnabled = config.StartEnabled;
            TestModeProfile = config.FindGameById(config.SelectedGameId);
            RebuildLookupTables();
        }

        public bool IsActionToggledHeld(string actionId)
        {
            lock (_stateLock) return _toggledHeldActions.ContainsKey(actionId);
        }

        public void ReplaceConfig(ModConfig newConfig)
        {
            ReleaseAllHeldKeys();
            UnclipCursorIfNeeded();
            Config = newConfig;
            ModEnabled = newConfig.StartEnabled;
            TestModeProfile = newConfig.FindGameById(newConfig.SelectedGameId);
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

            if (_kbHook != IntPtr.Zero) { NativeInput.UnhookWindowsHookEx(_kbHook); _kbHook = IntPtr.Zero; }
            if (_mouseHook != IntPtr.Zero) { NativeInput.UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
        }

        public void RebuildLookupTables()
        {
            lock (_stateLock)
            {
                ReleaseAllHeldKeysLocked();

                var procMap = new Dictionary<string, GameProfile>(StringComparer.OrdinalIgnoreCase);
                _gameInputMaps.Clear();

                foreach (var g in Config.Games)
                {
                    foreach (var p in g.ProcessNames)
                    {
                        if (!string.IsNullOrWhiteSpace(p))
                            procMap[p.Trim()] = g;
                    }
                    _gameInputMaps[g.Id] = BuildInputMapForGame(g);
                }

                _processLookup = procMap;
            }
        }

        public static Dictionary<InputCode, string> BuildInputMapForGame(GameProfile game)
        {
            var map = new Dictionary<InputCode, string>();
            if (game == null) return map;

            PresetDef preset = game.GetEffectivePreset();
            if (preset == null) return map;

            CharacterDef ch = game.GetActiveCharacter();

            // Build effective bindings starting from active preset + character overrides
            var effectiveBindings = new Dictionary<string, ActionBinding>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in game.Actions)
            {
                ActionBinding b;
                if (preset.Bindings.TryGetValue(a.Id, out b))
                    effectiveBindings[a.Id] = b.Clone();
                else
                    effectiveBindings[a.Id] = new ActionBinding();
            }

            if (ch != null)
            {
                foreach (var ov in ch.Overrides)
                    effectiveBindings[ov.Key] = ov.Value.Clone();

                // Apply character SwapActions (e.g., Lady Melee:Gun)
                foreach (var sw in ch.SwapActions)
                {
                    ActionBinding ba, bb;
                    if (effectiveBindings.TryGetValue(sw.Item1, out ba) && effectiveBindings.TryGetValue(sw.Item2, out bb))
                    {
                        effectiveBindings[sw.Item1] = bb;
                        effectiveBindings[sw.Item2] = ba;
                    }
                }
            }

            foreach (var a in game.Actions)
            {
                ActionBinding b;
                if (!effectiveBindings.TryGetValue(a.Id, out b)) continue;
                if (b.Primary != InputCode.None && !map.ContainsKey(b.Primary))
                    map[b.Primary] = a.Id;
                if (b.Secondary != InputCode.None && !map.ContainsKey(b.Secondary))
                    map[b.Secondary] = a.Id;
            }

            return map;
        }

        public GameProfile GetCurrentContextGame()
        {
            return ActiveGame ?? TestModeProfile ?? Config.FindGameById(Config.SelectedGameId);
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
                var g = GetCurrentContextGame();
                string info = g != null
                    ? g.Name + " · " + (g.GetEffectivePreset() != null ? g.GetEffectivePreset().DisplayLabel : "")
                    : "";
                RaiseToast(
                    ModEnabled
                        ? Localization.T("SLASHKBM: ENABLED", "SLASHKBM: ACTIVADO")
                        : Localization.T("SLASHKBM: PAUSED", "SLASHKBM: PAUSADO"),
                    ModEnabled ? info : Localization.T("Press ", "Pulsa ") + ModConfig.GetInputLabel(Config.HotkeyToggleMod) + Localization.T(" to resume", " para reactivar")
                );
            }
            RaiseStateChanged();
        }

        public void CyclePresetForGame(GameProfile game, bool showToast = true)
        {
            if (game == null || game.Presets.Count == 0) return;
            CharacterDef ch = game.GetActiveCharacter();
            if (ch != null && !string.IsNullOrEmpty(ch.ForcePresetId))
            {
                // User explicitly pressed F2 -> lift character forced preset override for this cycle
                ch.ForcePresetId = "";
            }
            int curIdx = 0;
            for (int i = 0; i < game.Presets.Count; i++)
            {
                if (game.Presets[i].Id.Equals(game.ActivePresetId, StringComparison.OrdinalIgnoreCase))
                {
                    curIdx = i;
                    break;
                }
            }
            PresetDef next = game.Presets[(curIdx + 1) % game.Presets.Count];
            SetPresetForGame(game, next.Id, showToast);
        }

        public void SetPresetForGame(GameProfile game, string presetId, bool showToast = false)
        {
            if (game == null) return;
            PresetDef p = game.FindPreset(presetId);
            if (p == null) return;
            game.ActivePresetId = p.Id;
            RebuildLookupTables();
            RaiseAutoSave();
            if (showToast && Config.ShowOverlayToast)
            {
                RaiseToast(
                    Localization.T("PRESET: ", "PRESET: ") + p.DisplayLabel,
                    game.Name
                );
            }
            RaiseStateChanged();
        }

        public void CycleCharacterForGame(GameProfile game, bool showToast = true)
        {
            if (game == null || game.Characters.Count == 0) return;
            int curIdx = 0;
            for (int i = 0; i < game.Characters.Count; i++)
            {
                if (game.Characters[i].Id.Equals(game.ActiveCharacterId, StringComparison.OrdinalIgnoreCase))
                {
                    curIdx = i;
                    break;
                }
            }
            CharacterDef next = game.Characters[(curIdx + 1) % game.Characters.Count];
            SetCharacterForGame(game, next.Id, showToast);
        }

        public void SetCharacterForGame(GameProfile game, string charId, bool showToast = false)
        {
            if (game == null) return;
            CharacterDef ch = game.FindCharacter(charId);
            if (ch == null) return;
            game.ActiveCharacterId = ch.Id;
            RebuildLookupTables();
            RaiseAutoSave();
            if (showToast && Config.ShowOverlayToast)
            {
                RaiseToast(
                    Localization.T("CHARACTER: ", "PERSONAJE: ") + ch.Name + " (" + game.Name + ")",
                    ch.DisplayHint
                );
            }
            RaiseStateChanged();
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
                SetActiveGame(null, null, IntPtr.Zero);
                return;
            }

            if (TestModeActive && AppWindowHandle != IntPtr.Zero && hwnd == AppWindowHandle)
            {
                if (ActiveGame != null) SetActiveGame(null, null, IntPtr.Zero);
                UnclipCursorIfNeeded();
                return;
            }

            uint pid;
            NativeInput.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0)
            {
                SetActiveGame(null, null, IntPtr.Zero);
                return;
            }

            string procName = null;
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                    procName = p.ProcessName;
            }
            catch { }

            GameProfile matched = null;
            if (!string.IsNullOrEmpty(procName))
                _processLookup.TryGetValue(procName, out matched);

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

            SetActiveGame(matched, procName, matched != null ? hwnd : IntPtr.Zero);
            UpdateCursorClip();

            // Periodically check if any configured game is open in the background so the UI
            // reassures the user when they Alt+Tab to SlashKBM instead of saying "Waiting".
            if (ActiveGame != null)
            {
                if (!ReferenceEquals(BackgroundGame, ActiveGame))
                {
                    BackgroundGame = ActiveGame;
                    RaiseStateChanged();
                }
            }
            else
            {
                _bgScanCounter++;
                if (_bgScanCounter >= 8)
                {
                    _bgScanCounter = 0;
                    GameProfile bgMatch = FindRunningBackgroundGame();
                    if (!ReferenceEquals(BackgroundGame, bgMatch))
                    {
                        BackgroundGame = bgMatch;
                        RaiseStateChanged();
                    }
                }
            }
        }

        private GameProfile FindRunningBackgroundGame()
        {
            try
            {
                foreach (var kv in _processLookup)
                {
                    Process[] found = Process.GetProcessesByName(kv.Key);
                    bool any = found != null && found.Length > 0;
                    if (found != null)
                    {
                        foreach (var fp in found) fp.Dispose();
                    }
                    if (any) return kv.Value;
                }
            }
            catch { }
            return null;
        }

        private void SetActiveGame(GameProfile profile, string procName, IntPtr hwnd)
        {
            bool gameSwitched = !ReferenceEquals(ActiveGame, profile);
            bool changed = gameSwitched || _activeGameHwnd != hwnd;

            if (ActiveGame != null && profile == null)
            {
                ReleaseAllHeldKeys();
                UnclipCursorIfNeeded();
            }

            ActiveGame = profile;
            ActiveProcessName = profile != null ? procName : null;
            _activeGameHwnd = hwnd;

            if (gameSwitched && profile != null)
            {
                Config.SelectedGameId = profile.Id;
                var detectedHandler = ActiveGameAutoDetected;
                if (detectedHandler != null) detectedHandler(profile);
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
                    clip.Left += 4; clip.Top += 4; clip.Right -= 4; clip.Bottom -= 4;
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
                return TestModeProfile ?? Config.FindGameById(Config.SelectedGameId);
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
                    InputCode target = effX > 0 ? prof.CameraRightKey : prof.CameraLeftKey;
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
                        if (isSimulated) EmitTelemetry(Localization.T("Mouse ", "Ratón ") + (effX > 0 ? "→" : "←"), effX > 0 ? Localization.T("Camera Right", "Cámara Der") : Localization.T("Camera Left", "Cámara Izq"), _camHeldX, true);
                    }
                }

                if (Math.Abs(effY) >= 1.5)
                {
                    InputCode target = effY > 0 ? prof.CameraDownKey : prof.CameraUpKey;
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
                        if (isSimulated) EmitTelemetry(Localization.T("Mouse ", "Ratón ") + (effY > 0 ? "↓" : "↑"), effY > 0 ? Localization.T("Camera Down", "Cámara Abajo") : Localization.T("Camera Up", "Cámara Arriba"), _camHeldY, true);
                    }
                }
            }
        }

        public void UpdateTimers()
        {
            long now = _clock.ElapsedMilliseconds;
            bool isSimulated = IsTestModeEngaged() && ActiveGame == null;
            double cyclePhase = (now % 36) / 36.0;

            lock (_stateLock)
            {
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
                    if (shouldHold && _camHeldX == InputCode.None) { _camHeldX = _camWantedX; PressTargetInputLocked(_camHeldX); }
                    else if (!shouldHold && _camHeldX != InputCode.None) { ReleaseTargetInputLocked(_camHeldX); _camHeldX = InputCode.None; }
                }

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
                    if (shouldHold && _camHeldY == InputCode.None) { _camHeldY = _camWantedY; PressTargetInputLocked(_camHeldY); }
                    else if (!shouldHold && _camHeldY != InputCode.None) { ReleaseTargetInputLocked(_camHeldY); _camHeldY = InputCode.None; }
                }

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

                        if ((code == InputCode.Tab || code == InputCode.F4 || code == InputCode.Escape) && NativeInput.IsAltPhysicallyHeld())
                        {
                            ReleaseAllHeldKeys();
                            UnclipCursorIfNeeded();
                            return NativeInput.CallNextHookEx(_kbHook, nCode, wParam, lParam);
                        }

                        if (isDown && code == InputCode.Escape && Config.AutoPauseOnEsc && ActiveGame != null && !TestModeActive)
                        {
                            SetModEnabled(!ModEnabled, true);
                            return NativeInput.CallNextHookEx(_kbHook, nCode, wParam, lParam);
                        }

                        bool isSimulated;
                        GameProfile prof = GetEffectiveProfile(out isSimulated);
                        if (prof != null)
                        {
                            if (HandleRemappedInput(prof, code, isDown, isSimulated))
                                return (IntPtr)1;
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
                            return NativeInput.CallNextHookEx(_mouseHook, nCode, wParam, lParam);

                        if (isPulse)
                        {
                            if (HandlePulseInput(prof, code, isSimulated)) return (IntPtr)1;
                        }
                        else
                        {
                            if (HandleRemappedInput(prof, code, isDown, isSimulated)) return (IntPtr)1;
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

                GameProfile ctxGame = GetCurrentContextGame();
                if (isToggle) SetModEnabled(!ModEnabled, true);
                else if (isSwitch) CyclePresetForGame(ctxGame, true);
                else if (isCam) ToggleMouseCamera(true);
                else if (isChar) CycleCharacterForGame(ctxGame, true);
            }
            else
            {
                _heldHotkeys.Remove(code);
            }
            return true;
        }

        private bool HandleRemappedInput(GameProfile prof, InputCode source, bool isDown, bool isSimulated)
        {
            lock (_stateLock)
            {
                Dictionary<InputCode, string> inputMap;
                if (!_gameInputMaps.TryGetValue(prof.Id, out inputMap))
                    return false;

                string actionId;
                if (!inputMap.TryGetValue(source, out actionId))
                    return false;

                ActionDef actDef = prof.FindAction(actionId);
                if (actDef == null || actDef.TargetKey == InputCode.None)
                    return false;

                InputCode target = actDef.TargetKey;
                CharacterDef ch = prof.GetActiveCharacter();
                bool isToggleAction = ch != null && ch.ToggleActions.Contains(actionId);

                if (isToggleAction)
                {
                    if (isDown)
                    {
                        if (_physicallyDownToggleSources.Contains(source))
                            return true;
                        _physicallyDownToggleSources.Add(source);

                        InputCode currentlyHeldTarget;
                        if (_toggledHeldActions.TryGetValue(actionId, out currentlyHeldTarget))
                        {
                            _toggledHeldActions.Remove(actionId);
                            if (!isSimulated) ReleaseTargetInputLocked(currentlyHeldTarget);
                            if (isSimulated) EmitTelemetry(ModConfig.GetInputLabel(source) + " [TOGGLE OFF]", actDef.DisplayLabel, currentlyHeldTarget, false);
                        }
                        else
                        {
                            _toggledHeldActions[actionId] = target;
                            if (!isSimulated) PressTargetInputLocked(target);
                            if (isSimulated) EmitTelemetry(ModConfig.GetInputLabel(source) + " [TOGGLE ON]", actDef.DisplayLabel, target, true);
                        }
                    }
                    else
                    {
                        _physicallyDownToggleSources.Remove(source);
                    }
                    return true;
                }

                // Direct passthrough when source == target in real game mode
                if (!isSimulated && source == target)
                    return false;

                if (isDown)
                {
                    if (!_activeSourceToTarget.ContainsKey(source))
                    {
                        _activeSourceToTarget[source] = target;
                        if (!isSimulated) PressTargetInputLocked(target);
                        if (isSimulated) EmitTelemetry(ModConfig.GetInputLabel(source), actDef.DisplayLabel, target, true);
                    }
                }
                else
                {
                    InputCode prevTarget;
                    if (_activeSourceToTarget.TryGetValue(source, out prevTarget))
                    {
                        _activeSourceToTarget.Remove(source);
                        if (!isSimulated) ReleaseTargetInputLocked(prevTarget);
                        if (isSimulated) EmitTelemetry(ModConfig.GetInputLabel(source), actDef.DisplayLabel, prevTarget, false);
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
                Dictionary<InputCode, string> inputMap;
                if (!_gameInputMaps.TryGetValue(prof.Id, out inputMap))
                    return false;

                string actionId;
                if (!inputMap.TryGetValue(source, out actionId))
                    return false;

                ActionDef actDef = prof.FindAction(actionId);
                if (actDef == null || actDef.TargetKey == InputCode.None)
                    return false;

                InputCode target = actDef.TargetKey;
                long releaseAt = _clock.ElapsedMilliseconds + Config.WheelPulseMs;
                if (!_pulseReleaseAtMs.ContainsKey(target))
                {
                    if (!isSimulated) PressTargetInputLocked(target);
                }
                _pulseReleaseAtMs[target] = releaseAt;

                if (isSimulated)
                    EmitTelemetry(ModConfig.GetInputLabel(source), actDef.DisplayLabel, target, true);
            }
            return true;
        }

        private void PressTargetInputLocked(InputCode target)
        {
            int count;
            _heldTargetRefCount.TryGetValue(target, out count);
            _heldTargetRefCount[target] = count + 1;
            if (count == 0) NativeInput.SendTargetInput(target, true);
        }

        private void ReleaseTargetInputLocked(InputCode target)
        {
            int count;
            if (!_heldTargetRefCount.TryGetValue(target, out count) || count <= 0) return;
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
                if (_camHeldX != InputCode.None) { ReleaseTargetInputLocked(_camHeldX); _camHeldX = InputCode.None; }
                if (_camHeldY != InputCode.None) { ReleaseTargetInputLocked(_camHeldY); _camHeldY = InputCode.None; }
                _camWantedX = InputCode.None;
                _camWantedY = InputCode.None;
                CameraDirX = 0; CameraDirY = 0; CameraImpulseX = 0; CameraImpulseY = 0;
            }
        }

        public void ReleaseAllHeldKeys()
        {
            lock (_stateLock) ReleaseAllHeldKeysLocked();
        }

        private void ReleaseAllHeldKeysLocked()
        {
            foreach (InputCode target in new List<InputCode>(_heldTargetRefCount.Keys))
                NativeInput.SendTargetInput(target, false);
            _heldTargetRefCount.Clear();
            _activeSourceToTarget.Clear();
            _toggledHeldActions.Clear();
            _physicallyDownToggleSources.Clear();
            _pulseReleaseAtMs.Clear();
            _camHeldX = InputCode.None; _camHeldY = InputCode.None;
            _camWantedX = InputCode.None; _camWantedY = InputCode.None;
            CameraDirX = 0; CameraDirY = 0; CameraImpulseX = 0; CameraImpulseY = 0;
        }

        private static bool IsPointInsideRect(NativeInput.POINT pt, NativeInput.RECT rc)
        {
            return pt.X >= rc.Left && pt.X <= rc.Right && pt.Y >= rc.Top && pt.Y <= rc.Bottom;
        }

        private void EmitTelemetry(string physicalLabel, string actionLabel, InputCode targetCode, bool isDown)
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
                ActionName = actionLabel,
                TargetKey = ModConfig.GetInputLabel(targetCode),
                ScanCodeHex = scanStr,
                IsDown = isDown
            });
        }

        private void RaiseStateChanged() { var h = StateChanged; if (h != null) h(); }
        private void RaiseAutoSave() { var h = ConfigAutoSaveRequested; if (h != null) h(); }
        private void RaiseToast(string title, string subtitle) { var h = ToastRequested; if (h != null) h(title, subtitle); }
        public void Dispose() { UninstallHooks(); }
    }
}
