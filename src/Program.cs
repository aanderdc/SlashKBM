using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace DmcKbmMod
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0].Equals("--selftest", StringComparison.OrdinalIgnoreCase))
            {
                RunSelfTest();
                return;
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "Local\\SlashKBM_SingleInstance_v2", out createdNew))
            {
                if (!createdNew)
                {
                    if (!NativeInput.BringExistingInstanceToFront())
                    {
                        MessageBox.Show(
                            Localization.T(
                                "SlashKBM is already running (check your Windows taskbar).",
                                "SlashKBM ya está abierto (mira en la barra de tareas de Windows)."),
                            "SlashKBM",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    return;
                }

                try { NativeInput.SetProcessDPIAware(); } catch { }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string settingsPath = Path.Combine(exeDir, "slashkbm_settings.ini");
                string profilesDir = Path.Combine(exeDir, "profiles");

                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                {
                    try { NativeInput.ClipCursor(IntPtr.Zero); } catch { }
                };

                Application.Run(new MainForm(settingsPath, profilesDir));
            }
        }

        private static void RunSelfTest()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string profilesDir = Path.Combine(exeDir, "profiles");
            string tempSettings = Path.Combine(Path.GetTempPath(), "slashkbm_selftest_settings.ini");
            try
            {
                if (File.Exists(tempSettings)) File.Delete(tempSettings);

                var cfg = ModConfig.LoadOrCreate(tempSettings, profilesDir);
                if (!File.Exists(tempSettings)) throw new Exception("Settings INI was not created.");
                if (cfg.Games.Count < 14)
                    throw new Exception("Expected at least 14 game profiles from profiles/*.ini, got " + cfg.Games.Count);

                // Ensure _TEMPLATE.ini was NOT loaded as an active game
                foreach (var g in cfg.Games)
                {
                    if (g.Id.StartsWith("_") || Path.GetFileName(g.FilePath).StartsWith("_"))
                        throw new Exception("Template file was mistakenly loaded as an active game: " + g.FilePath);
                }

                // Verify key shipped profiles exist and have distinct actions & characters
                GameProfile dmc4 = cfg.FindGameById("dmc4se");
                GameProfile dmc1 = cfg.FindGameById("dmc1");
                GameProfile bayo = cfg.FindGameById("bayonetta");
                GameProfile ng = cfg.FindGameById("ninja_gaiden");
                GameProfile mgr = cfg.FindGameById("mgr_revengeance");
                GameProfile nier = cfg.FindGameById("nier_automata");

                if (dmc4 == null || !dmc4.Id.Equals("dmc4se", StringComparison.OrdinalIgnoreCase)) throw new Exception("dmc4se profile missing.");
                if (dmc1 == null || !dmc1.Id.Equals("dmc1", StringComparison.OrdinalIgnoreCase)) throw new Exception("dmc1 profile missing.");
                if (bayo == null || !bayo.Id.Equals("bayonetta", StringComparison.OrdinalIgnoreCase)) throw new Exception("bayonetta profile missing.");
                if (ng == null || !ng.Id.Equals("ninja_gaiden", StringComparison.OrdinalIgnoreCase)) throw new Exception("ninja_gaiden profile missing.");
                if (mgr == null || !mgr.Id.Equals("mgr_revengeance", StringComparison.OrdinalIgnoreCase)) throw new Exception("mgr_revengeance profile missing.");
                if (nier == null || !nier.Id.Equals("nier_automata", StringComparison.OrdinalIgnoreCase)) throw new Exception("nier_automata profile missing.");

                // Verify DMC1 defaults to Classic (RMB = Gun) and has Examine instead of Style
                if (!dmc1.DefaultPresetId.Equals("Classic", StringComparison.OrdinalIgnoreCase))
                    throw new Exception("DMC1 default preset should be Classic.");
                if (dmc1.FindAction("Examine") == null)
                    throw new Exception("DMC1 should have Examine action.");

                // Verify Bayonetta has Punch/Kick/Dodge & Bayonetta/Jeanne/Rosa
                if (bayo.FindAction("Punch") == null || bayo.FindAction("Kick") == null)
                    throw new Exception("Bayonetta actions missing.");
                if (bayo.FindCharacter("Rosa") == null || !bayo.FindCharacter("Rosa").ToggleActions.Contains("LockOn"))
                    throw new Exception("Bayonetta Rosa ToggleActions=LockOn missing.");

                // Verify NieR 2B has ToggleActions=PodFire
                if (nier.FindCharacter("2B") == null || !nier.FindCharacter("2B").ToggleActions.Contains("PodFire"))
                    throw new Exception("NieR 2B ToggleActions=PodFire missing.");

                // Verify DMC4 Lady SwapActions swaps MouseLeft -> Gun and MouseX1 -> Melee
                dmc4.ActivePresetId = "DMC5";
                dmc4.ActiveCharacterId = "Lady";
                var ladyMap = InputEngine.BuildInputMapForGame(dmc4);
                string lmbAct;
                if (!ladyMap.TryGetValue(InputCode.MouseLeft, out lmbAct) || !lmbAct.Equals("Gun", StringComparison.OrdinalIgnoreCase))
                    throw new Exception("DMC4 Lady SwapActions failed: expected LMB -> Gun.");

                // Verify settings round-trip
                cfg.ProportionalCamera = true;
                cfg.AutoPauseOnEsc = true;
                cfg.HotkeyToggleMod = InputCode.F9;
                cfg.MouseSensitivityX = 1.65;
                cfg.SelectedGameId = "bayonetta";
                cfg.SaveSettings(tempSettings);

                var reloaded = ModConfig.LoadOrCreate(tempSettings, profilesDir);
                if (!reloaded.ProportionalCamera || !reloaded.AutoPauseOnEsc)
                    throw new Exception("Boolean settings persistence failed.");
                if (reloaded.HotkeyToggleMod != InputCode.F9)
                    throw new Exception("Custom hotkey persistence failed.");
                if (Math.Abs(reloaded.MouseSensitivityX - 1.65) > 0.01)
                    throw new Exception("Sensitivity persistence failed.");
                if (!reloaded.SelectedGameId.Equals("bayonetta", StringComparison.OrdinalIgnoreCase))
                    throw new Exception("SelectedGameId persistence failed.");

                // Verify DirectInput scan codes
                bool ext;
                if (NativeInput.GetScanCode((ushort)InputCode.I, out ext) != 0x17) throw new Exception("ScanCode I mismatch.");
                if (NativeInput.GetScanCode((ushort)InputCode.Space, out ext) != 0x39) throw new Exception("ScanCode Space mismatch.");
                if (NativeInput.GetScanCode((ushort)InputCode.Up, out ext) != 0x48 || !ext) throw new Exception("ScanCode Up mismatch.");
                if (NativeInput.GetScanCode((ushort)InputCode.Left, out ext) != 0x4B || !ext) throw new Exception("ScanCode Left mismatch.");

                // Verify engine cycling across characters & presets
                using (var engine = new InputEngine(reloaded))
                {
                    GameProfile b = reloaded.FindGameById("bayonetta");
                    string firstChar = b.ActiveCharacterId;
                    engine.CycleCharacterForGame(b, false);
                    if (b.ActiveCharacterId.Equals(firstChar, StringComparison.OrdinalIgnoreCase))
                        throw new Exception("CycleCharacterForGame did not advance character.");

                    string firstPreset = b.ActivePresetId;
                    engine.CyclePresetForGame(b, false);
                    if (b.ActivePresetId.Equals(firstPreset, StringComparison.OrdinalIgnoreCase))
                        throw new Exception("CyclePresetForGame did not advance preset.");
                }

                Console.WriteLine("SELFTEST_OK");
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SELFTEST_FAIL: " + ex.Message);
                Environment.Exit(1);
            }
            finally
            {
                try { if (File.Exists(tempSettings)) File.Delete(tempSettings); } catch { }
            }
        }
    }
}
