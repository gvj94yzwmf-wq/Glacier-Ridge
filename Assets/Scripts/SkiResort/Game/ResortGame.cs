using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using AlpineResort.Sim;
using AlpineResort.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AlpineResort.Game
{
    [Serializable]
    public sealed class ResortSlotData
    {
        public int SchemaVersion;
        public int Slot;
        public string ResortName;
        public MountainProfile Mountain;
        public ResortLayoutMode Layout;
        public double HoursPlayed;
        public int SeasonsCompleted;
        public int Day;
        public string SavedAt;
        public string SimulationChecksum;
        public ResortSimState Simulation;
    }

    public static class SaveSlotStore
    {
        public const int SlotCount = 3;
        public const int CurrentSchemaVersion = 6;
        private const string Prefix = "GlacierRidge.SaveSlot.";
        public static string LastLoadError = "";

        private sealed class SlotSummary
        {
            public string Json;
            public ResortSlotData Data;
            public string Error;
        }

        // The menu redraws many times per second; validation hashes the whole save, so
        // reuse the last result until the stored JSON for that slot actually changes.
        private static readonly SlotSummary[] Summaries = new SlotSummary[SlotCount];

        /// <summary>Menu-only load that reuses a validated summary until the slot changes.</summary>
        public static ResortSlotData LoadSummary(int slot, out string error)
        {
            error = "";
            if (slot < 0 || slot >= SlotCount)
            {
                error = "That save slot does not exist.";
                return null;
            }
            string json = PlayerPrefs.GetString(Prefix + slot, string.Empty);
            SlotSummary cached = Summaries[slot];
            if (cached != null && string.Equals(cached.Json, json, StringComparison.Ordinal))
            {
                LastLoadError = cached.Error;
                error = cached.Error;
                return cached.Data;
            }
            ResortSlotData data = Load(slot);
            error = LastLoadError;
            Summaries[slot] = new SlotSummary { Json = json, Data = data, Error = error };
            return data;
        }

        public static ResortSlotData Load(int slot)
        {
            LastLoadError = "";
            if (slot < 0 || slot >= SlotCount)
            {
                LastLoadError = "That save slot does not exist.";
                return null;
            }
            string json = PlayerPrefs.GetString(Prefix + slot, string.Empty);
            if (string.IsNullOrEmpty(json))
                return null;
            ResortSlotData data;
            try { data = JsonUtility.FromJson<ResortSlotData>(json); }
            catch
            {
                LastLoadError = "This resort save could not be read.";
                return null;
            }

            if (data == null || data.Simulation == null)
            {
                LastLoadError = "This resort save is missing its simulation data.";
                return null;
            }
            if (data.SchemaVersion > CurrentSchemaVersion)
            {
                LastLoadError = "This save was created by a newer version of Glacier Ridge.";
                return null;
            }
            if (data.SchemaVersion == CurrentSchemaVersion && !ChecksumMatches(json, data.SimulationChecksum))
            {
                LastLoadError = "This resort save failed its integrity check.";
                return null;
            }

            if (data.SchemaVersion == 3)
            {
                // Version 3 predates the checksum shape this build writes, so the old
                // digest cannot be recomputed without the old model. Require a well-formed
                // digest here; the next save re-signs the migrated state, and newer saves
                // are verified above with the current shape.
                if (string.IsNullOrEmpty(data.SimulationChecksum)
                    || data.SimulationChecksum.Length != 64)
                {
                    LastLoadError = "This resort save failed its integrity check.";
                    return null;
                }
            }

            if (!TryMigrate(data, slot))
            {
                LastLoadError = "This resort save version cannot be migrated.";
                return null;
            }
            return data;
        }

        public static void Save(ResortSlotData data)
        {
            if (data == null || data.Simulation == null || data.Slot < 0 || data.Slot >= SlotCount)
                return;
            data.SchemaVersion = CurrentSchemaVersion;
            data.SavedAt = DateTime.Now.ToString("MMM d, yyyy  h:mm tt");
            data.SimulationChecksum = string.Empty;
            string unsignedJson = JsonUtility.ToJson(data);
            data.SimulationChecksum = HashText(unsignedJson);
            PlayerPrefs.SetString(Prefix + data.Slot, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
            Summaries[data.Slot] = null;
        }

        private static bool TryMigrate(ResortSlotData data, int requestedSlot)
        {
            int version = data.SchemaVersion;
            if (version < 0)
                return false;

            if (version == 0)
            {
                // Version 0 is the existing unversioned PlayerPrefs format.
                data.Slot = requestedSlot;
                if (string.IsNullOrEmpty(data.ResortName)) data.ResortName = "Glacier Ridge";
                if (data.Day <= 0) data.Day = Math.Max(1, data.Simulation.Day);
                if (data.SeasonsCompleted < 0) data.SeasonsCompleted = 0;
                if (data.HoursPlayed < 0.0) data.HoursPlayed = 0.0;
                if ((int)data.Mountain < 0 || (int)data.Mountain > (int)MountainProfile.WhistlerBlackcomb)
                    data.Mountain = MountainProfile.Stratton;
            }

            if (version <= 3)
            {
                // Version 4 adds the staff research offer and per-run surface/groom data.
                // Older saves deserialise the missing enum as Powder and the day as zero,
                // so reclassify each run from its saved snow.
                ResortSimState simulation = data.Simulation;
                if (simulation != null && simulation.Runs != null)
                {
                    for (int i = 0; i < simulation.Runs.Length; i++)
                    {
                        Run run = simulation.Runs[i];
                        if (run == null)
                            continue;
                        run.Surface = SnowSurfaceModel.Classify(run, simulation.Weather,
                            simulation.Temperature, simulation.Day);
                    }
                }
            }

            // Version 5 digests the stored save text instead of parsed doubles. Older
            // checksums cannot be verified reliably, so accept them and re-sign on the
            // next save.
            // Version 6 adds guest-service facilities, lift corridor surveys and per-run
            // ski records. Missing fields load as empty lists or zero, so older saves
            // continue with no facilities and no ski records.
            data.SchemaVersion = CurrentSchemaVersion;
            return true;
        }

        /// <summary>
        /// Checks the digest against the stored JSON text. JsonUtility can change a double
        /// by one bit when it reads it back, so a digest recomputed from parsed doubles
        /// would reject intact saves.
        /// </summary>
        private static bool ChecksumMatches(string json, string storedChecksum)
        {
            if (string.IsNullOrEmpty(storedChecksum))
                return false;
            string unsignedJson = WithoutChecksum(json);
            return unsignedJson != null
                && string.Equals(storedChecksum, HashText(unsignedJson), StringComparison.Ordinal);
        }

        private static string WithoutChecksum(string json)
        {
            const string key = "\"SimulationChecksum\":\"";
            int start = json.IndexOf(key, StringComparison.Ordinal);
            if (start < 0)
                return null;
            int valueStart = start + key.Length;
            int end = json.IndexOf('"', valueStart);
            if (end < 0)
                return null;
            return json.Substring(0, valueStart) + json.Substring(end);
        }

        private static string HashText(string text)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "");
        }

        public static void Delete(int slot)
        {
            if (slot < 0 || slot >= SlotCount)
                return;
            PlayerPrefs.DeleteKey(Prefix + slot);
            PlayerPrefs.Save();
            Summaries[slot] = null;
        }
    }

    public enum BuildTool
    {
        None,
        Run,
        Lift,
        SnowCannon
    }

    /// <summary>Owns the simulation, the world and the game loop.</summary>
    public sealed class ResortGame : MonoBehaviour
    {
        // Daily simulation work is intentionally bounded so a slow render frame can
        // catch up without triggering an unbounded burst of resort updates.
        private const int MaxCatchUpDaysPerFrame = 2;

        public static ResortGame Instance;

        [System.NonSerialized] public ResortSim Sim;
        public ResortVisuals Visuals;
        public AlpineTerrain Terrain;
        public OrbitCamera Orbit;
        public SkiPlayer Skier;
        public ResortHud Hud;
        public ResortAudio Audio;
        public Camera GameCamera;

        public float DaySeconds = 16f;
        public float Speed = 1f;
        public bool Paused;
        private readonly SimClock _clock = new SimClock();
        public float DayProgress { get { return _clock.DayProgress; } }
        public bool AudioEnabled
        {
            get { return Audio == null || Audio.Enabled; }
            set
            {
                if (Audio != null)
                    Audio.Enabled = value;
                PlayerPrefs.SetInt("GlacierRidge.AudioEnabled", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
        public string Status = "";
        public float StatusUntil;
        public int SelectedRunId = -1;
        public int SelectedLiftId = -1;
        private int _skiRunId = -1;
        public string PendingLiftSurvey = "";

        public BuildTool Tool = BuildTool.None;
        public LiftKind ToolLiftKind = LiftKind.Chair4;
        public SnowGunType ToolSnowGunType = SnowGunType.FanGun;
        public bool HasFirstPoint;
        public Vector3 FirstPoint;
        public bool AwaitingBuildConfirmation;
        public Vector3 PendingSecondPoint;
        public Vector3 CursorPoint;
        public bool CursorOnTerrain;
        public float PendingCost;
        public float PendingRunAveragePitchPercent;
        public float PendingRunSteepest30mPitchPercent;
        public string PendingRunRating = "";
        public float SnowCannonYaw;
        public string PendingWarning = "";
        public string PendingAdvisory = "";
        public bool MenuOpen = true;
        public int CurrentSlot = -1;
        public ResortLayoutMode Layout = ResortLayoutMode.Starter;
        public bool SlotTransitionInProgress;
        public string SlotTransitionMessage = "";
        public int GraphicsPreset { get; private set; }
        public float SnowParticleScale { get; private set; } = 1f;
        public bool CinematicLookEnabled { get; private set; } = true;
        public MapOverlay ActiveOverlay { get; private set; }
        public bool SnowCoverageOverlay { get { return ActiveOverlay == MapOverlay.Snowmaking; } }
        public bool ResortNetworkOverlay { get { return ActiveOverlay == MapOverlay.Network; } }

        private LineRenderer _previewLine;
        private GameObject _firstMarker;
        private GameObject _cursorMarker;
        private GameObject _buildBoundary;
        private GameObject _snowLancePreview;
        private GameObject _snowFanPreview;
        private Material _previewGood;
        private Material _previewBad;
        private Material _previewAdvisory;
        private ParticleSystem _snowfall;
        private Light _sun;
        private Volume _cinematicVolume;
        private GameObject _snowObject;
        private ParticleSystem _cloudCover;
        private Material _cloudMaterial;
        private Texture2D _cloudTexture;
        private Color _targetSunColor;
        private Color _targetFogColor;
        private Color _targetAmbientSky;
        private Color _targetAmbientEquator;
        private Color _targetAmbientGround;
        private float _targetSunIntensity;
        private float _targetFogStart;
        private float _targetFogEnd;
        private float _targetCloudOpacity;
        private float _cloudOpacity;
        private float _visualClockSeconds = 115f;
        private bool _weatherLookInitialized;
        private const float VisualDayDurationSeconds = 480f;
        private const string GraphicsPresetKey = "GlacierRidge.GraphicsPreset";
        private const string SnowParticleScaleKey = "GlacierRidge.SnowParticleScale";
        private const string CinematicLookKey = "GlacierRidge.CinematicLook";
        private double _loadedHours;
        private float _sessionSeconds;
        private float _autosaveTimer;
        private int _focusLiftIndex = -1;
        private readonly List<float> _trailDistanceScratch = new List<float>(128);
        private const string PendingMountainKey = "GlacierRidge.PendingMountain";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<ResortGame>() != null)
                return;
            GameObject game = new GameObject("Alpine Tycoon Resort");
            game.AddComponent<ResortGame>();
        }

        private void Awake()
        {
            Instance = this;
            GraphicsPreset = Mathf.Clamp(PlayerPrefs.GetInt(GraphicsPresetKey, 1), 0, 2);
            SnowParticleScale = Mathf.Clamp(PlayerPrefs.GetFloat(SnowParticleScaleKey, 1f), 0.35f, 1.5f);
            CinematicLookEnabled = PlayerPrefs.GetInt(CinematicLookKey, 1) != 0;
            AlpineTerrain.ActiveProfile = (MountainProfile)PlayerPrefs.GetInt(PendingMountainKey, (int)MountainProfile.Stratton);
            Sim = new ResortSim(1);
            DisableLegacyCamera();
            BuildWorld();
            // The menu shows an unscattered terrain unless we plant its forest here.
            // Slot loads scatter once more after the real run corridors are seeded.
            Terrain.ScatterTrees(null);
            MenuOpen = true;
            Paused = true;
            if (Orbit != null)
                Orbit.enabled = false;
            ApplyWeatherLook();
            if (!MenuOpen)
                SetStatus("WASD pan · Shift fast pan · mouse wheel or +/- zoom · right mouse orbit", 8f);
        }

        private void Start()
        {
            // The sample scene still carries the pre-overhaul AlpineTycoon camera.
            // It writes the main camera every frame, so it must stay off or it fights
            // OrbitCamera as soon as the resort view starts.
            DisableLegacyCamera();
            if (Orbit != null)
                Orbit.Snap();
        }

        private void DisableLegacyCamera()
        {
            AlpineTycoon legacy = FindAnyObjectByType<AlpineTycoon>();
            if (legacy != null)
                legacy.enabled = false;
        }

        private void Update()
        {
            if (Sim == null)
                return;
            if (Hud != null && Hud.TutorialOpen)
            {
                // IMGUI owns the tutorial buttons, but OrbitCamera updates itself.
                // Freeze it alongside the simulation so the camera cannot drift
                // behind the modal tutorial panel.
                if (Orbit != null)
                {
                    Orbit.InputEnabled = false;
                    Orbit.PointerInputEnabled = false;
                    Orbit.PanEnabled = false;
                }
                return;
            }

            ReadGlobalInput();
            _visualClockSeconds += Time.unscaledDeltaTime;
            BlendWeatherLook(Time.unscaledDeltaTime);
            if (Audio != null)
                Audio.UpdateState(Sim, Skier);
            if (MenuOpen)
                return;

            UpdateBuildPreview();

            bool skiing = Skier != null && Skier.Active;
            if (Orbit != null)
            {
                Orbit.InputEnabled = !skiing;
                Orbit.PointerInputEnabled = !skiing && !Hud.PointerOverUi;
                Orbit.PanEnabled = Tool == BuildTool.None;
            }

            _sessionSeconds += Time.unscaledDeltaTime;
            _autosaveTimer += Time.unscaledDeltaTime;
            if (_autosaveTimer >= 20f)
            {
                _autosaveTimer = 0f;
                SaveCurrentSlot();
            }

            if (skiing)
                return;

            if (!Paused && !Sim.CalendarPaused)
            {
                // Fixed-rate clock: frame time is spent in equal steps and a long frame
                // advances at most MaxCatchUpDaysPerFrame days.
                _clock.DaySeconds = Mathf.Max(1f, DaySeconds);
                float frameDelta = Time.unscaledDeltaTime;
                int catchUpDays = 0;
                while (catchUpDays < MaxCatchUpDaysPerFrame && !Sim.CalendarPaused)
                {
                    int finished = _clock.Advance(frameDelta, Speed, paused: false, maxDays: 1);
                    frameDelta = 0f;
                    if (finished <= 0)
                        break;
                    AdvanceDay(resetDayProgress: false);
                    catchUpDays += finished;
                }
            }

            if (Visuals != null)
                Visuals.UpdateVisuals(Time.unscaledDeltaTime, Sim);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveCurrentSlot();
        }

        private void OnApplicationQuit()
        {
            SaveCurrentSlot();
        }

        public void BeginNewSlot(int slot, MountainProfile mountain)
        {
            BeginNewSlot(slot, mountain, ResortLayoutMode.Starter);
        }

        public void BeginNewSlot(int slot, MountainProfile mountain, ResortLayoutMode layout)
        {
            if (slot < 0 || slot >= SaveSlotStore.SlotCount || SlotTransitionInProgress)
                return;
            // Keep the old payload until the replacement build succeeds and saves over it;
            // a failed transition must not destroy a playable save.
            PlayerPrefs.SetInt(PendingMountainKey, (int)mountain);
            PlayerPrefs.Save();
            StartCoroutine(TransitionToSlot(slot, mountain, null, layout));
        }

        public void ContinueSlot(int slot)
        {
            ResortSlotData data = SaveSlotStore.Load(slot);
            if (data == null || data.Simulation == null || SlotTransitionInProgress)
                return;
            StartCoroutine(TransitionToSlot(slot, data.Mountain, data, data.Layout));
        }

        private IEnumerator TransitionToSlot(int slot, MountainProfile mountain, ResortSlotData savedData,
            ResortLayoutMode layout)
        {
            SlotTransitionInProgress = true;
            SlotTransitionMessage = savedData == null ? "BUILDING YOUR MOUNTAIN..." : "RESTORING YOUR RESORT...";
            MenuOpen = true;
            Paused = true;
            if (Orbit != null)
                Orbit.enabled = false;
            yield return null;
            ClearGeneratedWorld();
            yield return null;

            try
            {
                AlpineTerrain.ActiveProfile = mountain;
                Layout = layout;
                AlpineTerrain.BorderTrails = Layout == ResortLayoutMode.FullMountain;
                CurrentSlot = slot;
                _clock.Reset();
                Speed = 1f;
                Status = "";
                StatusUntil = 0f;
                SelectedRunId = -1;
                SelectedLiftId = -1;
                PendingLiftSurvey = "";
                Tool = BuildTool.None;
                HasFirstPoint = false;
                AwaitingBuildConfirmation = false;
                CursorOnTerrain = false;
                PendingCost = 0f;
                PendingWarning = "";
                _loadedHours = savedData != null ? savedData.HoursPlayed : 0.0;
                _sessionSeconds = 0f;
                _autosaveTimer = 0f;
                Sim = new ResortSim(1);

                BuildWorld();
                if (savedData == null)
                {
                    if (Layout == ResortLayoutMode.FullMountain)
                        MountainNetwork.Seed(Sim, Visuals, mountain);
                    else
                        SeedStartingResort();
                    // SyncResort rebuilds the forest once, after every seeded run
                    // corridor is known, including on the normal build-tool path.
                    Visuals.SyncResort(Sim, true);
                }
                else
                {
                    Sim.RestoreState(savedData.Simulation);
                    // SyncResort adds the restored run visuals and performs the one
                    // forest rebuild after the run corridors are known. Full-mountain
                    // runs keep the roster's OSM path instead of a generic S curve.
                    Visuals.SyncResort(Sim, true, null,
                        layout == ResortLayoutMode.FullMountain
                            ? (System.Func<Run, List<Vector3>>)(run => MountainNetwork.SavedRunPath(mountain, run))
                            : null);
                    for (int i = 0; i < Sim.SnowCannons.Count; i++)
                        Visuals.AddSnowCannon(Sim.SnowCannons[i]);
                }
                ApplyWeatherLook();
                MenuOpen = false;
                Paused = false;
                if (Orbit != null)
                    Orbit.enabled = true;
                SlotTransitionMessage = "";
                if (savedData == null && Hud != null)
                    Hud.ShowTutorial();
                SaveCurrentSlot();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                MenuOpen = true;
                Paused = true;
                SlotTransitionMessage = "Could not start the resort: " + exception.Message;
            }
            finally
            {
                SlotTransitionInProgress = false;
            }
        }

        private void ClearGeneratedWorld()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
            Terrain = null;
            Visuals = null;
            Skier = null;
            _previewLine = null;
            _firstMarker = null;
            _cursorMarker = null;
            _snowLancePreview = null;
            _snowFanPreview = null;
            _snowfall = null;
            _snowObject = null;
            if (_cloudMaterial != null)
            {
                if (Application.isPlaying) Destroy(_cloudMaterial);
                else DestroyImmediate(_cloudMaterial);
            }
            if (_cloudTexture != null)
            {
                if (Application.isPlaying) Destroy(_cloudTexture);
                else DestroyImmediate(_cloudTexture);
            }
            _cloudCover = null;
            _cloudMaterial = null;
            _cloudTexture = null;
        }

        public void SaveCurrentSlot()
        {
            if (CurrentSlot < 0 || CurrentSlot >= SaveSlotStore.SlotCount || Sim == null || MenuOpen)
                return;
            ResortSlotData data = new ResortSlotData
            {
                Slot = CurrentSlot,
                ResortName = "Glacier Ridge",
                Mountain = AlpineTerrain.ActiveProfile,
                Layout = Layout,
                HoursPlayed = _loadedHours + (_sessionSeconds / 3600.0),
                SeasonsCompleted = Sim.SeasonsCompleted,
                Day = Sim.Day,
                Simulation = Sim.CaptureState()
            };
            SaveSlotStore.Save(data);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // ---- World assembly --------------------------------------------------

        private void BuildWorld()
        {
            AlpineTerrain.BorderTrails = Layout == ResortLayoutMode.FullMountain;
            GameCamera = Camera.main;
            if (GameCamera == null)
                GameCamera = FindAnyObjectByType<Camera>();
            if (GameCamera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                GameCamera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            GameCamera.enabled = true;
            GameCamera.fieldOfView = 55f;
            GameCamera.nearClipPlane = 0.3f;
            GameCamera.farClipPlane = 4000f;
            GameCamera.clearFlags = CameraClearFlags.Skybox;
            // The legacy AlpineTycoon camera turns these off; restore them for the resort view.
            GameCamera.allowMSAA = true;
            GameCamera.allowHDR = true;
            GameCamera.targetTexture = null;
            GameCamera.rect = new Rect(0f, 0f, 1f, 1f);
            ConfigurePresentationQuality();

            GameObject sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(transform, false);
            _sun = sunObject.AddComponent<Light>();
            _sun.type = LightType.Directional;
            // Keep the snow white under direct light; warm light made the whole mountain read yellow.
            _sun.color = new Color(0.96f, 0.985f, 1f);
            _sun.intensity = 1.45f;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.9f;
            _sun.shadowBias = 0.025f;
            // Keep the shadow contact close to the terrain; a large normal bias makes the mountain look flat.
            _sun.shadowNormalBias = 0.28f;
            // Cross-lit from the south-west so the mountain's faces read as slopes, not a white dome.
            _sun.transform.rotation = Quaternion.Euler(33f, 128f, 0f);
            RenderSettings.sun = _sun;

            SetupSky();
            SetupCinematicVolume();

            GameObject terrainObject = new GameObject("Alpine Terrain");
            terrainObject.transform.SetParent(transform, false);
            Terrain = terrainObject.AddComponent<AlpineTerrain>();
            Terrain.Build();
            Terrain.SetSeasonalSnowCoverage((float)Sim.SeasonalSnowCoverage);

            GameObject visualsObject = new GameObject("Resort");
            visualsObject.transform.SetParent(transform, false);
            Visuals = visualsObject.AddComponent<ResortVisuals>();
            Visuals.Initialize(Terrain);
            Visuals.SetSeasonalState((float)Sim.SeasonalSnowCoverage);
            if (ActiveOverlay != MapOverlay.None)
                RefreshMapOverlay();

            Orbit = GameCamera.GetComponent<OrbitCamera>();
            if (Orbit == null)
                Orbit = GameCamera.gameObject.AddComponent<OrbitCamera>();
            Orbit.Camera = GameCamera;
            Orbit.Target = AlpineTerrain.ActiveProfile == MountainProfile.Stratton
                ? new Vector3(-150f, 105f, -80f)
                : AlpineTerrain.ActiveProfile == MountainProfile.WhistlerBlackcomb
                    ? new Vector3(170f, 105f, -100f)
                    : new Vector3(-210f, 440f, -335f);
            Orbit.Yaw = 181f;
            Orbit.Pitch = 34f;
            Orbit.Distance = AlpineTerrain.ActiveProfile == MountainProfile.Stratton ? 320f
                : AlpineTerrain.ActiveProfile == MountainProfile.WhistlerBlackcomb ? 650f : 390f;
            Orbit.MinimumDistance = 72f;
            Orbit.Snap();

            GameObject skierObject = new GameObject("Player Skier");
            skierObject.transform.SetParent(transform, false);
            Skier = skierObject.AddComponent<SkiPlayer>();
            Skier.Initialize(GameCamera);
            Skier.RunCompleted += OnSkiRunCompleted;

            CreatePreviewObjects();
            CreateSnowfall();
            CreateCloudCover();

            Audio = GetComponent<ResortAudio>();
            if (Audio == null)
                Audio = gameObject.AddComponent<ResortAudio>();
            Audio.Initialize();
            Audio.Enabled = PlayerPrefs.GetInt("GlacierRidge.AudioEnabled", 1) != 0;

            CreateHud();
        }

        private void CreateHud()
        {
            Hud = GetComponent<ResortHud>();
            if (Hud == null)
                Hud = gameObject.AddComponent<ResortHud>();
            Hud.Game = this;
            Hud.ResetForSlot(AlpineTerrain.ActiveProfile);
        }

        private void ConfigurePresentationQuality()
        {
            MeshKit.SetDetailLevel(GraphicsPreset);
            AlpineTerrain.SetDetailLevel(GraphicsPreset);
            float shadowDistance = GraphicsPreset == 0 ? 720f : GraphicsPreset == 1 ? 1120f : 1500f;
            int shadowMapSize = GraphicsPreset == 0 ? 1024 : 2048;
            int cascades = GraphicsPreset == 0 ? 1 : 2;
            int antiAliasing = GraphicsPreset == 0 ? 2 : 4;
            QualitySettings.shadowDistance = shadowDistance;
            QualitySettings.shadowResolution = GraphicsPreset == 0 ? UnityEngine.ShadowResolution.Medium : GraphicsPreset == 1 ? UnityEngine.ShadowResolution.High : UnityEngine.ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = cascades;
            QualitySettings.antiAliasing = antiAliasing;

            UniversalRenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null)
                return;

            // The default PC shadow distance was 50 m, shorter than the camera's distance to the resort.
            // Extend it across the playable mountain so trees, lifts and terrain shape cast visible shadows.
            pipeline.shadowDistance = shadowDistance;
            pipeline.shadowCascadeCount = cascades;
            pipeline.mainLightShadowmapResolution = shadowMapSize;
            pipeline.msaaSampleCount = antiAliasing;
            pipeline.supportsCameraDepthTexture = GraphicsPreset == 2;
            pipeline.supportsCameraOpaqueTexture = false;

            UniversalAdditionalCameraData cameraData = GameCamera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.requiresDepthTexture = GraphicsPreset == 2;
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
            QualitySettings.lodBias = GraphicsPreset == 0 ? 1f : GraphicsPreset == 1 ? 1.35f : 1.8f;
            QualitySettings.anisotropicFiltering = GraphicsPreset == 0
                ? AnisotropicFiltering.Disable
                : GraphicsPreset == 1
                    ? AnisotropicFiltering.Enable
                    : AnisotropicFiltering.ForceEnable;
        }

        public void SetGraphicsPreset(int preset)
        {
            GraphicsPreset = Mathf.Clamp(preset, 0, 2);
            PlayerPrefs.SetInt(GraphicsPresetKey, GraphicsPreset);
            PlayerPrefs.Save();
            if (GameCamera != null)
                ConfigurePresentationQuality();
            string[] names = { "Performance", "High", "Ultra" };
            SetStatus(names[GraphicsPreset] + " graphics applied. Shadow range and detail updated.", 4f);
        }

        public void SetSnowParticleScale(float scale)
        {
            SnowParticleScale = Mathf.Clamp(scale, 0.35f, 1.5f);
            PlayerPrefs.SetFloat(SnowParticleScaleKey, SnowParticleScale);
            PlayerPrefs.Save();
            ApplyWeatherLook();
        }

        public void SetSnowCoverageOverlay(bool enabled)
        {
            SetMapOverlay(enabled ? MapOverlay.Snowmaking : MapOverlay.None);
        }

        public void SetResortNetworkOverlay(bool enabled)
        {
            SetMapOverlay(enabled ? MapOverlay.Network : MapOverlay.None);
        }

        /// <summary>Turns one map overlay on, or turns it off when it is already active.</summary>
        public void ToggleMapOverlay(MapOverlay overlay)
        {
            SetMapOverlay(ActiveOverlay == overlay ? MapOverlay.None : overlay);
        }

        public void SetMapOverlay(MapOverlay overlay)
        {
            ActiveOverlay = overlay;
            RefreshMapOverlay();
        }

        /// <summary>Redraws the active map overlay from the current simulation state.</summary>
        public void RefreshMapOverlay()
        {
            if (Visuals == null || Sim == null)
                return;
            Visuals.SetSnowCoverageOverlay(ActiveOverlay == MapOverlay.Snowmaking, Sim);
            Visuals.SetResortNetworkOverlay(ActiveOverlay == MapOverlay.Network, Sim);
            Visuals.SetAnalysisOverlay(ActiveOverlay, Sim);
        }

        public void SetCinematicLook(bool enabled)
        {
            CinematicLookEnabled = enabled;
            PlayerPrefs.SetInt(CinematicLookKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (_cinematicVolume != null)
                _cinematicVolume.enabled = enabled;
            SetStatus(enabled ? "Cinematic alpine grading enabled." : "Natural color grading enabled.", 3f);
        }

        private void SetupCinematicVolume()
        {
            GameObject volumeObject = new GameObject("Alpine cinematic grading");
            volumeObject.transform.SetParent(transform, false);
            Volume volume = volumeObject.AddComponent<Volume>();
            _cinematicVolume = volume;
            volume.enabled = CinematicLookEnabled;
            volume.isGlobal = true;
            volume.priority = 5f;
            volume.weight = 1f;
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();

            ColorAdjustments color = volume.profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.12f);
            color.contrast.Override(14f);
            color.saturation.Override(10f);
            color.colorFilter.Override(new Color(0.96f, 0.985f, 1f, 1f));

            Tonemapping tonemapping = volume.profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            Bloom bloom = volume.profile.Add<Bloom>(true);
            bloom.threshold.Override(1.18f);
            bloom.intensity.Override(0.28f);
            bloom.scatter.Override(0.62f);
            bloom.tint.Override(new Color(0.78f, 0.88f, 1f, 1f));

            Vignette vignette = volume.profile.Add<Vignette>(true);
            vignette.intensity.Override(0.14f);
            vignette.smoothness.Override(0.78f);
            vignette.rounded.Override(true);

            FilmGrain grain = volume.profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.08f);
            grain.response.Override(0.75f);
        }

        private void SetupSky()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                Material sky = new Material(skyShader);
                sky.name = "Alpine sky";
                if (sky.HasProperty("_SkyTint"))
                    sky.SetColor("_SkyTint", new Color(0.30f, 0.50f, 0.78f));
                if (sky.HasProperty("_GroundColor"))
                    sky.SetColor("_GroundColor", new Color(0.68f, 0.74f, 0.84f));
                if (sky.HasProperty("_AtmosphereThickness"))
                    sky.SetFloat("_AtmosphereThickness", 1.05f);
                if (sky.HasProperty("_Exposure"))
                    sky.SetFloat("_Exposure", 1.18f);
                if (sky.HasProperty("_SunDisk"))
                    sky.SetFloat("_SunDisk", 2f);
                if (sky.HasProperty("_SunSize"))
                    sky.SetFloat("_SunSize", 0.045f);
                RenderSettings.skybox = sky;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.70f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.66f, 0.76f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.36f, 0.44f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.92f);
            RenderSettings.fogStartDistance = 700f;
            RenderSettings.fogEndDistance = 2900f;
        }

        private void CreateCloudCover()
        {
            GameObject cloudObject = new GameObject("High alpine cloud cover");
            cloudObject.transform.SetParent(transform, false);
            _cloudCover = cloudObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = _cloudCover.main;
            main.loop = true;
            main.prewarm = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(80f, 135f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(260f, 460f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(72f, 138f);
            main.startSizeZ = 1f;
            main.startColor = Color.white;
            main.maxParticles = GraphicsPreset == 0 ? 24 : GraphicsPreset == 1 ? 48 : 72;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = _cloudCover.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = _cloudCover.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2600f, 1f, 2600f);
            shape.position = new Vector3(0f, 225f, 0f);

            ParticleSystem.VelocityOverLifetimeModule drift = _cloudCover.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = 0.42f;
            drift.y = 0.015f;
            drift.z = -0.16f;

            ParticleSystem.ColorOverLifetimeModule fade = _cloudCover.colorOverLifetime;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.84f, 0.18f),
                    new GradientAlphaKey(0.84f, 0.74f),
                    new GradientAlphaKey(0f, 1f)
                });
            fade.enabled = true;
            fade.color = gradient;

            ParticleSystemRenderer renderer = _cloudCover.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            // Sprites/Default reliably honours the texture and particle alpha. The URP
            // particle shader defaults to opaque when created at runtime, which produced
            // rectangular cloud cards over the mountain.
            Shader cloudShader = Shader.Find("Sprites/Default");
            if (cloudShader == null)
                cloudShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (cloudShader != null)
            {
                _cloudMaterial = new Material(cloudShader);
                _cloudMaterial.name = "Procedural alpine cloud";
                _cloudTexture = CreateCloudTexture();
                Color cloudColor = new Color(0.79f, 0.86f, 0.96f, 1f);
                if (_cloudMaterial.HasProperty("_BaseMap"))
                    _cloudMaterial.SetTexture("_BaseMap", _cloudTexture);
                if (_cloudMaterial.HasProperty("_MainTex"))
                    _cloudMaterial.SetTexture("_MainTex", _cloudTexture);
                if (_cloudMaterial.HasProperty("_BaseColor"))
                    _cloudMaterial.SetColor("_BaseColor", cloudColor);
                if (_cloudMaterial.HasProperty("_Color"))
                    _cloudMaterial.SetColor("_Color", cloudColor);
                _cloudMaterial.SetOverrideTag("RenderType", "Transparent");
                _cloudMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                if (_cloudMaterial.HasProperty("_Surface"))
                    _cloudMaterial.SetFloat("_Surface", 1f);
                if (_cloudMaterial.HasProperty("_Blend"))
                    _cloudMaterial.SetFloat("_Blend", 0f);
                if (_cloudMaterial.HasProperty("_ZWrite"))
                    _cloudMaterial.SetFloat("_ZWrite", 0f);
                _cloudMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                renderer.sharedMaterial = _cloudMaterial;
            }
            _cloudCover.Play();
            _cloudCover.Emit(12);
        }

        private static Texture2D CreateCloudTexture()
        {
            const int width = 256;
            const int height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, true);
            texture.name = "Soft procedural cloud wisps";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float ny = (y / (float)(height - 1) - 0.5f) * 2f;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x / (float)(width - 1) - 0.5f) * 2f;
                    float ellipse = Mathf.Sqrt(nx * nx + ny * ny * 2.3f);
                    float edge = Mathf.Clamp01((1.02f - ellipse) * 2.8f);
                    float broad = Mathf.PerlinNoise(x * 0.018f + 7.3f, y * 0.024f + 2.1f);
                    float detail = Mathf.PerlinNoise(x * 0.061f + 14f, y * 0.073f + 19f);
                    float noiseMask = Mathf.Clamp01((broad * 0.68f + detail * 0.32f - 0.28f) * 1.8f);
                    float alpha = edge * noiseMask;
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private void SetCloudWeather(WeatherKind weather)
        {
            if (_cloudCover == null)
                return;
            float rate;
            switch (weather)
            {
                case WeatherKind.PowderDump: rate = 0.34f; _targetCloudOpacity = 0.44f; break;
                case WeatherKind.Storm: rate = 0.4f; _targetCloudOpacity = 0.48f; break;
                case WeatherKind.Rain: rate = 0.3f; _targetCloudOpacity = 0.4f; break;
                case WeatherKind.Overcast: rate = 0.27f; _targetCloudOpacity = 0.38f; break;
                case WeatherKind.Flurries: rate = 0.16f; _targetCloudOpacity = 0.28f; break;
                case WeatherKind.WarmSpell: rate = 0.08f; _targetCloudOpacity = 0.2f; break;
                default: rate = 0.035f; _targetCloudOpacity = 0.13f; break;
            }
            ParticleSystem.EmissionModule emission = _cloudCover.emission;
            emission.rateOverTime = rate;
        }

        private void CreateSnowfall()
        {
            _snowObject = new GameObject("Snowfall");
            _snowObject.transform.SetParent(transform, false);
            _snowfall = _snowObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = _snowfall.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 9f;
            main.startSpeed = 3.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.maxParticles = GraphicsPreset == 0 ? 900 : GraphicsPreset == 1 ? 1800 : 2600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.06f;

            ParticleSystem.EmissionModule emission = _snowfall.emission;
            emission.rateOverTime = 900f;

            ParticleSystem.ShapeModule shape = _snowfall.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(520f, 1f, 520f);
            shape.position = new Vector3(0f, 155f, -60f);

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = _snowfall.colorOverLifetime;
            colorOverLifetime.enabled = false;

            ParticleSystemRenderer renderer = _snowfall.GetComponent<ParticleSystemRenderer>();
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null)
                particleShader = Shader.Find("Sprites/Default");
            if (particleShader == null)
                particleShader = Shader.Find("Universal Render Pipeline/Unlit");
            Material snowMaterial = new Material(particleShader);
            if (snowMaterial.HasProperty("_BaseColor"))
                snowMaterial.SetColor("_BaseColor", Color.white);
            if (snowMaterial.HasProperty("_Color"))
                snowMaterial.SetColor("_Color", Color.white);
            renderer.material = snowMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void CreatePreviewObjects()
        {
            GameObject preview = new GameObject("Build preview");
            preview.transform.SetParent(transform, false);
            _previewLine = preview.AddComponent<LineRenderer>();
            _previewGood = MeshKit.Unlit(new Color(0.25f, 0.95f, 0.5f));
            _previewBad = MeshKit.Unlit(new Color(0.95f, 0.28f, 0.28f));
            _previewAdvisory = MeshKit.Unlit(new Color(1f, 0.68f, 0.18f));
            _previewLine.material = _previewGood;
            _previewLine.widthMultiplier = 1.6f;
            _previewLine.useWorldSpace = true;
            _previewLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _previewLine.positionCount = 0;

            _firstMarker = MeshKit.Create("Start marker", BuildMarkerMesh(), _previewGood, transform);
            _cursorMarker = MeshKit.Create("Cursor marker", BuildMarkerMesh(), _previewGood, transform);
            _buildBoundary = MeshKit.Create("Playable mountain boundary", BuildPlayableBoundaryMesh(),
                MeshKit.Unlit(new Color(0.42f, 0.83f, 0.98f)), transform);
            _buildBoundary.SetActive(false);
            MeshRenderer boundaryRenderer = _buildBoundary.GetComponent<MeshRenderer>();
            boundaryRenderer.shadowCastingMode = ShadowCastingMode.Off;
            boundaryRenderer.receiveShadows = false;
            _firstMarker.SetActive(false);
            _cursorMarker.SetActive(false);
            _snowLancePreview = CreateSnowLancePreview();
            _snowLancePreview.SetActive(false);
            _snowFanPreview = CreateSnowFanPreview();
            _snowFanPreview.SetActive(false);
        }

        private static Mesh BuildPlayableBoundaryMesh()
        {
            Vector2 center;
            float radiusX, radiusZ;
            if (AlpineTerrain.ActiveProfile == MountainProfile.Stratton)
            {
                center = new Vector2(-150f, -75f);
                radiusX = 565f * 1.02f;
                radiusZ = 650f * 1.02f;
            }
            else if (AlpineTerrain.ActiveProfile == MountainProfile.WhistlerBlackcomb)
            {
                // The real resort footprint runs from Whistler's south-west flank
                // through the village to Blackcomb's north-east flank.
                center = new Vector2(170f, -100f);
                radiusX = 690f * 1.01f;
                radiusZ = 620f * 1.01f;
            }
            else
            {
                center = new Vector2(-270f, -520f);
                radiusX = 670f * 1.01f;
                radiusZ = 650f * 1.01f;
            }

            const int dashCount = 128;
            const float dashFraction = 0.48f;
            const float dashWidth = 1.5f;
            MeshBuilder builder = new MeshBuilder();
            for (int i = 0; i < dashCount; i++)
            {
                float angle = (i + 0.5f) * Mathf.PI * 2f / dashCount;
                float halfAngle = Mathf.PI / dashCount * dashFraction;
                Vector3 start = BoundaryPoint(center, radiusX, radiusZ, angle - halfAngle);
                Vector3 end = BoundaryPoint(center, radiusX, radiusZ, angle + halfAngle);
                Vector3 tangent = end - start;
                tangent.y = 0f;
                float length = tangent.magnitude;
                if (length < 0.1f)
                    continue;
                Vector3 midpoint = (start + end) * 0.5f;
                Quaternion rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
                builder.AddBox(midpoint, new Vector3(dashWidth, 0.22f, length), rotation);
            }
            return builder.ToMesh("Playable boundary dashes");
        }

        private static Vector3 BoundaryPoint(Vector2 center, float radiusX, float radiusZ, float angle)
        {
            float x = center.x + Mathf.Cos(angle) * radiusX;
            float z = center.y + Mathf.Sin(angle) * radiusZ;
            return new Vector3(x, AlpineTerrain.SampleHeight(x, z) + 2.4f, z);
        }

        private GameObject CreateSnowFanPreview()
        {
            GameObject root = new GameObject("Fan gun placement preview");
            root.transform.SetParent(transform, false);
            CreatePreviewPart(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.62f, 0f), new Vector3(2.5f, 0.28f, 1.8f));
            CreatePreviewPart(PrimitiveType.Cube, root.transform, new Vector3(0f, 1.75f, -0.08f), new Vector3(0.42f, 2.3f, 0.42f));
            CreatePreviewPart(PrimitiveType.Cube, root.transform, new Vector3(0f, 2.86f, 0f), new Vector3(2.35f, 0.2f, 1.8f));
            GameObject barrel = CreatePreviewPart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 3.38f, 0.72f), new Vector3(2.25f, 0.58f, 2.25f));
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePreviewPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, 3.38f, 1.32f), new Vector3(0.42f, 0.42f, 0.22f));
            for (int side = -1; side <= 1; side += 2)
            {
                CreatePreviewPart(PrimitiveType.Cube, root.transform, new Vector3(side * 1.05f, 1.56f, 0f), new Vector3(0.14f, 1.95f, 0.14f));
                GameObject wheel = CreatePreviewPart(PrimitiveType.Cylinder, root.transform, new Vector3(side * 1.18f, 0.5f, -0.44f), new Vector3(0.74f, 0.24f, 0.74f));
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            return root;
        }

        private GameObject CreateSnowLancePreview()
        {
            GameObject root = new GameObject("Snow gun placement preview");
            root.transform.SetParent(transform, false);
            CreatePreviewPart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(1.65f, 0.12f, 1.65f));
            CreatePreviewPart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 3.75f, 0f), new Vector3(0.20f, 3.75f, 0.20f));
            CreatePreviewPart(PrimitiveType.Cube, root.transform, new Vector3(0f, 7.7f, 0.18f), new Vector3(0.9f, 0.34f, 0.72f));
            CreatePreviewPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.75f, 8f), new Vector3(6.8f, 1.7f, 9.2f));
            return root;
        }

        private GameObject CreatePreviewPart(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);
            part.GetComponent<Renderer>().sharedMaterial = _previewGood;
            return part;
        }

        private void SetLancePreviewMaterial(Material material)
        {
            if (_snowLancePreview == null)
                return;
            Renderer[] renderers = _snowLancePreview.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterial = material;
        }

        private void SetFanPreviewMaterial(Material material)
        {
            if (_snowFanPreview == null)
                return;
            Renderer[] renderers = _snowFanPreview.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].sharedMaterial = material;
        }

        private Mesh BuildMarkerMesh()
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddCylinder(new Vector3(0f, 0f, 0f), 3.2f, 0.6f, 12);
            builder.AddCylinder(new Vector3(0f, 0.6f, 0f), 0.45f, 9f, 6);
            builder.AddCone(new Vector3(0f, 9.6f, 0f), 2.2f, 4f, 8);
            return builder.ToMesh("Marker");
        }

        /// <summary>Places the opening lift and two runs so the mountain is playable on day one.</summary>
        private void SeedStartingResort()
        {
            Vector3 summitSearch = AlpineTerrain.ActiveProfile == MountainProfile.WhistlerBlackcomb
                ? new Vector3(-58f, 0f, -456f)
                : AlpineTerrain.ActiveProfile == MountainProfile.Stratton
                    ? new Vector3(-332f, 0f, -575f)
                    : new Vector3(-270f, 0f, -520f);
            Vector3 summit = FindSummit(summitSearch, 95f);

            Vector3 basePoint;
            Vector3 firstBottom;
            Vector3 secondBottom;
            switch (AlpineTerrain.ActiveProfile)
            {
                case MountainProfile.Stratton:
                    basePoint = new Vector3(10f, 0f, 180f);
                    firstBottom = basePoint;
                    secondBottom = new Vector3(-65f, 0f, 175f);
                    break;
                case MountainProfile.WhistlerBlackcomb:
                    // Real OSM bases for the Village and Creekside gondolas.
                    basePoint = new Vector3(-35.2f, 0f, 226f);
                    firstBottom = basePoint;
                    secondBottom = new Vector3(-301.5f, 0f, -16.9f);
                    break;
                default:
                    basePoint = new Vector3(summit.x - 4f, 0f, 210f);
                    firstBottom = new Vector3(summit.x - 6f, 0f, 180f);
                    secondBottom = new Vector3(summit.x + 92f, 0f, 175f);
                    break;
            }
            basePoint.y = AlpineTerrain.SampleHeight(basePoint.x, basePoint.z);

            float length, vertical, steepness;
            List<Vector3> liftPath = Visuals.BuildPath(basePoint, summit);
            ResortVisuals.MeasurePath(liftPath, out length, out vertical, out steepness);

            Lift lift;
            string error;
            if (Sim.TryBuildLift(LiftKind.Chair4, basePoint.x, basePoint.z, summit.x, summit.z, length, vertical, true, out lift, out error))
            {
                Visuals.AddLift(lift);
                SelectedLiftId = lift.Id;
            }
            else
                Debug.LogWarning("Could not seed the starting lift: " + error);

            SeedRun(summit, firstBottom, 1);
            SeedRun(summit, secondBottom, 2);
            Sim.RefreshServedRuns();
        }

        private void SeedRun(Vector3 top, Vector3 bottom, int index)
        {
            bottom.y = 0f;
            List<Vector3> path = Visuals.BuildPath(top, bottom, 96);
            float length, vertical, steepness;
            ResortVisuals.MeasurePath(path, out length, out vertical, out steepness);
            if (vertical < 30f)
            {
                Debug.LogWarning("Seed run " + index + " was too flat (" + vertical.ToString("0") + " m vertical).");
                return;
            }
            Run run;
            string error;
            if (Sim.TryBuildRun(top.x, top.z, bottom.x, bottom.z, length, vertical, steepness, true, out run, out error))
            {
                MeasureTrailPitchProfile(path, out float averagePitch, out float steepest30mPitch);
                run.AveragePitchPercent = averagePitch;
                run.Steepest30mPitchPercent = steepest30mPitch;
                Visuals.AddRun(run);
            }
            else
                Debug.LogWarning("Could not seed run " + index + ": " + error);
        }

        private static Vector3 FindSummit(Vector3 near, float radius)
        {
            Vector3 best = near;
            float bestHeight = -1f;
            for (float x = near.x - radius; x <= near.x + radius; x += 10f)
            {
                for (float z = near.z - radius; z <= near.z + radius; z += 10f)
                {
                    float height = AlpineTerrain.SampleHeight(x, z);
                    float slope = AlpineTerrain.SlopeDegrees(x, z);
                    float score = height - slope * 1.2f;
                    if (score > bestHeight)
                    {
                        bestHeight = score;
                        best = new Vector3(x, height, z);
                    }
                }
            }
            return best;
        }

        // ---- Game loop -------------------------------------------------------

        /// <summary>
        /// Runs one player command through the simulation dispatcher, then applies the
        /// visual changes the result asks for. All HUD actions use this entry point.
        /// </summary>
        public ResortCommandResult ExecuteCommand(ResortCommand command)
        {
            if (Sim == null)
                return ResortCommandResult.Fail("No resort is loaded.");
            ResortCommandResult result = Sim.Commands.Execute(command);
            if (!result.Success || command == null)
                return result;

            if (Visuals != null)
            {
                switch (command.Kind)
                {
                    case ResortCommandKind.RemoveRun:
                        Visuals.RemoveRunVisual(command.IntA);
                        if (SelectedRunId == command.IntA)
                            SelectedRunId = -1;
                        break;
                    case ResortCommandKind.RemoveLift:
                        Visuals.RemoveLiftVisual(command.IntA);
                        if (SelectedLiftId == command.IntA)
                            ClearLiftSelection();
                        break;
                    case ResortCommandKind.AcceptBoardUpgrade:
                        // The simulation fallback uses the straight top-to-bottom line. On
                        // curved OSM trails that midpoint can sit far from the visible piste,
                        // so snap the funded gun to the nearest visible trail point that still
                        // passes the simulation's coverage check.
                        if (command.Text == "snow_cannons" && Sim.SnowCannons.Count > 0)
                            SnapBoardSnowCannonToVisibleTrail(Sim.SnowCannons[Sim.SnowCannons.Count - 1]);
                        // SyncResort adds new runs and lifts but not snow cannons.
                        for (int i = 0; i < Sim.SnowCannons.Count; i++)
                            Visuals.AddSnowCannon(Sim.SnowCannons[i]);
                        break;
                    case ResortCommandKind.BuildSnowCannon:
                        if (result.Payload is SnowCannon cannon)
                            Visuals.AddSnowCannon(cannon);
                        break;
                }
                if (result.StructureChanged)
                    Visuals.SyncResort(Sim, false);
            }
            if (Audio != null && command.Kind != ResortCommandKind.SetTicketPrice && command.Kind != ResortCommandKind.SetMarketingSpend)
                Audio.PlayUiTick();
            if (result.RefreshMap)
                RefreshMapOverlay();
            return result;
        }

        private void SnapBoardSnowCannonToVisibleTrail(SnowCannon cannon)
        {
            if (cannon == null || Sim == null || Visuals == null)
                return;

            bool onVisibleTrail = false;
            foreach (KeyValuePair<int, RunVisual> pair in Visuals.Runs)
            {
                RunVisual visual = pair.Value;
                if (visual == null || visual.Run == null || !visual.Run.IsOpen || visual.Path == null || visual.Path.Count < 2)
                    continue;
                if (DistanceToPath(visual.Path, cannon.X, cannon.Z) <= visual.Width * 0.5f + 0.25f)
                {
                    onVisibleTrail = true;
                    break;
                }
            }
            if (onVisibleTrail)
                return;

            double range = cannon.CoverageRangeM > 0.0
                ? cannon.CoverageRangeM
                : SnowGunSpec.Get(cannon.Type).CoverageRangeM;
            SnowCannon probe = new SnowCannon { Type = cannon.Type, CoverageRangeM = range };
            float bestDistanceSq = float.MaxValue;
            Vector3 bestPoint = Vector3.zero;
            bool found = false;

            // Keep the gun on the trail the simulation says it covers when that trail
            // has a valid visible point. Otherwise use any open trail in range.
            Run covered = Sim.GetSnowGunCoveredRun(cannon);
            RunVisual coveredVisual = null;
            if (covered != null)
                Visuals.Runs.TryGetValue(covered.Id, out coveredVisual);
            if (coveredVisual != null)
                found = TryFindVisibleCannonPoint(coveredVisual, cannon, probe, ref bestDistanceSq, ref bestPoint);

            if (!found)
            {
                foreach (KeyValuePair<int, RunVisual> pair in Visuals.Runs)
                {
                    RunVisual visual = pair.Value;
                    if (visual == null || visual == coveredVisual)
                        continue;
                    if (TryFindVisibleCannonPoint(visual, cannon, probe, ref bestDistanceSq, ref bestPoint))
                        found = true;
                }
            }
            if (!found)
                return;
            cannon.X = bestPoint.x;
            cannon.Z = bestPoint.z;
        }

        private bool TryFindVisibleCannonPoint(RunVisual visual, SnowCannon cannon, SnowCannon probe,
            ref float bestDistanceSq, ref Vector3 bestPoint)
        {
            if (visual == null || visual.Run == null || !visual.Run.IsOpen || visual.Path == null || visual.Path.Count < 2)
                return false;
            bool found = false;
            for (int i = 0; i < visual.Path.Count - 1; i++)
            {
                Vector3 a = visual.Path[i];
                Vector3 b = visual.Path[i + 1];
                float dx = b.x - a.x;
                float dz = b.z - a.z;
                float length = Mathf.Sqrt(dx * dx + dz * dz);
                int steps = Mathf.Clamp(Mathf.CeilToInt(length / 2f), 1, 32);
                for (int step = 0; step <= steps; step++)
                {
                    float t = (float)step / steps;
                    float x = a.x + dx * t;
                    float z = a.z + dz * t;
                    probe.X = x;
                    probe.Z = z;
                    if (Sim.GetSnowGunCoveredRun(probe) == null)
                        continue;
                    float ex = x - cannon.X;
                    float ez = z - cannon.Z;
                    float distanceSq = ex * ex + ez * ez;
                    if (distanceSq >= bestDistanceSq)
                        continue;
                    bestDistanceSq = distanceSq;
                    bestPoint = new Vector3(x, 0f, z);
                    found = true;
                }
            }
            return found;
        }

        private static float DistanceToPath(List<Vector3> path, float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 a = path[i];
                Vector3 b = path[i + 1];
                float dx = b.x - a.x;
                float dz = b.z - a.z;
                float lengthSq = dx * dx + dz * dz;
                float t = lengthSq <= 0.000001f ? 0f : ((x - a.x) * dx + (z - a.z) * dz) / lengthSq;
                t = Mathf.Clamp01(t);
                float px = a.x + dx * t;
                float pz = a.z + dz * t;
                float ex = x - px;
                float ez = z - pz;
                best = Mathf.Min(best, ex * ex + ez * ez);
            }
            return Mathf.Sqrt(best);
        }

        public void AdvanceDay()
        {
            AdvanceDay(resetDayProgress: true);
        }

        private void AdvanceDay(bool resetDayProgress)
        {
            if (Sim == null || Sim.CalendarPaused)
                return;
            if (resetDayProgress)
                _clock.Reset();
            bool wasSeasonClosed = Sim.SeasonComplete;
            Sim.Tick();
            Visuals.SyncResort(Sim, false);
            Terrain.SetSeasonalSnowCoverage((float)Sim.SeasonalSnowCoverage);
            Visuals.SetSeasonalState((float)Sim.SeasonalSnowCoverage);
            ApplyWeatherLook();
            SaveCurrentSlot();
            if (!string.IsNullOrEmpty(Sim.Message))
                SetStatus(Sim.Message, 8f);
            if (Sim.Bankruptcy)
                SetStatus("Bankrupt. The bank has taken the mountain.", 999f);
            if (!wasSeasonClosed && Sim.SeasonComplete)
                SetStatus("Winter operations closed. The calendar continues into the off-season.", 8f);
            if (Sim.SeasonReviewPending)
                SetStatus("Season review ready. Your next challenge is on the mountain briefing.", 999f);
        }

        public void CloseSeasonImmediately()
        {
            if (Sim == null)
                return;
            ResortCommandResult result = ExecuteCommand(ResortCommand.CloseSeason());
            if (!result.Success)
                return;
            _clock.Reset();
            Visuals.SyncResort(Sim, false);
            SetStatus(Sim.Message, 8f);
            SaveCurrentSlot();
        }

        public void BeginNextSeason()
        {
            if (Sim == null)
                return;
            ResortCommandResult result = ExecuteCommand(ResortCommand.NextSeason());
            if (!result.Success)
                return;
            _clock.Reset();
            Paused = false;
            Visuals.SyncResort(Sim, false);
            ApplyWeatherLook();
            SetStatus(Sim.Message, 8f);
            SaveCurrentSlot();
        }

        private void ReadGlobalInput()
        {
            if (MenuOpen)
                return;
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (Hud != null && Hud.IsTyping)
                return;
            if (Hud != null && Hud.ModalOpen)
                return;
            bool overUi = Hud != null && Hud.PointerOverUi;

            if (keyboard.spaceKey.wasPressedThisFrame && !overUi && !(Skier != null && Skier.Active))
                TogglePause();
            if (!overUi && !(Skier != null && Skier.Active) && keyboard.homeKey.wasPressedThisFrame)
                FocusBaseLodge();
            if (!overUi && !(Skier != null && Skier.Active) && keyboard.tabKey.wasPressedThisFrame)
                FocusNextLift();
            if (keyboard.digit1Key.wasPressedThisFrame)
                SetSpeed(0);
            if (keyboard.digit2Key.wasPressedThisFrame)
                SetSpeed(1);
            if (keyboard.digit3Key.wasPressedThisFrame)
                SetSpeed(2);
            if (keyboard.digit4Key.wasPressedThisFrame)
                SetSpeed(3);
            if (keyboard.fKey.wasPressedThisFrame)
            {
                if (Skier != null && Skier.Active)
                    ExitSkiMode();
                else
                    EnterSkiMode();
            }
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (Skier != null && Skier.Active)
                    ExitSkiMode();
                else
                    CancelTool();
            }
            if (Tool == BuildTool.SnowCannon)
            {
                if (keyboard.qKey.wasPressedThisFrame)
                    RotateSnowCannon(-15f);
                if (keyboard.eKey.wasPressedThisFrame)
                    RotateSnowCannon(15f);
            }
            if (keyboard.nKey.wasPressedThisFrame && !Paused)
                AdvanceDay();
#else
            if (Input.GetKeyDown(KeyCode.Home) && !(Skier != null && Skier.Active))
                FocusBaseLodge();
            if (Input.GetKeyDown(KeyCode.Tab) && !(Skier != null && Skier.Active))
                FocusNextLift();
            if (Tool == BuildTool.SnowCannon)
            {
                if (Input.GetKeyDown(KeyCode.Q)) RotateSnowCannon(-15f);
                if (Input.GetKeyDown(KeyCode.E)) RotateSnowCannon(15f);
            }
#endif
        }

        private void FocusBaseLodge()
        {
            if (Orbit == null)
                return;
            Vector3 village = new Vector3(0f, 0f, 270f);
            village.y = AlpineTerrain.SampleHeight(village.x, village.z) + 28f;
            Orbit.FocusOn(village, 250f);
            SetStatus("Camera focused on the base lodge. Press Tab to inspect lifts.", 5f);
        }

        private void FocusNextLift()
        {
            if (Orbit == null || Sim == null || Sim.Lifts.Count == 0)
            {
                SetStatus("Build a lift to use the lift focus shortcut.", 4f);
                return;
            }

            for (int attempt = 0; attempt < Sim.Lifts.Count; attempt++)
            {
                _focusLiftIndex = (_focusLiftIndex + 1) % Sim.Lifts.Count;
                FocusLift(Sim.Lifts[_focusLiftIndex].Id);
                if (SelectedLiftId == Sim.Lifts[_focusLiftIndex].Id)
                    return;
            }
        }

        /// <summary>Selects a lift, frames its span and opens its inspection card in the Resort tab.</summary>
        public bool FocusLift(int liftId)
        {
            if (Orbit == null || Sim == null)
                return false;
            Lift lift = Sim.FindLift(liftId);
            if (lift == null)
            {
                SetStatus("That lift is no longer on the mountain.", 3f);
                return false;
            }
            SelectedLiftId = liftId;
            float x = (lift.BaseX + lift.TopX) * 0.5f;
            float z = (lift.BaseZ + lift.TopZ) * 0.5f;
            float y = AlpineTerrain.SampleHeight(x, z) + 24f;
            float distance = Mathf.Clamp((float)lift.LengthM * 0.55f, 170f, 470f);
            Orbit.FocusOn(new Vector3(x, y, z), distance);
            SetStatus("Camera focused on " + lift.Name + (lift.IsOpen ? "." : " (stopped)."), 4f);
            return true;
        }

        public void ClearLiftSelection()
        {
            SelectedLiftId = -1;
        }

        public void SetSpeed(int index)
        {
            switch (index)
            {
                case 0:
                    Speed = 1f;
                    Paused = false;
                    break;
                case 1:
                    Speed = 2f;
                    Paused = false;
                    break;
                case 2:
                    Speed = 4f;
                    Paused = false;
                    break;
                default:
                    Paused = true;
                    break;
            }
        }

        public void TogglePause()
        {
            Paused = !Paused;
        }

        public void SetStatus(string message, float seconds)
        {
            Status = message;
            StatusUntil = Time.unscaledTime + seconds;
        }

        public bool StatusVisible
        {
            get { return !string.IsNullOrEmpty(Status) && Time.unscaledTime < StatusUntil; }
        }

        // ---- Weather look ----------------------------------------------------

        private void ApplyWeatherLook()
        {
            if (_sun == null || Sim == null)
                return;
            WeatherKind weather = Sim.CurrentWeather;
            SetCloudWeather(weather);
            float intensity;
            Color sunColor;
            switch (weather)
            {
                case WeatherKind.Clear:
                    intensity = 1.02f;
                    sunColor = new Color(0.98f, 0.99f, 1f);
                    break;
                case WeatherKind.Flurries:
                    intensity = 0.78f;
                    sunColor = new Color(0.92f, 0.94f, 1f);
                    break;
                case WeatherKind.PowderDump:
                    intensity = 0.62f;
                    sunColor = new Color(0.88f, 0.92f, 1f);
                    break;
                case WeatherKind.Overcast:
                    intensity = 0.66f;
                    sunColor = new Color(0.86f, 0.9f, 0.98f);
                    break;
                case WeatherKind.WarmSpell:
                    intensity = 0.96f;
                    // Warm air changes the weather, while snow remains visually white.
                    sunColor = new Color(0.96f, 0.97f, 1f);
                    break;
                case WeatherKind.Storm:
                    intensity = 0.4f;
                    sunColor = new Color(0.75f, 0.8f, 0.92f);
                    break;
                default:
                    intensity = 0.55f;
                    sunColor = new Color(0.8f, 0.85f, 0.9f);
                    break;
            }
            _targetSunIntensity = intensity;
            _targetSunColor = sunColor;

            float fogStart;
            float fogEnd;
            switch (weather)
            {
                case WeatherKind.Storm:
                    fogStart = 60f;
                    fogEnd = 700f;
                    break;
                case WeatherKind.Rain:
                    fogStart = 120f;
                    fogEnd = 1100f;
                    break;
                case WeatherKind.PowderDump:
                    fogStart = 300f;
                    fogEnd = 2000f;
                    break;
                case WeatherKind.Flurries:
                    fogStart = 450f;
                    fogEnd = 2400f;
                    break;
                case WeatherKind.Overcast:
                    fogStart = 600f;
                    fogEnd = 2800f;
                    break;
                default:
                    fogStart = 700f;
                    fogEnd = 2900f;
                    break;
            }
            _targetFogStart = fogStart;
            _targetFogEnd = fogEnd;
            _targetFogColor = weather == WeatherKind.Storm
                ? new Color(0.74f, 0.78f, 0.85f)
                : new Color(0.75f, 0.82f, 0.92f);

            _targetAmbientSky = weather == WeatherKind.Storm || weather == WeatherKind.PowderDump
                ? new Color(0.48f, 0.56f, 0.68f) : new Color(0.54f, 0.66f, 0.84f);
            _targetAmbientEquator = weather == WeatherKind.Storm
                ? new Color(0.46f, 0.51f, 0.61f) : new Color(0.55f, 0.62f, 0.72f);
            _targetAmbientGround = weather == WeatherKind.Storm
                ? new Color(0.27f, 0.31f, 0.39f) : new Color(0.33f, 0.39f, 0.48f);
            if (!_weatherLookInitialized)
            {
                _sun.color = _targetSunColor;
                _sun.intensity = _targetSunIntensity;
                RenderSettings.fogStartDistance = _targetFogStart;
                RenderSettings.fogEndDistance = _targetFogEnd;
                RenderSettings.fogColor = _targetFogColor;
                RenderSettings.ambientSkyColor = _targetAmbientSky;
                RenderSettings.ambientEquatorColor = _targetAmbientEquator;
                RenderSettings.ambientGroundColor = _targetAmbientGround;
                _weatherLookInitialized = true;
            }

            if (_snowfall != null)
            {
                ParticleSystem.EmissionModule emission = _snowfall.emission;
                switch (weather)
                {
                    case WeatherKind.PowderDump:
                        emission.rateOverTime = 2600f * SnowParticleScale;
                        break;
                    case WeatherKind.Flurries:
                        emission.rateOverTime = 900f * SnowParticleScale;
                        break;
                    case WeatherKind.Storm:
                        emission.rateOverTime = 3200f * SnowParticleScale;
                        break;
                    case WeatherKind.Overcast:
                        emission.rateOverTime = 160f * SnowParticleScale;
                        break;
                    default:
                        emission.rateOverTime = 0f;
                        break;
                }
            }
        }

        private void BlendWeatherLook(float deltaTime)
        {
            if (!_weatherLookInitialized || _sun == null)
                return;
            float blend = 1f - Mathf.Exp(-Mathf.Max(0f, deltaTime) * 0.42f);
            float phase = Mathf.Repeat(_visualClockSeconds / VisualDayDurationSeconds, 1f);
            float daylight = Mathf.Sin(phase * Mathf.PI);
            float twilight = 1f - daylight;
            float elevation = Mathf.Lerp(13f, 57f, daylight);
            _sun.transform.rotation = Quaternion.Euler(elevation, 58f + phase * 244f, 0f);
            Color alpineDawn = new Color(1f, 0.94f, 0.85f);
            Color dawnSky = new Color(0.73f, 0.61f, 0.58f);
            Color dawnGround = new Color(0.43f, 0.39f, 0.43f);
            _sun.color = Color.Lerp(_sun.color, Color.Lerp(_targetSunColor, alpineDawn, twilight * 0.2f), blend);
            _sun.intensity = Mathf.Lerp(_sun.intensity, _targetSunIntensity * (0.9f + 0.1f * daylight), blend);
            RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, _targetFogStart, blend);
            RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, _targetFogEnd, blend);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, Color.Lerp(_targetFogColor, dawnSky, twilight * 0.08f), blend);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Color.Lerp(_targetAmbientSky, dawnSky, twilight * 0.18f), blend);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, Color.Lerp(_targetAmbientEquator, dawnSky, twilight * 0.1f), blend);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, Color.Lerp(_targetAmbientGround, dawnGround, twilight * 0.09f), blend);
            _cloudOpacity = Mathf.Lerp(_cloudOpacity, _targetCloudOpacity, blend);
            if (_cloudMaterial != null)
            {
                Color cloudTint = new Color(0.79f, 0.86f, 0.96f, _cloudOpacity);
                if (_cloudMaterial.HasProperty("_BaseColor")) _cloudMaterial.SetColor("_BaseColor", cloudTint);
                if (_cloudMaterial.HasProperty("_Color")) _cloudMaterial.SetColor("_Color", cloudTint);
            }
        }

        // ---- Build tools -----------------------------------------------------

        public void ArmRunTool()
        {
            Tool = BuildTool.Run;
            HasFirstPoint = false;
            AwaitingBuildConfirmation = false;
            PendingWarning = "";
            SetStatus("Click the TOP of the new run on the mountain.", 8f);
        }

        public void ArmLiftTool(LiftKind kind)
        {
            Tool = BuildTool.Lift;
            ToolLiftKind = kind;
            HasFirstPoint = false;
            AwaitingBuildConfirmation = false;
            PendingWarning = "";
            PendingCost = 0f;
            SetStatus("Click the BASE (lower terminal), then the TOP (higher terminal) for your " + LiftSpec.Get(kind).Name + ".", 8f);
        }

        public void ArmSnowCannonTool()
        {
            ArmSnowCannonTool(SnowGunType.Lance);
        }

        public void ArmSnowCannonTool(SnowGunType type)
        {
            if (!Sim.Tech.CanBuildSnowGun(type))
            {
                SetStatus(type == SnowGunType.Lance && Sim.Tech.SnowmakingUnlocked
                    ? "Research Snow Lances in the Research tab before placing a lance."
                    : "Research Snow Cannons in the Research tab before placing a fan gun.", 6f);
                return;
            }
            Tool = BuildTool.SnowCannon;
            ToolSnowGunType = type;
            HasFirstPoint = false;
            AwaitingBuildConfirmation = false;
            SnowCannonYaw = 0f;
            SnowGunSpec spec = SnowGunSpec.Get(type);
            PendingCost = (float)spec.BuildCost;
            PendingWarning = Sim.Cash < spec.BuildCost ? "Not enough cash for a " + spec.Name.ToLowerInvariant() + "." : "";
            SetStatus("Place the " + spec.Name.ToLowerInvariant() + ". Q/E rotates it 15°. Preview coverage and cost before confirming.", 8f);
        }

        public bool SelectSnowGunType(SnowGunType type)
        {
            if (!Sim.Tech.CanBuildSnowGun(type))
            {
                SetStatus(type == SnowGunType.Lance
                    ? "Research Snow Lances before selecting this machine."
                    : "Research Snow Cannons before selecting a fan gun.", 5f);
                return false;
            }
            ToolSnowGunType = type;
            if (Tool == BuildTool.SnowCannon)
            {
                SnowGunSpec spec = SnowGunSpec.Get(type);
                PendingCost = (float)spec.BuildCost;
                PendingWarning = Sim.Cash < spec.BuildCost ? "Not enough cash for a " + spec.Name.ToLowerInvariant() + "." : "";
            }
            return true;
        }

        public void RotateSnowCannon(float degrees)
        {
            if (Tool != BuildTool.SnowCannon)
                return;
            SnowCannonYaw = Mathf.Repeat(SnowCannonYaw + degrees, 360f);
            if (_snowLancePreview != null)
                _snowLancePreview.transform.rotation = Quaternion.Euler(0f, SnowCannonYaw, 0f);
            if (_snowFanPreview != null)
                _snowFanPreview.transform.rotation = Quaternion.Euler(0f, SnowCannonYaw, 0f);
        }

        public void CancelTool()
        {
            Tool = BuildTool.None;
            HasFirstPoint = false;
            AwaitingBuildConfirmation = false;
            PendingWarning = "";
            PendingAdvisory = "";
            PendingLiftSurvey = "";
            PendingCost = 0f;
            if (_buildBoundary != null)
                _buildBoundary.SetActive(false);
            if (_previewLine != null)
                _previewLine.positionCount = 0;
            if (_firstMarker != null)
                _firstMarker.SetActive(false);
            if (_cursorMarker != null)
                _cursorMarker.SetActive(false);
            if (_snowLancePreview != null)
                _snowLancePreview.SetActive(false);
            if (_snowFanPreview != null)
                _snowFanPreview.SetActive(false);
        }

        private void UpdateBuildPreview()
        {
            if (Tool == BuildTool.None)
            {
                if (_buildBoundary != null)
                    _buildBoundary.SetActive(false);
                if (_cursorMarker != null)
                    _cursorMarker.SetActive(false);
                if (_snowLancePreview != null)
                    _snowLancePreview.SetActive(false);
                if (_snowFanPreview != null)
                    _snowFanPreview.SetActive(false);
                return;
            }

            if (_buildBoundary != null)
                _buildBoundary.SetActive(true);

            PendingRunAveragePitchPercent = 0f;
            PendingRunSteepest30mPitchPercent = 0f;
            PendingRunRating = "";
            CursorOnTerrain = TryGetCursorPoint(out CursorPoint);
            if (AwaitingBuildConfirmation)
            {
                CursorPoint = PendingSecondPoint;
                CursorOnTerrain = true;
            }

            if (CursorOnTerrain)
            {
                _cursorMarker.SetActive(Tool != BuildTool.SnowCannon);
                _cursorMarker.transform.position = CursorPoint;
            }
            else
            {
                _cursorMarker.SetActive(false);
            }

            if (_firstMarker != null)
            {
                _firstMarker.SetActive(HasFirstPoint);
                if (HasFirstPoint)
                    _firstMarker.transform.position = FirstPoint;
            }

            PendingAdvisory = "";

            if (Tool == BuildTool.SnowCannon)
            {
                SnowGunSpec spec = SnowGunSpec.Get(ToolSnowGunType);
                PendingCost = (float)spec.BuildCost;
                string placementWarning;
                PendingWarning = !CursorOnTerrain ? "Place the preview on the mountain."
                    : Sim.CanPlaceSnowCannon(CursorPoint.x, CursorPoint.z, ToolSnowGunType, false, out placementWarning) ? ""
                    : placementWarning;
                _previewLine.positionCount = 0;
                Material cannonPreview = PendingWarning.Length == 0 ? _previewGood : _previewBad;
                _snowLancePreview.SetActive(CursorOnTerrain && ToolSnowGunType == SnowGunType.Lance);
                _snowFanPreview.SetActive(CursorOnTerrain && ToolSnowGunType == SnowGunType.FanGun);
                if (CursorOnTerrain)
                {
                    GameObject activePreview = ToolSnowGunType == SnowGunType.FanGun ? _snowFanPreview : _snowLancePreview;
                    activePreview.transform.position = CursorPoint;
                    activePreview.transform.rotation = Quaternion.Euler(0f, SnowCannonYaw, 0f);
                    if (ToolSnowGunType == SnowGunType.FanGun) SetFanPreviewMaterial(cannonPreview);
                    else SetLancePreviewMaterial(cannonPreview);
                }
                if (CursorOnTerrain && !AwaitingBuildConfirmation && WasPrimaryClicked() && !IsPointerOverUiNow())
                {
                    PendingSecondPoint = CursorPoint;
                    AwaitingBuildConfirmation = true;
                    SetStatus(SnowGunSpec.Get(ToolSnowGunType).Name + " preview ready. Review its cost, then confirm or cancel.", 8f);
                }
                return;
            }

            if (HasFirstPoint && CursorOnTerrain)
            {
                bool liftTool = Tool == BuildTool.Lift;
                List<Vector3> path = liftTool
                    ? ResortVisuals.BuildLiftCable(FirstPoint, CursorPoint, 24)
                    : Visuals.BuildPath(FirstPoint, CursorPoint, 96);
                _previewLine.positionCount = path.Count;
                _previewLine.SetPositions(path.ToArray());

                float length, vertical, steepness;
                if (liftTool)
                    ResortVisuals.MeasureLiftLine(FirstPoint, CursorPoint, out length, out vertical, out steepness);
                else
                    ResortVisuals.MeasurePath(path, out length, out vertical, out steepness);
                if (Tool == BuildTool.Run)
                {
                    PendingCost = (float)(length * 24.0 + vertical * 42.0 + 8000.0);
                    MeasureTrailPitchProfile(path, out float averagePitch, out float steepest30mPitch);
                    PendingRunAveragePitchPercent = averagePitch;
                    PendingRunSteepest30mPitchPercent = steepest30mPitch;
                    PendingRunRating = Run.TrailRatingLabel(averagePitch, steepest30mPitch);
                    PendingWarning = !PathInsidePlayableSlope(path) ? "Keep the run on the marked skiable mountain face."
                        : vertical < 18f
                        ? "Too flat: needs 18 m of vertical drop."
                        : length < 90f ? "Too short: needs 90 m of length." : "";
                }
                else
                {
                    PendingCost = (float)LiftSpec.Get(ToolLiftKind).BuildCost(length);
                    List<Vector3> groundRoute = Visuals.BuildLiftRoute(FirstPoint, CursorPoint, 24);
                    LiftSurvey survey = LiftAlignment.Survey(groundRoute, ToolLiftKind);
                    PendingLiftSurvey = survey.Summary;
                    PendingAdvisory = GetLiftConnectionAdvisory(CursorPoint) +
                        (string.IsNullOrEmpty(survey.Warning) ? "" : " · " + survey.Warning);
                    float rise = vertical;
                    PendingWarning = !PathInsidePlayableSlope(groundRoute) ? "Keep both terminals and the full lift line inside the skiable mountain boundary."
                        : length < 120f ? "Too short: a lift line needs at least 120 m. Move the terminals farther apart."
                        : rise < 25f ? "The upper terminal must be at least 25 m above the base. Move the base lower or summit higher."
                        : !Sim.Tech.CanBuildLift(ToolLiftKind) ? LiftSpec.Get(ToolLiftKind).Name + " needs research in the Research tab."
                        : "";
                }

                if (PendingWarning.Length == 0 && PendingCost > Sim.Cash)
                    PendingWarning = "Not enough cash for this construction.";

                bool affordable = PendingCost <= Sim.Cash && PendingWarning.Length == 0;
                Material material = !affordable ? _previewBad
                    : PendingAdvisory.Length > 0 ? _previewAdvisory : _previewGood;
                _previewLine.material = material;
                _firstMarker.GetComponent<MeshRenderer>().sharedMaterial = material;
                _cursorMarker.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            else
            {
                _previewLine.positionCount = 0;
            }

            if (CursorOnTerrain && !AwaitingBuildConfirmation && WasPrimaryClicked() && !IsPointerOverUiNow())
            {
                if (!HasFirstPoint)
                {
                    FirstPoint = CursorPoint;
                    HasFirstPoint = true;
                    SetStatus(Tool == BuildTool.Run ? "Now click the BOTTOM of the run." : "Now click the TOP station.", 8f);
                }
                else
                {
                    PendingSecondPoint = CursorPoint;
                    AwaitingBuildConfirmation = true;
                    SetStatus("Route preview ready. Review cost and access, then confirm or cancel.", 8f);
                }
            }
        }

        private string GetLiftConnectionAdvisory(Vector3 proposedTop)
        {
            int reachableOpenRuns = Sim.CountRunTopsNear(proposedTop.x, proposedTop.z, ResortSim.LiftServiceRadiusM, true);

            if (reachableOpenRuns == 0)
                return "No open trail top is within 140 m; this lift will initially serve no open runs.";
            return "Connects to " + reachableOpenRuns + " currently open trail" +
                (reachableOpenRuns == 1 ? " top." : " tops.");
        }

        private void MeasureTrailPitchProfile(List<Vector3> path, out float averagePitchPercent, out float steepest30mPitchPercent)
        {
            averagePitchPercent = 0f;
            steepest30mPitchPercent = 0f;
            if (path == null || path.Count < 2)
                return;

            float horizontalScale = AlpineTerrain.HorizontalWorldToMeters;
            float verticalScale = AlpineTerrain.VerticalWorldToMeters;
            _trailDistanceScratch.Clear();
            _trailDistanceScratch.Add(0f);
            float horizontalMeters = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                Vector2 flatDelta = new Vector2(path[i].x - path[i - 1].x, path[i].z - path[i - 1].z);
                float stepMeters = flatDelta.magnitude * horizontalScale;
                horizontalMeters += stepMeters;
                _trailDistanceScratch.Add(_trailDistanceScratch[i - 1] + stepMeters);
            }

            if (horizontalMeters > 0.01f)
                averagePitchPercent = Mathf.Abs(path[path.Count - 1].y - path[0].y) * verticalScale / horizontalMeters * 100f;

            float totalLengthMeters = _trailDistanceScratch[_trailDistanceScratch.Count - 1];
            float windowMeters = Mathf.Min(30f, totalLengthMeters);
            if (windowMeters < 0.01f)
                return;

            int endIndex = 1;
            for (int startIndex = 0; startIndex < path.Count - 1; startIndex++)
            {
                float targetDistance = _trailDistanceScratch[startIndex] + windowMeters;
                if (targetDistance > totalLengthMeters + 0.001f)
                    break;

                while (endIndex < _trailDistanceScratch.Count - 1 && _trailDistanceScratch[endIndex] < targetDistance)
                    endIndex++;
                int segmentIndex = Mathf.Max(startIndex + 1, endIndex);
                float segmentStart = _trailDistanceScratch[segmentIndex - 1];
                float segmentLength = Mathf.Max(0.001f, _trailDistanceScratch[segmentIndex] - segmentStart);
                float t = Mathf.Clamp01((targetDistance - segmentStart) / segmentLength);
                Vector3 endPoint = Vector3.Lerp(path[segmentIndex - 1], path[segmentIndex], t);
                Vector2 horizontal = new Vector2(endPoint.x - path[startIndex].x, endPoint.z - path[startIndex].z);
                float runMeters = horizontal.magnitude * horizontalScale;
                float dropMeters = Mathf.Abs(endPoint.y - path[startIndex].y) * verticalScale;
                if (runMeters > 0.01f)
                    steepest30mPitchPercent = Mathf.Max(steepest30mPitchPercent, dropMeters / runMeters * 100f);
            }

            if (steepest30mPitchPercent <= 0f)
                steepest30mPitchPercent = averagePitchPercent;
        }

        public void AdjustPendingRoute()
        {
            if (!AwaitingBuildConfirmation || Tool == BuildTool.None)
                return;
            AwaitingBuildConfirmation = false;
            PendingWarning = "";
            PendingAdvisory = "";
            SetStatus(Tool == BuildTool.Lift
                ? "Choose a new TOP terminal. Your selected base stays in place."
                : "Move the preview and choose a new endpoint.", 6f);
        }

        public void ConfirmPendingBuild()
        {
            if (!AwaitingBuildConfirmation || Tool == BuildTool.None)
                return;
            if (!string.IsNullOrEmpty(PendingWarning))
            {
                SetStatus(PendingWarning, 6f);
                return;
            }
            CommitBuild(PendingSecondPoint);
        }

        private bool WasPrimaryClicked()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        private bool TryGetCursorPoint(out Vector3 point)
        {
            point = Vector3.zero;
            Vector2 screen;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current == null)
                return false;
            screen = Mouse.current.position.ReadValue();
#else
            screen = Input.mousePosition;
#endif
            if (GameCamera == null)
                return false;
            if (!GameCamera.pixelRect.Contains(screen))
                return false;
            Ray ray = GameCamera.ScreenPointToRay(screen);
            Collider surface = Terrain != null ? Terrain.SurfaceCollider : null;
            if (surface != null && surface.enabled && surface.Raycast(ray, out RaycastHit terrainHit, 5000f))
            {
                point = terrainHit.point;
                point.y = AlpineTerrain.SampleHeight(point.x, point.z);
                return true;
            }
            return false;
        }

        private bool IsPointerOverUiNow()
        {
            if (Hud == null)
                return false;
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current == null)
                return false;
            Vector2 screen = Mouse.current.position.ReadValue();
#else
            Vector2 screen = Input.mousePosition;
#endif
            return Hud != null && Hud.PointerOverUi;
        }

        private void CommitBuild(Vector3 second)
        {
            float length, vertical, steepness;
            List<Vector3> path = Tool == BuildTool.Lift
                ? Visuals.BuildLiftRoute(FirstPoint, second, 24)
                : Visuals.BuildPath(FirstPoint, second, Tool == BuildTool.Run ? 96 : 30);
            if (Tool != BuildTool.SnowCannon && !PathInsidePlayableSlope(path))
            {
                SetStatus("That route leaves the playable ski face. Choose points inside the mountain boundary.", 6f);
                return;
            }
            if (Tool == BuildTool.Lift)
                ResortVisuals.MeasureLiftLine(FirstPoint, second, out length, out vertical, out steepness);
            else
                ResortVisuals.MeasurePath(path, out length, out vertical, out steepness);

            if (Tool == BuildTool.Run)
            {
                ResortCommandResult built = Sim.Commands.Execute(ResortCommand.BuildRun(
                    FirstPoint.x, FirstPoint.z, second.x, second.z, length, vertical, steepness));
                if (!built.Success)
                {
                    SetStatus(built.Error, 6f);
                    return;
                }
                Run run = built.Payload as Run;
                if (run == null)
                {
                    SetStatus("Trail construction did not return a trail.", 6f);
                    return;
                }
                MeasureTrailPitchProfile(path, out float averagePitch, out float steepest30mPitch);
                run.AveragePitchPercent = averagePitch;
                run.Steepest30mPitchPercent = steepest30mPitch;
                Visuals.AddRun(run);
                Visuals.SyncResort(Sim, true, new[] { path });
                Sim.RefreshServedRuns();
                SelectedRunId = run.Id;
                SetStatus(run.Served
                    ? "Opened " + run.Name + " (" + run.DifficultyLabel + "). Your existing lift serves it; trail variety and guest capacity improved."
                    : "Opened " + run.Name + ", but it is not lift-served yet. Place a lift top within 140 m of its summit.", 8f);
            }
            else if (Tool == BuildTool.Lift)
            {
                ResortCommandResult built = Sim.Commands.Execute(ResortCommand.BuildLift(
                    ToolLiftKind, FirstPoint.x, FirstPoint.z, second.x, second.z, length, vertical));
                if (!built.Success)
                {
                    SetStatus(built.Error, 6f);
                    return;
                }
                Lift lift = built.Payload as Lift;
                if (lift == null)
                {
                    SetStatus("Lift construction did not return a lift.", 6f);
                    return;
                }
                try
                {
                    Visuals.AddLift(lift);
                    Visuals.SyncResort(Sim, false);
                    Sim.RefreshServedRuns();
                    SelectedLiftId = lift.Id;
                    int reachedRuns = 0;
                    for (int i = 0; i < Sim.Runs.Count; i++)
                        if (Sim.Runs[i].IsOpen && Sim.Runs[i].Served) reachedRuns++;
                    double seats = LiftEngineering.ProjectedDailySeats(lift.Kind, Sim.StaffingRatio,
                        Sim.Tech.LiftThroughputBonus, Sim.OperatingHours);
                    SetStatus("Built " + lift.Name + " · " + lift.TowerCount + " towers · " +
                        lift.RideTimeMinutes.ToString("0.0") + " min ride · serves " + reachedRuns + " open trail(s) · about " +
                        Mathf.RoundToInt((float)seats).ToString("N0") + " daily seats · upkeep " +
                        LoanBook.FormatMoney(lift.DailyUpkeep) + "/day plus power. Inspect it in the Resort tab.", 10f);
                }
                catch (Exception exception)
                {
                    Visuals.RemoveLift(lift.Id);
                    Sim.RollbackLiftBuild(lift.Id);
                    Debug.LogException(exception);
                    SetStatus("Lift visuals could not be finished. Construction was cancelled and the full cost refunded.", 8f);
                    return;
                }
            }
            else
            {
                ResortCommandResult built = Sim.Commands.Execute(ResortCommand.BuildSnowCannon(
                    second.x, second.z, ToolSnowGunType));
                if (!built.Success)
                {
                    SetStatus(built.Error, 6f);
                    return;
                }
                SnowCannon cannon = built.Payload as SnowCannon;
                if (cannon == null)
                {
                    SetStatus("Snow gun placement did not return a machine.", 6f);
                    return;
                }
                cannon.Yaw = SnowCannonYaw;
                cannon.ElevationM = AlpineTerrain.SampleHeight(cannon.X, cannon.Z) *
                    AlpineTerrain.VerticalWorldToMeters;
                Visuals.AddSnowCannon(cannon);
                SetStatus(SnowGunSpec.Get(ToolSnowGunType).Name + " installed for " + LoanBook.FormatMoney(SnowGunSpec.Get(ToolSnowGunType).BuildCost) + ".", 6f);
                AwaitingBuildConfirmation = false;
            }

            RefreshMapOverlay();
            if (Tool != BuildTool.SnowCannon)
                CancelTool();
        }

        private static bool PathInsidePlayableSlope(List<Vector3> path)
        {
            for (int i = 0; i < path.Count; i++)
                if (!AlpineTerrain.IsOnPlayableSlope(path[i].x, path[i].z))
                    return false;
            return true;
        }

        // ---- Ski mode --------------------------------------------------------

        public void EnterSkiMode()
        {
            if (Skier == null || Sim == null)
                return;
            Run chosen = null;
            if (SelectedRunId >= 0)
                chosen = Sim.FindRun(SelectedRunId);
            if (chosen == null || !chosen.IsOpen || !chosen.Served || chosen.SnowQuality < 25.0)
            {
                for (int i = 0; i < Sim.Runs.Count; i++)
                {
                    Run run = Sim.Runs[i];
                    if (run.IsOpen && run.Served && run.SnowQuality >= 25.0)
                    {
                        chosen = run;
                        break;
                    }
                }
            }
            if (chosen == null)
            {
                SetStatus("No open, lift-served run to ski. Build a lift that reaches a run.", 7f);
                return;
            }

            List<Vector3> path;
            if (!Visuals.TryGetRunPath(chosen.Id, out path))
            {
                SetStatus("That run is not drawn yet.", 5f);
                return;
            }

            CancelTool();
            SelectedRunId = chosen.Id;
            _skiRunId = chosen.Id;
            Paused = true;
            Orbit.enabled = false;
            Orbit.ScreenShift = 0f;
            Vector3 bottom = new Vector3(chosen.BottomX, 0f, chosen.BottomZ);
            Skier.Launch(path, bottom);
            Hud.SkiMode = true;
            SetStatus("Skiing " + chosen.Name + ". A/D to turn, W to tuck, S to brake, Space to jump, F to exit.", 6f);
        }

        public void ExitSkiMode()
        {
            if (Skier == null)
                return;
            Skier.Stop();
            _skiRunId = -1;
            Orbit.enabled = true;
            Orbit.ScreenShift = 0.3f;
            Orbit.Snap();
            Paused = false;
            if (Hud != null)
                Hud.SkiMode = false;
        }

        private void OnSkiRunCompleted()
        {
            string result = Skier.Result;
            int runId = _skiRunId;
            float seconds = Skier.ElapsedSeconds;
            float topSpeed = Skier.TopSpeedKmh;
            _skiRunId = -1;
            bool newRecord = false;
            if (Sim != null && runId >= 0 && Sim.RecordSkiRun(runId, seconds, topSpeed, out newRecord) && newRecord)
                result = string.IsNullOrEmpty(result) ? Sim.Message : Sim.Message + " " + result;
            ExitSkiMode();
            if (!string.IsNullOrEmpty(result))
                SetStatus(result, 8f);
        }
    }
}
