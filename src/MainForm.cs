using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace DmcKbmMod
{
    public class MainForm : Form
    {
        private static readonly Color BgDark = Color.FromArgb(18, 18, 24);
        private static readonly Color BgCard = Color.FromArgb(28, 28, 38);
        private static readonly Color BgInput = Color.FromArgb(38, 38, 52);
        private static readonly Color BorderColor = Color.FromArgb(56, 56, 74);
        private static readonly Color AccentCrimson = Color.FromArgb(204, 38, 58);
        private static readonly Color AccentCrimsonHover = Color.FromArgb(228, 52, 72);
        private static readonly Color AccentBlue = Color.FromArgb(52, 132, 224);
        private static readonly Color AccentGreen = Color.FromArgb(46, 178, 108);
        private static readonly Color AccentAmber = Color.FromArgb(230, 162, 46);
        private static readonly Color TextPrimary = Color.FromArgb(242, 244, 250);
        private static readonly Color TextMuted = Color.FromArgb(164, 170, 188);

        private readonly string _configPath;
        private ModConfig _config;
        private readonly InputEngine _engine;
        private readonly OverlayToast _toast;

        private readonly System.Windows.Forms.Timer _pollTimer;
        private readonly System.Windows.Forms.Timer _engineTickTimer;

        private NotifyIcon _trayIcon;
        private ToolStripMenuItem _trayToggleItem;
        private ToolStripMenuItem _trayPresetDmc5Item;
        private ToolStripMenuItem _trayPresetClassicItem;
        private ToolStripMenuItem _trayCameraItem;
        private ToolStripMenuItem _trayCycleCharItem;
        private ToolStripMenuItem _trayOpenItem;
        private ToolStripMenuItem _trayExitItem;

        // Top bar
        private Label _lblStatusDot;
        private Label _lblStatusText;
        private Button _btnLangSwitch;
        private Button _btnRestartAdmin;
        private Button _btnMasterToggle;

        // Preset + Character Switch bar
        private Label _lblSwitchTitle;
        private Button _btnPresetDmc5;
        private Button _btnPresetClassic;
        private Label _lblCharTitle;
        private ComboBox _cmbCharacter;
        private Label _lblCharHint;

        // Tabs
        private TabPage _tabBindings;
        private TabPage _tabCamera;
        private TabPage _tabAssist;
        private TabPage _tabGames;
        private TabPage _tabTester;

        // Tab 1: Bindings
        private Panel _bindingsScrollPanel;
        private Label _lblCaptureBanner;
        private Button _btnResetPreset;
        private Label _lblColAction;
        private Label _lblColPrimary;
        private Label _lblColSecondary;
        private Label _lblBindingsNote;
        private readonly Dictionary<GameAction, Label> _actionLabels = new Dictionary<GameAction, Label>();
        private readonly Dictionary<GameAction, Tuple<Button, Button>> _bindButtons = new Dictionary<GameAction, Tuple<Button, Button>>();

        // Tab 2: Camera
        private CheckBox _chkCamMaster;
        private CheckBox _chkProportionalCam;
        private CheckBox _chkLockCursor;
        private CheckBox _chkShowToast;
        private CheckBox _chkInvertX;
        private CheckBox _chkInvertY;
        private Label _lblSensX;
        private Label _lblSensY;
        private Label _lblDeadzone;
        private Label _lblRelease;
        private Label _lblWheel;
        private TrackBar _trkSensX;
        private TrackBar _trkSensY;
        private TrackBar _trkDeadzone;
        private TrackBar _trkReleaseMs;
        private TrackBar _trkWheelMs;
        private Label _lblSensXVal;
        private Label _lblSensYVal;
        private Label _lblDeadzoneVal;
        private Label _lblReleaseVal;
        private Label _lblWheelVal;
        private Label _lblCameraTip;

        // Tab 3: Assist / Characters / Hotkeys / Tools
        private Label _lblAssistHeader;
        private CheckBox _chkToggleLockOn;
        private CheckBox _chkToggleGunHold;
        private CheckBox _chkAutoPauseEsc;
        private Label _lblCharCardHeader;
        private Label _lblCharCardSub;
        private CheckBox _chkCharOverrideLock;
        private CheckBox _chkCharLockVal;
        private CheckBox _chkCharOverrideGun;
        private CheckBox _chkCharGunVal;
        private CheckBox _chkCharSwapLmb;
        private Button _btnResetChars;

        private Label _lblHotkeysHeader;
        private Label _lblHkToggle;
        private Label _lblHkPreset;
        private Label _lblHkCamera;
        private Label _lblHkChar;
        private Button _btnHkToggle;
        private Button _btnHkPreset;
        private Button _btnHkCamera;
        private Button _btnHkChar;
        private Button _btnResetHotkeys;

        private Label _lblToolsHeader;
        private Button _btnExportIni;
        private Button _btnImportIni;
        private Button _btnCheckUpdates;
        private Label _lblUpdateStatus;

        // Tab 4: Games
        private Label _lblGameSel;
        private Label _lblGameProcs;
        private Label _lblGamePresetOvr;
        private ComboBox _cmbGamePresetOvr;
        private Label _lblGameKeysSub;
        private ComboBox _cmbGameProfile;
        private TextBox _txtProcessNames;
        private CheckBox _chkGameEnableCam;
        private CheckBox _chkGameHorizOnly;
        private Panel _gameKeysPanel;

        // Tab 5: Live Tester
        private Button _btnToggleTestMode;
        private Label _lblSimProfile;
        private Button _btnClearLog;
        private ComboBox _cmbTestGame;
        private Panel _testCanvas;
        private ListBox _lstTelemetry;
        private string _lastTesterAction = "";

        private bool _suppressUiEvents = false;

        public MainForm(string configPath)
        {
            _configPath = configPath;
            _config = ModConfig.LoadOrCreate(_configPath);
            Localization.SetLanguage(_config.Language);

            _engine = new InputEngine(_config);
            _toast = new OverlayToast();
            _lastTesterAction = Localization.T("Move mouse or press keys inside the box", "Mueve el ratón o pulsa teclas dentro del recuadro");

            Text = "DMC KBM Mod v" + ModConfig.CurrentVersion + " — DMC4 / DMC4SE, DMC HD Collection & DmC";
            Size = new Size(940, 740);
            MinimumSize = new Size(860, 660);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;
            Icon = CreateAppIcon();

            BuildLayout();
            BuildTrayIcon();
            ApplyLocalization();

            _engine.StateChanged += () => SafeInvoke(RefreshAllUiState);
            _engine.ConfigAutoSaveRequested += () => SafeInvoke(SaveConfigSafe);
            _engine.ToastRequested += (t, s) => SafeInvoke(() => _toast.ShowMessage(t, s));
            _engine.TelemetryLogged += (ev) => SafeInvoke(() => OnTelemetryEvent(ev));

            _pollTimer = new System.Windows.Forms.Timer { Interval = 120 };
            _pollTimer.Tick += (s, e) =>
            {
                UpdateTestCanvasBounds();
                _engine.PollForegroundWindow();
            };

            _engineTickTimer = new System.Windows.Forms.Timer { Interval = 12 };
            _engineTickTimer.Tick += (s, e) =>
            {
                _engine.UpdateTimers();
                if (_engine.TestModeActive && _testCanvas != null && _testCanvas.Visible)
                    _testCanvas.Invalidate();
            };

            Load += OnFormLoad;
            FormClosing += OnFormClosing;
            Resize += (s, e) =>
            {
                UpdateTestCanvasBounds();
                if (WindowState == FormWindowState.Minimized)
                {
                    Hide();
                    _trayIcon.ShowBalloonTip(
                        1500,
                        "DMC KBM Mod",
                        Localization.T("Running in background (system tray).", "Ejecutándose en segundo plano (bandeja del sistema)."),
                        ToolTipIcon.Info);
                }
            };
            Move += (s, e) => UpdateTestCanvasBounds();
        }

        private void OnFormLoad(object sender, EventArgs e)
        {
            _engine.AppWindowHandle = Handle;
            NativeInput.RegisterMouseRawInput(Handle);
            _engine.InstallHooks();
            _pollTimer.Start();
            _engineTickTimer.Start();
            RefreshAllUiState();
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            SaveConfigSafe();
            _pollTimer.Stop();
            _engineTickTimer.Stop();
            _engine.Dispose();
            if (_toast != null) _toast.Dispose();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeInput.WM_INPUT)
            {
                int dx, dy;
                if (NativeInput.TryReadRawMouseDelta(m.LParam, out dx, out dy))
                {
                    _engine.OnRawMouseDelta(dx, dy);
                }
            }
            base.WndProc(ref m);
        }

        private void SafeInvoke(Action act)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(act); } catch { }
            }
            else
            {
                act();
            }
        }

        private void SaveConfigSafe()
        {
            try { _config.Save(_configPath); } catch { }
        }

        private void ToggleLanguage()
        {
            AppLanguage next = Localization.IsEs ? AppLanguage.En : AppLanguage.Es;
            Localization.SetLanguage(next);
            _config.Language = next == AppLanguage.Es ? "es" : "en";
            SaveConfigSafe();
            ApplyLocalization();
            RefreshAllUiState();
            RefreshSelectedGameProfileUi();
            if (_testCanvas != null) _testCanvas.Invalidate();
        }

        private void ApplyLocalization()
        {
            _btnLangSwitch.Text = Localization.IsEs ? "ES / EN" : "EN / ES";
            _btnRestartAdmin.Text = Localization.T("Run as Admin", "Modo Admin");

            _lblSwitchTitle.Text = Localization.T(
                "CONTROL PRESET (" + ModConfig.GetInputLabel(_config.HotkeySwitchPreset) + ")",
                "ESQUEMA DE CONTROLES (" + ModConfig.GetInputLabel(_config.HotkeySwitchPreset) + ")");
            _btnPresetDmc5.Text = Localization.T("DMC5 Style (LMB Sword · RMB Style)", "Estilo DMC5 (LMB Espada · RMB Estilo)");
            _btnPresetClassic.Text = Localization.T("Classic Style (LMB Sword · RMB Gun)", "Estilo Clásico (LMB Espada · RMB Pistola)");

            _lblCharTitle.Text = Localization.T(
                "CHARACTER PROFILE (" + ModConfig.GetInputLabel(_config.HotkeyCycleCharacter) + ")",
                "PERFIL DE PERSONAJE (" + ModConfig.GetInputLabel(_config.HotkeyCycleCharacter) + ")");

            _suppressUiEvents = true;
            int selChar = (int)_config.ActiveCharacter;
            _cmbCharacter.Items.Clear();
            foreach (var ch in ModConfig.AllCharacters)
                _cmbCharacter.Items.Add(Localization.CharacterName(ch));
            if (selChar >= 0 && selChar < _cmbCharacter.Items.Count)
                _cmbCharacter.SelectedIndex = selChar;
            _suppressUiEvents = false;

            _tabBindings.Text = Localization.T("Controls", "Controles");
            _tabCamera.Text = Localization.T("Camera & Mouse", "Cámara y Ratón");
            _tabAssist.Text = Localization.T("Characters, Toggle & Hotkeys", "Personajes, Toggle y Atajos");
            _tabGames.Text = Localization.T("Game Profiles", "Perfiles por Juego");
            _tabTester.Text = Localization.T("Live Tester", "Probador en Vivo");

            _lblCaptureBanner.Text = Localization.T(
                "Click a button to rebind (mouse, wheel, or keyboard). Del: clear | Esc: cancel.",
                "Haz clic en un botón para reasignar (ratón, rueda o teclado). Supr: limpiar | Esc: cancelar.");
            _btnResetPreset.Text = Localization.T("Reset preset", "Restaurar preset");
            _lblColAction.Text = Localization.T("ACTION", "ACCIÓN");
            _lblColPrimary.Text = Localization.T("PRIMARY INPUT", "ENTRADA PRINCIPAL");
            _lblColSecondary.Text = Localization.T("SECONDARY INPUT", "ENTRADA SECUNDARIA");
            foreach (var kv in _actionLabels)
                kv.Value.Text = ModConfig.GetActionLabel(kv.Key);
            _lblBindingsNote.Text = Localization.T(
                "Movement (W, A, S, D) and Dante Styles (1-4) pass natively to the game. Duplicate bindings are cleared automatically.",
                "Movimiento (W, A, S, D) y Estilos de Dante (1-4) pasan nativamente. Los duplicados se limpian automáticamente.");

            // Camera tab
            _chkCamMaster.Text = Localization.T("Enable mouse camera (" + ModConfig.GetInputLabel(_config.HotkeyToggleCamera) + ")", "Activar cámara por ratón (" + ModConfig.GetInputLabel(_config.HotkeyToggleCamera) + ")");
            _chkProportionalCam.Text = Localization.T("Proportional variable-speed camera (smoother micro-aim)", "Cámara proporcional velocidad variable (giro más fino)");
            _chkLockCursor.Text = Localization.T("Confine cursor inside game window (multi-monitor safe)", "Confinar cursor dentro de la ventana del juego");
            _chkShowToast.Text = Localization.T("Show floating HUD toast on toggle/switch", "Mostrar aviso flotante en pantalla al cambiar");
            _chkInvertX.Text = Localization.T("Invert X axis", "Invertir eje X");
            _chkInvertY.Text = Localization.T("Invert Y axis", "Invertir eje Y");
            _lblSensX.Text = Localization.T("Horizontal Sensitivity (X):", "Sensibilidad Horizontal (X):");
            _lblSensY.Text = Localization.T("Vertical Sensitivity (Y):", "Sensibilidad Vertical (Y):");
            _lblDeadzone.Text = Localization.T("Mouse Deadzone:", "Zona muerta del ratón:");
            _lblRelease.Text = Localization.T("Camera hold smoothing (ms):", "Suavizado de cámara (ms):");
            _lblWheel.Text = Localization.T("Mouse wheel pulse (ms):", "Duración pulso rueda (ms):");
            _lblCameraTip.Text = Localization.T(
                "Tip: Continuous mode is snappier; Proportional mode scales turn speed with mouse velocity for finer camera nudges.",
                "Consejo: El modo continuo gira rápido; el modo proporcional adapta la velocidad al movimiento del ratón para ajustes finos.");

            // Assist / Characters / Hotkeys / Tools tab
            _lblAssistHeader.Text = Localization.T("GLOBAL TOGGLE HOLD & QUALITY OF LIFE", "MODO TOGGLE HOLD Y COMODIDAD (GLOBAL)");
            _chkToggleLockOn.Text = Localization.T("Toggle Lock-On (tap once to hold Lock-On, tap again to release)", "Toggle Lock-On (un toque mantiene Lock-On, otro lo suelta)");
            _chkToggleGunHold.Text = Localization.T("Toggle Gun Hold (tap once to charge Blue Rose / Summoned Swords, tap again to fire)", "Toggle Pistola (un toque carga Blue Rose / Espadas Invocadas, otro dispara)");
            _chkAutoPauseEsc.Text = Localization.T("Auto-pause / resume mod when pressing Esc in-game (menu helper)", "Auto-pausar / reanudar el mod al pulsar Esc en partida (menús)");

            _lblCharCardHeader.Text = Localization.T("ACTIVE CHARACTER OVERRIDES", "AJUSTES DEL PERSONAJE ACTIVO");
            _chkCharOverrideLock.Text = Localization.T("Override Toggle Lock-On for this character:", "Anular Toggle Lock-On para este personaje:");
            _chkCharLockVal.Text = Localization.T("Enabled", "Activado");
            _chkCharOverrideGun.Text = Localization.T("Override Toggle Gun Hold for this character:", "Anular Toggle Pistola para este personaje:");
            _chkCharGunVal.Text = Localization.T("Enabled", "Activado");
            _chkCharSwapLmb.Text = Localization.T("Swap Melee & Gun inputs (ideal for Lady's firearm-heavy combat)", "Intercambiar Espada y Pistola (ideal para Lady)");
            _btnResetChars.Text = Localization.T("Reset characters", "Restaurar personajes");

            _lblHotkeysHeader.Text = Localization.T("CONFIGURABLE GLOBAL HOTKEYS (Avoid conflicts with dmc4_hook / DDMK)", "ATAJOS GLOBALES REASIGNABLES (Evita conflictos con dmc4_hook / DDMK)");
            _lblHkToggle.Text = Localization.T("Enable / Pause Mod:", "Activar / Pausar Mod:");
            _lblHkPreset.Text = Localization.T("Switch DMC5 / Classic:", "Cambiar DMC5 / Clásico:");
            _lblHkCamera.Text = Localization.T("Toggle Mouse Camera:", "Activar/Apagar Cámara:");
            _lblHkChar.Text = Localization.T("Cycle Character:", "Cambiar Personaje:");
            _btnResetHotkeys.Text = Localization.T("Reset hotkeys", "Restaurar atajos");

            _lblToolsHeader.Text = Localization.T("PROFILES & UPDATES", "PERFILES Y ACTUALIZACIONES");
            _btnExportIni.Text = Localization.T("Export Profile (.ini)", "Exportar Perfil (.ini)");
            _btnImportIni.Text = Localization.T("Import Profile (.ini)", "Importar Perfil (.ini)");
            _btnCheckUpdates.Text = Localization.T("Check GitHub Updates", "Buscar Actualizaciones");

            // Games tab
            _lblGameSel.Text = Localization.T("Game:", "Juego:");
            _lblGameProcs.Text = Localization.T("Processes (.exe without extension, comma-separated):", "Procesos (.exe sin extensión, separados por coma):");
            _lblGamePresetOvr.Text = Localization.T("Preset override for this game:", "Esquema forzado en este juego:");
            _suppressUiEvents = true;
            int prevOvr = _cmbGamePresetOvr.SelectedIndex;
            _cmbGamePresetOvr.Items.Clear();
            _cmbGamePresetOvr.Items.Add(Localization.T("Inherit global preset", "Usar esquema global"));
            _cmbGamePresetOvr.Items.Add(Localization.T("Force DMC5 Style", "Forzar Estilo DMC5"));
            _cmbGamePresetOvr.Items.Add(Localization.T("Force Classic Style (recommended for DMC1)", "Forzar Estilo Clásico (recomendado en DMC1)"));
            _cmbGamePresetOvr.SelectedIndex = (prevOvr >= 0 && prevOvr < 3) ? prevOvr : 0;
            _suppressUiEvents = false;
            _chkGameEnableCam.Text = Localization.T("Enable mouse camera for this game", "Activar cámara por ratón en este juego");
            _chkGameHorizOnly.Text = Localization.T("Horizontal movement only (recommended for DMC1/2/3)", "Solo movimiento horizontal (recomendado en DMC1/2/3)");
            _lblGameKeysSub.Text = Localization.T(
                "  In-game target keys (only edit if you changed controls inside the game's own Options menu):",
                "  Teclas reales configuradas dentro del juego (solo cámbialas si modificaste los controles en Opciones del juego):");

            // Tester tab
            _btnToggleTestMode.Text = _engine.TestModeActive
                ? Localization.T("■ Stop Test Mode", "■ Detener Modo Prueba")
                : Localization.T("▶ Start Local Test Mode", "▶ Activar Modo Prueba Local");
            _lblSimProfile.Text = Localization.T("Simulate profile:", "Simular perfil:");
            _btnClearLog.Text = Localization.T("Clear log", "Limpiar log");

            if (_trayToggleItem != null)
            {
                _trayToggleItem.Text = Localization.T("Mod Enabled", "Mod Activado") + " (" + ModConfig.GetInputLabel(_config.HotkeyToggleMod) + ")";
                _trayPresetDmc5Item.Text = Localization.T("Preset: DMC5 Style", "Esquema: Estilo DMC5");
                _trayPresetClassicItem.Text = Localization.T("Preset: Classic Style", "Esquema: Estilo Clásico");
                _trayCameraItem.Text = Localization.T("Mouse Camera", "Cámara Ratón") + " (" + ModConfig.GetInputLabel(_config.HotkeyToggleCamera) + ")";
                _trayCycleCharItem.Text = Localization.T("Cycle Character", "Cambiar Personaje") + " (" + ModConfig.GetInputLabel(_config.HotkeyCycleCharacter) + ")";
                _trayOpenItem.Text = Localization.T("Open Window", "Abrir Ventana");
                _trayExitItem.Text = Localization.T("Exit", "Salir");
            }
        }

        private void BuildLayout()
        {
            // 1. Header
            var headerPanel = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = BgCard };
            headerPanel.Paint += (s, e) =>
            {
                using (var p = new Pen(AccentCrimson, 2))
                    e.Graphics.DrawLine(p, 0, headerPanel.Height - 1, headerPanel.Width, headerPanel.Height - 1);
            };

            var headerButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 20, 14, 0)
            };

            _btnMasterToggle = CreateStyledButton("MOD: ON", AccentGreen, 152, 36);
            _btnMasterToggle.Margin = new Padding(8, 0, 0, 0);
            _btnMasterToggle.Click += (s, e) =>
            {
                _engine.SetModEnabled(!_engine.ModEnabled, false);
                _config.StartEnabled = _engine.ModEnabled;
                SaveConfigSafe();
            };

            _btnRestartAdmin = CreateStyledButton("Run as Admin", BgInput, 112, 36);
            _btnRestartAdmin.Margin = new Padding(8, 0, 0, 0);
            _btnRestartAdmin.Visible = !NativeInput.IsCurrentProcessAdmin();
            _btnRestartAdmin.Click += (s, e) => RestartAsAdmin();

            _btnLangSwitch = CreateStyledButton("EN / ES", AccentBlue, 80, 36);
            _btnLangSwitch.Margin = new Padding(8, 0, 0, 0);
            _btnLangSwitch.Click += (s, e) => ToggleLanguage();

            headerButtons.Controls.Add(_btnMasterToggle);
            headerButtons.Controls.Add(_btnRestartAdmin);
            headerButtons.Controls.Add(_btnLangSwitch);

            var lblTitle = new Label
            {
                Text = "DEVIL MAY CRY — KBM MOD v" + ModConfig.CurrentVersion,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = TextPrimary,
                AutoSize = true,
                Location = new Point(16, 10)
            };

            _lblStatusDot = new Label
            {
                Text = "●",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = AccentAmber,
                AutoSize = true,
                Location = new Point(16, 40)
            };

            _lblStatusText = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 9.2f),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(36, 42)
            };

            headerPanel.Controls.AddRange(new Control[] { lblTitle, _lblStatusDot, _lblStatusText, headerButtons });

            // 2. Preset + Character Bar
            var switchBar = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Color.FromArgb(22, 22, 30) };

            _lblSwitchTitle = new Label { Text = "", Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), ForeColor = TextMuted, AutoSize = true, Location = new Point(16, 8) };
            _btnPresetDmc5 = CreateStyledButton("", AccentCrimson, 265, 34);
            _btnPresetDmc5.Location = new Point(16, 28);
            _btnPresetDmc5.Click += (s, e) => { _engine.SetPreset(PresetType.Dmc5Style, false); SaveConfigSafe(); };

            _btnPresetClassic = CreateStyledButton("", BgInput, 265, 34);
            _btnPresetClassic.Location = new Point(289, 28);
            _btnPresetClassic.Click += (s, e) => { _engine.SetPreset(PresetType.ClassicStyle, false); SaveConfigSafe(); };

            _lblCharTitle = new Label { Text = "", Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), ForeColor = TextMuted, AutoSize = true, Location = new Point(572, 8) };
            _cmbCharacter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgInput,
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(572, 29),
                Size = new Size(165, 30)
            };
            _cmbCharacter.SelectedIndexChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                if (_cmbCharacter.SelectedIndex >= 0 && _cmbCharacter.SelectedIndex < ModConfig.AllCharacters.Length)
                {
                    _engine.SetCharacter(ModConfig.AllCharacters[_cmbCharacter.SelectedIndex], false);
                    SaveConfigSafe();
                }
            };

            _lblCharHint = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.0f, FontStyle.Italic),
                ForeColor = AccentAmber,
                Location = new Point(745, 27),
                Size = new Size(165, 42)
            };
            switchBar.Resize += (s, e) =>
            {
                _lblCharHint.Width = Math.Max(120, switchBar.ClientSize.Width - _lblCharHint.Left - 12);
            };

            switchBar.Controls.AddRange(new Control[]
            {
                _lblSwitchTitle, _btnPresetDmc5, _btnPresetClassic, _lblCharTitle, _cmbCharacter, _lblCharHint
            });

            // 3. Tabs
            var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(12, 6), Font = new Font("Segoe UI", 9.2f, FontStyle.Bold) };

            _tabBindings = new TabPage { BackColor = BgDark, ForeColor = TextPrimary };
            _tabCamera = new TabPage { BackColor = BgDark, ForeColor = TextPrimary };
            _tabAssist = new TabPage { BackColor = BgDark, ForeColor = TextPrimary };
            _tabGames = new TabPage { BackColor = BgDark, ForeColor = TextPrimary };
            _tabTester = new TabPage { BackColor = BgDark, ForeColor = TextPrimary };

            BuildBindingsTab(_tabBindings);
            BuildCameraTab(_tabCamera);
            BuildAssistTab(_tabAssist);
            BuildGamesTab(_tabGames);
            BuildTesterTab(_tabTester);

            tabs.TabPages.AddRange(new[] { _tabBindings, _tabCamera, _tabAssist, _tabGames, _tabTester });
            tabs.SelectedIndexChanged += (s, e) =>
            {
                if (tabs.SelectedTab != _tabTester && _engine.TestModeActive) SetTestMode(false);
                UpdateTestCanvasBounds();
            };

            Controls.Add(tabs);
            Controls.Add(switchBar);
            Controls.Add(headerPanel);
        }

        private void BuildBindingsTab(TabPage page)
        {
            var topBar = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = BgDark };
            _lblCaptureBanner = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.8f), AutoSize = true, Location = new Point(14, 13) };
            _btnResetPreset = CreateStyledButton("", BgInput, 138, 30);
            _btnResetPreset.Location = new Point(740, 7);
            topBar.Resize += (s, e) => { _btnResetPreset.Left = Math.Max(520, topBar.ClientSize.Width - _btnResetPreset.Width - 14); };
            _btnResetPreset.Click += (s, e) =>
            {
                if (_config.ActivePreset == PresetType.Dmc5Style) _config.Dmc5Preset = ModConfig.CreateDefaultDmc5Preset();
                else _config.ClassicPreset = ModConfig.CreateDefaultClassicPreset();
                _engine.RebuildLookupTables();
                SaveConfigSafe();
                RefreshBindingsGrid();
            };
            topBar.Controls.AddRange(new Control[] { _lblCaptureBanner, _btnResetPreset });

            var colHeader = new Panel { Dock = DockStyle.Top, Height = 28, BackColor = BgCard };
            _lblColAction = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), Location = new Point(18, 6), AutoSize = true };
            _lblColPrimary = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), Location = new Point(290, 6), AutoSize = true };
            _lblColSecondary = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), Location = new Point(510, 6), AutoSize = true };
            colHeader.Controls.AddRange(new Control[] { _lblColAction, _lblColPrimary, _lblColSecondary });

            _bindingsScrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BgDark, Padding = new Padding(12) };

            int y = 8;
            var bindingRows = new List<Panel>();
            foreach (var action in ModConfig.EditablePlayerActions)
            {
                var row = new Panel { Location = new Point(8, y), Size = new Size(850, 36), BackColor = BgCard };
                bindingRows.Add(row);

                var lblAct = new Label { Text = ModConfig.GetActionLabel(action), ForeColor = TextPrimary, Font = new Font("Segoe UI", 9.3f), Location = new Point(12, 8), Size = new Size(260, 22) };
                var btnPrimary = CreateStyledButton("", BgInput, 200, 26);
                btnPrimary.Location = new Point(282, 5);
                GameAction capAct = action;
                btnPrimary.Click += (s, e) => BeginCapturePresetBind(capAct, true, btnPrimary);

                var btnSecondary = CreateStyledButton("", BgInput, 200, 26);
                btnSecondary.Location = new Point(502, 5);
                btnSecondary.Click += (s, e) => BeginCapturePresetBind(capAct, false, btnSecondary);

                row.Controls.AddRange(new Control[] { lblAct, btnPrimary, btnSecondary });
                _bindingsScrollPanel.Controls.Add(row);
                _actionLabels[action] = lblAct;
                _bindButtons[action] = Tuple.Create(btnPrimary, btnSecondary);
                y += 40;
            }

            _lblBindingsNote = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.5f, FontStyle.Italic), Location = new Point(12, y + 6), AutoSize = true };
            _bindingsScrollPanel.Controls.Add(_lblBindingsNote);
            _bindingsScrollPanel.Resize += (s, e) =>
            {
                int w = Math.Max(740, _bindingsScrollPanel.ClientSize.Width - 28);
                foreach (var r in bindingRows) r.Width = w;
            };

            page.Controls.Add(_bindingsScrollPanel);
            page.Controls.Add(colHeader);
            page.Controls.Add(topBar);
        }

        private void BeginCapturePresetBind(GameAction action, bool isPrimary, Button targetBtn)
        {
            targetBtn.Text = Localization.T("[ Press key or mouse... ]", "[ Pulsa tecla o ratón... ]");
            targetBtn.BackColor = AccentBlue;
            _lblCaptureBanner.Text = Localization.T(
                "Waiting for input for \"" + ModConfig.GetActionLabel(action) + "\"... (Esc: cancel | Del: clear)",
                "Esperando entrada para \"" + ModConfig.GetActionLabel(action) + "\"... (Esc: cancelar | Supr: borrar)");
            _lblCaptureBanner.ForeColor = AccentAmber;

            _engine.StartBindCapture(true, (code, cancelled) => SafeInvoke(() =>
            {
                _lblCaptureBanner.Text = Localization.T(
                    "Click a button to rebind (mouse, wheel, or keyboard). Del: clear | Esc: cancel.",
                    "Haz clic en un botón para reasignar (ratón, rueda o teclado). Supr: limpiar | Esc: cancelar.");
                _lblCaptureBanner.ForeColor = TextMuted;

                if (!cancelled)
                {
                    var preset = _config.GetPresetBindings(_config.ActivePreset);
                    if (code != InputCode.None)
                    {
                        foreach (var kv in preset)
                        {
                            if (kv.Value.Primary == code) kv.Value.Primary = InputCode.None;
                            if (kv.Value.Secondary == code) kv.Value.Secondary = InputCode.None;
                        }
                    }

                    ActionBinding binding;
                    if (!preset.TryGetValue(action, out binding))
                    {
                        binding = new ActionBinding();
                        preset[action] = binding;
                    }
                    if (isPrimary) binding.Primary = code;
                    else binding.Secondary = code;

                    _engine.RebuildLookupTables();
                    SaveConfigSafe();
                }
                RefreshBindingsGrid();
            }), false);
        }

        private void BuildCameraTab(TabPage page)
        {
            var container = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18), BackColor = BgDark };

            var cardToggles = new Panel { Location = new Point(18, 14), Size = new Size(850, 148), BackColor = BgCard };
            _chkCamMaster = CreateCheckBox("", 16, 14);
            _chkProportionalCam = CreateCheckBox("", 16, 44);
            _chkLockCursor = CreateCheckBox("", 16, 74);
            _chkShowToast = CreateCheckBox("", 16, 104);
            _chkInvertX = CreateCheckBox("", 490, 14);
            _chkInvertY = CreateCheckBox("", 640, 14);

            EventHandler onToggleChanged = (s, e) =>
            {
                if (_suppressUiEvents) return;
                _config.MouseCameraMasterEnabled = _chkCamMaster.Checked;
                _config.ProportionalCamera = _chkProportionalCam.Checked;
                _config.LockCursorToGame = _chkLockCursor.Checked;
                _config.ShowOverlayToast = _chkShowToast.Checked;
                _config.InvertCameraX = _chkInvertX.Checked;
                _config.InvertCameraY = _chkInvertY.Checked;
                SaveConfigSafe();
                RefreshAllUiState();
            };

            _chkCamMaster.CheckedChanged += onToggleChanged;
            _chkProportionalCam.CheckedChanged += onToggleChanged;
            _chkLockCursor.CheckedChanged += onToggleChanged;
            _chkShowToast.CheckedChanged += onToggleChanged;
            _chkInvertX.CheckedChanged += onToggleChanged;
            _chkInvertY.CheckedChanged += onToggleChanged;

            cardToggles.Controls.AddRange(new Control[] { _chkCamMaster, _chkProportionalCam, _chkLockCursor, _chkShowToast, _chkInvertX, _chkInvertY });

            var cardSliders = new Panel { Location = new Point(18, 174), Size = new Size(850, 290), BackColor = BgCard };
            AddSliderRow(cardSliders, 14, 10, 400, out _lblSensX, out _trkSensX, out _lblSensXVal);
            AddSliderRow(cardSliders, 66, 10, 400, out _lblSensY, out _trkSensY, out _lblSensYVal);
            AddSliderRow(cardSliders, 118, 0, 20, out _lblDeadzone, out _trkDeadzone, out _lblDeadzoneVal);
            AddSliderRow(cardSliders, 170, 20, 150, out _lblRelease, out _trkReleaseMs, out _lblReleaseVal);
            AddSliderRow(cardSliders, 222, 25, 120, out _lblWheel, out _trkWheelMs, out _lblWheelVal);

            EventHandler onSliderChanged = (s, e) =>
            {
                if (_suppressUiEvents) return;
                _config.MouseSensitivityX = _trkSensX.Value / 100.0;
                _config.MouseSensitivityY = _trkSensY.Value / 100.0;
                _config.MouseDeadzone = _trkDeadzone.Value;
                _config.CameraReleaseDelayMs = _trkReleaseMs.Value;
                _config.WheelPulseMs = _trkWheelMs.Value;
                UpdateCameraValueLabels();
                SaveConfigSafe();
            };

            _trkSensX.ValueChanged += onSliderChanged;
            _trkSensY.ValueChanged += onSliderChanged;
            _trkDeadzone.ValueChanged += onSliderChanged;
            _trkReleaseMs.ValueChanged += onSliderChanged;
            _trkWheelMs.ValueChanged += onSliderChanged;

            _lblCameraTip = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.5f, FontStyle.Italic), Location = new Point(18, 474), Size = new Size(850, 36) };

            container.Controls.AddRange(new Control[] { cardToggles, cardSliders, _lblCameraTip });
            page.Controls.Add(container);
        }

        private void BuildAssistTab(TabPage page)
        {
            var container = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16), BackColor = BgDark };

            // Card 1: Global Toggle Hold & QoL
            var cardAssist = new Panel { Location = new Point(16, 12), Size = new Size(856, 124), BackColor = BgCard };
            _lblAssistHeader = new Label { Text = "", ForeColor = AccentCrimsonHover, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Location = new Point(14, 10), AutoSize = true };
            _chkToggleLockOn = CreateCheckBox("", 16, 36);
            _chkToggleGunHold = CreateCheckBox("", 16, 64);
            _chkAutoPauseEsc = CreateCheckBox("", 16, 92);

            EventHandler onAssistChanged = (s, e) =>
            {
                if (_suppressUiEvents) return;
                _config.ToggleLockOn = _chkToggleLockOn.Checked;
                _config.ToggleGunHold = _chkToggleGunHold.Checked;
                _config.AutoPauseOnEsc = _chkAutoPauseEsc.Checked;
                _engine.ReleaseAllHeldKeys();
                SaveConfigSafe();
            };
            _chkToggleLockOn.CheckedChanged += onAssistChanged;
            _chkToggleGunHold.CheckedChanged += onAssistChanged;
            _chkAutoPauseEsc.CheckedChanged += onAssistChanged;
            cardAssist.Controls.AddRange(new Control[] { _lblAssistHeader, _chkToggleLockOn, _chkToggleGunHold, _chkAutoPauseEsc });

            // Card 2: Active Character Overrides
            var cardChar = new Panel { Location = new Point(16, 148), Size = new Size(856, 146), BackColor = BgCard };
            _lblCharCardHeader = new Label { Text = "", ForeColor = AccentCrimsonHover, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Location = new Point(14, 10), AutoSize = true };
            _lblCharCardSub = new Label { Text = "", ForeColor = AccentAmber, Font = new Font("Segoe UI", 8.5f, FontStyle.Italic), Location = new Point(250, 10), AutoSize = true };

            _btnResetChars = CreateStyledButton("", BgInput, 145, 26);
            _btnResetChars.Location = new Point(696, 8);
            _btnResetChars.Click += (s, e) =>
            {
                _config.Characters = ModConfig.CreateDefaultCharacters();
                _engine.RebuildLookupTables();
                SaveConfigSafe();
                RefreshAssistAndHotkeysUi();
            };

            _chkCharOverrideLock = CreateCheckBox("", 16, 42);
            _chkCharLockVal = CreateCheckBox("", 390, 42);
            _chkCharOverrideGun = CreateCheckBox("", 16, 74);
            _chkCharGunVal = CreateCheckBox("", 390, 74);
            _chkCharSwapLmb = CreateCheckBox("", 16, 106);

            EventHandler onCharSettingsChanged = (s, e) =>
            {
                if (_suppressUiEvents) return;
                CharacterSettings cs;
                if (!_config.Characters.TryGetValue(_config.ActiveCharacter, out cs))
                {
                    cs = new CharacterSettings(_config.ActiveCharacter);
                    _config.Characters[_config.ActiveCharacter] = cs;
                }
                cs.OverrideToggleLockOn = _chkCharOverrideLock.Checked;
                cs.ToggleLockOn = _chkCharLockVal.Checked;
                cs.OverrideToggleGunHold = _chkCharOverrideGun.Checked;
                cs.ToggleGunHold = _chkCharGunVal.Checked;
                cs.SwapLmbGunAndMelee = _chkCharSwapLmb.Checked;
                _chkCharLockVal.Enabled = cs.OverrideToggleLockOn;
                _chkCharGunVal.Enabled = cs.OverrideToggleGunHold;
                _engine.RebuildLookupTables();
                SaveConfigSafe();
            };
            _chkCharOverrideLock.CheckedChanged += onCharSettingsChanged;
            _chkCharLockVal.CheckedChanged += onCharSettingsChanged;
            _chkCharOverrideGun.CheckedChanged += onCharSettingsChanged;
            _chkCharGunVal.CheckedChanged += onCharSettingsChanged;
            _chkCharSwapLmb.CheckedChanged += onCharSettingsChanged;

            cardChar.Controls.AddRange(new Control[]
            {
                _lblCharCardHeader, _lblCharCardSub, _btnResetChars,
                _chkCharOverrideLock, _chkCharLockVal, _chkCharOverrideGun, _chkCharGunVal, _chkCharSwapLmb
            });

            // Card 3: Configurable Global Hotkeys
            var cardHk = new Panel { Location = new Point(16, 306), Size = new Size(856, 118), BackColor = BgCard };
            _lblHotkeysHeader = new Label { Text = "", ForeColor = AccentCrimsonHover, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Location = new Point(14, 10), AutoSize = true };
            _btnResetHotkeys = CreateStyledButton("", BgInput, 145, 26);
            _btnResetHotkeys.Location = new Point(696, 8);
            _btnResetHotkeys.Click += (s, e) =>
            {
                _config.HotkeyToggleMod = InputCode.F1;
                _config.HotkeySwitchPreset = InputCode.F2;
                _config.HotkeyToggleCamera = InputCode.F3;
                _config.HotkeyCycleCharacter = InputCode.F4;
                SaveConfigSafe();
                ApplyLocalization();
                RefreshAllUiState();
            };

            _lblHkToggle = new Label { Text = "", ForeColor = TextPrimary, Location = new Point(16, 46), Size = new Size(175, 22) };
            _btnHkToggle = CreateStyledButton("", BgInput, 120, 26);
            _btnHkToggle.Location = new Point(196, 42);
            _btnHkToggle.Click += (s, e) => CaptureGlobalHotkey(0, _btnHkToggle);

            _lblHkPreset = new Label { Text = "", ForeColor = TextPrimary, Location = new Point(350, 46), Size = new Size(175, 22) };
            _btnHkPreset = CreateStyledButton("", BgInput, 120, 26);
            _btnHkPreset.Location = new Point(530, 42);
            _btnHkPreset.Click += (s, e) => CaptureGlobalHotkey(1, _btnHkPreset);

            _lblHkCamera = new Label { Text = "", ForeColor = TextPrimary, Location = new Point(16, 80), Size = new Size(175, 22) };
            _btnHkCamera = CreateStyledButton("", BgInput, 120, 26);
            _btnHkCamera.Location = new Point(196, 76);
            _btnHkCamera.Click += (s, e) => CaptureGlobalHotkey(2, _btnHkCamera);

            _lblHkChar = new Label { Text = "", ForeColor = TextPrimary, Location = new Point(350, 80), Size = new Size(175, 22) };
            _btnHkChar = CreateStyledButton("", BgInput, 120, 26);
            _btnHkChar.Location = new Point(530, 76);
            _btnHkChar.Click += (s, e) => CaptureGlobalHotkey(3, _btnHkChar);

            cardHk.Controls.AddRange(new Control[]
            {
                _lblHotkeysHeader, _btnResetHotkeys,
                _lblHkToggle, _btnHkToggle, _lblHkPreset, _btnHkPreset,
                _lblHkCamera, _btnHkCamera, _lblHkChar, _btnHkChar
            });

            // Card 4: Export / Import & Check Updates
            var cardTools = new Panel { Location = new Point(16, 436), Size = new Size(856, 84), BackColor = BgCard };
            _lblToolsHeader = new Label { Text = "", ForeColor = AccentCrimsonHover, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Location = new Point(14, 10), AutoSize = true };

            _btnExportIni = CreateStyledButton("", BgInput, 175, 32);
            _btnExportIni.Location = new Point(16, 38);
            _btnExportIni.Click += (s, e) => ExportProfileIni();

            _btnImportIni = CreateStyledButton("", BgInput, 175, 32);
            _btnImportIni.Location = new Point(202, 38);
            _btnImportIni.Click += (s, e) => ImportProfileIni();

            _btnCheckUpdates = CreateStyledButton("", AccentBlue, 185, 32);
            _btnCheckUpdates.Location = new Point(388, 38);
            _btnCheckUpdates.Click += (s, e) => CheckForUpdatesAsync();

            _lblUpdateStatus = new Label { Text = "v" + ModConfig.CurrentVersion, ForeColor = TextMuted, Font = new Font("Segoe UI", 8.8f), Location = new Point(586, 44), Size = new Size(256, 24) };

            cardTools.Controls.AddRange(new Control[] { _lblToolsHeader, _btnExportIni, _btnImportIni, _btnCheckUpdates, _lblUpdateStatus });

            container.Controls.AddRange(new Control[] { cardAssist, cardChar, cardHk, cardTools });
            page.Controls.Add(container);
        }

        private void CaptureGlobalHotkey(int slot, Button btn)
        {
            btn.Text = Localization.T("[ Press key... ]", "[ Pulsa tecla... ]");
            btn.BackColor = AccentBlue;
            _engine.StartBindCapture(false, (code, cancelled) => SafeInvoke(() =>
            {
                if (!cancelled)
                {
                    if (slot == 0) _config.HotkeyToggleMod = code;
                    else if (slot == 1) _config.HotkeySwitchPreset = code;
                    else if (slot == 2) _config.HotkeyToggleCamera = code;
                    else if (slot == 3) _config.HotkeyCycleCharacter = code;
                    SaveConfigSafe();
                    ApplyLocalization();
                }
                RefreshAllUiState();
            }), true);
        }

        private void ExportProfileIni()
        {
            using (var sfd = new SaveFileDialog
            {
                Filter = "INI Config (*.ini)|*.ini",
                FileName = "dmc_kbm_profile.ini",
                Title = Localization.T("Export DMC KBM Profile", "Exportar perfil DMC KBM")
            })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        _config.Save(sfd.FileName);
                        _lblUpdateStatus.ForeColor = AccentGreen;
                        _lblUpdateStatus.Text = Localization.T("Exported successfully!", "¡Perfil exportado!");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ImportProfileIni()
        {
            using (var ofd = new OpenFileDialog
            {
                Filter = "INI Config (*.ini)|*.ini",
                Title = Localization.T("Import DMC KBM Profile", "Importar perfil DMC KBM")
            })
            {
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        ModConfig loaded = ModConfig.LoadOrCreate(ofd.FileName);
                        _config = loaded;
                        Localization.SetLanguage(_config.Language);
                        _engine.ReplaceConfig(_config);
                        SaveConfigSafe();
                        ApplyLocalization();
                        RefreshAllUiState();
                        RefreshSelectedGameProfileUi();
                        _lblUpdateStatus.ForeColor = AccentGreen;
                        _lblUpdateStatus.Text = Localization.T("Profile imported!", "¡Perfil importado!");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void CheckForUpdatesAsync()
        {
            _btnCheckUpdates.Enabled = false;
            _lblUpdateStatus.ForeColor = AccentAmber;
            _lblUpdateStatus.Text = Localization.T("Checking GitHub...", "Comprobando GitHub...");

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                    var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/aanderdc/dmc-kbm-mod/releases/latest");
                    req.UserAgent = "DMC-KBM-Mod/" + ModConfig.CurrentVersion;
                    req.Timeout = 8000;

                    string json;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var reader = new StreamReader(resp.GetResponseStream()))
                    {
                        json = reader.ReadToEnd();
                    }

                    Match m = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                    string latestTag = m.Success ? m.Groups[1].Value.TrimStart('v', 'V') : ModConfig.CurrentVersion;
                    bool hasNewer = IsNewerVersion(latestTag, ModConfig.CurrentVersion);

                    SafeInvoke(() =>
                    {
                        _btnCheckUpdates.Enabled = true;
                        if (hasNewer)
                        {
                            _lblUpdateStatus.ForeColor = AccentGreen;
                            _lblUpdateStatus.Text = Localization.T("New version v" + latestTag + " available!", "¡Nueva versión v" + latestTag + "!");
                            var dr = MessageBox.Show(
                                Localization.T(
                                    "A new version (v" + latestTag + ") is available on GitHub Releases. Open download page?",
                                    "Hay una nueva versión (v" + latestTag + ") disponible en GitHub Releases. ¿Abrir la página de descarga?"),
                                "DMC KBM Mod",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Information);
                            if (dr == DialogResult.Yes)
                            {
                                Process.Start("https://github.com/aanderdc/dmc-kbm-mod/releases/latest");
                            }
                        }
                        else
                        {
                            _lblUpdateStatus.ForeColor = AccentGreen;
                            _lblUpdateStatus.Text = Localization.T("Up to date (v" + ModConfig.CurrentVersion + ")", "Al día (v" + ModConfig.CurrentVersion + ")");
                        }
                    });
                }
                catch
                {
                    SafeInvoke(() =>
                    {
                        _btnCheckUpdates.Enabled = true;
                        _lblUpdateStatus.ForeColor = AccentCrimsonHover;
                        _lblUpdateStatus.Text = Localization.T("Could not reach GitHub", "Sin conexión con GitHub");
                    });
                }
            });
        }

        public static bool IsNewerVersion(string candidate, string current)
        {
            try
            {
                Version vCand = new Version(candidate);
                Version vCur = new Version(current);
                return vCand > vCur;
            }
            catch
            {
                return false;
            }
        }

        private void AddSliderRow(Panel parent, int y, int min, int max, out Label lbl, out TrackBar track, out Label valLabel)
        {
            lbl = new Label { Text = "", ForeColor = TextPrimary, Font = new Font("Segoe UI", 9.3f), Location = new Point(18, y + 6), Size = new Size(280, 24) };
            track = new TrackBar { Minimum = min, Maximum = max, TickStyle = TickStyle.None, Location = new Point(308, y), Size = new Size(410, 38), BackColor = BgCard };
            valLabel = new Label { Text = "", ForeColor = AccentCrimsonHover, Font = new Font("Segoe UI", 9.3f, FontStyle.Bold), Location = new Point(730, y + 6), Size = new Size(95, 24) };
            parent.Controls.AddRange(new Control[] { lbl, track, valLabel });
        }

        private void BuildGamesTab(TabPage page)
        {
            var topCard = new Panel { Dock = DockStyle.Top, Height = 122, BackColor = BgCard, Padding = new Padding(16) };

            _lblGameSel = new Label { Text = "", ForeColor = TextMuted, Location = new Point(16, 16), AutoSize = true };
            _cmbGameProfile = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgInput, ForeColor = TextPrimary, Location = new Point(80, 12), Size = new Size(300, 28) };
            foreach (var g in _config.Games) _cmbGameProfile.Items.Add(g.DisplayName);
            _cmbGameProfile.SelectedIndex = 0;
            _cmbGameProfile.SelectedIndexChanged += (s, e) => RefreshSelectedGameProfileUi();

            _lblGameProcs = new Label { Text = "", ForeColor = TextMuted, Location = new Point(400, 12), AutoSize = true };
            _txtProcessNames = new TextBox { BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle, Location = new Point(400, 34), Size = new Size(460, 24) };
            _txtProcessNames.Leave += (s, e) => SaveSelectedGameProcessNames();

            _lblGamePresetOvr = new Label { Text = "", ForeColor = TextMuted, Location = new Point(400, 66), AutoSize = true };
            _cmbGamePresetOvr = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgInput, ForeColor = TextPrimary, Location = new Point(400, 86), Size = new Size(340, 26) };
            _cmbGamePresetOvr.SelectedIndexChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                var prof = GetSelectedGameProfile();
                if (prof == null || _cmbGamePresetOvr.SelectedIndex < 0) return;
                prof.PresetOverride = (PresetOverrideMode)_cmbGamePresetOvr.SelectedIndex;
                SaveConfigSafe();
            };

            _chkGameEnableCam = CreateCheckBox("", 16, 52);
            _chkGameHorizOnly = CreateCheckBox("", 16, 82);

            _chkGameEnableCam.CheckedChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                var prof = GetSelectedGameProfile();
                if (prof == null) return;
                prof.EnableMouseCamera = _chkGameEnableCam.Checked;
                SaveConfigSafe();
            };

            _chkGameHorizOnly.CheckedChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                var prof = GetSelectedGameProfile();
                if (prof == null) return;
                prof.HorizontalOnlyCamera = _chkGameHorizOnly.Checked;
                SaveConfigSafe();
            };

            topCard.Controls.AddRange(new Control[] { _lblGameSel, _cmbGameProfile, _lblGameProcs, _txtProcessNames, _lblGamePresetOvr, _cmbGamePresetOvr, _chkGameEnableCam, _chkGameHorizOnly });

            _lblGameKeysSub = new Label { Dock = DockStyle.Top, Height = 28, Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.5f), TextAlign = ContentAlignment.MiddleLeft, BackColor = BgDark };
            _gameKeysPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BgDark, Padding = new Padding(12) };

            page.Controls.Add(_gameKeysPanel);
            page.Controls.Add(_lblGameKeysSub);
            page.Controls.Add(topCard);

            RefreshSelectedGameProfileUi();
        }

        private GameProfile GetSelectedGameProfile()
        {
            int idx = _cmbGameProfile.SelectedIndex;
            if (idx < 0 || idx >= _config.Games.Count) return null;
            return _config.Games[idx];
        }

        private void SaveSelectedGameProcessNames()
        {
            var prof = GetSelectedGameProfile();
            if (prof == null) return;
            prof.ProcessNames.Clear();
            foreach (string p in _txtProcessNames.Text.Split(','))
            {
                string c = p.Trim();
                if (c.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) c = c.Substring(0, c.Length - 4);
                if (c.Length > 0) prof.ProcessNames.Add(c);
            }
            _engine.RebuildLookupTables();
            SaveConfigSafe();
        }

        private void RefreshSelectedGameProfileUi()
        {
            var prof = GetSelectedGameProfile();
            if (prof == null) return;

            _suppressUiEvents = true;
            _txtProcessNames.Text = string.Join(", ", prof.ProcessNames.ToArray());
            _chkGameEnableCam.Checked = prof.EnableMouseCamera;
            _chkGameHorizOnly.Checked = prof.HorizontalOnlyCamera;
            if ((int)prof.PresetOverride >= 0 && (int)prof.PresetOverride < _cmbGamePresetOvr.Items.Count)
                _cmbGamePresetOvr.SelectedIndex = (int)prof.PresetOverride;
            _suppressUiEvents = false;

            _gameKeysPanel.SuspendLayout();
            _gameKeysPanel.Controls.Clear();

            int y = 6;
            foreach (var action in ModConfig.AllGameKeyActions)
            {
                var row = new Panel { Location = new Point(8, y), Size = new Size(850, 34), BackColor = BgCard };
                var lbl = new Label { Text = ModConfig.GetActionLabel(action), ForeColor = TextPrimary, Location = new Point(12, 7), Size = new Size(340, 22) };

                InputCode currentKey;
                if (!prof.GameKeys.TryGetValue(action, out currentKey)) currentKey = InputCode.None;

                var btnKey = CreateStyledButton(ModConfig.GetInputLabel(currentKey), BgInput, 210, 26);
                btnKey.Location = new Point(370, 4);
                GameAction capAct = action;
                btnKey.Click += (s, e) =>
                {
                    btnKey.Text = Localization.T("[ Press key or mouse... ]", "[ Pulsa tecla o ratón... ]");
                    btnKey.BackColor = AccentBlue;
                    _engine.StartBindCapture(true, (code, cancelled) => SafeInvoke(() =>
                    {
                        if (!cancelled)
                        {
                            prof.GameKeys[capAct] = code;
                            SaveConfigSafe();
                        }
                        RefreshSelectedGameProfileUi();
                    }), false);
                };

                string scanText = "—";
                if (ModConfig.IsKeyboardCode(currentKey))
                {
                    bool ext;
                    ushort scan = NativeInput.GetScanCode((ushort)currentKey, out ext);
                    if (scan != 0) scanText = string.Format("DirectInput ScanCode: 0x{0:X2}", scan);
                }
                else if (ModConfig.IsMouseCode(currentKey))
                {
                    scanText = Localization.T("Native Mouse Button", "Botón de Ratón Nativo");
                }
                var lblScan = new Label { Text = scanText, ForeColor = TextMuted, Font = new Font("Consolas", 8.5f), Location = new Point(595, 8), AutoSize = true };

                row.Controls.AddRange(new Control[] { lbl, btnKey, lblScan });
                _gameKeysPanel.Controls.Add(row);
                y += 38;
            }
            _gameKeysPanel.ResumeLayout();
        }

        private void BuildTesterTab(TabPage page)
        {
            var topPanel = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = BgCard, Padding = new Padding(14) };

            _btnToggleTestMode = CreateStyledButton("", AccentCrimson, 220, 34);
            _btnToggleTestMode.Location = new Point(14, 11);
            _btnToggleTestMode.Click += (s, e) => SetTestMode(!_engine.TestModeActive);

            _lblSimProfile = new Label { Text = "", ForeColor = TextMuted, Location = new Point(252, 18), AutoSize = true };
            _cmbTestGame = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = BgInput, ForeColor = TextPrimary, Location = new Point(365, 14), Size = new Size(270, 28) };
            foreach (var g in _config.Games) _cmbTestGame.Items.Add(g.DisplayName);
            _cmbTestGame.SelectedIndex = 0;
            _cmbTestGame.SelectedIndexChanged += (s, e) =>
            {
                if (_cmbTestGame.SelectedIndex >= 0 && _cmbTestGame.SelectedIndex < _config.Games.Count)
                    _engine.TestModeProfile = _config.Games[_cmbTestGame.SelectedIndex];
            };

            _btnClearLog = CreateStyledButton("", BgInput, 100, 32);
            _btnClearLog.Location = new Point(770, 12);
            topPanel.Resize += (s, e) => { _btnClearLog.Left = Math.Max(650, topPanel.ClientSize.Width - _btnClearLog.Width - 14); };
            _btnClearLog.Click += (s, e) => _lstTelemetry.Items.Clear();

            topPanel.Controls.AddRange(new Control[] { _btnToggleTestMode, _lblSimProfile, _cmbTestGame, _btnClearLog });

            var body = new Panel { Dock = DockStyle.Fill, BackColor = BgDark, Padding = new Padding(14) };
            _testCanvas = new Panel { Dock = DockStyle.Left, Width = 340, BackColor = Color.FromArgb(24, 24, 34), BorderStyle = BorderStyle.FixedSingle };
            typeof(Panel).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, _testCanvas, new object[] { true });
            _testCanvas.Paint += PaintTestCanvas;

            var spacer = new Panel { Dock = DockStyle.Left, Width = 14, BackColor = BgDark };
            _lstTelemetry = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 14, 20),
                ForeColor = Color.FromArgb(215, 225, 240),
                Font = new Font("Consolas", 8.8f),
                BorderStyle = BorderStyle.FixedSingle
            };

            body.Controls.Add(_lstTelemetry);
            body.Controls.Add(spacer);
            body.Controls.Add(_testCanvas);

            page.Controls.Add(body);
            page.Controls.Add(topPanel);
        }

        private void SetTestMode(bool active)
        {
            _engine.TestModeActive = active;
            UpdateTestCanvasBounds();
            _btnToggleTestMode.Text = active ? Localization.T("■ Stop Test Mode", "■ Detener Modo Prueba") : Localization.T("▶ Start Local Test Mode", "▶ Activar Modo Prueba Local");
            _btnToggleTestMode.BackColor = active ? AccentGreen : AccentCrimson;
            if (active)
            {
                _lstTelemetry.Items.Insert(0, "--- " + Localization.T("Test Mode ACTIVE", "Modo Prueba ACTIVADO") + " (" + InputEngine.GetPresetDisplayName(_config.ActivePreset) + " · " + Localization.CharacterName(_config.ActiveCharacter) + ") ---");
            }
            else
            {
                _engine.ReleaseAllHeldKeys();
            }
            RefreshAllUiState();
            _testCanvas.Invalidate();
        }

        private void UpdateTestCanvasBounds()
        {
            if (_testCanvas == null || !_testCanvas.IsHandleCreated || !_testCanvas.Visible)
            {
                _engine.TestCanvasScreenRect = new NativeInput.RECT();
                return;
            }
            Point tl = _testCanvas.PointToScreen(Point.Empty);
            _engine.TestCanvasScreenRect = new NativeInput.RECT { Left = tl.X, Top = tl.Y, Right = tl.X + _testCanvas.Width, Bottom = tl.Y + _testCanvas.Height };
        }

        private void PaintTestCanvas(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int cx = _testCanvas.Width / 2;
            int cy = _testCanvas.Height / 2 - 15;
            int radius = 92;

            using (var ringPen = new Pen(_engine.TestModeActive ? AccentCrimson : BorderColor, 2))
                g.DrawEllipse(ringPen, cx - radius, cy - radius, radius * 2, radius * 2);

            using (var crossPen = new Pen(Color.FromArgb(48, 48, 66), 1))
            {
                g.DrawLine(crossPen, cx - radius, cy, cx + radius, cy);
                g.DrawLine(crossPen, cx, cy - radius, cx, cy + radius);
            }

            DrawDirBadge(g, cx, cy - radius - 18, "▲", _engine.CameraDirY < 0);
            DrawDirBadge(g, cx, cy + radius + 18, "▼", _engine.CameraDirY > 0);
            DrawDirBadge(g, cx - radius - 22, cy, "◀", _engine.CameraDirX < 0);
            DrawDirBadge(g, cx + radius + 22, cy, "▶", _engine.CameraDirX > 0);

            int dotX = cx + (int)(_engine.CameraImpulseX * (radius - 16));
            int dotY = cy + (int)(_engine.CameraImpulseY * (radius - 16));
            using (var vecPen = new Pen(AccentCrimsonHover, 2.5f))
                g.DrawLine(vecPen, cx, cy, dotX, dotY);
            using (var dotBrush = new SolidBrush(_engine.TestModeActive ? AccentCrimsonHover : TextMuted))
                g.FillEllipse(dotBrush, dotX - 8, dotY - 8, 16, 16);

            using (var fTitle = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (var fSub = new Font("Segoe UI", 8.2f))
            using (var brTitle = new SolidBrush(TextPrimary))
            using (var brSub = new SolidBrush(TextMuted))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                string header = _engine.TestModeActive ? Localization.T("TEST ZONE ACTIVE", "ZONA DE PRUEBA ACTIVA") : Localization.T("TEST ZONE (INACTIVE)", "ZONA DE PRUEBA (INACTIVA)");
                g.DrawString(header, fTitle, brTitle, new RectangleF(8, 10, _testCanvas.Width - 16, 22), sf);
                g.DrawString(_lastTesterAction, fSub, brSub, new RectangleF(10, _testCanvas.Height - 44, _testCanvas.Width - 20, 36), sf);
            }
        }

        private void DrawDirBadge(Graphics g, int x, int y, string symbol, bool active)
        {
            using (var f = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var br = new SolidBrush(active ? AccentGreen : Color.FromArgb(75, 75, 95)))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(symbol, f, br, new PointF(x, y), sf);
            }
        }

        private void OnTelemetryEvent(LiveInputTelemetry ev)
        {
            string state = ev.IsDown ? "DOWN" : "UP  ";
            string keyWord = Localization.T("Key", "Tecla");
            string line = string.Format("[{0}] {1} {2,-18} -> {3,-24} => {4} {5,-10} (Scan {6})",
                ev.Timestamp, state, ev.PhysicalInput, ev.ActionName, keyWord, ev.TargetKey, ev.ScanCodeHex);

            _lastTesterAction = ev.PhysicalInput + "  →  " + ev.ActionName + " (" + ev.TargetKey + ")";
            _lstTelemetry.Items.Insert(0, line);
            while (_lstTelemetry.Items.Count > 120) _lstTelemetry.Items.RemoveAt(_lstTelemetry.Items.Count - 1);
            _testCanvas.Invalidate();
        }

        private void RefreshAllUiState()
        {
            string hkMod = ModConfig.GetInputLabel(_config.HotkeyToggleMod);
            if (!_engine.ModEnabled)
            {
                _lblStatusDot.ForeColor = AccentCrimson;
                _lblStatusText.Text = Localization.T("PAUSED — Press " + hkMod + " to resume", "PAUSADO — Pulsa " + hkMod + " para reactivar");
                _btnMasterToggle.Text = Localization.T("MOD: PAUSED", "MOD: PAUSADO") + " (" + hkMod + ")";
                _btnMasterToggle.BackColor = AccentCrimson;
            }
            else if (_engine.ActiveGame != null)
            {
                _lblStatusDot.ForeColor = AccentGreen;
                _lblStatusText.Text = Localization.T("ACTIVE in ", "ACTIVO en ") + _engine.ActiveGame.DisplayName + " (" + _engine.ActiveProcessName + ".exe)";
                _btnMasterToggle.Text = Localization.T("MOD: ACTIVE", "MOD: ACTIVO") + " (" + hkMod + ")";
                _btnMasterToggle.BackColor = AccentGreen;
            }
            else if (_engine.TestModeActive)
            {
                _lblStatusDot.ForeColor = AccentBlue;
                _lblStatusText.Text = Localization.T("LOCAL TEST MODE ACTIVE (no real keystrokes sent)", "MODO PRUEBA LOCAL ACTIVO (sin enviar teclas reales)");
                _btnMasterToggle.Text = Localization.T("MOD: ACTIVE", "MOD: ACTIVO") + " (" + hkMod + ")";
                _btnMasterToggle.BackColor = AccentGreen;
            }
            else
            {
                _lblStatusDot.ForeColor = AccentAmber;
                _lblStatusText.Text = Localization.T(
                    "Waiting — Launch DMC4/SE, DMC HD Collection (DMC1/2/3), DMC3 (2006) or DmC",
                    "En espera — Abre DMC4/SE, DMC HD Collection (DMC1/2/3), DMC3 (2006) o DmC");
                _btnMasterToggle.Text = Localization.T("MOD: ACTIVE", "MOD: ACTIVO") + " (" + hkMod + ")";
                _btnMasterToggle.BackColor = AccentGreen;
            }

            bool isDmc5 = _config.ActivePreset == PresetType.Dmc5Style;
            _btnPresetDmc5.BackColor = isDmc5 ? AccentCrimson : BgInput;
            _btnPresetDmc5.FlatAppearance.BorderColor = isDmc5 ? AccentCrimsonHover : BorderColor;
            _btnPresetClassic.BackColor = !isDmc5 ? AccentCrimson : BgInput;
            _btnPresetClassic.FlatAppearance.BorderColor = !isDmc5 ? AccentCrimsonHover : BorderColor;

            _suppressUiEvents = true;
            if ((int)_config.ActiveCharacter >= 0 && (int)_config.ActiveCharacter < _cmbCharacter.Items.Count)
                _cmbCharacter.SelectedIndex = (int)_config.ActiveCharacter;
            _suppressUiEvents = false;
            string ctxGameId = _engine.ActiveGame != null ? _engine.ActiveGame.Id : (GetSelectedGameProfile() != null ? GetSelectedGameProfile().Id : "DMC4");
            _lblCharHint.Text = Localization.CharacterHintForGame(ctxGameId, _config.ActiveCharacter);

            RefreshBindingsGrid();
            RefreshCameraControls();
            RefreshAssistAndHotkeysUi();
            RefreshTrayMenu();
        }

        private void RefreshBindingsGrid()
        {
            var preset = _config.GetPresetBindings(_config.ActivePreset);
            foreach (var kv in _bindButtons)
            {
                ActionBinding bind;
                if (!preset.TryGetValue(kv.Key, out bind)) bind = new ActionBinding();
                kv.Value.Item1.Text = ModConfig.GetInputLabel(bind.Primary);
                kv.Value.Item1.BackColor = BgInput;
                kv.Value.Item2.Text = ModConfig.GetInputLabel(bind.Secondary);
                kv.Value.Item2.BackColor = BgInput;
            }
        }

        private void RefreshCameraControls()
        {
            _suppressUiEvents = true;
            _chkCamMaster.Checked = _config.MouseCameraMasterEnabled;
            _chkProportionalCam.Checked = _config.ProportionalCamera;
            _chkLockCursor.Checked = _config.LockCursorToGame;
            _chkShowToast.Checked = _config.ShowOverlayToast;
            _chkInvertX.Checked = _config.InvertCameraX;
            _chkInvertY.Checked = _config.InvertCameraY;

            _trkSensX.Value = Clamp((int)Math.Round(_config.MouseSensitivityX * 100), _trkSensX.Minimum, _trkSensX.Maximum);
            _trkSensY.Value = Clamp((int)Math.Round(_config.MouseSensitivityY * 100), _trkSensY.Minimum, _trkSensY.Maximum);
            _trkDeadzone.Value = Clamp(_config.MouseDeadzone, _trkDeadzone.Minimum, _trkDeadzone.Maximum);
            _trkReleaseMs.Value = Clamp(_config.CameraReleaseDelayMs, _trkReleaseMs.Minimum, _trkReleaseMs.Maximum);
            _trkWheelMs.Value = Clamp(_config.WheelPulseMs, _trkWheelMs.Minimum, _trkWheelMs.Maximum);
            _suppressUiEvents = false;
            UpdateCameraValueLabels();
        }

        private void RefreshAssistAndHotkeysUi()
        {
            _suppressUiEvents = true;
            _chkToggleLockOn.Checked = _config.ToggleLockOn;
            _chkToggleGunHold.Checked = _config.ToggleGunHold;
            _chkAutoPauseEsc.Checked = _config.AutoPauseOnEsc;

            CharacterSettings cs;
            if (!_config.Characters.TryGetValue(_config.ActiveCharacter, out cs))
                cs = new CharacterSettings(_config.ActiveCharacter);

            string ctxGameId = _engine.ActiveGame != null ? _engine.ActiveGame.Id : (GetSelectedGameProfile() != null ? GetSelectedGameProfile().Id : "DMC4");
            _lblCharCardSub.Text = "[" + ctxGameId + " · " + Localization.CharacterName(_config.ActiveCharacter) + "]  " + Localization.CharacterHintForGame(ctxGameId, _config.ActiveCharacter);
            _chkCharOverrideLock.Checked = cs.OverrideToggleLockOn;
            _chkCharLockVal.Checked = cs.ToggleLockOn;
            _chkCharLockVal.Enabled = cs.OverrideToggleLockOn;
            _chkCharOverrideGun.Checked = cs.OverrideToggleGunHold;
            _chkCharGunVal.Checked = cs.ToggleGunHold;
            _chkCharGunVal.Enabled = cs.OverrideToggleGunHold;
            _chkCharSwapLmb.Checked = cs.SwapLmbGunAndMelee;

            _btnHkToggle.Text = ModConfig.GetInputLabel(_config.HotkeyToggleMod);
            _btnHkToggle.BackColor = BgInput;
            _btnHkPreset.Text = ModConfig.GetInputLabel(_config.HotkeySwitchPreset);
            _btnHkPreset.BackColor = BgInput;
            _btnHkCamera.Text = ModConfig.GetInputLabel(_config.HotkeyToggleCamera);
            _btnHkCamera.BackColor = BgInput;
            _btnHkChar.Text = ModConfig.GetInputLabel(_config.HotkeyCycleCharacter);
            _btnHkChar.BackColor = BgInput;
            _suppressUiEvents = false;
        }

        private void UpdateCameraValueLabels()
        {
            _lblSensXVal.Text = _config.MouseSensitivityX.ToString("0.00") + "x";
            _lblSensYVal.Text = _config.MouseSensitivityY.ToString("0.00") + "x";
            _lblDeadzoneVal.Text = _config.MouseDeadzone + " px";
            _lblReleaseVal.Text = _config.CameraReleaseDelayMs + " ms";
            _lblWheelVal.Text = _config.WheelPulseMs + " ms";
        }

        private void BuildTrayIcon()
        {
            var menu = new ContextMenuStrip();
            _trayToggleItem = new ToolStripMenuItem("", null, (s, e) => _engine.SetModEnabled(!_engine.ModEnabled, true));
            _trayPresetDmc5Item = new ToolStripMenuItem("", null, (s, e) => { _engine.SetPreset(PresetType.Dmc5Style, true); SaveConfigSafe(); });
            _trayPresetClassicItem = new ToolStripMenuItem("", null, (s, e) => { _engine.SetPreset(PresetType.ClassicStyle, true); SaveConfigSafe(); });
            _trayCameraItem = new ToolStripMenuItem("", null, (s, e) => { _engine.ToggleMouseCamera(true); SaveConfigSafe(); });
            _trayCycleCharItem = new ToolStripMenuItem("", null, (s, e) => { _engine.CycleCharacter(true); SaveConfigSafe(); });
            _trayOpenItem = new ToolStripMenuItem("", null, (s, e) => RestoreFromTray());
            _trayExitItem = new ToolStripMenuItem("", null, (s, e) => Close());

            menu.Items.Add(_trayToggleItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_trayPresetDmc5Item);
            menu.Items.Add(_trayPresetClassicItem);
            menu.Items.Add(_trayCycleCharItem);
            menu.Items.Add(_trayCameraItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_trayOpenItem);
            menu.Items.Add(_trayExitItem);

            _trayIcon = new NotifyIcon { Icon = Icon, Text = "DMC KBM Mod", Visible = true, ContextMenuStrip = menu };
            _trayIcon.DoubleClick += (s, e) => RestoreFromTray();
        }

        private void RefreshTrayMenu()
        {
            if (_trayToggleItem == null) return;
            _trayToggleItem.Checked = _engine.ModEnabled;
            _trayPresetDmc5Item.Checked = _config.ActivePreset == PresetType.Dmc5Style;
            _trayPresetClassicItem.Checked = _config.ActivePreset == PresetType.ClassicStyle;
            _trayCameraItem.Checked = _config.MouseCameraMasterEnabled;
            _trayIcon.Text = "DMC KBM Mod — " + (_engine.ModEnabled ? InputEngine.GetPresetDisplayName(_config.ActivePreset) + " / " + Localization.CharacterName(_config.ActiveCharacter) : Localization.T("Paused", "Pausado"));
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void RestartAsAdmin()
        {
            try
            {
                SaveConfigSafe();
                Process.Start(new ProcessStartInfo { FileName = Application.ExecutablePath, UseShellExecute = true, Verb = "runas" });
                Close();
            }
            catch { }
        }

        private static Button CreateStyledButton(string text, Color bg, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                BackColor = bg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(w, h),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = BorderColor;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private static CheckBox CreateCheckBox(string text, int x, int y)
        {
            return new CheckBox { Text = text, ForeColor = TextPrimary, Font = new Font("Segoe UI", 9.0f), AutoSize = true, Location = new Point(x, y) };
        }

        private static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private static Icon CreateAppIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(20, 20, 28));
                using (var br = new SolidBrush(AccentCrimson)) g.FillEllipse(br, 2, 2, 28, 28);
                using (var f = new Font("Segoe UI", 13f, FontStyle.Bold))
                using (var w = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("D", f, w, new RectangleF(0, 0, 32, 32), sf);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }
    }
}
