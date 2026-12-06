using System.Collections.Generic;
using UnityEngine;

namespace AlpineResort.UI
{
    /// <summary>
    /// Access to the baked HUD art under Assets/Resources/Ui.
    ///
    /// Every texture here is optional: each call returns null when the asset is missing and the
    /// caller falls back to the flat colour it used before. That keeps the HUD working if someone
    /// strips the art out, and lets the icon renderer stay as a safety net.
    /// </summary>
    public static class UiSkin
    {
        public const string Root = "Ui/";

        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();
        private static bool _anyPresent;
        private static bool _probed;

        private static readonly List<string> MissingNames = new List<string>();

        /// <summary>Every sprite name the HUD has asked for since the last domain reload.</summary>
        public static int Requests { get; private set; }

        /// <summary>Names that were asked for and are not in Resources/Ui, in request order.</summary>
        public static IReadOnlyList<string> Missing { get { return MissingNames; } }

        /// <summary>
        /// Clears the request and miss telemetry without dropping the texture cache, so a second
        /// build - another density pass, or a re-run of the editor smoke test - reports its own
        /// wiring rather than inheriting the first one's.
        /// </summary>
        public static void ResetTelemetry()
        {
            Requests = 0;
            MissingNames.Clear();
        }

        /// <summary>True once any skin texture has been found in Resources.</summary>
        public static bool Available
        {
            get
            {
                Probe();
                return _anyPresent;
            }
        }

        public static Texture2D Get(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            Texture2D texture;
            if (Cache.TryGetValue(name, out texture))
                return texture;

            Requests++;
            texture = Resources.Load<Texture2D>(Root + name);
            Cache[name] = texture;
            if (texture != null)
            {
                _anyPresent = true;
            }
            else if (!MissingNames.Contains(name))
            {
                MissingNames.Add(name);
            }
            return texture;
        }

        public static Texture2D Icon(HudIcon icon, bool small)
        {
            string path = small ? "Icons/Small/" + icon : "Icons/" + icon;
            return Get(path);
        }

        /// <summary>Assigns the nine-sliced art to a style, or returns false when it is absent.</summary>
        public static bool Apply(GUIStyle style, string name, int border)
        {
            if (style == null)
                return false;
            Texture2D texture = Get(name);
            if (texture == null)
                return false;
            style.normal.background = texture;
            if (border > 0)
                style.border = new RectOffset(border, border, border, border);
            return true;
        }

        /// <summary>Nine-sliced texture for callers that draw with GUI.DrawTexture.</summary>
        public static Texture2D Nine(string name)
        {
            return Get(name);
        }

        private static void Probe()
        {
            if (_probed)
                return;
            _probed = true;
            Texture2D probe = Get("panel");
            if (probe != null)
                _anyPresent = true;
        }
    }
}
