using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AlpineResort.Game;
using AlpineResort.Sim;
using AlpineResort.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Renders the resort to PNG files with no window and no editor UI, so the mountain and the HUD can
/// be looked at from a terminal or a build machine.
///
/// Both stills come out of the same place: the game boots in play mode, the scene camera draws into
/// a RenderTexture instead of the screen, and the pixels are read back and encoded. The HUD is the
/// awkward half - a screen-space overlay canvas is composited by the windowing system and never
/// reaches a camera, so for that shot the canvas is pointed at a second camera that renders only the
/// UI layer, with post-processing off. The result is the same stack a player sees: post-processed
/// scene, then the interface on top, untouched by bloom or the colour grade.
///
///   Unity -batchmode -projectPath . -executeMethod OffscreenCapture.RunBatch \
///         -captureSize 1920x1080 -captureOut "$(pwd)/Captures" \
///         -logFile "$(pwd)/Logs/capture.log"
///
/// Note the missing -quit: the process has to stay alive long enough to enter play mode. It leaves
/// by itself, with a non-zero exit code if either shot could not be written. -nographics will not
/// work, because the pixels have to be rasterised.
/// </summary>
internal static class OffscreenCapture
{
    private const string PendingKey = "AlpineResort.Capture.Pending";
    private const string DirectoryKey = "AlpineResort.Capture.Directory";
    private const string WidthKey = "AlpineResort.Capture.Width";
    private const string HeightKey = "AlpineResort.Capture.Height";
    private const string StartedKey = "AlpineResort.Capture.StartedTicks";
    private const string PreviousHudKey = "AlpineResort.Capture.PreviousHud";
    private const string PreviousPromptKey = "AlpineResort.Capture.PreviousPrompt";

    private const string HudPreference = "gr_hud_legacy";
    private const string StylePromptPreference = "gr_hud_style_prompt";
    private const float PlayModeStartTimeout = 120f;

    private static bool _driverStarted;

    /// <summary>Batch entry point: records what was asked for, then starts play mode and steps aside.</summary>
    public static void RunBatch()
    {
        if (!Application.isBatchMode)
        {
            Debug.LogError("[capture] This is the headless capture, and it ends by closing the editor. Run it " +
                "with -batchmode -executeMethod OffscreenCapture.RunBatch from a terminal instead.");
            return;
        }

        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            Debug.LogError("[capture] No graphics device, so there is nothing to rasterise. Drop " +
                "-nographics from the command line: the capture draws the scene into a RenderTexture, " +
                "which needs the GPU even though no window is ever opened.");
            EditorApplication.Exit(1);
            return;
        }

        string directory = Argument("-captureOut", Path.Combine(Directory.GetCurrentDirectory(), "Captures"));
        Vector2Int size = ParseSize(Argument("-captureSize", "1920x1080"), new Vector2Int(1920, 1080));

        try
        {
            Directory.CreateDirectory(directory);
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[capture] Cannot write to " + directory + ": " + exception.Message);
            EditorApplication.Exit(1);
            return;
        }

        SessionState.SetString(DirectoryKey, directory);
        SessionState.SetInt(WidthKey, size.x);
        SessionState.SetInt(HeightKey, size.y);
        SessionState.SetString(StartedKey, System.DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
        SessionState.SetBool(PendingKey, true);

        // An IMGUI overlay paints straight to the window, so a camera never sees it and the HUD shot
        // would come out bare. The capture needs the uGUI tree, and the player's own choice goes back
        // afterwards - this is a read, not a change of preference.
        SessionState.SetInt(PreviousHudKey, PlayerPrefs.GetInt(HudPreference, 0));
        PlayerPrefs.SetInt(HudPreference, 0);

        // The one-time "set up your HUD" card lands 1.2 s after the resort opens, which is squarely in
        // the middle of the capture - and showing it marks it as seen, so a capture on a fresh machine
        // would swallow the player's first visit. It is skipped here and the flag is put back after.
        SessionState.SetInt(PreviousPromptKey, PlayerPrefs.GetInt(StylePromptPreference, 0));
        PlayerPrefs.SetInt(StylePromptPreference, 1);
        PlayerPrefs.Save();

        if (HasArgument("-quit"))
        {
            Debug.LogWarning("[capture] The command line carries -quit, which closes the editor as soon as " +
                "this method returns - before play mode and before any pixels are drawn. Remove it from the " +
                "capture command; the process exits by itself when the stills are written.");
        }

        // Play mode loads whatever scene is open, and a batch editor opens none. The resort is built
        // from code, so a bare scene would still render, but without whatever the shipping scene adds.
        OpenBuildScene();

        // Registered here as well as after the reload, because entering play mode only reloads the
        // domain when Enter Play Mode Options leave that on.
        EditorApplication.update -= WaitForPlayMode;
        EditorApplication.update += WaitForPlayMode;

        Debug.Log("[capture] Entering play mode to build the resort, then writing " + size.x + "x" + size.y +
            " stills to " + directory);
        EditorApplication.EnterPlaymode();
    }

    /// <summary>Re-arms the pump once entering play mode has reloaded the scripts.</summary>
    [InitializeOnLoadMethod]
    private static void ResumeAfterReload()
    {
        if (!SessionState.GetBool(PendingKey, false))
            return;

        EditorApplication.update -= WaitForPlayMode;
        EditorApplication.update += WaitForPlayMode;
    }

    /// <summary>
    /// Waits for play mode to actually run, then hands over to <see cref="CaptureDriver"/>. Objects
    /// created before the play-mode scene load would be destroyed with the old scene, which is why the
    /// driver is created from here rather than from the resume hook.
    /// </summary>
    private static void WaitForPlayMode()
    {
        if (!SessionState.GetBool(PendingKey, false))
        {
            EditorApplication.update -= WaitForPlayMode;
            return;
        }

        // Waiting for the resort rather than just for isPlaying: the driver has to be created after
        // play mode has loaded its scene, because a GameObject made before that load is destroyed with
        // the old scene and nothing would ever capture anything.
        if (EditorApplication.isPlaying && FindGame() != null)
        {
            StartDriver();
            return;
        }

        if (ElapsedSinceRequest() < PlayModeStartTimeout)
            return;

        EditorApplication.update -= WaitForPlayMode;
        SessionState.SetBool(PendingKey, false);
        RestorePreferences();
        Debug.LogError(EditorApplication.isPlaying
            ? "[capture] Play mode is running but no ResortGame was created, so the scene does not " +
              "boot the resort. Check that the scene in the build settings is the game."
            : "[capture] Play mode never started, so there was nothing to render. The editor may be " +
              "blocked on a compile error or a dialog.");
        EditorApplication.Exit(1);
    }

    /// <summary>
    /// A second trigger that fires from inside play mode, so the capture does not depend on the editor
    /// update loop still pumping once the game is running. Whichever fires first wins.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartAfterSceneLoad()
    {
        StartDriver();
    }

    private static void StartDriver()
    {
        if (_driverStarted || !SessionState.GetBool(PendingKey, false))
            return;

        _driverStarted = true;
        SessionState.SetBool(PendingKey, false);
        EditorApplication.update -= WaitForPlayMode;

        int width = SessionState.GetInt(WidthKey, 1920);
        int height = SessionState.GetInt(HeightKey, 1080);
        string directory = SessionState.GetString(DirectoryKey, Path.Combine(Directory.GetCurrentDirectory(), "Captures"));

        GameObject host = new GameObject("Offscreen Capture");
        host.AddComponent<CaptureDriver>().Begin(directory, width, height);
    }

    internal static ResortGame FindGame()
    {
        if (ResortGame.Instance != null)
            return ResortGame.Instance;

        return Object.FindAnyObjectByType<ResortGame>();
    }

    private static double ElapsedSinceRequest()
    {
        long ticks;
        if (!long.TryParse(SessionState.GetString(StartedKey, ""), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out ticks))
            return 0.0;

        return (System.DateTime.UtcNow - new System.DateTime(ticks, System.DateTimeKind.Utc)).TotalSeconds;
    }

    /// <summary>Puts the player's HUD preferences back, whoever ended the capture.</summary>
    internal static void RestorePreferences()
    {
        PlayerPrefs.SetInt(HudPreference, SessionState.GetInt(PreviousHudKey, 0));
        PlayerPrefs.SetInt(StylePromptPreference, SessionState.GetInt(PreviousPromptKey, 0));
        PlayerPrefs.Save();
        SessionState.EraseInt(PreviousHudKey);
        SessionState.EraseInt(PreviousPromptKey);
    }

    /// <summary>Opens the first enabled scene in the build settings, which is the one the game ships with.</summary>
    private static void OpenBuildScene()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        for (int i = 0; i < scenes.Length; i++)
        {
            if (!scenes[i].enabled || string.IsNullOrEmpty(scenes[i].path))
                continue;

            if (EditorSceneManager.GetActiveScene().path == scenes[i].path)
                return;

            try
            {
                EditorSceneManager.OpenScene(scenes[i].path, OpenSceneMode.Single);
                Debug.Log("[capture] Opened " + scenes[i].path + " for the capture.");
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("[capture] Could not open " + scenes[i].path + ": " + exception.Message +
                    ". Capturing the currently open scene instead.");
            }
            return;
        }

        Debug.LogWarning("[capture] No enabled scene in the build settings; capturing the currently open " +
            "scene. The resort is assembled from code, so this still works, but lighting and volume " +
            "settings that live in the scene will be missing.");
    }

    private static bool HasArgument(string name)
    {
        string[] arguments = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < arguments.Length; i++)
        {
            if (string.Equals(arguments[i], name, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static string Argument(string name, string fallback)
    {
        string[] arguments = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < arguments.Length - 1; i++)
        {
            if (string.Equals(arguments[i], name, System.StringComparison.OrdinalIgnoreCase))
                return arguments[i + 1];
        }
        return fallback;
    }

    private static Vector2Int ParseSize(string text, Vector2Int fallback)
    {
        string[] parts = (text ?? "").Split('x', 'X');
        int width = 0;
        int height = 0;
        bool parsed = parts.Length == 2 &&
            int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out width) &&
            int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out height);

        if (!parsed || width < 320 || height < 240 || width > 8192 || height > 8192)
        {
            Debug.LogWarning("[capture] -captureSize \"" + text + "\" is not WIDTHxHEIGHT between 320x240 and " +
                "8192x8192; using " + fallback.x + "x" + fallback.y + ".");
            return fallback;
        }

        return new Vector2Int(width, height);
    }
}

/// <summary>
/// Runs inside play mode: waits for the resort to finish loading, then renders the HUD and the
/// mountain into render textures and writes them out.
/// </summary>
internal sealed class CaptureDriver : MonoBehaviour
{
    private const float ReadyTimeout = 240f;
    private const float HudEntrance = 0.45f;
    private const int SettleFrames = 2;
    private const float UiPlaneDistance = 10f;

    private string _directory;
    private int _width;
    private int _height;
    private string _failure;
    private readonly List<string> _written = new List<string>();

    public void Begin(string directory, int width, int height)
    {
        _directory = directory;
        _width = width;
        _height = height;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        yield return Drive(Capture());
        Finish();
    }

    /// <summary>
    /// Steps an inner routine by hand so a fault inside it cannot escape as a console exception and
    /// leave the batch process spinning forever. Disposing the inner iterator still runs its finally.
    /// </summary>
    private IEnumerator Drive(IEnumerator routine)
    {
        while (true)
        {
            object step = null;
            bool moved;
            try
            {
                moved = routine.MoveNext();
                if (moved)
                    step = routine.Current;
            }
            catch (System.Exception exception)
            {
                _failure = "the capture threw " + exception.GetType().Name + ": " + exception.Message;
                Debug.LogException(exception);
                yield break;
            }

            if (!moved)
                yield break;

            yield return step;
        }
    }

    private IEnumerator Capture()
    {
        ResortGame game = null;
        float deadline = Time.realtimeSinceStartup + ReadyTimeout;
        while (true)
        {
            game = OffscreenCapture.FindGame();
            if (game != null && game.Ready && game.GameCamera != null)
                break;

            if (Time.realtimeSinceStartup > deadline)
            {
                _failure = game == null
                    ? "no ResortGame appeared, so the wrong scene was loaded"
                    : "the resort never finished loading (" + game.LoadStage + " " +
                      Mathf.RoundToInt(game.LoadProgress * 100f) + "%)";
                yield break;
            }

            yield return null;
        }

        // The canvas is rendered by a camera, so what the HUD lays out against is the render texture.
        // Matching the screen to it keeps everything that still reads Screen in step as well.
        Screen.SetResolution(_width, _height, false);

        int legacy = SilenceLegacySceneCamera();
        if (legacy > 0)
        {
            Debug.Log("[capture] Paused " + legacy + " legacy AlpineTycoon camera component" +
                (legacy == 1 ? "" : "s") + ": it writes the main camera's transform every frame and would " +
                "reframe the shot. The capture uses the framing ResortGame laid out.");
        }

        if (game.Orbit != null)
            game.Orbit.Snap();

        yield return null;
        yield return null;

        Debug.Log("[capture] Resort is up: day " + game.Sim.Day + ", " + WeatherSystem.Describe(game.Sim.Weather.Current) +
            " " + Mathf.RoundToInt((float)game.Sim.Temperature) + "C, cash " + game.Sim.Cash.ToString("N0", CultureInfo.InvariantCulture) +
            ", HUD " + HudStyle.DensityLabel + " / " + HudStyle.ContrastLabel + ", screen " + Screen.width + "x" +
            Screen.height + " (safe area " + Screen.safeArea + "), device " + SystemInfo.graphicsDeviceType + ".");

        // The interface first: the auto-contrast sensor debounces for 0.9 s after the resort opens and
        // a rebuild would swap the canvas out from under the shot.
        yield return Drive(Shot(game, "hud", true));
        if (_failure != null)
            yield break;

        yield return Drive(Shot(game, "terrain", false));
    }

    private IEnumerator Shot(ResortGame game, string name, bool withHud)
    {
        ResortHudUgui hud = game.Hud as ResortHudUgui;
        Canvas canvas = hud != null ? hud.CanvasForTests : null;
        if (withHud && canvas == null)
        {
            // The HUD builds itself on its first frame after the resort is ready, so the canvas can be
            // a frame or two behind the game.
            float canvasDeadline = Time.realtimeSinceStartup + 30f;
            while (canvas == null && Time.realtimeSinceStartup < canvasDeadline)
            {
                yield return null;
                hud = game.Hud as ResortHudUgui;
                canvas = hud != null ? hud.CanvasForTests : null;
            }
        }

        RenderTexture target = new RenderTexture(_width, _height, 24, RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.Default);
        target.name = "capture " + name;
        if (!target.Create())
        {
            _failure = "could not create a " + _width + "x" + _height + " render texture";
            yield break;
        }

        Camera sceneCamera = game.GameCamera;
        RenderTexture previousTarget = sceneCamera.targetTexture;

        Camera uiCamera = null;
        List<Transform> moved = null;
        List<int> layers = null;

        bool hadCanvas = canvas != null;
        bool canvasEnabled = hadCanvas && canvas.enabled;
        RenderMode canvasMode = hadCanvas ? canvas.renderMode : RenderMode.ScreenSpaceOverlay;
        Camera canvasCamera = hadCanvas ? canvas.worldCamera : null;
        int canvasSorting = hadCanvas ? canvas.sortingOrder : 0;
        float canvasPlane = hadCanvas ? canvas.planeDistance : 100f;
        try
        {
            if (withHud)
            {
                if (hud == null || canvas == null)
                {
                    _failure = game.UsesLegacyHud
                        ? "the HUD fell back to the IMGUI overlay, which paints straight to the window and " +
                          "cannot be captured offscreen (see hud-error.log in the persistent data path)"
                        : "the uGUI HUD never built a canvas";
                    yield break;
                }

                OpenPanel(hud);

                // The rail and panel slide in over 0.24 s; a frame taken mid-slide is not a still of the
                // interface, it is a still of the animation.
                yield return new WaitForSecondsRealtime(HudEntrance);

                // The auto-contrast sensor rebuilds the widget tree, so re-read it rather than keeping a
                // reference to a canvas that may have been destroyed.
                ResortHudUgui current = game.Hud as ResortHudUgui;
                if (current != null && current.CanvasForTests != null && current.CanvasForTests != canvas)
                {
                    canvas = current.CanvasForTests;
                    canvasEnabled = canvas.enabled;
                    canvasMode = canvas.renderMode;
                    canvasCamera = canvas.worldCamera;
                    canvasSorting = canvas.sortingOrder;
                    canvasPlane = canvas.planeDistance;
                    OpenPanel(current);
                    yield return new WaitForSecondsRealtime(HudEntrance);
                }

                int layer = UiLayer();
                moved = new List<Transform>();
                layers = new List<int>();
                MoveToLayer(canvas, layer, moved, layers);

                uiCamera = CreateUiCamera(target, layer, sceneCamera);

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = uiCamera;
                canvas.planeDistance = UiPlaneDistance;
                canvas.enabled = true;
                Canvas.ForceUpdateCanvases();
            }
            else if (canvas != null)
            {
                canvas.enabled = false;
            }

            sceneCamera.targetTexture = target;

            for (int frame = 0; frame < SettleFrames; frame++)
                yield return null;

            Save(target, Path.Combine(_directory, name + ".png"));
        }
        finally
        {
            sceneCamera.targetTexture = previousTarget;

            if (hadCanvas && canvas != null)
            {
                canvas.enabled = canvasEnabled;
                canvas.renderMode = canvasMode;
                canvas.worldCamera = canvasCamera;
                canvas.sortingOrder = canvasSorting;
                canvas.planeDistance = canvasPlane;
            }

            RestoreLayers(moved, layers);

            if (uiCamera != null)
            {
                uiCamera.enabled = false;
                Destroy(uiCamera.gameObject);
            }

            target.Release();
            Destroy(target);
        }
    }

    /// <summary>
    /// The sample scene still carries the pre-overhaul camera script, which writes the main camera's
    /// transform every frame. Whether it runs before or after OrbitCamera is not defined, so leaving it
    /// on would let the framing of a still depend on script order.
    /// </summary>
    private static int SilenceLegacySceneCamera()
    {
        AlpineTycoon[] legacy = Object.FindObjectsByType<AlpineTycoon>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < legacy.Length; i++)
            legacy[i].enabled = false;
        return legacy.Length;
    }

    /// <summary>Opens the management panel the way a player does, by pressing the first rail tab.</summary>
    private static void OpenPanel(ResortHudUgui hud)
    {
        Dictionary<string, RectTransform> regions = new Dictionary<string, RectTransform>();
        hud.GetRegionsForTests(regions);

        RectTransform panel;
        if (regions.TryGetValue("panel", out panel) && panel != null && panel.gameObject.activeInHierarchy)
            return;

        RectTransform rail;
        if (!regions.TryGetValue("rail", out rail) || rail == null)
            return;

        Button[] buttons = rail.GetComponentsInChildren<Button>(true);
        if (buttons.Length > 0)
            buttons[0].onClick.Invoke();
    }

    private static int UiLayer()
    {
        int layer = LayerMask.NameToLayer("UI");
        return layer < 0 ? 5 : layer;
    }

    /// <summary>
    /// The UI camera sees one layer only, so the canvas has to move onto it. Everything is put back
    /// afterwards: the layer is also what a future raycast against the HUD would use.
    /// </summary>
    private static void MoveToLayer(Canvas canvas, int layer, List<Transform> moved, List<int> previous)
    {
        Transform[] nodes = canvas.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < nodes.Length; i++)
        {
            moved.Add(nodes[i]);
            previous.Add(nodes[i].gameObject.layer);
            nodes[i].gameObject.layer = layer;
        }
    }

    private static void RestoreLayers(List<Transform> moved, List<int> previous)
    {
        if (moved == null || previous == null)
            return;

        for (int i = 0; i < moved.Count && i < previous.Count; i++)
        {
            if (moved[i] != null)
                moved[i].gameObject.layer = previous[i];
        }
    }

    /// <summary>
    /// A camera that renders nothing but the canvas, after the scene camera has already filled the
    /// texture. Clearing depth only keeps the scene, and turning post-processing off matters: an
    /// overlay canvas is composited after post, so letting the grade touch the UI would show a HUD
    /// that the game never displays.
    /// </summary>
    private Camera CreateUiCamera(RenderTexture target, int layer, Camera sceneCamera)
    {
        GameObject host = new GameObject("Capture UI Camera");
        host.transform.SetParent(transform, false);

        Camera camera = host.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Depth;
        camera.backgroundColor = Color.clear;
        camera.cullingMask = 1 << layer;
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = UiPlaneDistance * 4f;
        camera.depth = sceneCamera.depth + 10f;
        camera.targetTexture = target;
        camera.allowHDR = false;
        camera.allowMSAA = false;
        camera.useOcclusionCulling = false;
        camera.stereoTargetEye = StereoTargetEyeMask.None;

        UniversalAdditionalCameraData data = host.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = false;
        data.antialiasing = AntialiasingMode.None;
        data.renderShadows = false;
        // An overlay camera is the only render type URP lets clear depth without clearing colour, and
        // it stacks onto the base camera that is drawing the mountain into the same texture.
        data.renderType = CameraRenderType.Overlay;

        return camera;
    }

    private void Save(RenderTexture target, string path)
    {
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;

        Texture2D image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0, false);
        image.Apply(false);

        RenderTexture.active = previous;

        byte[] png = image.EncodeToPNG();
        Destroy(image);

        File.WriteAllBytes(path, png);
        _written.Add(path);
        Debug.Log("[capture] wrote " + path + " (" + target.width + "x" + target.height + ", " +
            Mathf.Max(1, png.Length / 1024) + " KB)");
    }

    private void Finish()
    {
        OffscreenCapture.RestorePreferences();

        if (_failure == null)
        {
            Debug.Log("[capture] Captured " + _written.Count + " still" + (_written.Count == 1 ? "" : "s") + ": " +
                string.Join(", ", _written.ToArray()));
            EditorApplication.Exit(0);
            return;
        }

        Debug.LogError("[capture] FAILED: " + _failure);
        EditorApplication.Exit(1);
    }
}
