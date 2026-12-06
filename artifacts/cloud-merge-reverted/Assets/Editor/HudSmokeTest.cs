using System.Collections.Generic;
using System.Text;
using AlpineResort.Game;
using AlpineResort.Sim;
using AlpineResort.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds the screen-space HUD outside play mode and audits it: the regions against the style
/// metrics, every sprite the build asked for, the fonts, the input plumbing and the buttons.
///
/// It runs the build twice - Comfortable and Compact - because the metrics, the card padding and the
/// type scale all change with density, and Compact is where a two-line label is most likely to clip.
/// The HUD audits itself during the build too, and its findings are folded into this report.
///
/// Tools > Alpine Resort > Smoke test the uGUI HUD, or headless:
///   Unity -batchmode -quit -projectPath . -executeMethod HudSmokeTest.RunBatch
/// which exits non-zero when anything is wrong.
/// </summary>
internal static class HudSmokeTest
{
    private const string PassedHeader = "HUD SMOKE TEST PASSED";
    private const string FailedHeader = "HUD SMOKE TEST FAILED";
    private const string EventSystemName = "HUD Event System";

    [MenuItem("Tools/Alpine Resort/Smoke test the uGUI HUD")]
    private static void RunFromMenu()
    {
        string report = Run();
        if (report.StartsWith(FailedHeader))
            Debug.LogError(report);
        else
            Debug.Log(report);

        EditorUtility.DisplayDialog("Alpine HUD smoke test", Head(report, 9), "Close");
    }

    /// <summary>Batch entry point, so a command line build can fail on a broken HUD.</summary>
    public static void RunBatch()
    {
        string report = Run();
        Debug.Log(report);

        if (!report.StartsWith(FailedHeader))
            return;

        if (Application.isBatchMode)
            EditorApplication.Exit(1);
        else
            throw new System.Exception("HUD smoke test failed. See the log above.");
    }

    public static string Run()
    {
        List<string> problems = new List<string>();
        List<string> detail = new List<string>();

        HudDensity savedDensity = HudStyle.Density;
        bool savedContrast = HudStyle.HighContrast;
        bool savedAuto = HudStyle.AutoContrastActive;
        try
        {
            // The editor never calls Awake, so the statics hold their defaults; set them explicitly
            // so the report cannot depend on what the last play session left behind.
            HudStyle.HighContrast = false;
            HudStyle.AutoContrastActive = false;

            HudStyle.Density = HudDensity.Comfortable;
            RunOnce(problems, detail);

            HudStyle.Density = HudDensity.Compact;
            RunOnce(problems, detail);
        }
        catch (System.Exception exception)
        {
            problems.Add("the smoke test threw " + exception.GetType().Name + ": " + exception.Message);
        }
        finally
        {
            HudStyle.Density = savedDensity;
            HudStyle.HighContrast = savedContrast;
            HudStyle.AutoContrastActive = savedAuto;
            UiSkin.ResetTelemetry();
        }

        List<string> unique = new List<string>();
        HashSet<string> seen = new HashSet<string>();
        for (int i = 0; i < problems.Count; i++)
        {
            if (seen.Add(problems[i]))
                unique.Add(problems[i]);
        }

        StringBuilder report = new StringBuilder();
        report.AppendLine(unique.Count == 0 ? PassedHeader : FailedHeader);
        for (int i = 0; i < detail.Count; i++)
            report.AppendLine("  " + detail[i]);

        if (unique.Count > 0)
        {
            report.AppendLine();
            for (int i = 0; i < unique.Count; i++)
                report.AppendLine("  - " + unique[i]);
        }

        return report.ToString();
    }

    private static void RunOnce(List<string> problems, List<string> detail)
    {
        string prefix = HudStyle.DensityLabel.ToLowerInvariant() + ": ";
        UiSkin.ResetTelemetry();

        GameObject host = new GameObject("HUD smoke test");
        try
        {
            ResortGame game = host.AddComponent<ResortGame>();
            // AddComponent does not run Awake outside play mode, so seed what the HUD reads.
            game.Sim = new ResortSim(1);
            game.Ready = true;

            ResortHudUgui hud = host.AddComponent<ResortHudUgui>();
            bool built = hud.BuildForSmokeTest(game);

            for (int i = 0; i < hud.SelfTestFailures.Count; i++)
                problems.Add(prefix + hud.SelfTestFailures[i]);

            if (!built)
            {
                problems.Add(prefix + "the HUD did not build, so nothing else could be checked");
                return;
            }

            Canvas canvas = hud.CanvasForTests;
            if (canvas == null)
            {
                problems.Add(prefix + "no canvas exists after a successful build");
                return;
            }

            Canvas.ForceUpdateCanvases();
            int widgets = canvas.GetComponentsInChildren<RectTransform>(true).Length;
            detail.Add(prefix + widgets + " widgets, " + canvas.GetComponentsInChildren<Text>(true).Length + " labels");

            CheckCanvas(prefix, canvas, problems);
            CheckSprites(prefix, canvas, problems);
            CheckButtons(prefix, canvas, problems);
            CheckRegions(prefix, hud, problems, detail);
        }
        catch (System.Exception exception)
        {
            problems.Add(prefix + "the test threw " + exception.GetType().Name + ": " + exception.Message);
        }
        finally
        {
            Object.DestroyImmediate(host);
            DestroyEventSystem();
        }
    }

    private static void CheckCanvas(string prefix, Canvas canvas, List<string> problems)
    {
        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            problems.Add(prefix + "the canvas is not screen-space overlay");
        if (canvas.GetComponent<GraphicRaycaster>() == null)
            problems.Add(prefix + "the canvas has no GraphicRaycaster, so nothing can be clicked");

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            problems.Add(prefix + "the canvas has no CanvasScaler, so it will not scale with the window");
        }
        else if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
        {
            problems.Add(prefix + "the CanvasScaler is not tied to the screen size");
        }

        EventSystem system = EventSystem.current;
        if (system == null)
            system = Object.FindAnyObjectByType<EventSystem>();

        if (system == null)
            problems.Add(prefix + "no EventSystem, so buttons cannot receive clicks");
        else if (system.GetComponent<BaseInputModule>() == null)
            problems.Add(prefix + "the EventSystem has no input module");
    }

    private static void CheckSprites(string prefix, Canvas canvas, List<string> problems)
    {
        if (!UiSkin.Available)
            problems.Add(prefix + "no baked HUD art was found under Resources/Ui");

        IReadOnlyList<string> missing = UiSkin.Missing;
        for (int i = 0; i < missing.Count; i++)
            problems.Add(prefix + "sprite not found in Resources/Ui: " + missing[i]);

        Image[] images = canvas.GetComponentsInChildren<Image>(true);
        int flat = 0;
        int broken = 0;
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image.sprite == null)
            {
                flat++;
                continue;
            }

            if (image.sprite.texture == null)
                broken++;
        }

        if (broken > 0)
            problems.Add(prefix + broken + " images use a sprite whose texture is missing");
        if (flat < 4)
            problems.Add(prefix + "only " + flat + " flat images, which is too few for the rules and tints");

        // Every icon button carries its art on a child called Glyph, and falls back to a "?" label
        // when the sprite is absent - so a null glyph means the icon art never resolved.
        Transform[] all = canvas.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name != "Glyph")
                continue;

            Image glyph = all[i].GetComponent<Image>();
            if (glyph == null || glyph.sprite == null)
                problems.Add(prefix + "an icon button has no glyph sprite (" + all[i].parent.name + ")");
        }
    }

    private static void CheckButtons(string prefix, Canvas canvas, List<string> problems)
    {
        Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
        if (buttons.Length == 0)
        {
            problems.Add(prefix + "no buttons were built");
            return;
        }

        int blind = 0;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].targetGraphic == null)
                blind++;
        }

        if (blind > 0)
            problems.Add(prefix + blind + " buttons have no target graphic, so they cannot highlight");
    }

    private static void CheckRegions(string prefix, ResortHudUgui hud, List<string> problems, List<string> detail)
    {
        Dictionary<string, RectTransform> regions = new Dictionary<string, RectTransform>();
        hud.GetRegionsForTests(regions);

        foreach (KeyValuePair<string, RectTransform> pair in regions)
        {
            if (pair.Value == null)
                problems.Add(prefix + "the " + pair.Key + " was never created");
        }

        RectTransform panel;
        if (!regions.TryGetValue("panel", out panel) || panel == null)
            return;

        // The management panel starts closed, which is why the runtime self-test cannot measure it.
        bool reopened = !panel.gameObject.activeSelf;
        if (reopened)
            panel.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();

        RectTransform rail;
        regions.TryGetValue("rail", out rail);
        RectTransform bar;
        regions.TryGetValue("top bar", out bar);
        detail.Add(prefix + "panel " + Size(panel) + ", rail " + Size(rail) + ", top bar " + Size(bar));

        ExpectWidth(prefix, problems, "the management panel", panel, HudStyle.PanelWidth);
        if (rail != null)
            ExpectWidth(prefix, problems, "the icon rail", rail, HudStyle.RailWidth);
        if (bar != null)
            ExpectHeight(prefix, problems, "the top bar", bar, HudStyle.BarHeight);

        foreach (KeyValuePair<string, RectTransform> pair in regions)
        {
            RectTransform region = pair.Value;
            if (region == null || !region.gameObject.activeInHierarchy)
                continue;

            if (region.rect.width <= 1f || region.rect.height <= 1f)
                problems.Add(prefix + "the " + pair.Key + " measures zero");
        }

        if (reopened)
        {
            panel.gameObject.SetActive(false);
            Canvas.ForceUpdateCanvases();
        }
    }

    private static void ExpectWidth(string prefix, List<string> problems, string label, RectTransform rect, float expected)
    {
        float actual = rect.rect.width;
        if (Mathf.Abs(actual - expected) > 1.5f)
            problems.Add(prefix + label + " is " + Mathf.RoundToInt(actual) + " wide but the style says " +
                Mathf.RoundToInt(expected));
    }

    private static void ExpectHeight(string prefix, List<string> problems, string label, RectTransform rect, float expected)
    {
        float actual = rect.rect.height;
        if (Mathf.Abs(actual - expected) > 1.5f)
            problems.Add(prefix + label + " is " + Mathf.RoundToInt(actual) + " tall but the style says " +
                Mathf.RoundToInt(expected));
    }

    private static string Size(RectTransform rect)
    {
        if (rect == null)
            return "missing";
        return Mathf.RoundToInt(rect.rect.width) + "x" + Mathf.RoundToInt(rect.rect.height);
    }

    /// <summary>The HUD parents its EventSystem to the scene root, so destroying the host leaves it.</summary>
    private static void DestroyEventSystem()
    {
        GameObject system = GameObject.Find(EventSystemName);
        if (system != null)
            Object.DestroyImmediate(system);
    }

    private static string Head(string report, int lines)
    {
        string[] split = report.Replace("\r", "").Split('\n');
        StringBuilder head = new StringBuilder();
        for (int i = 0; i < split.Length && i < lines; i++)
            head.AppendLine(split[i]);
        return head.ToString().TrimEnd();
    }
}
