using System;
using System.Collections;
using System.IO;
using System.Text;
using AlpineResort.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Launches the build's game scene, watches runtime logs, and captures a screenshot.</summary>
internal static class PlayModeSmokeTest
{
    private const string PendingKey = "AlpineResort.PlayModeSmoke.Pending";
    private const string OutputKey = "AlpineResort.PlayModeSmoke.Output";
    private const string StartedKey = "AlpineResort.PlayModeSmoke.Started";
    private const double TimeoutSeconds = 300.0;
    private static readonly StringBuilder Failures = new StringBuilder();
    private static bool _subscribed;
    private static bool _waitingForPlayExit;
    private static bool _batch;
    private static double _startedAt;

    [MenuItem("Tools/Alpine Resort/Run Play Mode Smoke Test")]
    private static void RunFromMenu()
    {
        Begin(false);
    }

    /// <summary>Run with Unity -batchmode -projectPath . -executeMethod PlayModeSmokeTest.RunBatch.</summary>
    public static void RunBatch()
    {
        if (!Application.isBatchMode)
        {
            Debug.LogError("Run PlayModeSmokeTest.RunBatch with Unity -batchmode.");
            return;
        }
        Begin(true);
    }

    private static void Begin(bool batch)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(PendingKey, false))
        {
            Debug.LogError("[play-smoke] Cannot start while Play mode is active or another smoke test is pending.");
            if (batch)
                EditorApplication.Exit(1);
            return;
        }

        string scenePath = FirstEnabledScene();
        if (string.IsNullOrEmpty(scenePath) || !File.Exists(scenePath))
        {
            Debug.LogError("[play-smoke] No enabled existing scene is configured in Build Settings.");
            if (batch)
                EditorApplication.Exit(1);
            return;
        }

        string output = Argument("-smokeScreenshot", Path.Combine("TestResults", "play-mode-smoke.png"));
        try
        {
            string fullOutput = Path.GetFullPath(output);
            string directory = Path.GetDirectoryName(fullOutput);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            output = fullOutput;
        }
        catch (Exception exception)
        {
            Debug.LogError("[play-smoke] Cannot prepare screenshot output: " + exception.Message);
            if (batch)
                EditorApplication.Exit(1);
            return;
        }

        Failures.Length = 0;
        _batch = batch;
        _startedAt = EditorApplication.timeSinceStartup;
        _waitingForPlayExit = false;
        SessionState.SetString(OutputKey, output);
        SessionState.SetBool(PendingKey, true);
        SessionState.SetBool(StartedKey, false);

        try
        {
            if (EditorSceneManager.GetActiveScene().path != scenePath)
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            SubscribeLogs();
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update -= Watchdog;
            EditorApplication.update += Watchdog;
            Debug.Log("[play-smoke] Opening " + scenePath + " in Play mode; screenshot output: " + output);
            EditorApplication.EnterPlaymode();
        }
        catch (Exception exception)
        {
            Failures.AppendLine("Could not start Play mode: " + exception);
            Finish(false);
        }
    }

    [InitializeOnLoadMethod]
    private static void ResumeAfterDomainReload()
    {
        if (!SessionState.GetBool(PendingKey, false))
            return;
        _batch = Application.isBatchMode;
        _startedAt = EditorApplication.timeSinceStartup;
        SubscribeLogs();
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.update -= Watchdog;
        EditorApplication.update += Watchdog;
    }

    private static void SubscribeLogs()
    {
        if (_subscribed)
            return;
        Application.logMessageReceived += OnLogMessage;
        _subscribed = true;
    }

    private static void UnsubscribeLogs()
    {
        if (!_subscribed)
            return;
        Application.logMessageReceived -= OnLogMessage;
        _subscribed = false;
    }

    private static void OnLogMessage(string condition, string stackTrace, LogType type)
    {
        if (!SessionState.GetBool(PendingKey, false) || !SessionState.GetBool(StartedKey, false))
            return;
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            return;
        Failures.AppendLine(type + ": " + condition);
        if (!string.IsNullOrEmpty(stackTrace))
            Failures.AppendLine(stackTrace);
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(PendingKey, false))
            return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            SessionState.SetBool(StartedKey, true);
            _startedAt = EditorApplication.timeSinceStartup;
            SubscribeLogs();
            GameObject host = new GameObject("Play Mode Smoke Test Driver");
            host.hideFlags = HideFlags.HideAndDontSave;
            host.AddComponent<PlayModeSmokeDriver>().Begin(SessionState.GetString(OutputKey, ""));
        }
        else if (state == PlayModeStateChange.ExitingPlayMode)
        {
            _waitingForPlayExit = true;
            UnsubscribeLogs();
        }
        else if (state == PlayModeStateChange.EnteredEditMode && _waitingForPlayExit)
        {
            _waitingForPlayExit = false;
            Finish(Failures.Length == 0);
        }
        else if (state == PlayModeStateChange.EnteredEditMode && !SessionState.GetBool(StartedKey, false))
        {
            Failures.AppendLine("Play mode was cancelled or failed to start.");
            Finish(false);
        }
    }

    private static void Watchdog()
    {
        if (!SessionState.GetBool(PendingKey, false))
        {
            EditorApplication.update -= Watchdog;
            return;
        }
        if (EditorApplication.timeSinceStartup - _startedAt <= TimeoutSeconds)
            return;

        Failures.AppendLine("Timed out waiting for the game scene to become ready and capture a screenshot.");
        if (EditorApplication.isPlaying)
            EditorApplication.ExitPlaymode();
        else
            Finish(false);
    }

    private static void Finish(bool passed)
    {
        UnsubscribeLogs();
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.update -= Watchdog;
        if (_batch && !Application.isBatchMode)
            _batch = false;
        string output = SessionState.GetString(OutputKey, "");
        bool screenshotExists = !string.IsNullOrEmpty(output) && File.Exists(output) && new FileInfo(output).Length > 0;
        if (!screenshotExists)
        {
            passed = false;
            Failures.AppendLine("Screenshot was not created: " + output);
        }
        if (_waitingForPlayExit && SessionState.GetBool(StartedKey, false) && Failures.Length > 0)
            passed = false;

        bool errorsFound = Failures.Length > 0;
        passed &= !errorsFound;
        string report = (passed ? "[play-smoke] PASSED" : "[play-smoke] FAILED") +
            (screenshotExists ? " Screenshot: " + output : "") +
            (errorsFound ? "\n" + Failures : "");
        if (passed)
            Debug.Log(report);
        else
            Debug.LogError(report);
        _waitingForPlayExit = false;
        SessionState.SetBool(PendingKey, false);
        SessionState.SetBool(StartedKey, false);
        SessionState.EraseString(OutputKey);
        if (_batch)
            EditorApplication.Exit(passed ? 0 : 1);
        else if (!passed)
            EditorUtility.DisplayDialog("Play mode smoke test failed", Failures.ToString(), "Close");
    }

    private static string FirstEnabledScene()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        for (int i = 0; i < scenes.Length; i++)
            if (scenes[i].enabled && !string.IsNullOrEmpty(scenes[i].path))
                return scenes[i].path;
        return null;
    }

    private static string Argument(string name, string fallback)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < args.Length; i++)
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        return fallback;
    }
}

/// <summary>Waits for the complete runtime scene, then uses Unity's screenshot capture API.</summary>
internal sealed class PlayModeSmokeDriver : MonoBehaviour
{
    private const float ReadyTimeout = 240f;
    private string _output;

    public void Begin(string output)
    {
        _output = output;
        StartCoroutine(CaptureWhenReady());
    }

    private IEnumerator CaptureWhenReady()
    {
        double deadline = Time.realtimeSinceStartupAsDouble + ReadyTimeout;
        ResortGame game;
        do
        {
            game = ResortGame.Instance;
            if (game != null && game.Ready && game.GameCamera != null)
                break;
            if (Time.realtimeSinceStartupAsDouble >= deadline)
            {
                Debug.LogError("[play-smoke] ResortGame did not become ready before timeout.");
                EditorApplication.ExitPlaymode();
                yield break;
            }
            yield return null;
        } while (true);

        yield return new WaitForEndOfFrame();
        try
        {
            string directory = Path.GetDirectoryName(_output);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            ScreenCapture.CaptureScreenshot(_output);
            double screenshotDeadline = Time.realtimeSinceStartupAsDouble + 15.0;
            while ((!File.Exists(_output) || new FileInfo(_output).Length == 0) &&
                   Time.realtimeSinceStartupAsDouble < screenshotDeadline)
                yield return null;
            if (!File.Exists(_output) || new FileInfo(_output).Length == 0)
                Debug.LogError("[play-smoke] Unity did not write the screenshot to " + _output);
            else
                Debug.Log("[play-smoke] Screenshot captured at " + _output);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }

        // Keep Play mode alive for a short settling window so delayed boot/UI exceptions are collected.
        float settleDeadline = Time.realtimeSinceStartup + 2f;
        while (Time.realtimeSinceStartup < settleDeadline)
            yield return null;
        EditorApplication.ExitPlaymode();
    }
}
