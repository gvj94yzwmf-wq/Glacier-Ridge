using System.Collections.Generic;
using System.Text;
using AlpineResort.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AlpineResort.UI
{
    /// <summary>
    /// Startup audit of the screen-space HUD.
    ///
    /// The widget tree is built at runtime, so a wrong sprite name, a missing font or a region that
    /// never got sized fails silently: the game keeps running and simply shows less interface than it
    /// should. This walks the canvas once, immediately after the build, and says in the Console - and
    /// in hud-selftest.log next to hud-error.log - exactly how many widgets exist, which baked sprites
    /// went missing and whether the input plumbing is there.
    ///
    /// Everything here is read-only; it never changes the interface.
    /// </summary>
    public sealed partial class ResortHudUgui
    {
        private const string SelfTestFile = "hud-selftest.log";

        /// <summary>Widget counts for the last self-test, exposed so the pause menu can show them.</summary>
        public int WidgetCount { get; private set; }
        public string SelfTestSummary { get; private set; } = "";
        public bool SelfTestPassed { get; private set; }

        /// <summary>The full report from the last run, for the editor smoke test and for support.</summary>
        public string SelfTestReport { get; private set; } = "";

        /// <summary>Everything the last run considered broken. Empty means the HUD audited clean.</summary>
        public readonly List<string> SelfTestFailures = new List<string>();

        // ---- Editor hooks ---------------------------------------------------

        /// <summary>
        /// Builds the widget tree outside play mode so the editor smoke test can inspect it without
        /// entering Play. The game never calls this; unlike <see cref="EnsureBuilt"/> it does not wait
        /// for <c>Game.Ready</c>, because in edit mode nothing has run Awake to set it.
        /// </summary>
        public bool BuildForSmokeTest(ResortGame game)
        {
            Game = game;
            Built = false;
            _broken = false;
            SelfTestFailures.Clear();
            SelfTestReport = "";

            try
            {
                Build();
                Built = true;
            }
            catch (System.Exception exception)
            {
                _broken = true;
                Built = false;
                SelfTestPassed = false;
                SelfTestFailures.Add("the build threw " + exception.GetType().Name + ": " + exception.Message);
                SelfTestReport = "build failed\n" + exception;
                Debug.LogError("HUD smoke build failed: " + exception);
            }

            return Built;
        }

        /// <summary>The canvas this HUD built, so the editor test can walk it. Null before a build.</summary>
        public Canvas CanvasForTests
        {
            get { return _canvas; }
        }

        /// <summary>The named regions of the HUD, so the editor test can measure them.</summary>
        public void GetRegionsForTests(IDictionary<string, RectTransform> into)
        {
            if (into == null)
                return;
            into["top bar"] = _topBar;
            into["rail"] = _rail;
            into["panel"] = _panel;
            into["minimap"] = _minimap;
            into["banner"] = _banner;
            into["tooltip"] = _tip;
            into["toast root"] = _toastRoot;
            into["first-run card"] = _stylePanel;
        }

        private void RunSelfTest()
        {
            StringBuilder report = new StringBuilder();
            List<string> failures = new List<string>();

            report.AppendLine("HUD self-test - " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine("renderer     uGUI (screen space overlay)");
            report.AppendLine("density      " + HudStyle.DensityLabel + " (type " + HudStyle.Font(13) + "px, panel " +
                HudStyle.PanelWidth + "px, rail " + HudStyle.RailWidth + "px, bar " + HudStyle.BarHeight + "px)");
            report.AppendLine("contrast     " + HudStyle.ContrastLabel);
            report.AppendLine("screen       " + Screen.width + " x " + Screen.height + " @ " +
                (Screen.dpi > 0f ? Mathf.RoundToInt(Screen.dpi) + " dpi" : "unknown dpi"));

            if (_canvas == null)
            {
                failures.Add("no canvas was created");
                Finish(report, failures);
                return;
            }

            Canvas.ForceUpdateCanvases();

            report.AppendLine("canvas       " + _canvas.renderMode + " sorting " + _canvas.sortingOrder +
                " scale " + _canvas.scaleFactor.ToString("0.00") +
                " reference " + (_scaler != null ? _scaler.referenceResolution.x + "x" + _scaler.referenceResolution.y : "none"));

            if (_scaler == null)
                failures.Add("no CanvasScaler, so the HUD will not scale with the window");
            if (Screen.width <= 0 || Screen.height <= 0)
                failures.Add("the screen reports zero size");

            RectTransform root = _canvas.transform as RectTransform;
            if (root == null)
            {
                failures.Add("the canvas has no RectTransform");
                Finish(report, failures);
                return;
            }

            RectTransform[] rects = root.GetComponentsInChildren<RectTransform>(true);
            Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            Image[] images = root.GetComponentsInChildren<Image>(true);
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            ScrollRect[] scrolls = root.GetComponentsInChildren<ScrollRect>(true);
            Slider[] sliders = root.GetComponentsInChildren<Slider>(true);
            InputField[] fields = root.GetComponentsInChildren<InputField>(true);
            Toggle[] toggles = root.GetComponentsInChildren<Toggle>(true);
            Mask[] masks = root.GetComponentsInChildren<Mask>(true);

            WidgetCount = rects.Length;

            int nullFonts = 0;
            int flatImages = 0;
            int clipped = 0;
            List<string> clippedSamples = new List<string>();

            for (int i = 0; i < texts.Length; i++)
            {
                Text text = texts[i];
                if (text.font == null)
                    nullFonts++;
                else if (text.verticalOverflow == VerticalWrapMode.Truncate &&
                         text.preferredHeight > text.rectTransform.rect.height + 1.5f)
                {
                    clipped++;
                    if (clippedSamples.Count < 6)
                        clippedSamples.Add((string.IsNullOrEmpty(text.text) ? "(blank)" : Short(text.text)) +
                            " needs " + Mathf.RoundToInt(text.preferredHeight) + "px in " +
                            Mathf.RoundToInt(text.rectTransform.rect.height) + "px");
                }
            }

            for (int i = 0; i < images.Length; i++)
            {
                if (images[i].sprite == null)
                    flatImages++;
            }

            report.AppendLine("widgets      " + rects.Length + " rects, " + graphics.Length + " graphics (" +
                texts.Length + " text, " + images.Length + " image, " + (graphics.Length - texts.Length - images.Length) + " other), " +
                buttons.Length + " buttons, " + scrolls.Length + " scroll views, " + sliders.Length + " sliders, " +
                fields.Length + " fields, " + toggles.Length + " toggles, " + masks.Length + " masks");
            report.AppendLine("sprites      " + UiSkin.Requests + " lookups, " + UiSkin.Missing.Count +
                " names not found under Resources/Ui" + (UiSkin.Available ? "" : "  (no baked art found at all)"));
            report.AppendLine("fonts        " + (texts.Length - nullFonts) + " of " + texts.Length + " labels have a font");
            report.AppendLine("flat images  " + flatImages + " images are untextured colour blocks (expected for rules and tints)");
            report.AppendLine("clipping     " + clipped + " labels are truncated by their height");

            if (clippedSamples.Count > 0)
            {
                for (int i = 0; i < clippedSamples.Count; i++)
                    report.AppendLine("             " + clippedSamples[i]);
            }

            CheckRegion(report, failures, "top bar", _topBar);
            CheckRegion(report, failures, "icon rail", _rail);
            CheckRegion(report, failures, "panel", _panel);
            CheckRegion(report, failures, "minimap", _minimap);
            CheckRegion(report, failures, "banner", _banner);
            CheckRegion(report, failures, "tooltip", _tip);
            CheckRegion(report, failures, "first-run card", _stylePanel);

            if (_panel != null && _panel.gameObject.activeInHierarchy)
            {
                float panelWidth = _panel.rect.width;
                report.AppendLine("layout       panel " + Mathf.RoundToInt(panelWidth) + "px wide (style says " +
                    HudStyle.PanelWidth + "), rail " + Mathf.RoundToInt(_rail != null ? _rail.rect.width : 0f) +
                    "px (style says " + HudStyle.RailWidth + ")");
            }
            else
            {
                report.AppendLine("layout       management panel is closed (Tab opens it), so its width is unmeasured");
            }

            if (texts.Length == 0)
                failures.Add("no Text widgets exist, so the HUD would be invisible");
            if (graphics.Length < 20)
                failures.Add("only " + graphics.Length + " graphics were built, which is too few for a full HUD");
            if (buttons.Length == 0)
                failures.Add("no buttons were built, so nothing can be clicked");
            if (nullFonts == texts.Length && texts.Length > 0)
                failures.Add("no label has a font, so every label renders blank");
            else if (nullFonts > 0)
                failures.Add(nullFonts + " labels have no font and render blank");

            if (!UiSkin.Available)
                failures.Add("no baked HUD art was found under Resources/Ui");
            for (int i = 0; i < UiSkin.Missing.Count; i++)
                failures.Add("missing sprite " + UiSkin.Missing[i]);

            CheckInputModule(report, failures);

            Finish(report, failures);
        }

        private void CheckRegion(StringBuilder report, List<string> failures, string label, RectTransform region)
        {
            if (region == null)
            {
                failures.Add("the " + label + " was never created");
                return;
            }

            int count = region.GetComponentsInChildren<Graphic>(true).Length;
            bool visible = region.gameObject.activeInHierarchy;
            float width = region.rect.width;
            float height = region.rect.height;
            report.AppendLine("region       " + label + " " + (visible
                    ? Mathf.RoundToInt(width) + "x" + Mathf.RoundToInt(height) + " with " + count + " graphics"
                    : "hidden with " + count + " graphics"));

            // A hidden panel legitimately has no layout, so only an active region can be too small.
            if (visible && (width <= 0.5f || height <= 0.5f))
                failures.Add("the " + label + " has a zero size, so nothing in it can be seen");
            else if (count == 0)
                failures.Add("the " + label + " contains no graphics");
        }

        private void CheckInputModule(StringBuilder report, List<string> failures)
        {
            EventSystem system = EventSystem.current;
            if (system == null)
            {
                // Outside play mode - the editor smoke test - nothing has run OnEnable to set the
                // static, so look for the one the HUD just created before calling it missing.
                system = FindAnyObjectByType<EventSystem>();
            }

            if (system == null)
            {
                failures.Add("no EventSystem, so the HUD cannot receive clicks or scrolling");
                return;
            }

            BaseInputModule module = system.GetComponent<BaseInputModule>();
            report.AppendLine("input        EventSystem with " + (module != null ? module.GetType().Name : "no input module"));

            if (module == null)
                failures.Add("the EventSystem has no input module, so buttons will not respond");
        }

        private void Finish(StringBuilder report, List<string> failures)
        {
            SelfTestPassed = failures.Count == 0;
            string summary = SelfTestPassed
                ? WidgetCount + " widgets, all " + UiSkin.Requests + " sprite lookups resolved, " +
                  HudStyle.DensityLabel + " / " + HudStyle.ContrastLabel
                : failures.Count + (failures.Count == 1 ? " problem" : " problems");
            SelfTestSummary = summary;

            report.AppendLine();
            report.AppendLine(SelfTestPassed ? "RESULT       passed" : "RESULT       failed");
            for (int i = 0; i < failures.Count; i++)
                report.AppendLine("  - " + failures[i]);

            SelfTestFailures.Clear();
            SelfTestFailures.AddRange(failures);
            SelfTestReport = report.ToString();

            if (SelfTestPassed)
            {
                Debug.Log("[HUD] self-test passed: " + summary + ".");
            }
            else
            {
                Debug.LogWarning("[HUD] self-test failed: " + summary + ".\n  - " +
                    string.Join("\n  - ", failures.ToArray()));
                if (Game != null)
                    Game.SetStatus("HUD self-test: " + failures[0] + " (see hud-selftest.log)", 14f, 2);
            }

            try
            {
                System.IO.File.WriteAllText(
                    System.IO.Path.Combine(Application.persistentDataPath, SelfTestFile), report.ToString());
            }
            catch
            {
                // A read-only persistent path must not turn a diagnostic into a failure.
            }
        }

        private static string Short(string value)
        {
            value = value.Replace('\n', ' ');
            return value.Length <= 34 ? value : value.Substring(0, 33) + "\u2026";
        }
    }
}
