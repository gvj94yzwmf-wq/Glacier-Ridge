using UnityEngine;

namespace AlpineResort.UI
{
    public enum HudDensity
    {
        Comfortable,
        Compact
    }

    /// <summary>
    /// Player-facing HUD sizing and contrast. Density tightens type, rows, cards and the chrome
    /// around them; high contrast brightens every label and darkens the neutral panels so the
    /// interface still reads against sunlit snow.
    ///
    /// Both are read while the widget tree is built, so changing one rebuilds the canvas.
    /// </summary>
    public static class HudStyle
    {
        public const string DensityKey = "gr_hud_compact";
        public const string ContrastKey = "gr_hud_contrast";
        public const string AutoKey = "gr_hud_auto_contrast";

        public static HudDensity Density = HudDensity.Comfortable;

        /// <summary>The contrast the player chose. This is what the contrast row reads and writes.</summary>
        public static bool HighContrast;

        /// <summary>May the HUD raise contrast by itself when the view fills with sunlit snow?</summary>
        public static bool AutoContrast = true;

        /// <summary>Runtime only: the automatic boost is engaged right now. Never persisted.</summary>
        public static bool AutoContrastActive;

        /// <summary>
        /// The palette state to draw with: the player's choice, or the temporary automatic boost.
        /// Everything that picks colours reads this, so the rest of the code stays unaware of why
        /// high contrast is on.
        /// </summary>
        public static bool HighContrastNow
        {
            get { return HighContrast || (AutoContrast && AutoContrastActive); }
        }

        /// <summary>True when high contrast is on only because of the sunlight.</summary>
        public static bool HighContrastFromSunlight
        {
            get { return !HighContrast && AutoContrast && AutoContrastActive; }
        }

        public static bool Compact
        {
            get { return Density == HudDensity.Compact; }
        }

        public static void Load()
        {
            Density = PlayerPrefs.GetInt(DensityKey, 0) != 0 ? HudDensity.Compact : HudDensity.Comfortable;
            HighContrast = PlayerPrefs.GetInt(ContrastKey, 0) != 0;
            AutoContrast = PlayerPrefs.GetInt(AutoKey, 1) != 0;
            AutoContrastActive = false;
        }

        public static void Save()
        {
            PlayerPrefs.SetInt(DensityKey, Compact ? 1 : 0);
            PlayerPrefs.SetInt(ContrastKey, HighContrast ? 1 : 0);
            PlayerPrefs.SetInt(AutoKey, AutoContrast ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>Allows or forbids the automatic boost. Turning it off drops the boost immediately.</summary>
        public static void SetAutoContrast(bool enabled)
        {
            AutoContrast = enabled;
            if (!enabled)
                AutoContrastActive = false;
            Save();
        }

        public static string DensityLabel
        {
            get { return Compact ? "Compact" : "Comfortable"; }
        }

        public static string ContrastLabel
        {
            get
            {
                if (HighContrastFromSunlight)
                    return "High contrast (sunlight)";
                return HighContrast ? "High contrast" : "Standard";
            }
        }

        /// <summary>The automatic boost as a word, for the settings rows.</summary>
        public static string AutoContrastLabel
        {
            get
            {
                if (!AutoContrast)
                    return "off";
                return AutoContrastActive ? "on - engaged" : "on";
            }
        }

        // ---- Metrics --------------------------------------------------------

        public static float BarHeight
        {
            get { return Compact ? 42f : 48f; }
        }

        public static float RailWidth
        {
            get { return Compact ? 48f : 54f; }
        }

        public static float PanelWidth
        {
            get { return Compact ? 338f : 380f; }
        }

        public static float ChipHeight
        {
            get { return Compact ? 26f : 30f; }
        }

        public static float RailButton
        {
            get { return Compact ? 34f : 40f; }
        }

        public static float TileHeight
        {
            get { return Compact ? 46f : 54f; }
        }

        public static float ToastHeight
        {
            get { return Compact ? 38f : 46f; }
        }

        public static int CardPadding
        {
            get { return Compact ? 6 : 9; }
        }

        public static int CardSpacing
        {
            get { return Compact ? 2 : 3; }
        }

        /// <summary>Row and container heights in a list.</summary>
        public static float Row(float height)
        {
            return Compact ? Mathf.Max(12f, Mathf.Round(height * 0.82f)) : height;
        }

        /// <summary>Box heights for text, scaled more gently so two-line labels still fit.</summary>
        public static float TextHeight(float height)
        {
            return Compact ? Mathf.Max(11f, Mathf.Round(height * 0.9f)) : height;
        }

        public static int Font(int size)
        {
            return Compact ? Mathf.Max(8, Mathf.RoundToInt(size * 0.88f)) : size;
        }

        public static float Icon(float box)
        {
            return Compact ? Mathf.Max(16f, Mathf.Round(box * 0.86f)) : box;
        }

        /// <summary>True for the amber and state-coloured art, which must not be darkened.</summary>
        public static bool AccentArt(string art)
        {
            return art == "button-amber" || art == "button-amber-hover" || art == "tab-active" ||
                   art == "iconbutton-active" || art == "tech-ready" || art == "tech-owned";
        }

        /// <summary>
        /// Darkens neutral chrome under high contrast, leaving accent colours (amber buttons,
        /// state tints) alone so colour still carries meaning.
        /// </summary>
        public static Color Chrome(Color tint)
        {
            if (!HighContrastNow)
                return tint;
            bool neutral = Mathf.Abs(tint.r - tint.g) < 0.06f && Mathf.Abs(tint.g - tint.b) < 0.06f && tint.r > 0.45f;
            if (!neutral)
                return tint;
            return new Color(tint.r * 0.55f, tint.g * 0.55f, tint.b * 0.55f, tint.a);
        }
    }
}
