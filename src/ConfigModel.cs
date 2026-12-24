using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace DmcKbmMod
{
    public enum InputCode
    {
        None = 0,

        MouseLeft = 1001,
        MouseRight = 1002,
        MouseMiddle = 1003,
        MouseX1 = 1004,
        MouseX2 = 1005,
        MouseWheelUp = 1006,
        MouseWheelDown = 1007,

        Backspace = 0x08,
        Tab = 0x09,
        Enter = 0x0D,
        Pause = 0x13,
        CapsLock = 0x14,
        Escape = 0x1B,
        Space = 0x20,
        PageUp = 0x21,
        PageDown = 0x22,
        End = 0x23,
        Home = 0x24,
        Left = 0x25,
        Up = 0x26,
        Right = 0x27,
        Down = 0x28,
        Insert = 0x2D,
        Delete = 0x2E,

        D0 = 0x30, D1 = 0x31, D2 = 0x32, D3 = 0x33, D4 = 0x34,
        D5 = 0x35, D6 = 0x36, D7 = 0x37, D8 = 0x38, D9 = 0x39,

        A = 0x41, B = 0x42, C = 0x43, D = 0x44, E = 0x45, F = 0x46, G = 0x47,
        H = 0x48, I = 0x49, J = 0x4A, K = 0x4B, L = 0x4C, M = 0x4D, N = 0x4E,
        O = 0x4F, P = 0x50, Q = 0x51, R = 0x52, S = 0x53, T = 0x54, U = 0x55,
        V = 0x56, W = 0x57, X = 0x58, Y = 0x59, Z = 0x5A,

        Num0 = 0x60, Num1 = 0x61, Num2 = 0x62, Num3 = 0x63, Num4 = 0x64,
        Num5 = 0x65, Num6 = 0x66, Num7 = 0x67, Num8 = 0x68, Num9 = 0x69,

        F1 = 0x70, F2 = 0x71, F3 = 0x72, F4 = 0x73, F5 = 0x74, F6 = 0x75,
        F7 = 0x76, F8 = 0x77, F9 = 0x78, F10 = 0x79, F11 = 0x7A, F12 = 0x7B,

        LShift = 0xA0, RShift = 0xA1,
        LCtrl = 0xA2, RCtrl = 0xA3,
        LAlt = 0xA4, RAlt = 0xA5
    }

    public class ActionBinding
    {
        public InputCode Primary { get; set; }
        public InputCode Secondary { get; set; }

        public ActionBinding(InputCode primary = InputCode.None, InputCode secondary = InputCode.None)
        {
            Primary = primary;
            Secondary = secondary;
        }

        public ActionBinding Clone()
        {
            return new ActionBinding(Primary, Secondary);
        }
    }

    // Fully dynamic action definition loaded from profiles/<game>.ini
    public class ActionDef
    {
        public string Id { get; set; }
        public string LabelEn { get; set; }
        public string LabelEs { get; set; }
        public InputCode TargetKey { get; set; }

        public string DisplayLabel { get { return Localization.T(LabelEn, LabelEs); } }

        public ActionDef(string id, string en, string es, InputCode target)
        {
            Id = id;
            LabelEn = en;
            LabelEs = string.IsNullOrEmpty(es) ? en : es;
            TargetKey = target;
        }
    }

    // Dynamic preset definition per game (supports 1, 2, or N presets!)
    public class PresetDef
    {
        public string Id { get; set; }
        public string LabelEn { get; set; }
        public string LabelEs { get; set; }
        public Dictionary<string, ActionBinding> Bindings { get; set; }

        public string DisplayLabel { get { return Localization.T(LabelEn, LabelEs); } }

        public PresetDef(string id, string en, string es)
        {
            Id = id;
            LabelEn = en;
            LabelEs = string.IsNullOrEmpty(es) ? en : es;
            Bindings = new Dictionary<string, ActionBinding>(StringComparer.OrdinalIgnoreCase);
        }
    }

    // Dynamic character definition per game
    public class CharacterDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string HintEn { get; set; }
        public string HintEs { get; set; }
        public string ForcePresetId { get; set; }
        public HashSet<string> ToggleActions { get; set; }
        public List<Tuple<string, string>> SwapActions { get; set; }
        public Dictionary<string, ActionBinding> Overrides { get; set; }

        public string DisplayHint { get { return Localization.T(HintEn, HintEs); } }

        public CharacterDef(string id, string name)
        {
            Id = id;
            Name = name;
            HintEn = "";
            HintEs = "";
            ForcePresetId = "";
            ToggleActions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            SwapActions = new List<Tuple<string, string>>();
            Overrides = new Dictionary<string, ActionBinding>(StringComparer.OrdinalIgnoreCase);
        }
    }

    // Complete self-contained game profile loaded from profiles/<id>.ini
    public class GameProfile
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Author { get; set; }
        public string NotesEn { get; set; }
        public string NotesEs { get; set; }
        public string FilePath { get; set; }

        public List<string> ProcessNames { get; set; }
        public bool EnableMouseCamera { get; set; }
        public bool HorizontalOnlyCamera { get; set; }

        public InputCode CameraUpKey { get; set; }
        public InputCode CameraDownKey { get; set; }
        public InputCode CameraLeftKey { get; set; }
        public InputCode CameraRightKey { get; set; }

        public string DefaultPresetId { get; set; }
        public string DefaultCharacterId { get; set; }
        public string ActivePresetId { get; set; }
        public string ActiveCharacterId { get; set; }

        public List<ActionDef> Actions { get; set; }
        public List<PresetDef> Presets { get; set; }
        public List<CharacterDef> Characters { get; set; }

        public string DisplayNotes { get { return Localization.T(NotesEn, NotesEs); } }

        public GameProfile()
        {
            Id = "custom";
            Name = "Custom Game";
            Author = "Community";
            NotesEn = "";
            NotesEs = "";
            FilePath = "";
            ProcessNames = new List<string>();
            EnableMouseCamera = true;
            HorizontalOnlyCamera = false;
            CameraUpKey = InputCode.Up;
            CameraDownKey = InputCode.Down;
            CameraLeftKey = InputCode.Left;
            CameraRightKey = InputCode.Right;
            DefaultPresetId = "";
            DefaultCharacterId = "";
            ActivePresetId = "";
            ActiveCharacterId = "";
            Actions = new List<ActionDef>();
            Presets = new List<PresetDef>();
            Characters = new List<CharacterDef>();
        }

        public ActionDef FindAction(string actionId)
        {
            if (string.IsNullOrEmpty(actionId)) return null;
            for (int i = 0; i < Actions.Count; i++)
                if (Actions[i].Id.Equals(actionId, StringComparison.OrdinalIgnoreCase))
                    return Actions[i];
            return null;
        }

        public PresetDef FindPreset(string presetId)
        {
            if (Presets.Count == 0) return null;
            if (!string.IsNullOrEmpty(presetId))
            {
                for (int i = 0; i < Presets.Count; i++)
                    if (Presets[i].Id.Equals(presetId, StringComparison.OrdinalIgnoreCase))
                        return Presets[i];
            }
            return Presets[0];
        }

        public CharacterDef FindCharacter(string charId)
        {
            if (Characters.Count == 0) return null;
            if (!string.IsNullOrEmpty(charId))
            {
                for (int i = 0; i < Characters.Count; i++)
                    if (Characters[i].Id.Equals(charId, StringComparison.OrdinalIgnoreCase))
                        return Characters[i];
            }
            return Characters[0];
        }

        public CharacterDef GetActiveCharacter()
        {
            return FindCharacter(!string.IsNullOrEmpty(ActiveCharacterId) ? ActiveCharacterId : DefaultCharacterId);
        }

        public PresetDef GetEffectivePreset()
        {
            CharacterDef ch = GetActiveCharacter();
            if (ch != null && !string.IsNullOrEmpty(ch.ForcePresetId))
            {
                PresetDef forced = FindPreset(ch.ForcePresetId);
                if (forced != null) return forced;
            }
            return FindPreset(!string.IsNullOrEmpty(ActivePresetId) ? ActivePresetId : DefaultPresetId);
        }

        // Load a game profile from a community .ini file
        public static GameProfile LoadFromIni(string path)
        {
            var gp = new GameProfile { FilePath = path };
            string fileId = Path.GetFileNameWithoutExtension(path);
            gp.Id = fileId;
            gp.Name = fileId;

            string section = "";
            PresetDef curPreset = null;
            CharacterDef curChar = null;

            foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
                    continue;

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    section = line.Substring(1, line.Length - 2).Trim();
                    curPreset = null;
                    curChar = null;

                    if (section.StartsWith("Preset.", StringComparison.OrdinalIgnoreCase))
                    {
                        string pid = section.Substring(7).Trim();
                        curPreset = gp.FindPreset(pid);
                        if (curPreset == null || !curPreset.Id.Equals(pid, StringComparison.OrdinalIgnoreCase))
                        {
                            curPreset = new PresetDef(pid, pid, pid);
                            gp.Presets.Add(curPreset);
                        }
                    }
                    else if (section.StartsWith("Character.", StringComparison.OrdinalIgnoreCase))
                    {
                        string cid = section.Substring(10).Trim();
                        curChar = gp.FindCharacter(cid);
                        if (curChar == null || !curChar.Id.Equals(cid, StringComparison.OrdinalIgnoreCase))
                        {
                            curChar = new CharacterDef(cid, cid);
                            gp.Characters.Add(curChar);
                        }
                    }
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1).Trim();

                if (section.Equals("Game", StringComparison.OrdinalIgnoreCase))
                {
                    if (key.Equals("Id", StringComparison.OrdinalIgnoreCase)) gp.Id = val;
                    else if (key.Equals("Name", StringComparison.OrdinalIgnoreCase)) gp.Name = val;
                    else if (key.Equals("Author", StringComparison.OrdinalIgnoreCase)) gp.Author = val;
                    else if (key.Equals("Notes", StringComparison.OrdinalIgnoreCase))
                    {
                        string[] np = val.Split('|');
                        gp.NotesEn = np[0].Trim();
                        gp.NotesEs = np.Length > 1 ? np[1].Trim() : gp.NotesEn;
                    }
                    else if (key.Equals("Processes", StringComparison.OrdinalIgnoreCase))
                    {
                        gp.ProcessNames.Clear();
                        foreach (string p in val.Split(','))
                        {
                            string c = p.Trim();
                            if (c.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                                c = c.Substring(0, c.Length - 4);
                            if (c.Length > 0) gp.ProcessNames.Add(c);
                        }
                    }
                    else if (key.Equals("EnableMouseCamera", StringComparison.OrdinalIgnoreCase))
                        gp.EnableMouseCamera = ModConfig.ParseBool(val, gp.EnableMouseCamera);
                    else if (key.Equals("HorizontalOnlyCamera", StringComparison.OrdinalIgnoreCase))
                        gp.HorizontalOnlyCamera = ModConfig.ParseBool(val, gp.HorizontalOnlyCamera);
                    else if (key.Equals("DefaultPreset", StringComparison.OrdinalIgnoreCase))
                        gp.DefaultPresetId = val;
                    else if (key.Equals("DefaultCharacter", StringComparison.OrdinalIgnoreCase))
                        gp.DefaultCharacterId = val;
                    else if (key.Equals("CameraKeys", StringComparison.OrdinalIgnoreCase))
                    {
                        string[] ck = val.Split(',');
                        if (ck.Length >= 4)
                        {
                            gp.CameraUpKey = ModConfig.ParseInputCode(ck[0]);
                            gp.CameraDownKey = ModConfig.ParseInputCode(ck[1]);
                            gp.CameraLeftKey = ModConfig.ParseInputCode(ck[2]);
                            gp.CameraRightKey = ModConfig.ParseInputCode(ck[3]);
                        }
                    }
                }
                else if (section.Equals("Actions", StringComparison.OrdinalIgnoreCase))
                {
                    // Format: ActionId = English Label | Spanish Label | TargetKey
                    // Or simplified: ActionId = Label | TargetKey
                    string[] parts = val.Split('|');
                    if (parts.Length >= 3)
                    {
                        gp.Actions.Add(new ActionDef(key, parts[0].Trim(), parts[1].Trim(), ModConfig.ParseInputCode(parts[2])));
                    }
                    else if (parts.Length == 2)
                    {
                        gp.Actions.Add(new ActionDef(key, parts[0].Trim(), parts[0].Trim(), ModConfig.ParseInputCode(parts[1])));
                    }
                }
                else if (curPreset != null)
                {
                    if (key.Equals("Label", StringComparison.OrdinalIgnoreCase))
                    {
                        string[] lp = val.Split('|');
                        curPreset.LabelEn = lp[0].Trim();
                        curPreset.LabelEs = lp.Length > 1 ? lp[1].Trim() : curPreset.LabelEn;
                    }
                    else
                    {
                        curPreset.Bindings[key] = ParseBindingPair(val);
                    }
                }
                else if (curChar != null)
                {
                    if (key.Equals("Name", StringComparison.OrdinalIgnoreCase)) curChar.Name = val;
                    else if (key.Equals("Hint", StringComparison.OrdinalIgnoreCase))
                    {
                        string[] hp = val.Split('|');
                        curChar.HintEn = hp[0].Trim();
                        curChar.HintEs = hp.Length > 1 ? hp[1].Trim() : curChar.HintEn;
                    }
                    else if (key.Equals("ForcePreset", StringComparison.OrdinalIgnoreCase)) curChar.ForcePresetId = val;
                    else if (key.Equals("ToggleActions", StringComparison.OrdinalIgnoreCase))
                    {
                        curChar.ToggleActions.Clear();
                        foreach (string ta in val.Split(','))
                        {
                            string t = ta.Trim();
                            if (t.Length > 0) curChar.ToggleActions.Add(t);
                        }
                    }
                    else if (key.Equals("SwapActions", StringComparison.OrdinalIgnoreCase))
                    {
                        curChar.SwapActions.Clear();
                        foreach (string sw in val.Split(','))
                        {
                            string[] ab = sw.Split(':');
                            if (ab.Length == 2 && ab[0].Trim().Length > 0 && ab[1].Trim().Length > 0)
                                curChar.SwapActions.Add(Tuple.Create(ab[0].Trim(), ab[1].Trim()));
                        }
                    }
                    else if (key.StartsWith("Override.", StringComparison.OrdinalIgnoreCase))
                    {
                        string actId = key.Substring(9).Trim();
                        if (actId.Length > 0) curChar.Overrides[actId] = ParseBindingPair(val);
                    }
                }
            }

            if (gp.Presets.Count == 0)
                gp.Presets.Add(new PresetDef("Default", "Default Layout", "Esquema Predeterminado"));
            if (gp.Characters.Count == 0)
                gp.Characters.Add(new CharacterDef("Default", "Default"));

            if (string.IsNullOrEmpty(gp.DefaultPresetId)) gp.DefaultPresetId = gp.Presets[0].Id;
            if (string.IsNullOrEmpty(gp.DefaultCharacterId)) gp.DefaultCharacterId = gp.Characters[0].Id;
            gp.ActivePresetId = gp.DefaultPresetId;
            gp.ActiveCharacterId = gp.DefaultCharacterId;

            return gp;
        }

        public void SaveToIni(string path = null)
        {
            string dest = string.IsNullOrEmpty(path) ? FilePath : path;
            if (string.IsNullOrEmpty(dest)) return;

            var sb = new StringBuilder();
            sb.AppendLine("; =============================================================================");
            sb.AppendLine("; AnderDracoKBM Game Profile: " + Name);
            sb.AppendLine("; Community-editable .ini profile. Drop into profiles/ folder to use.");
            sb.AppendLine("; =============================================================================");
            sb.AppendLine();

            sb.AppendLine("[Game]");
            sb.AppendLine("Id=" + Id);
            sb.AppendLine("Name=" + Name);
            sb.AppendLine("Author=" + Author);
            if (!string.IsNullOrEmpty(NotesEn) || !string.IsNullOrEmpty(NotesEs))
                sb.AppendLine("Notes=" + NotesEn + " | " + NotesEs);
            sb.AppendLine("Processes=" + string.Join(",", ProcessNames.ToArray()));
            sb.AppendLine("EnableMouseCamera=" + EnableMouseCamera.ToString().ToLowerInvariant());
            sb.AppendLine("HorizontalOnlyCamera=" + HorizontalOnlyCamera.ToString().ToLowerInvariant());
            sb.AppendLine("DefaultPreset=" + (!string.IsNullOrEmpty(ActivePresetId) ? ActivePresetId : DefaultPresetId));
            sb.AppendLine("DefaultCharacter=" + (!string.IsNullOrEmpty(ActiveCharacterId) ? ActiveCharacterId : DefaultCharacterId));
            sb.AppendLine("CameraKeys=" + CameraUpKey + "," + CameraDownKey + "," + CameraLeftKey + "," + CameraRightKey);
            sb.AppendLine();

            sb.AppendLine("[Actions]");
            sb.AppendLine("; Format: ActionId=English Label | Spanish Label | InGameKey");
            foreach (var a in Actions)
            {
                sb.AppendLine(a.Id + "=" + a.LabelEn + " | " + a.LabelEs + " | " + a.TargetKey);
            }
            sb.AppendLine();

            foreach (var p in Presets)
            {
                sb.AppendLine("[Preset." + p.Id + "]");
                sb.AppendLine("Label=" + p.LabelEn + " | " + p.LabelEs);
                foreach (var a in Actions)
                {
                    ActionBinding b;
                    if (!p.Bindings.TryGetValue(a.Id, out b)) b = new ActionBinding();
                    sb.AppendLine(a.Id + "=" + b.Primary + "," + b.Secondary);
                }
                sb.AppendLine();
            }

            foreach (var c in Characters)
            {
                sb.AppendLine("[Character." + c.Id + "]");
                sb.AppendLine("Name=" + c.Name);
                sb.AppendLine("Hint=" + c.HintEn + " | " + c.HintEs);
                if (!string.IsNullOrEmpty(c.ForcePresetId))
                    sb.AppendLine("ForcePreset=" + c.ForcePresetId);
                sb.AppendLine("ToggleActions=" + string.Join(",", new List<string>(c.ToggleActions).ToArray()));
                if (c.SwapActions.Count > 0)
                {
                    var swList = new List<string>();
                    foreach (var sw in c.SwapActions) swList.Add(sw.Item1 + ":" + sw.Item2);
                    sb.AppendLine("SwapActions=" + string.Join(",", swList.ToArray()));
                }
                foreach (var ov in c.Overrides)
                {
                    sb.AppendLine("Override." + ov.Key + "=" + ov.Value.Primary + "," + ov.Value.Secondary);
                }
                sb.AppendLine();
            }

            string dir = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(dest, sb.ToString(), Encoding.UTF8);
            FilePath = dest;
        }

        private static ActionBinding ParseBindingPair(string val)
        {
            string[] parts = val.Split(',');
            InputCode p1 = parts.Length > 0 ? ModConfig.ParseInputCode(parts[0]) : InputCode.None;
            InputCode p2 = parts.Length > 1 ? ModConfig.ParseInputCode(parts[1]) : InputCode.None;
            return new ActionBinding(p1, p2);
        }
    }

    // Global engine settings + dynamic profile loader from profiles/*.ini
    public class ModConfig
    {
        public const string AppName = "AnderDracoKBM";
        public const string CurrentVersion = "2.1.0";

        public string Language { get; set; }
        public bool StartEnabled { get; set; }
        public bool ShowOverlayToast { get; set; }
        public bool LockCursorToGame { get; set; }
        public bool MouseCameraMasterEnabled { get; set; }
        public bool ProportionalCamera { get; set; }
        public bool AutoPauseOnEsc { get; set; }
        public string SelectedGameId { get; set; }

        public double MouseSensitivityX { get; set; }
        public double MouseSensitivityY { get; set; }
        public int MouseDeadzone { get; set; }
        public int CameraReleaseDelayMs { get; set; }
        public int WheelPulseMs { get; set; }
        public bool InvertCameraX { get; set; }
        public bool InvertCameraY { get; set; }

        public InputCode HotkeyToggleMod { get; set; }
        public InputCode HotkeySwitchPreset { get; set; }
        public InputCode HotkeyToggleCamera { get; set; }
        public InputCode HotkeyCycleCharacter { get; set; }

        public List<GameProfile> Games { get; set; }
        public string ProfilesDirectory { get; set; }

        public ModConfig()
        {
            Language = "auto";
            StartEnabled = true;
            ShowOverlayToast = true;
            LockCursorToGame = true;
            MouseCameraMasterEnabled = true;
            ProportionalCamera = false;
            AutoPauseOnEsc = false;
            SelectedGameId = "dmc4se";

            MouseSensitivityX = 1.0;
            MouseSensitivityY = 0.85;
            MouseDeadzone = 2;
            CameraReleaseDelayMs = 45;
            WheelPulseMs = 45;
            InvertCameraX = false;
            InvertCameraY = false;

            HotkeyToggleMod = InputCode.F1;
            HotkeySwitchPreset = InputCode.F2;
            HotkeyToggleCamera = InputCode.F3;
            HotkeyCycleCharacter = InputCode.F4;

            Games = new List<GameProfile>();
            ProfilesDirectory = "";
        }

        public bool IsReservedGlobalHotkey(InputCode code)
        {
            if (code == InputCode.None) return false;
            return code == HotkeyToggleMod ||
                   code == HotkeySwitchPreset ||
                   code == HotkeyToggleCamera ||
                   code == HotkeyCycleCharacter;
        }

        public GameProfile FindGameById(string id)
        {
            if (Games.Count == 0) return null;
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < Games.Count; i++)
                    if (Games[i].Id.Equals(id, StringComparison.OrdinalIgnoreCase))
                        return Games[i];
            }
            return Games[0];
        }

        public void ReloadProfilesFromDirectory(string profilesDir)
        {
            ProfilesDirectory = profilesDir;
            var loaded = new List<GameProfile>();

            if (!string.IsNullOrEmpty(profilesDir) && Directory.Exists(profilesDir))
            {
                string[] files = Directory.GetFiles(profilesDir, "*.ini");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string f in files)
                {
                    string fname = Path.GetFileName(f);
                    // Files starting with "_" (like _TEMPLATE.ini) are documentation templates, not active games
                    if (fname.StartsWith("_")) continue;
                    try
                    {
                        GameProfile gp = GameProfile.LoadFromIni(f);
                        if (gp != null && gp.Actions.Count > 0)
                            loaded.Add(gp);
                    }
                    catch
                    {
                        // Skip malformed community INI safely without crashing app
                    }
                }
            }

            if (loaded.Count == 0)
            {
                // Fallback built-in starter profile if profiles/ folder is empty
                loaded.Add(CreateFallbackProfile());
            }

            Games = loaded;
        }

        public static GameProfile CreateFallbackProfile()
        {
            var gp = new GameProfile
            {
                Id = "dmc4se",
                Name = "Devil May Cry 4 / Special Edition",
                Author = "Anderdraco",
                ProcessNames = new List<string> { "DevilMayCry4SpecialEdition", "DevilMayCry4_DX9", "DevilMayCry4_DX10" },
                EnableMouseCamera = true,
                HorizontalOnlyCamera = false,
                DefaultPresetId = "DMC5",
                DefaultCharacterId = "Nero",
                ActivePresetId = "DMC5",
                ActiveCharacterId = "Nero"
            };
            gp.Actions.Add(new ActionDef("Melee", "Sword / Melee", "Espada / Melee", InputCode.I));
            gp.Actions.Add(new ActionDef("Style", "Devil Bringer / Style", "Devil Bringer / Estilo", InputCode.L));
            gp.Actions.Add(new ActionDef("Gun", "Gun / Shoot", "Pistola / Disparo", InputCode.J));
            gp.Actions.Add(new ActionDef("Jump", "Jump", "Saltar", InputCode.K));
            gp.Actions.Add(new ActionDef("LockOn", "Lock-On", "Fijar Objetivo", InputCode.Space));

            var p1 = new PresetDef("DMC5", "DMC5 Style", "Estilo DMC5");
            p1.Bindings["Melee"] = new ActionBinding(InputCode.MouseLeft);
            p1.Bindings["Style"] = new ActionBinding(InputCode.MouseRight);
            p1.Bindings["Gun"] = new ActionBinding(InputCode.MouseX1, InputCode.MouseMiddle);
            p1.Bindings["Jump"] = new ActionBinding(InputCode.Space);
            p1.Bindings["LockOn"] = new ActionBinding(InputCode.LShift);
            gp.Presets.Add(p1);

            var c1 = new CharacterDef("Nero", "Nero") { HintEn = "Default starter profile", HintEs = "Perfil inicial" };
            c1.ToggleActions.Add("Gun");
            gp.Characters.Add(c1);
            return gp;
        }

        public void SaveSettings(string settingsPath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("; AnderDracoKBM v" + CurrentVersion + " — Global Engine Settings");
            sb.AppendLine("; Game-specific profiles live in the profiles/ folder (*.ini)");
            sb.AppendLine();

            sb.AppendLine("[General]");
            sb.AppendLine("Language=" + (string.IsNullOrEmpty(Language) ? "auto" : Language));
            sb.AppendLine("StartEnabled=" + StartEnabled);
            sb.AppendLine("ShowOverlayToast=" + ShowOverlayToast);
            sb.AppendLine("LockCursorToGame=" + LockCursorToGame);
            sb.AppendLine("MouseCameraMasterEnabled=" + MouseCameraMasterEnabled);
            sb.AppendLine("ProportionalCamera=" + ProportionalCamera);
            sb.AppendLine("AutoPauseOnEsc=" + AutoPauseOnEsc);
            sb.AppendLine("SelectedGameId=" + SelectedGameId);
            sb.AppendLine();

            sb.AppendLine("[Hotkeys]");
            sb.AppendLine("HotkeyToggleMod=" + HotkeyToggleMod);
            sb.AppendLine("HotkeySwitchPreset=" + HotkeySwitchPreset);
            sb.AppendLine("HotkeyToggleCamera=" + HotkeyToggleCamera);
            sb.AppendLine("HotkeyCycleCharacter=" + HotkeyCycleCharacter);
            sb.AppendLine();

            sb.AppendLine("[Camera]");
            sb.AppendLine("MouseSensitivityX=" + MouseSensitivityX.ToString("0.00", CultureInfo.InvariantCulture));
            sb.AppendLine("MouseSensitivityY=" + MouseSensitivityY.ToString("0.00", CultureInfo.InvariantCulture));
            sb.AppendLine("MouseDeadzone=" + MouseDeadzone);
            sb.AppendLine("CameraReleaseDelayMs=" + CameraReleaseDelayMs);
            sb.AppendLine("WheelPulseMs=" + WheelPulseMs);
            sb.AppendLine("InvertCameraX=" + InvertCameraX);
            sb.AppendLine("InvertCameraY=" + InvertCameraY);
            sb.AppendLine();

            sb.AppendLine("[LastSession]");
            foreach (var g in Games)
            {
                sb.AppendLine("Preset." + g.Id + "=" + g.ActivePresetId);
                sb.AppendLine("Character." + g.Id + "=" + g.ActiveCharacterId);
            }

            File.WriteAllText(settingsPath, sb.ToString(), Encoding.UTF8);
        }

        public static ModConfig LoadOrCreate(string settingsPath, string profilesDir)
        {
            var cfg = new ModConfig();
            cfg.ReloadProfilesFromDirectory(profilesDir);

            if (!File.Exists(settingsPath))
            {
                try { cfg.SaveSettings(settingsPath); } catch { }
                return cfg;
            }

            try
            {
                string sec = "";
                foreach (string rawLine in File.ReadAllLines(settingsPath, Encoding.UTF8))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        sec = line.Substring(1, line.Length - 2).Trim();
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (sec.Equals("General", StringComparison.OrdinalIgnoreCase))
                    {
                        if (key == "Language") cfg.Language = val;
                        else if (key == "StartEnabled") cfg.StartEnabled = ParseBool(val, cfg.StartEnabled);
                        else if (key == "ShowOverlayToast") cfg.ShowOverlayToast = ParseBool(val, cfg.ShowOverlayToast);
                        else if (key == "LockCursorToGame") cfg.LockCursorToGame = ParseBool(val, cfg.LockCursorToGame);
                        else if (key == "MouseCameraMasterEnabled") cfg.MouseCameraMasterEnabled = ParseBool(val, cfg.MouseCameraMasterEnabled);
                        else if (key == "ProportionalCamera") cfg.ProportionalCamera = ParseBool(val, cfg.ProportionalCamera);
                        else if (key == "AutoPauseOnEsc") cfg.AutoPauseOnEsc = ParseBool(val, cfg.AutoPauseOnEsc);
                        else if (key == "SelectedGameId") cfg.SelectedGameId = val;
                    }
                    else if (sec.Equals("Hotkeys", StringComparison.OrdinalIgnoreCase))
                    {
                        if (key == "HotkeyToggleMod") cfg.HotkeyToggleMod = ParseInputCode(val);
                        else if (key == "HotkeySwitchPreset") cfg.HotkeySwitchPreset = ParseInputCode(val);
                        else if (key == "HotkeyToggleCamera") cfg.HotkeyToggleCamera = ParseInputCode(val);
                        else if (key == "HotkeyCycleCharacter") cfg.HotkeyCycleCharacter = ParseInputCode(val);
                    }
                    else if (sec.Equals("Camera", StringComparison.OrdinalIgnoreCase))
                    {
                        if (key == "MouseSensitivityX") cfg.MouseSensitivityX = ParseDouble(val, cfg.MouseSensitivityX, 0.1, 5.0);
                        else if (key == "MouseSensitivityY") cfg.MouseSensitivityY = ParseDouble(val, cfg.MouseSensitivityY, 0.1, 5.0);
                        else if (key == "MouseDeadzone") cfg.MouseDeadzone = ParseInt(val, cfg.MouseDeadzone, 0, 50);
                        else if (key == "CameraReleaseDelayMs") cfg.CameraReleaseDelayMs = ParseInt(val, cfg.CameraReleaseDelayMs, 15, 250);
                        else if (key == "WheelPulseMs") cfg.WheelPulseMs = ParseInt(val, cfg.WheelPulseMs, 20, 200);
                        else if (key == "InvertCameraX") cfg.InvertCameraX = ParseBool(val, cfg.InvertCameraX);
                        else if (key == "InvertCameraY") cfg.InvertCameraY = ParseBool(val, cfg.InvertCameraY);
                    }
                    else if (sec.Equals("LastSession", StringComparison.OrdinalIgnoreCase))
                    {
                        if (key.StartsWith("Preset."))
                        {
                            var g = cfg.FindGameById(key.Substring(7));
                            if (g != null && g.Id.Equals(key.Substring(7), StringComparison.OrdinalIgnoreCase))
                                g.ActivePresetId = val;
                        }
                        else if (key.StartsWith("Character."))
                        {
                            var g = cfg.FindGameById(key.Substring(10));
                            if (g != null && g.Id.Equals(key.Substring(10), StringComparison.OrdinalIgnoreCase))
                                g.ActiveCharacterId = val;
                        }
                    }
                }
            }
            catch { }

            return cfg;
        }

        public static bool IsMouseCode(InputCode code)
        {
            int v = (int)code;
            return v >= 1001 && v <= 1007;
        }

        public static bool IsKeyboardCode(InputCode code)
        {
            int v = (int)code;
            return v > 0 && v <= 255;
        }

        public static InputCode FromVirtualKey(uint vk)
        {
            if (vk == 0x10) vk = 0xA0;
            if (vk == 0x11) vk = 0xA2;
            if (vk == 0x12) vk = 0xA4;
            if (Enum.IsDefined(typeof(InputCode), (int)vk))
                return (InputCode)(int)vk;
            return InputCode.None;
        }

        public static InputCode ParseInputCode(string raw)
        {
            string s = (raw ?? "").Trim();
            if (s.Length == 0 || s.Equals("None", StringComparison.OrdinalIgnoreCase))
                return InputCode.None;

            // Support friendly aliases in community .ini files!
            switch (s.ToLowerInvariant())
            {
                case "lmb": case "lbutton": return InputCode.MouseLeft;
                case "rmb": case "rbutton": return InputCode.MouseRight;
                case "mmb": case "mbutton": return InputCode.MouseMiddle;
                case "mouse4": case "xbutton1": case "side4": return InputCode.MouseX1;
                case "mouse5": case "xbutton2": case "side5": return InputCode.MouseX2;
                case "wheelup": return InputCode.MouseWheelUp;
                case "wheeldown": return InputCode.MouseWheelDown;
                case "shift": case "leftshift": return InputCode.LShift;
                case "ctrl": case "lcontrol": case "leftctrl": return InputCode.LCtrl;
                case "alt": case "leftalt": return InputCode.LAlt;
                case "esc": return InputCode.Escape;
                case "0": return InputCode.D0;
                case "1": return InputCode.D1;
                case "2": return InputCode.D2;
                case "3": return InputCode.D3;
                case "4": return InputCode.D4;
                case "5": return InputCode.D5;
                case "6": return InputCode.D6;
                case "7": return InputCode.D7;
                case "8": return InputCode.D8;
                case "9": return InputCode.D9;
            }

            InputCode result;
            return Enum.TryParse(s, true, out result) ? result : InputCode.None;
        }

        public static string GetInputLabel(InputCode code)
        {
            return Localization.InputLabel(code);
        }

        public static bool ParseBool(string value, bool fallback)
        {
            string s = (value ?? "").Trim().ToLowerInvariant();
            if (s == "1" || s == "true" || s == "yes" || s == "on") return true;
            if (s == "0" || s == "false" || s == "no" || s == "off") return false;
            return fallback;
        }

        public static int ParseInt(string value, int fallback, int min, int max)
        {
            int n;
            if (!int.TryParse(value, out n)) return fallback;
            if (n < min) return min;
            if (n > max) return max;
            return n;
        }

        public static double ParseDouble(string value, double fallback, double min, double max)
        {
            double d;
            string cleaned = (value ?? "").Trim().Replace(',', '.');
            if (!double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return fallback;
            if (d < min) return min;
            if (d > max) return max;
            return d;
        }
    }
}
