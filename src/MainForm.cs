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
        private static readonly Color BgSubCard = Color.FromArgb(22, 22, 30);
        private static readonly Color BgInput = Color.FromArgb(38, 38, 52);
        private static readonly Color BorderColor = Color.FromArgb(56, 56, 74);
        private static readonly Color AccentCrimson = Color.FromArgb(204, 38, 58);
        private static readonly Color AccentCrimsonHover = Color.FromArgb(228, 52, 72);
        private static readonly Color AccentBlue = Color.FromArgb(52, 132, 224);
        private static readonly Color AccentGreen = Color.FromArgb(46, 178, 108);
        private static readonly Color AccentAmber = Color.FromArgb(230, 162, 46);
        private static readonly Color AccentPurple = Color.FromArgb(142, 86, 214);
        private static readonly Color TextPrimary = Color.FromArgb(242, 244, 250);
        private static readonly Color TextMuted = Color.FromArgb(164, 170, 188);

        private readonly string _settingsPath;
        private readonly string _profilesDir;
        private ModConfig _config;
        private readonly InputEngine _engine;
        private readonly OverlayToast _toast;

        private readonly System.Windows.Forms.Timer _pollTimer;
        private readonly System.Windows.Forms.Timer _engineTickTimer;

        private NotifyIcon _trayIcon;
        private ToolStripMenuItem _trayToggleItem;
        private ToolStripMenuItem _trayCyclePresetItem;
        private ToolStripMenuItem _trayCycleCharItem;
        private ToolStripMenuItem _trayCameraItem;
        private ToolStripMenuItem _trayOpenItem;
        private ToolStripMenuItem _trayExitItem;

        // Top Header
        private Label _lblStatusDot;
        private Label _lblStatusText;
        private Button _btnLangSwitch;
        private Button _btnRestartAdmin;
        private Button _btnMasterToggle;

        // Dynamic Game + Preset + Character Switch Bar
        private Label _lblActiveGameTitle;
        private ComboBox _cmbActiveGame;
        private Label _lblProfileCountBadge;
        private Button _btnQuickReload;
        private Button _btnQuickNewProfile;
        private Label _lblPresetTitle;
        private FlowLayoutPanel _presetButtonsPanel;
        private ComboBox _cmbPresetOverflow;
        private Label _lblCharTitle;
        private ComboBox _cmbCharacter;
        private Label _lblCharHint;

        // Tabs
        private TabControl _tabs;
        private TabPage _tabBindings;
        private TabPage _tabCamera;
        private TabPage _tabAssist;
        private TabPage _tabProfileEditor;
        private TabPage _tabTester;

        // Tab 1: Dynamic Bindings per selected/detected game
        private Label _lblGameNotesBanner;
        private Label _lblCaptureBanner;
        private Button _btnReloadCurrentIni;
        private Label _lblColAction;
        private Label _lblColPrimary;
        private Label _lblColSecondary;
        private Panel _bindingsScrollPanel;

        // Tab 2: Camera & Mouse
        private CheckBox _chkCamMaster;
        private CheckBox _chkProportionalCam;
        private CheckBox _chkLockCursor;
        private CheckBox _chkShowToast;
        private CheckBox _chkInvertX;
        private CheckBox _chkInvertY;
        private Label _lblCamGameHeader;
        private CheckBox _chkCamGameEnable;
        private CheckBox _chkCamGameHoriz;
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

        // Tab 3: Dynamic Character Toggle Hold & Global Hotkeys
        private Label _lblCharToggleHeader;
        private Label _lblCharToggleSub;
        private FlowLayoutPanel _charToggleFlow;
        private Label _lblCharSwapInfo;
        private Label _lblQolHeader;
        private CheckBox _chkAutoPauseEsc;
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

        // Tab 4: Profile Editor & Community Tools
        private Button _btnNewProfile;
        private Button _btnOpenProfilesDir;
        private Button _btnEditInNotepad;
        private Button _btnReloadProfiles;
        private Button _btnImportProfile;
        private Button _btnExportProfile;
        private Button _btnCheckUpdates;
        private Label _lblToolsStatus;
        private Label _lblEdName;
        private TextBox _txtEdName;
        private Label _lblEdProcs;
        private TextBox _txtEdProcs;
        private Label _lblEdCamKeys;
        private Button _btnCamUp;
        private Button _btnCamDown;
        private Button _btnCamLeft;
        private Button _btnCamRight;
        private CheckBox _chkEdEnableCam;
        private CheckBox _chkEdHorizOnly;
        private Label _lblEdTargetKeysSub;
        private Panel _edTargetKeysPanel;
        private TextBox _txtNewActId;
        private TextBox _txtNewActLabel;
        private Button _btnAddAction;

        // Tab 5: Live Tester
        private Button _btnToggleTestMode;
        private Label _lblSimProfile;
        private Label _lblSimProfileVal;
        private Button _btnClearLog;
        private Panel _testCanvas;
        private ListBox _lstTelemetry;
        private string _lastTesterAction = "";

        private bool _suppressUiEvents = false;
        private string _lastRenderedGameId = "";

        public MainForm(string settingsPath, string profilesDir)
        {
            _settingsPath = settingsPath;
            _profilesDir = profilesDir;
            _config = ModConfig.LoadOrCreate(_settingsPath, _profilesDir);
            Localization.SetLanguage(_config.Language);

            _engine = new InputEngine(_config);
            _toast = new OverlayToast();
            _lastTesterAction = Localization.T("Move mouse or press keys inside the box", "Mueve el ratón o pulsa teclas dentro del recuadro");

            Text = "AnderDracoKBM v" + ModConfig.CurrentVersion + " — Universal Hack & Slash KBM Engine";
            Size = new Size(968, 768);
            MinimumSize = new Size(910, 690);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;
            Icon = CreateAppIcon();

            BuildLayout();
            BuildTrayIcon();
            PopulateGameDropdown();
            ApplyLocalization();

            _engine.StateChanged += () => SafeInvoke(RefreshAllUiState);
            _engine.ConfigAutoSaveRequested += () => SafeInvoke(SaveSettingsSafe);
            _engine.ActiveGameAutoDetected += (detectedGame) => SafeInvoke(() => OnGameAutoDetected(detectedGame));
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
                        "AnderDracoKBM",
                        Localization.T("Running in background (system tray).", "Ejecutándose en segundo plano (bandeja del sistema)."),
                        ToolTipIcon.Info);
                }
            };
            Move += (s, e) => UpdateTestCanvasBounds();
        }

        private GameProfile CurrentGame
        {
            get { return _config.FindGameById(_config.SelectedGameId); }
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
            SaveSettingsSafe();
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

        private void SaveSettingsSafe()
        {
            try { _config.SaveSettings(_settingsPath); } catch { }
        }

        private void SaveGameProfileSafe(GameProfile gp)
        {
            if (gp == null) return;
            try
            {
                if (string.IsNullOrEmpty(gp.FilePath))
                    gp.FilePath = Path.Combine(_profilesDir, SanitizeFileSlug(gp.Id) + ".ini");
                gp.SaveToIni();
            }
            catch { }
        }

        private void OnGameAutoDetected(GameProfile detectedGame)
        {
            if (detectedGame == null) return;
            SelectGameById(detectedGame.Id, true);
            if (_config.ShowOverlayToast)
            {
                var ch = detectedGame.GetActiveCharacter();
                var pr = detectedGame.GetEffectivePreset();
                string sub = (pr != null ? pr.DisplayLabel : "") + (ch != null ? " · " + ch.Name : "");
                _toast.ShowMessage(Localization.T("GAME DETECTED: ", "JUEGO DETECTADO: ") + detectedGame.Name, sub);
            }
        }

        public void SelectGameById(string gameId, bool forceRebuild = false)
        {
            GameProfile g = _config.FindGameById(gameId);
            if (g == null) return;
            _config.SelectedGameId = g.Id;
            _engine.TestModeProfile = g;

            _suppressUiEvents = true;
            for (int i = 0; i < _config.Games.Count; i++)
            {
                if (_config.Games[i].Id.Equals(g.Id, StringComparison.OrdinalIgnoreCase))
                {
                    if (_cmbActiveGame != null && i < _cmbActiveGame.Items.Count)
                        _cmbActiveGame.SelectedIndex = i;
                    break;
                }
            }
            _suppressUiEvents = false;

            if (forceRebuild) _lastRenderedGameId = "";
            SaveSettingsSafe();
            RefreshAllUiState();
        }

        private void PopulateGameDropdown()
        {
            _suppressUiEvents = true;
            _cmbActiveGame.Items.Clear();
            int selIdx = 0;
            for (int i = 0; i < _config.Games.Count; i++)
            {
                var g = _config.Games[i];
                _cmbActiveGame.Items.Add(g.Name);
                if (g.Id.Equals(_config.SelectedGameId, StringComparison.OrdinalIgnoreCase))
                    selIdx = i;
            }
            if (_cmbActiveGame.Items.Count > 0)
            {
                _cmbActiveGame.SelectedIndex = selIdx;
                _config.SelectedGameId = _config.Games[selIdx].Id;
                _engine.TestModeProfile = _config.Games[selIdx];
            }
            _suppressUiEvents = false;
        }

        private void ReloadAllProfilesFromDisk(string selectGameIdAfter = null)
        {
            string prevId = !string.IsNullOrEmpty(selectGameIdAfter) ? selectGameIdAfter : _config.SelectedGameId;
            _config.ReloadProfilesFromDirectory(_profilesDir);
            _config.SelectedGameId = _config.FindGameById(prevId) != null ? _config.FindGameById(prevId).Id : _config.Games[0].Id;
            _engine.RebuildLookupTables();
            _lastRenderedGameId = "";
            PopulateGameDropdown();
            RefreshAllUiState();
            if (_lblToolsStatus != null)
            {
                _lblToolsStatus.ForeColor = AccentGreen;
                _lblToolsStatus.Text = Localization.T(
                    "Loaded " + _config.Games.Count + " game profile(s) from profiles/",
                    "Cargados " + _config.Games.Count + " perfiles desde profiles/");
            }
        }

        private void ToggleLanguage()
        {
            AppLanguage next = Localization.IsEs ? AppLanguage.En : AppLanguage.Es;
            Localization.SetLanguage(next);
            _config.Language = next == AppLanguage.Es ? "es" : "en";
            SaveSettingsSafe();
            _lastRenderedGameId = "";
            ApplyLocalization();
            RefreshAllUiState();
            if (_testCanvas != null) _testCanvas.Invalidate();
        }

        private void ApplyLocalization()
        {
            _btnLangSwitch.Text = Localization.IsEs ? "ES / EN" : "EN / ES";
            _btnRestartAdmin.Text = Localization.T("Run as Admin", "Modo Admin");

            _lblActiveGameTitle.Text = Localization.T("ACTIVE GAME PROFILE (Each game has its own .ini in profiles/ — Auto-detects!)", "PERFIL DE JUEGO ACTIVO (Cada juego tiene su propio .ini en profiles/ — ¡Auto-detecta!)");
            _btnQuickReload.Text = Localization.T("Reload .ini", "Recargar .ini");
            _btnQuickNewProfile.Text = Localization.T("+ New Game", "+ Nuevo Juego");

            _lblPresetTitle.Text = Localization.T(
                "PRESET (" + ModConfig.GetInputLabel(_config.HotkeySwitchPreset) + ")",
                "ESQUEMA (" + ModConfig.GetInputLabel(_config.HotkeySwitchPreset) + ")");
            _lblCharTitle.Text = Localization.T(
                "CHARACTER (" + ModConfig.GetInputLabel(_config.HotkeyCycleCharacter) + ")",
                "PERSONAJE (" + ModConfig.GetInputLabel(_config.HotkeyCycleCharacter) + ")");

            _tabBindings.Text = Localization.T("Controls", "Controles");
            _tabCamera.Text = Localization.T("Camera & Mouse", "Cámara y Ratón");
            _tabAssist.Text = Localization.T("Character, Toggle & Hotkeys", "Personaje, Toggle y Atajos");
            _tabProfileEditor.Text = Localization.T("Profile Editor (.ini)", "Editor de Perfiles (.ini)");
            _tabTester.Text = Localization.T("Live Tester", "Probador en Vivo");

            _lblCaptureBanner.Text = Localization.T(
                "Click any button to rebind (mouse, wheel, or keyboard). Del: clear | Esc: cancel. Saves directly to this game's .ini.",
                "Haz clic en un botón para reasignar (ratón, rueda o teclado). Supr: borrar | Esc: cancelar. Se guarda en el .ini del juego.");
            _btnReloadCurrentIni.Text = Localization.T("Reload .ini", "Recargar .ini");
            _lblColAction.Text = Localization.T("GAME ACTION", "ACCIÓN DEL JUEGO");
            _lblColPrimary.Text = Localization.T("PRIMARY INPUT", "ENTRADA PRINCIPAL");
            _lblColSecondary.Text = Localization.T("SECONDARY INPUT", "ENTRADA SECUNDARIA");

            // Camera tab
            _chkCamMaster.Text = Localization.T("Enable mouse camera (" + ModConfig.GetInputLabel(_config.HotkeyToggleCamera) + ")", "Activar cámara por ratón (" + ModConfig.GetInputLabel(_config.HotkeyToggleCamera) + ")");
            _chkProportionalCam.Text = Localization.T("Proportional variable-speed camera (smoother micro-aim)", "Cámara proporcional velocidad variable (giro más fino)");
            _chkLockCursor.Text = Localization.T("Confine cursor inside game window (multi-monitor safe)", "Confinar cursor dentro de la ventana del juego");
            _chkShowToast.Text = Localization.T("Show floating HUD toast on game/preset/character switch", "Mostrar aviso flotante al cambiar juego/esquema/personaje");
            _chkInvertX.Text = Localization.T("Invert X axis", "Invertir eje X");
            _chkInvertY.Text = Localization.T("Invert Y axis", "Invertir eje Y");
            _chkCamGameEnable.Text = Localization.T("Enable mouse camera for this game (disable if game has native mouse look)", "Activar cámara ratón en este juego (desactívalo si el juego ya tiene cámara nativa)");
            _chkCamGameHoriz.Text = Localization.T("Horizontal camera only (left/right arrows only)", "Solo cámara horizontal (solo flechas izq/der)");
            _lblSensX.Text = Localization.T("Horizontal Sensitivity (X):", "Sensibilidad Horizontal (X):");
            _lblSensY.Text = Localization.T("Vertical Sensitivity (Y):", "Sensibilidad Vertical (Y):");
            _lblDeadzone.Text = Localization.T("Mouse Deadzone:", "Zona muerta del ratón:");
            _lblRelease.Text = Localization.T("Camera hold smoothing (ms):", "Suavizado de cámara (ms):");
            _lblWheel.Text = Localization.T("Mouse wheel pulse (ms):", "Duración pulso rueda (ms):");
            _lblCameraTip.Text = Localization.T(
                "Tip: Games with fixed or native mouse cameras (like Bayonetta, NieR, DmC, DMC1) have per-game mouse camera OFF by default so they never conflict.",
                "Consejo: Juegos con cámara fija o ratón nativo (Bayonetta, NieR, DmC, DMC1) traen la cámara del mod apagada por defecto para no chocar.");

            // Assist / Toggle Hold / Hotkeys tab
            _lblCharToggleHeader.Text = Localization.T("DYNAMIC TOGGLE HOLD — ACTIVE CHARACTER", "TOGGLE HOLD DINÁMICO — PERSONAJE ACTIVO");
            _lblQolHeader.Text = Localization.T("QUALITY OF LIFE", "COMODIDAD EN PARTIDA");
            _chkAutoPauseEsc.Text = Localization.T("Auto-pause / resume AnderDracoKBM when pressing Esc inside a game (menu helper)", "Auto-pausar / reanudar AnderDracoKBM al pulsar Esc en partida (menús)");

            _lblHotkeysHeader.Text = Localization.T("GLOBAL HOTKEYS (Rebindable to avoid trainer/overlay conflicts)", "ATAJOS GLOBALES (Reasignables para evitar conflictos con trainers)");
            _lblHkToggle.Text = Localization.T("Enable / Pause AnderDracoKBM:", "Activar / Pausar AnderDracoKBM:");
            _lblHkPreset.Text = Localization.T("Cycle Game Preset:", "Cambiar Esquema del Juego:");
            _lblHkCamera.Text = Localization.T("Toggle Mouse Camera:", "Activar/Apagar Cámara:");
            _lblHkChar.Text = Localization.T("Cycle Character:", "Cambiar Personaje:");
            _btnResetHotkeys.Text = Localization.T("Reset hotkeys", "Restaurar atajos");

            // Profile Editor tab
            _btnNewProfile.Text = Localization.T("+ New Game Profile", "+ Nuevo Perfil");
            _btnOpenProfilesDir.Text = Localization.T("Open profiles/ Folder", "Abrir Carpeta profiles/");
            _btnEditInNotepad.Text = Localization.T("Edit .ini", "Editar .ini");
            _btnReloadProfiles.Text = Localization.T("Reload All", "Recargar Todo");
            _btnImportProfile.Text = Localization.T("Import .ini", "Importar .ini");
            _btnExportProfile.Text = Localization.T("Export .ini", "Exportar .ini");
            _btnCheckUpdates.Text = Localization.T("Updates", "Actualizar");

            _lblEdName.Text = Localization.T("Game Display Name:", "Nombre del Juego:");
            _lblEdProcs.Text = Localization.T("Process Names (.exe without extension, comma-separated):", "Procesos (.exe sin extensión, separados por coma):");
            _lblEdCamKeys.Text = Localization.T("Camera Keys (Up / Down / Left / Right):", "Teclas Cámara (Arriba / Abajo / Izq / Der):");
            _chkEdEnableCam.Text = Localization.T("Enable mouse camera", "Activar cámara ratón");
            _chkEdHorizOnly.Text = Localization.T("Horizontal only", "Solo horizontal");
            _lblEdTargetKeysSub.Text = Localization.T(
                "  In-game target keys sent to the game (DirectInput ScanCodes or native mouse buttons):",
                "  Teclas reales enviadas al juego (ScanCodes DirectInput o botones nativos de ratón):");
            _btnAddAction.Text = Localization.T("+ Add Action", "+ Añadir Acción");

            // Tester tab
            _btnToggleTestMode.Text = _engine.TestModeActive
                ? Localization.T("■ Stop Test Mode", "■ Detener Modo Prueba")
                : Localization.T("▶ Start Local Test Mode", "▶ Activar Modo Prueba Local");
            _lblSimProfile.Text = Localization.T("Testing profile:", "Probando perfil:");
            _btnClearLog.Text = Localization.T("Clear log", "Limpiar log");

            if (_trayToggleItem != null)
            {
                _trayToggleItem.Text = Localization.T("Engine Enabled", "Motor Activado") + " (" + ModConfig.GetInputLabel(_config.HotkeyToggleMod) + ")";
                _trayCyclePresetItem.Text = Localization.T("Cycle Preset", "Cambiar Esquema") + " (" + ModConfig.GetInputLabel(_config.HotkeySwitchPreset) + ")";
                _trayCycleCharItem.Text = Localization.T("Cycle Character", "Cambiar Personaje") + " (" + ModConfig.GetInputLabel(_config.HotkeyCycleCharacter) + ")";
                _trayCameraItem.Text = Localization.T("Mouse Camera", "Cámara Ratón") + " (" + ModConfig.GetInputLabel(_config.HotkeyToggleCamera) + ")";
                _trayOpenItem.Text = Localization.T("Open Window", "Abrir Ventana");
                _trayExitItem.Text = Localization.T("Exit", "Salir");
            }
        }

        private void BuildLayout()
        {
            // 1. Header
            var headerPanel = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = BgCard };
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
                Padding = new Padding(0, 19, 14, 0)
            };

            _btnMasterToggle = CreateStyledButton("MOD: ON", AccentGreen, 152, 36);
            _btnMasterToggle.Margin = new Padding(8, 0, 0, 0);
            _btnMasterToggle.Click += (s, e) =>
            {
                _engine.SetModEnabled(!_engine.ModEnabled, false);
                _config.StartEnabled = _engine.ModEnabled;
                SaveSettingsSafe();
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
                Text = "ANDERDRACOKBM v" + ModConfig.CurrentVersion + " — UNIVERSAL HACK & SLASH ENGINE",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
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
                Location = new Point(16, 39)
            };

            _lblStatusText = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 9.0f),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(36, 41)
            };

            headerPanel.Controls.AddRange(new Control[] { lblTitle, _lblStatusDot, _lblStatusText, headerButtons });

            // 2. Dynamic Game + Preset + Character Switch Bar
            var switchBar = new Panel { Dock = DockStyle.Top, Height = 124, BackColor = BgSubCard };
            switchBar.Paint += (s, e) =>
            {
                using (var p = new Pen(BorderColor, 1))
                    e.Graphics.DrawLine(p, 0, switchBar.Height - 1, switchBar.Width, switchBar.Height - 1);
            };

            // Row 1: Game Profile Selector
            _lblActiveGameTitle = new Label { Text = "", Font = new Font("Segoe UI", 8.0f, FontStyle.Bold), ForeColor = TextMuted, AutoSize = true, Location = new Point(16, 7) };
            _cmbActiveGame = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgInput,
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 10.0f, FontStyle.Bold),
                Location = new Point(16, 25),
                Size = new Size(370, 30)
            };
            _cmbActiveGame.SelectedIndexChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                if (_cmbActiveGame.SelectedIndex >= 0 && _cmbActiveGame.SelectedIndex < _config.Games.Count)
                {
                    SelectGameById(_config.Games[_cmbActiveGame.SelectedIndex].Id, true);
                }
            };

            _lblProfileCountBadge = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = AccentGreen,
                AutoSize = true,
                Location = new Point(398, 30)
            };

            var quickGameBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 22, 14, 0),
                Height = 56
            };

            _btnQuickNewProfile = CreateStyledButton("+ New Game", AccentPurple, 118, 30);
            _btnQuickNewProfile.Margin = new Padding(8, 0, 0, 0);
            _btnQuickNewProfile.Click += (s, e) => ShowCreateProfileDialog();

            _btnQuickReload = CreateStyledButton("Reload .ini", BgInput, 98, 30);
            _btnQuickReload.Margin = new Padding(8, 0, 0, 0);
            _btnQuickReload.Click += (s, e) => ReloadAllProfilesFromDisk();

            quickGameBtns.Controls.Add(_btnQuickNewProfile);
            quickGameBtns.Controls.Add(_btnQuickReload);

            var topSwitchRow = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = BgSubCard };
            topSwitchRow.Controls.AddRange(new Control[] { _lblActiveGameTitle, _cmbActiveGame, _lblProfileCountBadge, quickGameBtns });

            // Row 2: Dynamic Presets (left) + Dynamic Characters (right)
            var bottomSwitchRow = new Panel { Dock = DockStyle.Fill, BackColor = BgSubCard };

            _lblPresetTitle = new Label { Text = "", Font = new Font("Segoe UI", 8.0f, FontStyle.Bold), ForeColor = TextMuted, AutoSize = true, Location = new Point(16, 4) };
            _presetButtonsPanel = new FlowLayoutPanel
            {
                Location = new Point(16, 22),
                Size = new Size(515, 36),
                WrapContents = false,
                BackColor = Color.Transparent
            };
            _cmbPresetOverflow = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgInput,
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(16, 24),
                Size = new Size(380, 28),
                Visible = false
            };
            _cmbPresetOverflow.SelectedIndexChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                var g = CurrentGame;
                if (g != null && _cmbPresetOverflow.SelectedIndex >= 0 && _cmbPresetOverflow.SelectedIndex < g.Presets.Count)
                {
                    _engine.SetPresetForGame(g, g.Presets[_cmbPresetOverflow.SelectedIndex].Id, false);
                    SaveGameProfileSafe(g);
                }
            };

            _lblCharTitle = new Label { Text = "", Font = new Font("Segoe UI", 8.0f, FontStyle.Bold), ForeColor = TextMuted, AutoSize = true, Location = new Point(544, 4) };
            _cmbCharacter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgInput,
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(544, 24),
                Size = new Size(155, 28)
            };
            _cmbCharacter.SelectedIndexChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                var g = CurrentGame;
                if (g != null && _cmbCharacter.SelectedIndex >= 0 && _cmbCharacter.SelectedIndex < g.Characters.Count)
                {
                    _engine.SetCharacterForGame(g, g.Characters[_cmbCharacter.SelectedIndex].Id, false);
                    SaveGameProfileSafe(g);
                }
            };

            _lblCharHint = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.0f, FontStyle.Italic),
                ForeColor = AccentAmber,
                Location = new Point(708, 20),
                Size = new Size(235, 38)
            };
            bottomSwitchRow.Resize += (s, e) =>
            {
                _lblCharHint.Width = Math.Max(140, bottomSwitchRow.ClientSize.Width - _lblCharHint.Left - 12);
            };

            bottomSwitchRow.Controls.AddRange(new Control[]
            {
                _lblPresetTitle, _presetButtonsPanel, _cmbPresetOverflow,
                _lblCharTitle, _cmbCharacter, _lblCharHint
            });

            switchBar.Controls.Add(bottomSwitchRow);
            switchBar.Controls.Add(topSwitchRow);

            // 3. Tabs
            _tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(12, 6), Font = new Font("Segoe UI", 9.0f, FontStyle.Bold) };

            _tabBindings = new TabPage { BackColor = BgDark, ForeColor = TextPrimary };
            _tabCamera = new TabPage { BackColor = BgDark, ForeColor = TextPrimary };
            _tabAssist = new TabPage { BackColor = BgDark, ForeColor = TextPrimary };
            _tabProfileEditor = new TabPage { BackColor = BgDark, ForeColor = TextPrimary };
            _tabTester = new TabPage { BackColor = BgDark, ForeColor = TextPrimary };

            BuildBindingsTab(_tabBindings);
            BuildCameraTab(_tabCamera);
            BuildAssistTab(_tabAssist);
            BuildProfileEditorTab(_tabProfileEditor);
            BuildTesterTab(_tabTester);

            _tabs.TabPages.AddRange(new[] { _tabBindings, _tabCamera, _tabAssist, _tabProfileEditor, _tabTester });
            _tabs.SelectedIndexChanged += (s, e) =>
            {
                if (_tabs.SelectedTab != _tabTester && _engine.TestModeActive) SetTestMode(false);
                UpdateTestCanvasBounds();
            };

            Controls.Add(_tabs);
            Controls.Add(switchBar);
            Controls.Add(headerPanel);
        }

        // =====================================================================
        // TAB 1: DYNAMIC CONTROLS PER GAME
        // =====================================================================
        private void BuildBindingsTab(TabPage page)
        {
            var notesBar = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.FromArgb(24, 30, 44) };
            _lblGameNotesBanner = new Label
            {
                Text = "",
                ForeColor = Color.FromArgb(165, 210, 255),
                Font = new Font("Segoe UI", 8.5f),
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 0, 14, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };
            notesBar.Controls.Add(_lblGameNotesBanner);

            var topBar = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = BgDark };
            _lblCaptureBanner = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.5f), AutoSize = true, Location = new Point(14, 11) };
            _btnReloadCurrentIni = CreateStyledButton("Reload .ini", BgInput, 110, 28);
            _btnReloadCurrentIni.Location = new Point(790, 6);
            topBar.Resize += (s, e) => { _btnReloadCurrentIni.Left = Math.Max(600, topBar.ClientSize.Width - _btnReloadCurrentIni.Width - 14); };
            _btnReloadCurrentIni.Click += (s, e) => ReloadAllProfilesFromDisk();
            topBar.Controls.AddRange(new Control[] { _lblCaptureBanner, _btnReloadCurrentIni });

            var colHeader = new Panel { Dock = DockStyle.Top, Height = 26, BackColor = BgCard };
            _lblColAction = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.0f, FontStyle.Bold), Location = new Point(18, 5), AutoSize = true };
            _lblColPrimary = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.0f, FontStyle.Bold), Location = new Point(320, 5), AutoSize = true };
            _lblColSecondary = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.0f, FontStyle.Bold), Location = new Point(540, 5), AutoSize = true };
            colHeader.Controls.AddRange(new Control[] { _lblColAction, _lblColPrimary, _lblColSecondary });

            _bindingsScrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BgDark, Padding = new Padding(10) };

            page.Controls.Add(_bindingsScrollPanel);
            page.Controls.Add(colHeader);
            page.Controls.Add(topBar);
            page.Controls.Add(notesBar);
        }

        private void RebuildDynamicBindingsGrid(GameProfile game)
        {
            _bindingsScrollPanel.SuspendLayout();
            _bindingsScrollPanel.Controls.Clear();

            if (game == null)
            {
                _bindingsScrollPanel.ResumeLayout();
                return;
            }

            _lblGameNotesBanner.Text = !string.IsNullOrEmpty(game.DisplayNotes)
                ? "ℹ  " + game.DisplayNotes
                : "ℹ  " + game.Name + " (" + Path.GetFileName(game.FilePath) + ")";

            PresetDef preset = game.GetEffectivePreset();
            CharacterDef ch = game.GetActiveCharacter();

            int rowWidth = Math.Max(780, _bindingsScrollPanel.ClientSize.Width - 30);
            int y = 6;
            foreach (var act in game.Actions)
            {
                var row = new Panel { Location = new Point(8, y), Size = new Size(rowWidth, 36), BackColor = BgCard, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };

                string badges = "";
                if (ch != null && ch.ToggleActions.Contains(act.Id))
                    badges += " [TOGGLE]";
                if (ch != null)
                {
                    foreach (var sw in ch.SwapActions)
                    {
                        if (sw.Item1.Equals(act.Id, StringComparison.OrdinalIgnoreCase) || sw.Item2.Equals(act.Id, StringComparison.OrdinalIgnoreCase))
                        {
                            badges += Localization.T(" [SWAPPED]", " [INTERCAMB.]");
                            break;
                        }
                    }
                }

                var lblAct = new Label
                {
                    Text = act.DisplayLabel + badges,
                    ForeColor = badges.Length > 0 ? AccentAmber : TextPrimary,
                    Font = new Font("Segoe UI", 9.2f, badges.Length > 0 ? FontStyle.Bold : FontStyle.Regular),
                    Location = new Point(12, 8),
                    Size = new Size(295, 22)
                };

                ActionBinding bind = null;
                if (preset != null) preset.Bindings.TryGetValue(act.Id, out bind);
                if (bind == null) bind = new ActionBinding();

                var btnPrimary = CreateStyledButton(ModConfig.GetInputLabel(bind.Primary), BgInput, 200, 26);
                btnPrimary.Location = new Point(312, 5);
                ActionDef capAct = act;
                btnPrimary.Click += (s, e) => BeginCaptureActionBind(game, capAct, true, btnPrimary);

                var btnSecondary = CreateStyledButton(ModConfig.GetInputLabel(bind.Secondary), BgInput, 200, 26);
                btnSecondary.Location = new Point(532, 5);
                btnSecondary.Click += (s, e) => BeginCaptureActionBind(game, capAct, false, btnSecondary);

                var lblTargetBadge = new Label
                {
                    Text = "→ " + ModConfig.GetInputLabel(act.TargetKey),
                    ForeColor = TextMuted,
                    Font = new Font("Consolas", 8.2f),
                    Location = new Point(744, 9),
                    AutoSize = true
                };

                row.Controls.AddRange(new Control[] { lblAct, btnPrimary, btnSecondary, lblTargetBadge });
                _bindingsScrollPanel.Controls.Add(row);
                y += 40;
            }

            var lblFooter = new Label
            {
                Text = Localization.T(
                    "Profile file: profiles/" + Path.GetFileName(game.FilePath) + " · Author: " + game.Author + " · Duplicate binds are auto-cleared.",
                    "Archivo de perfil: profiles/" + Path.GetFileName(game.FilePath) + " · Autor: " + game.Author + " · Los duplicados se limpian solos."),
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.3f, FontStyle.Italic),
                Location = new Point(10, y + 6),
                AutoSize = true
            };
            _bindingsScrollPanel.Controls.Add(lblFooter);
            _bindingsScrollPanel.ResumeLayout();
        }

        private void BeginCaptureActionBind(GameProfile game, ActionDef action, bool isPrimary, Button targetBtn)
        {
            if (game == null || action == null) return;
            PresetDef preset = game.GetEffectivePreset();
            if (preset == null) return;

            targetBtn.Text = Localization.T("[ Press key or mouse... ]", "[ Pulsa tecla o ratón... ]");
            targetBtn.BackColor = AccentBlue;
            _lblCaptureBanner.Text = Localization.T(
                "Waiting for input for \"" + action.DisplayLabel + "\"... (Esc: cancel | Del: clear)",
                "Esperando entrada para \"" + action.DisplayLabel + "\"... (Esc: cancelar | Supr: borrar)");
            _lblCaptureBanner.ForeColor = AccentAmber;

            _engine.StartBindCapture(true, (code, cancelled) => SafeInvoke(() =>
            {
                _lblCaptureBanner.Text = Localization.T(
                    "Click any button to rebind (mouse, wheel, or keyboard). Del: clear | Esc: cancel. Saves directly to this game's .ini.",
                    "Haz clic en un botón para reasignar (ratón, rueda o teclado). Supr: borrar | Esc: cancelar. Se guarda en el .ini del juego.");
                _lblCaptureBanner.ForeColor = TextMuted;

                if (!cancelled)
                {
                    if (code != InputCode.None)
                    {
                        foreach (var kv in preset.Bindings)
                        {
                            if (kv.Value.Primary == code) kv.Value.Primary = InputCode.None;
                            if (kv.Value.Secondary == code) kv.Value.Secondary = InputCode.None;
                        }
                    }

                    ActionBinding b;
                    if (!preset.Bindings.TryGetValue(action.Id, out b))
                    {
                        b = new ActionBinding();
                        preset.Bindings[action.Id] = b;
                    }
                    if (isPrimary) b.Primary = code;
                    else b.Secondary = code;

                    _engine.RebuildLookupTables();
                    SaveGameProfileSafe(game);
                }
                RebuildDynamicBindingsGrid(game);
            }), false);
        }

        // =====================================================================
        // TAB 2: CAMERA & MOUSE
        // =====================================================================
        private void BuildCameraTab(TabPage page)
        {
            var container = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16), BackColor = BgDark };

            var cardToggles = new Panel { Location = new Point(16, 12), Size = new Size(880, 140), BackColor = BgCard };
            _chkCamMaster = CreateCheckBox("", 16, 12);
            _chkProportionalCam = CreateCheckBox("", 16, 40);
            _chkLockCursor = CreateCheckBox("", 16, 68);
            _chkShowToast = CreateCheckBox("", 16, 96);
            _chkInvertX = CreateCheckBox("", 560, 12);
            _chkInvertY = CreateCheckBox("", 700, 12);

            EventHandler onToggleChanged = (s, e) =>
            {
                if (_suppressUiEvents) return;
                _config.MouseCameraMasterEnabled = _chkCamMaster.Checked;
                _config.ProportionalCamera = _chkProportionalCam.Checked;
                _config.LockCursorToGame = _chkLockCursor.Checked;
                _config.ShowOverlayToast = _chkShowToast.Checked;
                _config.InvertCameraX = _chkInvertX.Checked;
                _config.InvertCameraY = _chkInvertY.Checked;
                SaveSettingsSafe();
                RefreshAllUiState();
            };

            _chkCamMaster.CheckedChanged += onToggleChanged;
            _chkProportionalCam.CheckedChanged += onToggleChanged;
            _chkLockCursor.CheckedChanged += onToggleChanged;
            _chkShowToast.CheckedChanged += onToggleChanged;
            _chkInvertX.CheckedChanged += onToggleChanged;
            _chkInvertY.CheckedChanged += onToggleChanged;
            cardToggles.Controls.AddRange(new Control[] { _chkCamMaster, _chkProportionalCam, _chkLockCursor, _chkShowToast, _chkInvertX, _chkInvertY });

            var cardPerGame = new Panel { Location = new Point(16, 162), Size = new Size(880, 82), BackColor = BgCard };
            _lblCamGameHeader = new Label { Text = "", ForeColor = AccentCrimsonHover, Font = new Font("Segoe UI", 8.6f, FontStyle.Bold), Location = new Point(14, 8), AutoSize = true };
            _chkCamGameEnable = CreateCheckBox("", 16, 30);
            _chkCamGameHoriz = CreateCheckBox("", 16, 54);
            _chkCamGameEnable.CheckedChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                var g = CurrentGame;
                if (g == null) return;
                g.EnableMouseCamera = _chkCamGameEnable.Checked;
                SaveGameProfileSafe(g);
                RefreshProfileEditorUi(g);
            };
            _chkCamGameHoriz.CheckedChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                var g = CurrentGame;
                if (g == null) return;
                g.HorizontalOnlyCamera = _chkCamGameHoriz.Checked;
                SaveGameProfileSafe(g);
                RefreshProfileEditorUi(g);
            };
            cardPerGame.Controls.AddRange(new Control[] { _lblCamGameHeader, _chkCamGameEnable, _chkCamGameHoriz });

            var cardSliders = new Panel { Location = new Point(16, 254), Size = new Size(880, 265), BackColor = BgCard };
            AddSliderRow(cardSliders, 12, 10, 400, out _lblSensX, out _trkSensX, out _lblSensXVal);
            AddSliderRow(cardSliders, 60, 10, 400, out _lblSensY, out _trkSensY, out _lblSensYVal);
            AddSliderRow(cardSliders, 108, 0, 20, out _lblDeadzone, out _trkDeadzone, out _lblDeadzoneVal);
            AddSliderRow(cardSliders, 156, 20, 150, out _lblRelease, out _trkReleaseMs, out _lblReleaseVal);
            AddSliderRow(cardSliders, 204, 25, 120, out _lblWheel, out _trkWheelMs, out _lblWheelVal);

            EventHandler onSliderChanged = (s, e) =>
            {
                if (_suppressUiEvents) return;
                _config.MouseSensitivityX = _trkSensX.Value / 100.0;
                _config.MouseSensitivityY = _trkSensY.Value / 100.0;
                _config.MouseDeadzone = _trkDeadzone.Value;
                _config.CameraReleaseDelayMs = _trkReleaseMs.Value;
                _config.WheelPulseMs = _trkWheelMs.Value;
                UpdateCameraValueLabels();
                SaveSettingsSafe();
            };

            _trkSensX.ValueChanged += onSliderChanged;
            _trkSensY.ValueChanged += onSliderChanged;
            _trkDeadzone.ValueChanged += onSliderChanged;
            _trkReleaseMs.ValueChanged += onSliderChanged;
            _trkWheelMs.ValueChanged += onSliderChanged;

            _lblCameraTip = new Label { Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.5f, FontStyle.Italic), Location = new Point(16, 526), Size = new Size(880, 32) };

            container.Controls.AddRange(new Control[] { cardToggles, cardPerGame, cardSliders, _lblCameraTip });
            page.Controls.Add(container);
        }

        // =====================================================================
        // TAB 3: DYNAMIC CHARACTER TOGGLE HOLD & GLOBAL HOTKEYS
        // =====================================================================
        private void BuildAssistTab(TabPage page)
        {
            var container = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16), BackColor = BgDark };

            // Card 1: Dynamic Toggle Hold per active character
            var cardChar = new Panel { Location = new Point(16, 12), Size = new Size(880, 224), BackColor = BgCard };
            _lblCharToggleHeader = new Label { Text = "", ForeColor = AccentCrimsonHover, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Location = new Point(14, 10), AutoSize = true };
            _lblCharToggleSub = new Label { Text = "", ForeColor = AccentAmber, Font = new Font("Segoe UI", 8.5f, FontStyle.Italic), Location = new Point(14, 32), Size = new Size(850, 22) };

            _charToggleFlow = new FlowLayoutPanel
            {
                Location = new Point(14, 58),
                Size = new Size(852, 128),
                AutoScroll = true,
                BackColor = BgSubCard,
                Padding = new Padding(10)
            };

            _lblCharSwapInfo = new Label
            {
                Text = "",
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.4f),
                Location = new Point(14, 194),
                Size = new Size(852, 22)
            };

            cardChar.Controls.AddRange(new Control[] { _lblCharToggleHeader, _lblCharToggleSub, _charToggleFlow, _lblCharSwapInfo });

            // Card 2: Quality of Life
            var cardQol = new Panel { Location = new Point(16, 248), Size = new Size(880, 68), BackColor = BgCard };
            _lblQolHeader = new Label { Text = "", ForeColor = AccentCrimsonHover, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Location = new Point(14, 8), AutoSize = true };
            _chkAutoPauseEsc = CreateCheckBox("", 16, 34);
            _chkAutoPauseEsc.CheckedChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                _config.AutoPauseOnEsc = _chkAutoPauseEsc.Checked;
                SaveSettingsSafe();
            };
            cardQol.Controls.AddRange(new Control[] { _lblQolHeader, _chkAutoPauseEsc });

            // Card 3: Configurable Global Hotkeys
            var cardHotkeys = new Panel { Location = new Point(16, 328), Size = new Size(880, 134), BackColor = BgCard };
            _lblHotkeysHeader = new Label { Text = "", ForeColor = AccentCrimsonHover, Font = new Font("Segoe UI", 8.8f, FontStyle.Bold), Location = new Point(14, 10), AutoSize = true };

            _btnResetHotkeys = CreateStyledButton("", BgInput, 140, 26);
            _btnResetHotkeys.Location = new Point(724, 8);
            _btnResetHotkeys.Click += (s, e) =>
            {
                _config.HotkeyToggleMod = InputCode.F1;
                _config.HotkeySwitchPreset = InputCode.F2;
                _config.HotkeyToggleCamera = InputCode.F3;
                _config.HotkeyCycleCharacter = InputCode.F4;
                SaveSettingsSafe();
                ApplyLocalization();
                RefreshAllUiState();
            };

            _lblHkToggle = new Label { Text = "", ForeColor = TextPrimary, Location = new Point(16, 48), Size = new Size(200, 22) };
            _btnHkToggle = CreateStyledButton("F1", BgInput, 160, 28);
            _btnHkToggle.Location = new Point(222, 43);
            _btnHkToggle.Click += (s, e) => BeginCaptureGlobalHotkey("toggle", _btnHkToggle);

            _lblHkPreset = new Label { Text = "", ForeColor = TextPrimary, Location = new Point(430, 48), Size = new Size(200, 22) };
            _btnHkPreset = CreateStyledButton("F2", BgInput, 160, 28);
            _btnHkPreset.Location = new Point(640, 43);
            _btnHkPreset.Click += (s, e) => BeginCaptureGlobalHotkey("preset", _btnHkPreset);

            _lblHkCamera = new Label { Text = "", ForeColor = TextPrimary, Location = new Point(16, 86), Size = new Size(200, 22) };
            _btnHkCamera = CreateStyledButton("F3", BgInput, 160, 28);
            _btnHkCamera.Location = new Point(222, 81);
            _btnHkCamera.Click += (s, e) => BeginCaptureGlobalHotkey("camera", _btnHkCamera);

            _lblHkChar = new Label { Text = "", ForeColor = TextPrimary, Location = new Point(430, 86), Size = new Size(200, 22) };
            _btnHkChar = CreateStyledButton("F4", BgInput, 160, 28);
            _btnHkChar.Location = new Point(640, 81);
            _btnHkChar.Click += (s, e) => BeginCaptureGlobalHotkey("character", _btnHkChar);

            cardHotkeys.Controls.AddRange(new Control[]
            {
                _lblHotkeysHeader, _btnResetHotkeys,
                _lblHkToggle, _btnHkToggle, _lblHkPreset, _btnHkPreset,
                _lblHkCamera, _btnHkCamera, _lblHkChar, _btnHkChar
            });

            container.Controls.AddRange(new Control[] { cardChar, cardQol, cardHotkeys });
            page.Controls.Add(container);
        }

        private void RebuildDynamicCharacterToggles(GameProfile game)
        {
            _charToggleFlow.SuspendLayout();
            _charToggleFlow.Controls.Clear();

            if (game == null)
            {
                _charToggleFlow.ResumeLayout();
                return;
            }

            CharacterDef ch = game.GetActiveCharacter();
            string chName = ch != null ? ch.Name : "Default";
            _lblCharToggleSub.Text = "[" + game.Name + " · " + chName + "]  " +
                Localization.T("Check any action below to turn it into Toggle Hold (1 tap holds, 2nd tap releases):",
                               "Marca cualquier acción abajo para convertirla en Toggle Hold (1 toque mantiene, 2º suelta):");

            foreach (var act in game.Actions)
            {
                var chk = new CheckBox
                {
                    Text = act.DisplayLabel,
                    ForeColor = TextPrimary,
                    Font = new Font("Segoe UI", 8.8f),
                    Width = 260,
                    Height = 26,
                    Checked = ch != null && ch.ToggleActions.Contains(act.Id)
                };
                ActionDef capAct = act;
                chk.CheckedChanged += (s, e) =>
                {
                    if (_suppressUiEvents || ch == null) return;
                    if (chk.Checked) ch.ToggleActions.Add(capAct.Id);
                    else ch.ToggleActions.Remove(capAct.Id);
                    _engine.ReleaseAllHeldKeys();
                    _engine.RebuildLookupTables();
                    SaveGameProfileSafe(game);
                    RebuildDynamicBindingsGrid(game);
                };
                _charToggleFlow.Controls.Add(chk);
            }

            if (ch != null && ch.SwapActions.Count > 0)
            {
                var swTexts = new List<string>();
                foreach (var sw in ch.SwapActions) swTexts.Add(sw.Item1 + " ⇄ " + sw.Item2);
                _lblCharSwapInfo.ForeColor = AccentAmber;
                _lblCharSwapInfo.Text = Localization.T("Active character swaps: ", "Intercambios activos de este personaje: ") + string.Join(", ", swTexts.ToArray()) +
                    Localization.T(" (editable in profiles/" + Path.GetFileName(game.FilePath) + ")", " (editable en profiles/" + Path.GetFileName(game.FilePath) + ")");
            }
            else
            {
                _lblCharSwapInfo.ForeColor = TextMuted;
                _lblCharSwapInfo.Text = Localization.T(
                    "Tip: Toggle settings are saved directly per-character inside profiles/" + Path.GetFileName(game.FilePath),
                    "Consejo: Los ajustes de Toggle se guardan por personaje dentro de profiles/" + Path.GetFileName(game.FilePath));
            }

            _charToggleFlow.ResumeLayout();
        }

        private void BeginCaptureGlobalHotkey(string slot, Button btn)
        {
            btn.Text = Localization.T("[ Press key... ]", "[ Pulsa tecla... ]");
            btn.BackColor = AccentBlue;
            _engine.StartBindCapture(false, (code, cancelled) => SafeInvoke(() =>
            {
                if (!cancelled && code != InputCode.None)
                {
                    if (slot == "toggle") _config.HotkeyToggleMod = code;
                    else if (slot == "preset") _config.HotkeySwitchPreset = code;
                    else if (slot == "camera") _config.HotkeyToggleCamera = code;
                    else if (slot == "character") _config.HotkeyCycleCharacter = code;
                    SaveSettingsSafe();
                    ApplyLocalization();
                }
                RefreshAllUiState();
            }), true);
        }

        // =====================================================================
        // TAB 4: PROFILE EDITOR & COMMUNITY TOOLS (.ini)
        // =====================================================================
        private void BuildProfileEditorTab(TabPage page)
        {
            // Community Toolbar
            var toolsBar = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = BgSubCard };
            var toolsFlow = new FlowLayoutPanel
            {
                Location = new Point(12, 8),
                Size = new Size(920, 34),
                WrapContents = false,
                BackColor = Color.Transparent
            };

            _btnNewProfile = CreateStyledButton("+ New Game Profile", AccentPurple, 146, 30);
            _btnNewProfile.Click += (s, e) => ShowCreateProfileDialog();

            _btnOpenProfilesDir = CreateStyledButton("Open profiles/", BgInput, 144, 30);
            _btnOpenProfilesDir.Click += (s, e) => OpenProfilesFolder();

            _btnEditInNotepad = CreateStyledButton("Edit .ini", BgInput, 114, 30);
            _btnEditInNotepad.Click += (s, e) => OpenCurrentIniInNotepad();

            _btnReloadProfiles = CreateStyledButton("Reload All", AccentBlue, 96, 30);
            _btnReloadProfiles.Click += (s, e) => ReloadAllProfilesFromDisk();

            _btnImportProfile = CreateStyledButton("Import .ini", BgInput, 96, 30);
            _btnImportProfile.Click += (s, e) => ImportCommunityIni();

            _btnExportProfile = CreateStyledButton("Export .ini", BgInput, 96, 30);
            _btnExportProfile.Click += (s, e) => ExportCurrentIni();

            _btnCheckUpdates = CreateStyledButton("Updates", AccentGreen, 86, 30);
            _btnCheckUpdates.Click += (s, e) => CheckGitHubUpdatesAsync();

            toolsFlow.Controls.AddRange(new Control[]
            {
                _btnNewProfile, _btnOpenProfilesDir, _btnEditInNotepad, _btnReloadProfiles,
                _btnImportProfile, _btnExportProfile, _btnCheckUpdates
            });

            _lblToolsStatus = new Label
            {
                Text = "",
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.3f, FontStyle.Italic),
                Location = new Point(16, 44),
                Size = new Size(900, 20)
            };
            toolsBar.Controls.AddRange(new Control[] { toolsFlow, _lblToolsStatus });

            // Metadata Card for Selected Game
            var metaCard = new Panel { Dock = DockStyle.Top, Height = 114, BackColor = BgCard };
            _lblEdName = new Label { Text = "", ForeColor = TextMuted, Location = new Point(14, 10), AutoSize = true };
            _txtEdName = new TextBox { BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle, Location = new Point(14, 28), Size = new Size(290, 24) };
            _txtEdName.Leave += (s, e) => SaveProfileMetaFromUi();

            _lblEdProcs = new Label { Text = "", ForeColor = TextMuted, Location = new Point(324, 10), AutoSize = true };
            _txtEdProcs = new TextBox { BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle, Location = new Point(324, 28), Size = new Size(570, 24) };
            _txtEdProcs.Leave += (s, e) => SaveProfileMetaFromUi();

            _lblEdCamKeys = new Label { Text = "", ForeColor = TextMuted, Location = new Point(14, 62), AutoSize = true };
            _btnCamUp = CreateStyledButton("Up", BgInput, 114, 26);
            _btnCamUp.Location = new Point(14, 80);
            _btnCamUp.Click += (s, e) => CaptureCameraKey("up", _btnCamUp);

            _btnCamDown = CreateStyledButton("Down", BgInput, 114, 26);
            _btnCamDown.Location = new Point(134, 80);
            _btnCamDown.Click += (s, e) => CaptureCameraKey("down", _btnCamDown);

            _btnCamLeft = CreateStyledButton("Left", BgInput, 114, 26);
            _btnCamLeft.Location = new Point(254, 80);
            _btnCamLeft.Click += (s, e) => CaptureCameraKey("left", _btnCamLeft);

            _btnCamRight = CreateStyledButton("Right", BgInput, 114, 26);
            _btnCamRight.Location = new Point(374, 80);
            _btnCamRight.Click += (s, e) => CaptureCameraKey("right", _btnCamRight);

            _chkEdEnableCam = CreateCheckBox("", 506, 82);
            _chkEdHorizOnly = CreateCheckBox("", 690, 82);
            _chkEdEnableCam.CheckedChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                var g = CurrentGame;
                if (g == null) return;
                g.EnableMouseCamera = _chkEdEnableCam.Checked;
                SaveGameProfileSafe(g);
                RefreshCameraControls();
            };
            _chkEdHorizOnly.CheckedChanged += (s, e) =>
            {
                if (_suppressUiEvents) return;
                var g = CurrentGame;
                if (g == null) return;
                g.HorizontalOnlyCamera = _chkEdHorizOnly.Checked;
                SaveGameProfileSafe(g);
                RefreshCameraControls();
            };

            metaCard.Controls.AddRange(new Control[]
            {
                _lblEdName, _txtEdName, _lblEdProcs, _txtEdProcs,
                _lblEdCamKeys, _btnCamUp, _btnCamDown, _btnCamLeft, _btnCamRight,
                _chkEdEnableCam, _chkEdHorizOnly
            });

            _lblEdTargetKeysSub = new Label { Dock = DockStyle.Top, Height = 26, Text = "", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.4f), TextAlign = ContentAlignment.MiddleLeft, BackColor = BgDark };

            // Quick Add Action Footer
            var addActionBar = new Panel { Dock = DockStyle.Bottom, Height = 44, BackColor = BgCard };
            var lblAddHint = new Label { Text = "ID:", ForeColor = TextMuted, Location = new Point(14, 13), AutoSize = true };
            _txtNewActId = new TextBox { BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle, Location = new Point(38, 10), Size = new Size(140, 24), Text = "SpecialSkill" };
            var lblAddName = new Label { Text = "Label:", ForeColor = TextMuted, Location = new Point(190, 13), AutoSize = true };
            _txtNewActLabel = new TextBox { BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle, Location = new Point(236, 10), Size = new Size(250, 24), Text = "Special Skill" };
            _btnAddAction = CreateStyledButton("+ Add Action", AccentGreen, 130, 26);
            _btnAddAction.Location = new Point(500, 9);
            _btnAddAction.Click += (s, e) => AddActionToCurrentProfile();
            addActionBar.Controls.AddRange(new Control[] { lblAddHint, _txtNewActId, lblAddName, _txtNewActLabel, _btnAddAction });

            _edTargetKeysPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BgDark, Padding = new Padding(10) };

            page.Controls.Add(_edTargetKeysPanel);
            page.Controls.Add(addActionBar);
            page.Controls.Add(_lblEdTargetKeysSub);
            page.Controls.Add(metaCard);
            page.Controls.Add(toolsBar);
        }

        private void SaveProfileMetaFromUi()
        {
            if (_suppressUiEvents) return;
            var g = CurrentGame;
            if (g == null) return;
            string newName = _txtEdName.Text.Trim();
            if (newName.Length > 0) g.Name = newName;
            g.ProcessNames.Clear();
            foreach (string p in _txtEdProcs.Text.Split(','))
            {
                string c = p.Trim();
                if (c.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) c = c.Substring(0, c.Length - 4);
                if (c.Length > 0) g.ProcessNames.Add(c);
            }
            _engine.RebuildLookupTables();
            SaveGameProfileSafe(g);
            PopulateGameDropdown();
        }

        private void CaptureCameraKey(string dir, Button btn)
        {
            var g = CurrentGame;
            if (g == null) return;
            btn.Text = "[ ... ]";
            btn.BackColor = AccentBlue;
            _engine.StartBindCapture(false, (code, cancelled) => SafeInvoke(() =>
            {
                if (!cancelled && code != InputCode.None)
                {
                    if (dir == "up") g.CameraUpKey = code;
                    else if (dir == "down") g.CameraDownKey = code;
                    else if (dir == "left") g.CameraLeftKey = code;
                    else if (dir == "right") g.CameraRightKey = code;
                    SaveGameProfileSafe(g);
                }
                RefreshProfileEditorUi(g);
            }), false);
        }

        private void AddActionToCurrentProfile()
        {
            var g = CurrentGame;
            if (g == null) return;
            string id = Regex.Replace(_txtNewActId.Text.Trim(), @"[^A-Za-z0-9_]", "");
            string label = _txtNewActLabel.Text.Trim();
            if (string.IsNullOrEmpty(id)) return;
            if (string.IsNullOrEmpty(label)) label = id;
            if (g.FindAction(id) != null)
            {
                _lblToolsStatus.ForeColor = AccentAmber;
                _lblToolsStatus.Text = Localization.T("Action ID already exists: " + id, "Ya existe una acción con ID: " + id);
                return;
            }
            g.Actions.Add(new ActionDef(id, label, label, InputCode.None));
            foreach (var p in g.Presets)
                p.Bindings[id] = new ActionBinding(InputCode.None, InputCode.None);
            SaveGameProfileSafe(g);
            _engine.RebuildLookupTables();
            _lastRenderedGameId = "";
            RefreshAllUiState();
            _lblToolsStatus.ForeColor = AccentGreen;
            _lblToolsStatus.Text = Localization.T("Added action '" + label + "' to " + g.Name, "Acción '" + label + "' añadida a " + g.Name);
        }

        private void RefreshProfileEditorUi(GameProfile g)
        {
            if (g == null) return;
            _suppressUiEvents = true;
            _txtEdName.Text = g.Name;
            _txtEdProcs.Text = string.Join(", ", g.ProcessNames.ToArray());
            _btnCamUp.Text = "↑ " + ModConfig.GetInputLabel(g.CameraUpKey);
            _btnCamUp.BackColor = BgInput;
            _btnCamDown.Text = "↓ " + ModConfig.GetInputLabel(g.CameraDownKey);
            _btnCamDown.BackColor = BgInput;
            _btnCamLeft.Text = "← " + ModConfig.GetInputLabel(g.CameraLeftKey);
            _btnCamLeft.BackColor = BgInput;
            _btnCamRight.Text = "→ " + ModConfig.GetInputLabel(g.CameraRightKey);
            _btnCamRight.BackColor = BgInput;
            _chkEdEnableCam.Checked = g.EnableMouseCamera;
            _chkEdHorizOnly.Checked = g.HorizontalOnlyCamera;
            _suppressUiEvents = false;

            _edTargetKeysPanel.SuspendLayout();
            _edTargetKeysPanel.Controls.Clear();
            int rowWidth = Math.Max(780, _edTargetKeysPanel.ClientSize.Width - 30);
            int y = 4;
            foreach (var act in g.Actions)
            {
                var row = new Panel { Location = new Point(8, y), Size = new Size(rowWidth, 34), BackColor = BgCard, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                var lbl = new Label { Text = act.DisplayLabel + "  (" + act.Id + ")", ForeColor = TextPrimary, Location = new Point(12, 7), Size = new Size(340, 22) };
                var btnKey = CreateStyledButton(ModConfig.GetInputLabel(act.TargetKey), BgInput, 200, 26);
                btnKey.Location = new Point(360, 4);
                ActionDef capAct = act;
                btnKey.Click += (s, e) =>
                {
                    btnKey.Text = Localization.T("[ Press key or mouse... ]", "[ Pulsa tecla o ratón... ]");
                    btnKey.BackColor = AccentBlue;
                    _engine.StartBindCapture(true, (code, cancelled) => SafeInvoke(() =>
                    {
                        if (!cancelled)
                        {
                            capAct.TargetKey = code;
                            SaveGameProfileSafe(g);
                            _engine.RebuildLookupTables();
                        }
                        RefreshProfileEditorUi(g);
                        RebuildDynamicBindingsGrid(g);
                    }), false);
                };

                string scanText = "—";
                if (ModConfig.IsKeyboardCode(act.TargetKey))
                {
                    bool ext;
                    ushort scan = NativeInput.GetScanCode((ushort)act.TargetKey, out ext);
                    if (scan != 0) scanText = string.Format("DirectInput ScanCode: 0x{0:X2}", scan);
                }
                else if (ModConfig.IsMouseCode(act.TargetKey))
                {
                    scanText = Localization.T("Native Mouse Button", "Botón de Ratón Nativo");
                }
                var lblScan = new Label { Text = scanText, ForeColor = TextMuted, Font = new Font("Consolas", 8.4f), Location = new Point(575, 8), AutoSize = true };

                row.Controls.AddRange(new Control[] { lbl, btnKey, lblScan });
                _edTargetKeysPanel.Controls.Add(row);
                y += 38;
            }
            _edTargetKeysPanel.ResumeLayout();
        }

        private void ShowCreateProfileDialog()
        {
            using (var dlg = new Form())
            {
                dlg.Text = Localization.T("Create New Game Profile (.ini)", "Crear Nuevo Perfil de Juego (.ini)");
                dlg.Size = new Size(460, 290);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = BgDark;
                dlg.ForeColor = TextPrimary;

                var lbl1 = new Label { Text = Localization.T("Game Name (e.g. God Hand, Darksiders, Hi-Fi RUSH):", "Nombre del Juego (ej. God Hand, Darksiders, Hi-Fi RUSH):"), Location = new Point(16, 16), AutoSize = true };
                var txtName = new TextBox { BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle, Location = new Point(16, 38), Size = new Size(410, 24), Text = "My Hack & Slash Game" };

                var lbl2 = new Label { Text = Localization.T("Process .exe name (check Task Manager, without .exe):", "Nombre del proceso .exe (en Admin. Tareas, sin .exe):"), Location = new Point(16, 74), AutoSize = true };
                var txtProc = new TextBox { BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle, Location = new Point(16, 96), Size = new Size(410, 24), Text = "MyGame" };

                var lbl3 = new Label { Text = Localization.T("Characters (comma-separated, e.g. Hero, Rival):", "Personajes (separados por coma, ej. Protagonista, Rival):"), Location = new Point(16, 132), AutoSize = true };
                var txtChars = new TextBox { BackColor = BgInput, ForeColor = TextPrimary, BorderStyle = BorderStyle.FixedSingle, Location = new Point(16, 154), Size = new Size(410, 24), Text = "Default" };

                var chkCam = CreateCheckBox(Localization.T("Enable mouse-to-arrow camera for this game", "Activar cámara de ratón a flechas en este juego"), 16, 188);
                chkCam.Checked = true;

                var btnCreate = CreateStyledButton(Localization.T("Create Profile", "Crear Perfil"), AccentGreen, 130, 32);
                btnCreate.Location = new Point(296, 214);
                btnCreate.DialogResult = DialogResult.OK;

                var btnCancel = CreateStyledButton(Localization.T("Cancel", "Cancelar"), BgInput, 100, 32);
                btnCancel.Location = new Point(188, 214);
                btnCancel.DialogResult = DialogResult.Cancel;

                dlg.Controls.AddRange(new Control[] { lbl1, txtName, lbl2, txtProc, lbl3, txtChars, chkCam, btnCreate, btnCancel });
                dlg.AcceptButton = btnCreate;
                dlg.CancelButton = btnCancel;

                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string name = txtName.Text.Trim();
                if (string.IsNullOrEmpty(name)) return;
                string slug = SanitizeFileSlug(name);
                if (string.IsNullOrEmpty(slug)) slug = "custom_game";

                var gp = new GameProfile
                {
                    Id = slug,
                    Name = name,
                    Author = Environment.UserName,
                    NotesEn = "Custom community profile for " + name + ". Edit bindings here or in Notepad!",
                    NotesEs = "Perfil personalizado para " + name + ". ¡Edita controles aquí o en el Bloc de Notas!",
                    EnableMouseCamera = chkCam.Checked,
                    HorizontalOnlyCamera = false,
                    FilePath = Path.Combine(_profilesDir, slug + ".ini")
                };

                foreach (string p in txtProc.Text.Split(','))
                {
                    string c = p.Trim();
                    if (c.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) c = c.Substring(0, c.Length - 4);
                    if (c.Length > 0) gp.ProcessNames.Add(c);
                }

                // Starter Hack & Slash action skeleton
                gp.Actions.Add(new ActionDef("LightAttack", "Light Attack", "Ataque Ligero", InputCode.J));
                gp.Actions.Add(new ActionDef("HeavyAttack", "Heavy / Special", "Ataque Pesado / Especial", InputCode.K));
                gp.Actions.Add(new ActionDef("Ranged", "Shoot / Ranged", "Disparo / Distancia", InputCode.L));
                gp.Actions.Add(new ActionDef("Dodge", "Dodge / Dash", "Esquivar / Dash", InputCode.LShift));
                gp.Actions.Add(new ActionDef("Jump", "Jump", "Saltar", InputCode.Space));
                gp.Actions.Add(new ActionDef("LockOn", "Lock-On", "Fijar Objetivo", InputCode.Tab));
                gp.Actions.Add(new ActionDef("Special", "Super / Rage Mode", "Super / Modo Furia", InputCode.F));

                var p1 = new PresetDef("ActionKBM", "Modern Action KBM", "Acción KBM Moderna");
                p1.Bindings["LightAttack"] = new ActionBinding(InputCode.MouseLeft);
                p1.Bindings["HeavyAttack"] = new ActionBinding(InputCode.MouseRight);
                p1.Bindings["Ranged"] = new ActionBinding(InputCode.MouseX1, InputCode.Q);
                p1.Bindings["Dodge"] = new ActionBinding(InputCode.LShift, InputCode.MouseX2);
                p1.Bindings["Jump"] = new ActionBinding(InputCode.Space);
                p1.Bindings["LockOn"] = new ActionBinding(InputCode.Tab, InputCode.MouseMiddle);
                p1.Bindings["Special"] = new ActionBinding(InputCode.F);
                gp.Presets.Add(p1);
                gp.DefaultPresetId = p1.Id;
                gp.ActivePresetId = p1.Id;

                foreach (string cRaw in txtChars.Text.Split(','))
                {
                    string cn = cRaw.Trim();
                    if (cn.Length == 0) continue;
                    string cid = SanitizeFileSlug(cn);
                    if (string.IsNullOrEmpty(cid)) cid = "Char";
                    gp.Characters.Add(new CharacterDef(cid, cn) { HintEn = "Custom character", HintEs = "Personaje personalizado" });
                }
                if (gp.Characters.Count == 0)
                    gp.Characters.Add(new CharacterDef("Default", "Default"));
                gp.DefaultCharacterId = gp.Characters[0].Id;
                gp.ActiveCharacterId = gp.Characters[0].Id;

                SaveGameProfileSafe(gp);
                ReloadAllProfilesFromDisk(gp.Id);
            }
        }

        private void OpenProfilesFolder()
        {
            try
            {
                if (!Directory.Exists(_profilesDir)) Directory.CreateDirectory(_profilesDir);
                Process.Start(new ProcessStartInfo { FileName = _profilesDir, UseShellExecute = true });
            }
            catch { }
        }

        private void OpenCurrentIniInNotepad()
        {
            var g = CurrentGame;
            if (g == null || string.IsNullOrEmpty(g.FilePath) || !File.Exists(g.FilePath)) return;
            try
            {
                Process.Start(new ProcessStartInfo { FileName = "notepad.exe", Arguments = "\"" + g.FilePath + "\"", UseShellExecute = true });
            }
            catch { }
        }

        private void ExportCurrentIni()
        {
            var g = CurrentGame;
            if (g == null) return;
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = Localization.T("Export Game Profile (.ini)", "Exportar Perfil de Juego (.ini)");
                sfd.Filter = "AnderDracoKBM Profile (*.ini)|*.ini";
                sfd.FileName = SanitizeFileSlug(g.Id) + ".ini";
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        g.SaveToIni(sfd.FileName);
                        _lblToolsStatus.ForeColor = AccentGreen;
                        _lblToolsStatus.Text = Localization.T("Exported: " + Path.GetFileName(sfd.FileName), "Exportado: " + Path.GetFileName(sfd.FileName));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "AnderDracoKBM", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ImportCommunityIni()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = Localization.T("Import Community Game Profile (.ini)", "Importar Perfil Comunitario (.ini)");
                ofd.Filter = "AnderDracoKBM Profile (*.ini)|*.ini";
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        GameProfile parsed = GameProfile.LoadFromIni(ofd.FileName);
                        if (parsed == null || parsed.Actions.Count == 0)
                            throw new Exception(Localization.T("Invalid profile: no [Actions] found.", "Perfil inválido: no tiene sección [Actions]."));

                        if (!Directory.Exists(_profilesDir)) Directory.CreateDirectory(_profilesDir);
                        string destName = Path.GetFileName(ofd.FileName);
                        if (destName.StartsWith("_")) destName = destName.TrimStart('_');
                        string destPath = Path.Combine(_profilesDir, destName);
                        File.Copy(ofd.FileName, destPath, true);

                        ReloadAllProfilesFromDisk(parsed.Id);
                        _lblToolsStatus.ForeColor = AccentGreen;
                        _lblToolsStatus.Text = Localization.T("Imported profile: " + parsed.Name, "Perfil importado: " + parsed.Name);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(ex.Message, "AnderDracoKBM", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void CheckGitHubUpdatesAsync()
        {
            _btnCheckUpdates.Enabled = false;
            _lblToolsStatus.ForeColor = TextMuted;
            _lblToolsStatus.Text = Localization.T("Checking GitHub releases...", "Buscando actualizaciones en GitHub...");

            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
                    var req = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/aanderdc/dmc-kbm-mod/releases/latest");
                    req.UserAgent = "AnderDracoKBM/" + ModConfig.CurrentVersion;
                    req.Timeout = 7000;
                    string json;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream()))
                        json = sr.ReadToEnd();

                    var m = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([^\"]+)\"");
                    string latest = m.Success ? m.Groups[1].Value.Trim() : "";

                    SafeInvoke(() =>
                    {
                        _btnCheckUpdates.Enabled = true;
                        if (string.IsNullOrEmpty(latest))
                        {
                            _lblToolsStatus.ForeColor = AccentAmber;
                            _lblToolsStatus.Text = Localization.T("Could not read release version.", "No se pudo leer la versión.");
                            return;
                        }
                        if (IsNewerVersion(latest, ModConfig.CurrentVersion))
                        {
                            _lblToolsStatus.ForeColor = AccentGreen;
                            _lblToolsStatus.Text = Localization.T("New version available: v" + latest + "!", "¡Nueva versión disponible: v" + latest + "!");
                            var ans = MessageBox.Show(
                                Localization.T("AnderDracoKBM v" + latest + " is available on GitHub! Open download page?",
                                               "¡AnderDracoKBM v" + latest + " está disponible en GitHub! ¿Abrir página de descarga?"),
                                "AnderDracoKBM", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                            if (ans == DialogResult.Yes)
                            {
                                try { Process.Start(new ProcessStartInfo { FileName = "https://github.com/aanderdc/dmc-kbm-mod/releases/latest", UseShellExecute = true }); } catch { }
                            }
                        }
                        else
                        {
                            _lblToolsStatus.ForeColor = AccentGreen;
                            _lblToolsStatus.Text = Localization.T("Up to date (v" + ModConfig.CurrentVersion + ")", "Actualizado (v" + ModConfig.CurrentVersion + ")");
                        }
                    });
                }
                catch
                {
                    SafeInvoke(() =>
                    {
                        _btnCheckUpdates.Enabled = true;
                        _lblToolsStatus.ForeColor = AccentCrimsonHover;
                        _lblToolsStatus.Text = Localization.T("Could not reach GitHub", "Sin conexión con GitHub");
                    });
                }
            });
        }

        public static bool IsNewerVersion(string candidate, string current)
        {
            try { return new Version(candidate) > new Version(current); }
            catch { return false; }
        }

        // =====================================================================
        // TAB 5: LIVE TESTER
        // =====================================================================
        private void BuildTesterTab(TabPage page)
        {
            var topPanel = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = BgCard };

            _btnToggleTestMode = CreateStyledButton("", AccentCrimson, 220, 34);
            _btnToggleTestMode.Location = new Point(14, 10);
            _btnToggleTestMode.Click += (s, e) => SetTestMode(!_engine.TestModeActive);

            _lblSimProfile = new Label { Text = "", ForeColor = TextMuted, Location = new Point(250, 18), AutoSize = true };
            _lblSimProfileVal = new Label { Text = "", ForeColor = AccentAmber, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Location = new Point(358, 17), AutoSize = true };

            _btnClearLog = CreateStyledButton("", BgInput, 100, 32);
            _btnClearLog.Location = new Point(790, 11);
            topPanel.Resize += (s, e) => { _btnClearLog.Left = Math.Max(680, topPanel.ClientSize.Width - _btnClearLog.Width - 14); };
            _btnClearLog.Click += (s, e) => _lstTelemetry.Items.Clear();

            topPanel.Controls.AddRange(new Control[] { _btnToggleTestMode, _lblSimProfile, _lblSimProfileVal, _btnClearLog });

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
            var g = CurrentGame;
            _engine.TestModeProfile = g;
            _engine.TestModeActive = active;
            UpdateTestCanvasBounds();
            _btnToggleTestMode.Text = active ? Localization.T("■ Stop Test Mode", "■ Detener Modo Prueba") : Localization.T("▶ Start Local Test Mode", "▶ Activar Modo Prueba Local");
            _btnToggleTestMode.BackColor = active ? AccentGreen : AccentCrimson;
            if (active && g != null)
            {
                var p = g.GetEffectivePreset();
                var ch = g.GetActiveCharacter();
                _lstTelemetry.Items.Insert(0, "--- " + Localization.T("Test Mode ACTIVE", "Modo Prueba ACTIVADO") + " [" + g.Name + " · " + (p != null ? p.DisplayLabel : "") + " · " + (ch != null ? ch.Name : "") + "] ---");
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
            int radius = 88;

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

        // =====================================================================
        // GLOBAL UI SYNCHRONIZATION
        // =====================================================================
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
                _lblStatusText.Text = Localization.T("ACTIVE in ", "ACTIVO en ") + _engine.ActiveGame.Name + " (" + _engine.ActiveProcessName + ".exe)";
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
                    "Waiting — Listening for " + _config.Games.Count + " game profiles in profiles/*.ini",
                    "En espera — Escuchando " + _config.Games.Count + " perfiles de juegos en profiles/*.ini");
                _btnMasterToggle.Text = Localization.T("MOD: ACTIVE", "MOD: ACTIVO") + " (" + hkMod + ")";
                _btnMasterToggle.BackColor = AccentGreen;
            }

            _lblProfileCountBadge.Text = "✓ " + _config.Games.Count + Localization.T(" profiles loaded", " perfiles cargados");

            GameProfile g = CurrentGame;
            if (g != null)
            {
                _engine.TestModeProfile = g;
                RefreshDynamicPresetAndCharacterBar(g);

                bool gameChanged = !_lastRenderedGameId.Equals(g.Id, StringComparison.OrdinalIgnoreCase);
                _lastRenderedGameId = g.Id;

                RebuildDynamicBindingsGrid(g);
                RebuildDynamicCharacterToggles(g);
                if (gameChanged)
                    RefreshProfileEditorUi(g);

                _lblSimProfileVal.Text = g.Name + (g.GetActiveCharacter() != null ? " (" + g.GetActiveCharacter().Name + ")" : "");
            }

            RefreshCameraControls();
            RefreshHotkeysAndQolUi();
            RefreshTrayMenu();
        }

        private void RefreshDynamicPresetAndCharacterBar(GameProfile g)
        {
            PresetDef effPreset = g.GetEffectivePreset();

            // Dynamic Presets UI (2-3 buttons when <= 3, ComboBox when > 3)
            if (g.Presets.Count <= 3)
            {
                _cmbPresetOverflow.Visible = false;
                _presetButtonsPanel.Visible = true;
                _presetButtonsPanel.SuspendLayout();
                _presetButtonsPanel.Controls.Clear();
                int btnW = g.Presets.Count == 1 ? 300 : (g.Presets.Count == 2 ? 248 : 165);
                foreach (var pr in g.Presets)
                {
                    bool isActive = effPreset != null && pr.Id.Equals(effPreset.Id, StringComparison.OrdinalIgnoreCase);
                    var btn = CreateStyledButton(pr.DisplayLabel, isActive ? AccentCrimson : BgInput, btnW, 32);
                    btn.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
                    btn.UseMnemonic = false;
                    btn.Margin = new Padding(0, 0, 8, 0);
                    btn.FlatAppearance.BorderColor = isActive ? AccentCrimsonHover : BorderColor;
                    PresetDef capPr = pr;
                    btn.Click += (s, e) =>
                    {
                        var ch = g.GetActiveCharacter();
                        if (ch != null) ch.ForcePresetId = "";
                        _engine.SetPresetForGame(g, capPr.Id, false);
                        SaveGameProfileSafe(g);
                    };
                    _presetButtonsPanel.Controls.Add(btn);
                }
                _presetButtonsPanel.ResumeLayout();
            }
            else
            {
                _presetButtonsPanel.Visible = false;
                _cmbPresetOverflow.Visible = true;
                _suppressUiEvents = true;
                _cmbPresetOverflow.Items.Clear();
                int selP = 0;
                for (int i = 0; i < g.Presets.Count; i++)
                {
                    _cmbPresetOverflow.Items.Add(g.Presets[i].DisplayLabel);
                    if (effPreset != null && g.Presets[i].Id.Equals(effPreset.Id, StringComparison.OrdinalIgnoreCase))
                        selP = i;
                }
                if (_cmbPresetOverflow.Items.Count > 0) _cmbPresetOverflow.SelectedIndex = selP;
                _suppressUiEvents = false;
            }

            // Dynamic Characters Dropdown
            _suppressUiEvents = true;
            _cmbCharacter.Items.Clear();
            CharacterDef activeChar = g.GetActiveCharacter();
            int selChar = 0;
            for (int i = 0; i < g.Characters.Count; i++)
            {
                _cmbCharacter.Items.Add(g.Characters[i].Name);
                if (activeChar != null && g.Characters[i].Id.Equals(activeChar.Id, StringComparison.OrdinalIgnoreCase))
                    selChar = i;
            }
            if (_cmbCharacter.Items.Count > 0) _cmbCharacter.SelectedIndex = selChar;
            _suppressUiEvents = false;

            _lblCharHint.Text = activeChar != null ? activeChar.DisplayHint : "";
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

            var g = CurrentGame;
            if (g != null)
            {
                _lblCamGameHeader.Text = Localization.T("PER-GAME CAMERA SETTING: ", "CÁMARA PARA ESTE JUEGO: ") + g.Name.ToUpperInvariant();
                _chkCamGameEnable.Checked = g.EnableMouseCamera;
                _chkCamGameHoriz.Checked = g.HorizontalOnlyCamera;
            }

            _trkSensX.Value = Clamp((int)Math.Round(_config.MouseSensitivityX * 100), _trkSensX.Minimum, _trkSensX.Maximum);
            _trkSensY.Value = Clamp((int)Math.Round(_config.MouseSensitivityY * 100), _trkSensY.Minimum, _trkSensY.Maximum);
            _trkDeadzone.Value = Clamp(_config.MouseDeadzone, _trkDeadzone.Minimum, _trkDeadzone.Maximum);
            _trkReleaseMs.Value = Clamp(_config.CameraReleaseDelayMs, _trkReleaseMs.Minimum, _trkReleaseMs.Maximum);
            _trkWheelMs.Value = Clamp(_config.WheelPulseMs, _trkWheelMs.Minimum, _trkWheelMs.Maximum);
            _suppressUiEvents = false;
            UpdateCameraValueLabels();
        }

        private void RefreshHotkeysAndQolUi()
        {
            _suppressUiEvents = true;
            _chkAutoPauseEsc.Checked = _config.AutoPauseOnEsc;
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
            _trayCyclePresetItem = new ToolStripMenuItem("", null, (s, e) => { var g = _engine.GetCurrentContextGame(); _engine.CyclePresetForGame(g, true); SaveGameProfileSafe(g); });
            _trayCycleCharItem = new ToolStripMenuItem("", null, (s, e) => { var g = _engine.GetCurrentContextGame(); _engine.CycleCharacterForGame(g, true); SaveGameProfileSafe(g); });
            _trayCameraItem = new ToolStripMenuItem("", null, (s, e) => { _engine.ToggleMouseCamera(true); SaveSettingsSafe(); });
            _trayOpenItem = new ToolStripMenuItem("", null, (s, e) => RestoreFromTray());
            _trayExitItem = new ToolStripMenuItem("", null, (s, e) => Close());

            menu.Items.Add(_trayToggleItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_trayCyclePresetItem);
            menu.Items.Add(_trayCycleCharItem);
            menu.Items.Add(_trayCameraItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_trayOpenItem);
            menu.Items.Add(_trayExitItem);

            _trayIcon = new NotifyIcon { Icon = Icon, Text = "AnderDracoKBM", Visible = true, ContextMenuStrip = menu };
            _trayIcon.DoubleClick += (s, e) => RestoreFromTray();
        }

        private void RefreshTrayMenu()
        {
            if (_trayToggleItem == null) return;
            _trayToggleItem.Checked = _engine.ModEnabled;
            _trayCameraItem.Checked = _config.MouseCameraMasterEnabled;
            var g = CurrentGame;
            string gName = g != null ? g.Name : "AnderDracoKBM";
            string chName = (g != null && g.GetActiveCharacter() != null) ? g.GetActiveCharacter().Name : "";
            string trayText = "AnderDracoKBM — " + (_engine.ModEnabled ? gName + (chName.Length > 0 ? " / " + chName : "") : Localization.T("Paused", "Pausado"));
            if (trayText.Length > 63) trayText = trayText.Substring(0, 60) + "...";
            _trayIcon.Text = trayText;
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
                SaveSettingsSafe();
                Process.Start(new ProcessStartInfo { FileName = Application.ExecutablePath, UseShellExecute = true, Verb = "runas" });
                Close();
            }
            catch { }
        }

        private void AddSliderRow(Panel parent, int y, int min, int max, out Label lbl, out TrackBar track, out Label valLabel)
        {
            lbl = new Label { Text = "", ForeColor = TextPrimary, Font = new Font("Segoe UI", 9.2f), Location = new Point(16, y + 6), Size = new Size(290, 24) };
            track = new TrackBar { Minimum = min, Maximum = max, TickStyle = TickStyle.None, Location = new Point(312, y), Size = new Size(430, 36), BackColor = BgCard };
            valLabel = new Label { Text = "", ForeColor = AccentCrimsonHover, Font = new Font("Segoe UI", 9.2f, FontStyle.Bold), Location = new Point(756, y + 6), Size = new Size(95, 24) };
            parent.Controls.AddRange(new Control[] { lbl, track, valLabel });
        }

        private static string SanitizeFileSlug(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "custom";
            string s = Regex.Replace(raw.ToLowerInvariant(), @"[^a-z0-9]+", "_").Trim('_');
            return s.Length > 0 ? s : "custom";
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
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = BorderColor;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private static CheckBox CreateCheckBox(string text, int x, int y)
        {
            return new CheckBox { Text = text, ForeColor = TextPrimary, Font = new Font("Segoe UI", 8.9f), AutoSize = true, Location = new Point(x, y) };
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
                    g.DrawString("A", f, w, new RectangleF(0, 0, 32, 32), sf);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }
    }
}
