using System;
using System.Globalization;

namespace DmcKbmMod
{
    public enum AppLanguage
    {
        En = 0,
        Es = 1
    }

    public static class Localization
    {
        public static AppLanguage Current { get; private set; }

        static Localization()
        {
            Current = DetectSystemLanguage();
        }

        public static AppLanguage DetectSystemLanguage()
        {
            try
            {
                string iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                return iso.Equals("es", StringComparison.OrdinalIgnoreCase) ? AppLanguage.Es : AppLanguage.En;
            }
            catch
            {
                return AppLanguage.En;
            }
        }

        public static void SetLanguage(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                Current = DetectSystemLanguage();
                return;
            }
            Current = code.Equals("es", StringComparison.OrdinalIgnoreCase) ? AppLanguage.Es : AppLanguage.En;
        }

        public static void SetLanguage(AppLanguage lang)
        {
            Current = lang;
        }

        public static bool IsEs { get { return Current == AppLanguage.Es; } }

        public static string T(string en, string es)
        {
            return IsEs ? es : en;
        }

        public static string ActionLabel(GameAction action)
        {
            switch (action)
            {
                case GameAction.Melee: return T("Sword / Melee Attack", "Espada / Ataque Melee");
                case GameAction.Gun: return T("Gun / Shoot", "Pistola / Disparo");
                case GameAction.StyleOrBuster: return T("Style / Devil Bringer / Action", "Estilo / Devil Bringer / Acción");
                case GameAction.Jump: return T("Jump", "Saltar");
                case GameAction.LockOn: return T("Lock-On", "Fijar Objetivo (Lock-On)");
                case GameAction.DevilTrigger: return "Devil Trigger";
                case GameAction.ChangeGunOrExceed: return T("Switch Gun / Exceed", "Cambiar Pistola / Exceed");
                case GameAction.ChangeSword: return T("Switch Melee Weapon", "Cambiar Arma Melee");
                case GameAction.CameraReset: return T("Center Camera", "Centrar Cámara");
                case GameAction.ChangeTarget: return T("Switch Target", "Cambiar Objetivo");
                case GameAction.Taunt: return T("Taunt", "Burla (Taunt)");
                case GameAction.CameraUp: return T("Camera Up", "Cámara Arriba");
                case GameAction.CameraDown: return T("Camera Down", "Cámara Abajo");
                case GameAction.CameraLeft: return T("Camera Left", "Cámara Izquierda");
                case GameAction.CameraRight: return T("Camera Right", "Cámara Derecha");
                default: return action.ToString();
            }
        }

        public static string InputLabel(InputCode code)
        {
            switch (code)
            {
                case InputCode.None: return T("(Unbound)", "(Sin asignar)");
                case InputCode.MouseLeft: return T("Left Click (LMB)", "Clic Izq (LMB)");
                case InputCode.MouseRight: return T("Right Click (RMB)", "Clic Der (RMB)");
                case InputCode.MouseMiddle: return T("Middle Click (MMB)", "Clic Medio (MMB)");
                case InputCode.MouseX1: return T("Mouse Side 4 (Back)", "Ratón Lat. 4 (Atrás)");
                case InputCode.MouseX2: return T("Mouse Side 5 (Forward)", "Ratón Lat. 5 (Adelante)");
                case InputCode.MouseWheelUp: return T("Wheel Up", "Rueda Arriba");
                case InputCode.MouseWheelDown: return T("Wheel Down", "Rueda Abajo");
                case InputCode.Space: return T("Space", "Espacio");
                case InputCode.LShift: return T("Left Shift", "Shift Izq");
                case InputCode.RShift: return T("Right Shift", "Shift Der");
                case InputCode.LCtrl: return T("Left Ctrl", "Ctrl Izq");
                case InputCode.RCtrl: return T("Right Ctrl", "Ctrl Der");
                case InputCode.LAlt: return T("Left Alt", "Alt Izq");
                case InputCode.RAlt: return T("Right Alt", "Alt Der");
                case InputCode.Up: return T("Up Arrow", "Flecha Arriba");
                case InputCode.Down: return T("Down Arrow", "Flecha Abajo");
                case InputCode.Left: return T("Left Arrow", "Flecha Izquierda");
                case InputCode.Right: return T("Right Arrow", "Flecha Derecha");
                case InputCode.D0: return "0";
                case InputCode.D1: return "1";
                case InputCode.D2: return "2";
                case InputCode.D3: return "3";
                case InputCode.D4: return "4";
                case InputCode.D5: return "5";
                case InputCode.D6: return "6";
                case InputCode.D7: return "7";
                case InputCode.D8: return "8";
                case InputCode.D9: return "9";
                default: return code.ToString();
            }
        }

        public static string PresetName(PresetType preset)
        {
            return preset == PresetType.Dmc5Style
                ? T("DMC5 Style", "Estilo DMC5")
                : T("Classic Style", "Estilo Clásico");
        }

        public static string CharacterName(CharacterType ch)
        {
            switch (ch)
            {
                case CharacterType.Default: return T("General (All)", "General (Todos)");
                case CharacterType.Nero: return "Nero";
                case CharacterType.Dante: return "Dante";
                case CharacterType.Vergil: return "Vergil";
                case CharacterType.Lady: return "Lady";
                case CharacterType.Trish: return "Trish";
                case CharacterType.Lucia: return "Lucia";
                default: return ch.ToString();
            }
        }

        public static string CharacterHintForGame(string gameId, CharacterType ch)
        {
            string g = (gameId ?? "DMC4").ToUpperInvariant();
            if (g == "DMC1")
            {
                return T(
                    "DMC1 Dante: No Styles — auto-uses Classic (LMB Sword / RMB Gun, Side4 Examine)",
                    "Dante (DMC1): Sin Estilos — usa Clásico automático (LMB Espada / RMB Pistola, Lat4 Acción)");
            }
            if (g == "DMC2")
            {
                return ch == CharacterType.Lucia
                    ? T("DMC2 Lucia: Dedicated Dodge/Flip + Throwing Knives", "Lucia (DMC2): Esquiva dedicada + Cuchillos")
                    : T("DMC2 Dante: Dedicated Dodge (RMB in DMC5 / Side4 in Classic)", "Dante (DMC2): Esquiva dedicada (RMB en DMC5 / Lat4 en Clásico)");
            }
            if (g == "DMC3" || g == "DMC3_2006")
            {
                if (ch == CharacterType.Vergil)
                    return T("DMC3 Vergil: Dark Slayer Trick (RMB) + Toggle Gun Hold for Summoned Swords", "Vergil (DMC3): Trick (RMB) + Toggle Pistola para Espadas Invocadas");
                if (ch == CharacterType.Dante)
                    return T("DMC3 Dante: 1 active Style (RMB) + Q/E Weapons (or 1-4 with DDMK/Crimson)", "Dante (DMC3): 1 Estilo activo (RMB) + Q/E Armas (o 1-4 con DDMK/Crimson)");
            }
            if (g == "DMC")
            {
                return ch == CharacterType.Vergil
                    ? T("DmC Vergil: Native mouse look + Angel/Demon Q/E + Summoned Swords", "Vergil (DmC): Ratón nativo + Ángel/Demonio Q/E + Espadas Invocadas")
                    : T("DmC Dante: Native mouse look + Angel (Q) / Demon (E) + Special (F)", "Dante (DmC): Ratón nativo + Ángel (Q) / Demonio (E) + Especial (F)");
            }

            // DMC4 / DMC4SE default hints
            switch (ch)
            {
                case CharacterType.Default: return T("Uses global Toggle Hold settings", "Usa los ajustes globales");
                case CharacterType.Nero: return T("DMC4 Nero: Blue Rose Charge Shot (Toggle Gun Hold ON) + Exceed (Q)", "Nero (DMC4): Charge Shot Blue Rose (Toggle Pistola ON) + Exceed (Q)");
                case CharacterType.Dante: return T("DMC4 Dante: Live 4-Style switching (1-4 native) + Q/E Weapons", "Dante (DMC4): 4 Estilos al vuelo (1-4 nativos) + Q/E Armas");
                case CharacterType.Vergil: return T("DMC4SE Vergil: Summoned Swords (Toggle Gun Hold ON) + Grim Trick", "Vergil (DMC4SE): Espadas Invocadas (Toggle Pistola ON) + Grim Trick");
                case CharacterType.Lady: return T("DMC4SE Lady: Firearm-focused (LMB Shoot / Side4 Bayonet)", "Lady (DMC4SE): Enfocada en disparos (LMB Pistola / Lat4 Bayoneta)");
                case CharacterType.Trish: return T("DMC4SE Trish: Round Trip (RMB) & Bare Knuckle combos", "Trish (DMC4SE): Round Trip (RMB) y combos Bare Knuckle");
                default: return "";
            }
        }
    }
}
