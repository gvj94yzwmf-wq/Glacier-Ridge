using System.Collections.Generic;
using AlpineResort.Graphics;
using AlpineResort.Sim;
using AlpineResort.UI;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AlpineResort.Game
{
    public enum BuildTool
    {
        None,
        Run,
        Lift
    }

    /// <summary>Owns the simulation, the world and the game loop.</summary>
    public sealed class ResortGame : MonoBehaviour
    {
        public static ResortGame Instance;

        [System.NonSerialized] public ResortSim Sim;
        public ResortVisuals Visuals;
        public AlpineTerrain Terrain;
        public OrbitCamera Orbit;
        public SkiPlayer Skier;
        public IResortHud Hud;
        public bool UsesLegacyHud { get; private set; }
        public Camera GameCamera;

        public float DaySeconds = 16f;
        public float Speed = 1f;
        public bool Paused;
        public float DayProgress;
        public bool Ready;
        public float LoadProgress;
        public string LoadStage = "Preparing the mountain";

        // Player settings, persisted in PlayerPrefs.
        public float MasterVolume = 0.8f;
        public bool HighShadows = true;
        public bool SnowfallEnabled = true;
        public VisualQuality Quality = VisualQuality.High;
        public bool BloomEnabled = true;
        public bool GrainEnabled = true;
        public bool AberrationEnabled = true;
        public bool DepthOfFieldEnabled = true;
        public bool PaintedSkyEnabled = true;
        public bool SceneryFxEnabled = true;
        public PostFx Post;
        public AlpineSky Sky;
        private DetailFx _detailFx;
        private Landmarks _landmarks;

        public sealed class StatusToast
        {
            public string Message;
            public float Until;
            public int Kind;
        }

        public readonly List<StatusToast> Toasts = new List<StatusToast>();
        public bool SparklesEnabled = true;
        public string Status = "";
        public float StatusUntil;
        public int SelectedRunId = -1;

        public BuildTool Tool = BuildTool.None;
        public LiftKind ToolLiftKind = LiftKind.Chair4;
        public bool HasFirstPoint;
        public Vector3 FirstPoint;
        public Vector3 CursorPoint;
        public bool CursorOnTerrain;
        public float PendingCost;
        public string PendingWarning = "";

        private LineRenderer _previewLine;
        private GameObject _firstMarker;
        private GameObject _cursorMarker;
        private Material _previewGood;
        private Material _previewBad;
        private ParticleSystem _snowfall;
        private Light _sun;
        private GameObject _snowObject;
        private Material _skyMaterial;
        private AlpineLoading _loading;
        private float _weatherIntensity = 1f;
        private Color _weatherSunColor = Color.white;
        private Color _weatherFogColor = new Color(0.75f, 0.82f, 0.92f);
        private float _weatherFogStart = 1800f;
        private float _weatherFogEnd = 8200f;
        private bool _nightApplied;
        private bool _litApplied;
        private bool _loadedSave;
        private bool _saveFailureReported;
        private bool _streamedSceneryStarted;
        private Coroutine _sceneryRoutine;
        private System.Diagnostics.Stopwatch _bootElapsed;
        private ResortAudio _audio;
        private ParticleSystem _sparkle;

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
            LoadSettings();

            Sim = new ResortSim(1);
            string loadError;
            ResortSim saved = SaveSystem.Load(out loadError);
            if (saved != null)
            {
                Sim = saved;
                _loadedSave = true;
            }

            _loading = gameObject.AddComponent<AlpineLoading>();
            _loading.Begin(this);
            StartCoroutine(BootRoutine());
        }

        // ---- Settings ---------------------------------------------------------

        private void LoadSettings()
        {
            MasterVolume = PlayerPrefs.GetFloat("gr_volume", 0.8f);
            HighShadows = PlayerPrefs.GetInt("gr_shadows", 1) != 0;
            SnowfallEnabled = PlayerPrefs.GetInt("gr_snowfall", 1) != 0;
            Quality = (VisualQuality)PlayerPrefs.GetInt("gr_gfx", (int)VisualQuality.High);
            BloomEnabled = PlayerPrefs.GetInt("gr_bloom", 1) != 0;
            GrainEnabled = PlayerPrefs.GetInt("gr_grain", 1) != 0;
            AberrationEnabled = PlayerPrefs.GetInt("gr_aberration", 1) != 0;
            DepthOfFieldEnabled = PlayerPrefs.GetInt("gr_dof", 1) != 0;
            PaintedSkyEnabled = PlayerPrefs.GetInt("gr_sky", 1) != 0;
            SceneryFxEnabled = PlayerPrefs.GetInt("gr_detail", 1) != 0;
            HudStyle.Load();
            AudioListener.volume = MasterVolume;
        }

        public void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = MasterVolume;
            PlayerPrefs.SetFloat("gr_volume", MasterVolume);
        }

        public void SetHighShadows(bool high)
        {
            HighShadows = high;
            QualitySettings.shadowDistance = high ? 900f : 260f;
            PlayerPrefs.SetInt("gr_shadows", high ? 1 : 0);
        }

        public void SetSnowfallEnabled(bool enabled)
        {
            SnowfallEnabled = enabled;
            if (_snowObject != null)
                _snowObject.SetActive(enabled);
            PlayerPrefs.SetInt("gr_snowfall", enabled ? 1 : 0);
        }

        // The individual post-processing passes. Each one is a gate on top of the preset: the preset
        // still decides whether a pass can run, so turning bloom on at Low changes nothing visible.

        public void SetBloom(bool enabled)
        {
            BloomEnabled = enabled;
            if (Post != null)
                Post.SetBloom(enabled);
            PlayerPrefs.SetInt("gr_bloom", enabled ? 1 : 0);
        }

        public void SetGrain(bool enabled)
        {
            GrainEnabled = enabled;
            if (Post != null)
                Post.SetGrain(enabled);
            PlayerPrefs.SetInt("gr_grain", enabled ? 1 : 0);
        }

        public void SetAberration(bool enabled)
        {
            AberrationEnabled = enabled;
            if (Post != null)
                Post.SetAberration(enabled);
            PlayerPrefs.SetInt("gr_aberration", enabled ? 1 : 0);
        }

        public void SetDepthOfField(bool enabled)
        {
            DepthOfFieldEnabled = enabled;
            if (Post != null)
                Post.SetDepthOfField(enabled);
            PlayerPrefs.SetInt("gr_dof", enabled ? 1 : 0);
        }

        /// <summary>
        /// The painted sky dome, clouds, aurora and the sun and moon billboards. With it off the camera
        /// falls back to the procedural skybox, which is what the game looked like before the overhaul.
        /// The sun itself keeps tracking the clock, because the light is driven from the game, not from
        /// the sky object.
        /// </summary>
        public void SetPaintedSky(bool enabled)
        {
            PaintedSkyEnabled = enabled;
            if (Sky != null)
                Sky.gameObject.SetActive(enabled);
            PlayerPrefs.SetInt("gr_sky", enabled ? 1 : 0);
        }

        /// <summary>Smoke, exhaust, steam, ground blizzard, ridge spindrift and the birds.</summary>
        public void SetSceneryFx(bool enabled)
        {
            SceneryFxEnabled = enabled;
            if (_detailFx != null)
                _detailFx.gameObject.SetActive(enabled);
            PlayerPrefs.SetInt("gr_detail", enabled ? 1 : 0);
        }

        /// <summary>Pushes the saved effect switches into the objects once they exist at boot.</summary>
        private void ApplyVisualToggles()
        {
            if (Post != null)
            {
                Post.SetBloom(BloomEnabled);
                Post.SetGrain(GrainEnabled);
                Post.SetAberration(AberrationEnabled);
                Post.SetDepthOfField(DepthOfFieldEnabled);
            }
            if (Sky != null)
                Sky.gameObject.SetActive(PaintedSkyEnabled);
            if (_detailFx != null)
                _detailFx.gameObject.SetActive(SceneryFxEnabled);
        }

        /// <summary>Graphics preset: Low drops bloom and grade, High enables the full stack.</summary>
        public void SetQuality(VisualQuality quality)
        {
            Quality = quality;
            if (Post != null)
                Post.SetQuality(quality);
            QualitySettings.shadowDistance = quality == VisualQuality.Low ? 320f : HighShadows ? 900f : 260f;
            QualitySettings.shadowCascades = quality == VisualQuality.Low ? 1 : 4;
            PlayerPrefs.SetInt("gr_gfx", (int)quality);
            SetStatus("Graphics: " + quality + ".", 4f);
        }

        public void CycleQuality()
        {
            int next = ((int)Quality + 1) % 3;
            SetQuality((VisualQuality)next);
        }

        public void SaveNow()
        {
            string error;
            if (SaveSystem.Save(Sim, out error))
                SetStatus("Season saved.", 3f, 1);
            else
            {
                _saveFailureReported = true;
                SetStatus(error, 6f, 2);
            }
        }

        /// <summary>The world is assembled over several frames so the loading screen can actually draw.</summary>
        private System.Collections.IEnumerator BootRoutine()
        {
            _bootElapsed = System.Diagnostics.Stopwatch.StartNew();
            LoadStage = "Laying out the resort";
            LoadProgress = 0.05f;
            yield return null;
            yield return StartCoroutine(BuildWorld());

            LoadStage = _loadedSave ? "Rebuilding your lifts and pistes" : "Seeding the lifts and pistes";
            LoadProgress = 0.74f;
            yield return null;
            if (!_loadedSave)
                MeasureWorldBuild("seed starting resort", () => SeedStartingResort());
            // The forest and distant backdrop are streamed after play begins.
            MeasureWorldBuild("initial resort visuals", () =>
            {
                Visuals.SyncResort(Sim, false);
                Visuals.SetSnowmaking(Sim.SnowmakingEnabled && Sim.Temperature <= -1.0);
            });

            LoadStage = "Preparing the ski area";
            LoadProgress = 0.90f;
            yield return null;

            LoadStage = "Opening the doors";
            LoadProgress = 0.98f;
            ApplyWeatherLook();
            yield return null;

            LoadProgress = 1f;
            if (_bootElapsed != null)
                Debug.Log("[WorldBuild] playable resort ready: " + _bootElapsed.ElapsedMilliseconds + " ms total");
            Ready = true;
            if (Orbit != null)
                Orbit.Snap();
            if (_loadedSave)
                SetStatus("Welcome back. Day " + Sim.Day + " of " + ResortSim.SeasonDays + " is loaded — F5 saves, Esc opens the menu.", 9f, 1);
            else
            {
                SetStatus("Welcome to Glacier Ridge. Pick an icon on the left rail to open its panel — Tab hides it again.", 9f, 0);
                SaveSeason("new season");
            }
            if (_loading != null)
                _loading.Finish();
            StartSceneryStreaming();
        }

        private void StartSceneryStreaming()
        {
            if (_streamedSceneryStarted || Terrain == null || Visuals == null)
                return;
            _streamedSceneryStarted = true;
            _sceneryRoutine = StartCoroutine(StreamDistantScenery());
        }

        private System.Collections.IEnumerator StreamDistantScenery()
        {
            // Keep the first playable frame clear, then add scenery in small, visible stages.
            yield return null;
            LoadStage = "Raising the distant peaks";
            MeasureWorldBuild("distant mountain backdrop", () => Terrain.BuildDistantBackdrop());
            yield return null;
            LoadStage = "Scattering alpine rock";
            MeasureWorldBuild("rock outcrops", () => Terrain.BuildRockOutcrops());
            yield return null;
            LoadStage = "Planting the mountain forest";
            Terrain.BeginForestBuild();
            yield return null;
            MeasureWorldBuild("forest scatter", () => Terrain.ScatterTrees(Visuals.RunPaths));
            yield return null;
            LoadStage = "Lighting the valley hamlet";
            if (_landmarks != null)
                MeasureWorldBuild("valley hamlet and fog", () => _landmarks.BuildDistantScenery());
            if (_bootElapsed != null)
            {
                Debug.Log("[WorldBuild] scenery cumulative: " + _bootElapsed.ElapsedMilliseconds + " ms from startup");
                _bootElapsed = null;
            }
            LoadStage = "Resort open";
            _sceneryRoutine = null;
        }

        private void ApplySettingsLook()
        {
            QualitySettings.shadowDistance = HighShadows ? 900f : 260f;
            if (_snowObject != null)
                _snowObject.SetActive(SnowfallEnabled);
            AudioListener.volume = MasterVolume;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveSeason("application pause");
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                SaveSeason("application focus loss");
        }

        private void OnApplicationQuit()
        {
            SaveSeason("application quit");
        }

        private void SaveSeason(string reason)
        {
            if (Sim == null || (!Ready && !_loadedSave))
                return;

            string error;
            if (!SaveSystem.Save(Sim, out error) && !_saveFailureReported)
            {
                _saveFailureReported = true;
                if (Ready)
                    SetStatus(error, 8f, 2);
                else
                    Debug.LogWarning("[SeasonSave] " + reason + ": " + error);
            }
        }

        private void OnDestroy()
        {
            SaveSeason("game object destroy");
            if (_sceneryRoutine != null)
            {
                StopCoroutine(_sceneryRoutine);
                _sceneryRoutine = null;
            }
            if (Instance == this)
                Instance = null;
        }

        // ---- World assembly --------------------------------------------------

        private System.Collections.IEnumerator BuildWorld()
        {
            LoadStage = "Finding a camera";
            LoadProgress = 0.08f;
            yield return null;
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
            GameCamera.farClipPlane = 24000f;
            // HDR so lamps can blow out, and post-processing on: URP leaves it off per camera by default.
            GameCamera.allowHDR = true;
            GameCamera.allowMSAA = false;
            UnityEngine.Rendering.Universal.UniversalAdditionalCameraData cameraData =
                GameCamera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (cameraData == null)
                cameraData = GameCamera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
            GameCamera.clearFlags = CameraClearFlags.Skybox;

            GameObject sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(transform, false);
            _sun = sunObject.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.color = new Color(1f, 0.96f, 0.88f);
            _sun.intensity = 1.25f;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.82f;
            _sun.shadowBias = 0.06f;
            // Normal bias is what stops acne streaks across smooth snow slopes.
            _sun.shadowNormalBias = 1.3f;
            // Cross-lit from the south-west so the mountain's faces read as slopes, not a white dome.
            _sun.transform.rotation = Quaternion.Euler(33f, 128f, 0f);
            RenderSettings.sun = _sun;

            SetupSky();

            // The painted sky: dome, sun, moon, stars, aurora and cloud banks.
            GameObject skyObject = new GameObject("Sky");
            skyObject.transform.SetParent(transform, false);
            Sky = skyObject.AddComponent<AlpineSky>();
            Sky.Initialize(_sun, GameCamera);

            LoadStage = "Sculpting 2.4 km of mountain";
            LoadProgress = 0.22f;
            yield return null;
            GameObject terrainObject = new GameObject("Alpine Terrain");
            terrainObject.transform.SetParent(transform, false);
            Terrain = terrainObject.AddComponent<AlpineTerrain>();
            TerrainPaint.SetSeasonDay(Sim != null ? Sim.Day : 1);
            MeasureWorldBuild("playable terrain mesh and summit marker", () => Terrain.Build());

            // Lake, summit hut, avalanche fencing and the hamlet down the valley.
            GameObject landmarkObject = new GameObject("Landmarks");
            landmarkObject.transform.SetParent(transform, false);
            _landmarks = landmarkObject.AddComponent<Landmarks>();
            MeasureWorldBuild("core landmarks", () => _landmarks.Build());
            yield return null;

            LoadStage = "Building the base area";
            LoadProgress = 0.52f;
            yield return null;
            GameObject visualsObject = new GameObject("Resort");
            visualsObject.transform.SetParent(transform, false);
            Visuals = visualsObject.AddComponent<ResortVisuals>();
            MeasureWorldBuild("resort base visuals", () => Visuals.Initialize(Terrain));

            Orbit = GameCamera.GetComponent<OrbitCamera>();
            if (Orbit == null)
                Orbit = GameCamera.gameObject.AddComponent<OrbitCamera>();
            Orbit.Camera = GameCamera;
            Orbit.Target = new Vector3(40f, 120f, -110f);
            Orbit.Yaw = 181f;
            Orbit.Pitch = 30f;
            Orbit.Distance = 1500f;
            Orbit.InputEnabled = false;
            Orbit.Snap();

            LoadStage = "Waxing your skis";
            LoadProgress = 0.64f;
            yield return null;
            GameObject skierObject = new GameObject("Player Skier");
            skierObject.transform.SetParent(transform, false);
            Skier = skierObject.AddComponent<SkiPlayer>();
            Skier.Initialize(GameCamera);
            Skier.RunCompleted += OnSkiRunCompleted;
            MeasureWorldBuild("ski preview effects", () =>
            {
                CreatePreviewObjects();
                CreateSnowfall();
                CreateSparkle();
                ApplySettingsLook();
            });

            GameObject audioObject = new GameObject("Ambience");
            audioObject.transform.SetParent(transform, false);
            _audio = audioObject.AddComponent<ResortAudio>();
            _audio.Initialize();

            LoadStage = "Sculpting the light";
            LoadProgress = 0.68f;
            GameObject postObject = new GameObject("Colour grade");
            postObject.transform.SetParent(transform, false);
            Post = postObject.AddComponent<PostFx>();

            GameObject detailObject = new GameObject("Ambience FX");
            detailObject.transform.SetParent(transform, false);
            _detailFx = detailObject.AddComponent<DetailFx>();
            MeasureWorldBuild("post FX and ambience", () =>
            {
                Post.Initialize(Quality);
                _detailFx.Build();
                ApplyVisualToggles();
            });
            yield return null;

            LoadStage = "Hanging the HUD";
            LoadProgress = 0.7f;
            yield return null;
            MeasureWorldBuild("HUD construction", () => CreateHud());
        }

        private void MeasureWorldBuild(string stage, System.Action build)
        {
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            build();
            watch.Stop();
            if (_bootElapsed != null)
                _bootElapsed.Stop();
            Debug.Log("[WorldBuild] " + stage + ": " + watch.ElapsedMilliseconds + " ms");
            if (_bootElapsed != null)
                _bootElapsed.Start();
        }

        /// <summary>
        /// Builds the HUD the player asked for. The uGUI panels are the default; the IMGUI overlay
        /// stays available through PlayerPrefs or the settings panel if the widget tree ever fails.
        /// </summary>
        private void CreateHud()
        {
            bool legacy = PlayerPrefs.GetInt("gr_hud_legacy", 0) != 0;
            UsesLegacyHud = legacy;
            if (legacy)
            {
                ResortHud fallback = gameObject.AddComponent<ResortHud>();
                fallback.Game = this;
                Hud = fallback;
                return;
            }

            ResortHudUgui hud = gameObject.AddComponent<ResortHudUgui>();
            hud.Game = this;
            Hud = hud;
        }

        /// <summary>Called by the uGUI HUD if its widget tree throws, so the game never loses its interface.</summary>
        public void UseFallbackHud(string reason)
        {
            if (Hud is ResortHud)
                return;

            MonoBehaviour old = Hud as MonoBehaviour;
            if (old != null)
                Destroy(old);

            ResortHud fallback = gameObject.AddComponent<ResortHud>();
            fallback.Game = this;
            Hud = fallback;
            UsesLegacyHud = true;

            string detail = string.IsNullOrEmpty(reason) ? "unknown error" : reason;
            Debug.LogError("uGUI HUD failed, running the IMGUI overlay instead: " + detail);
            SetStatus("HUD error: " + detail + " — running the legacy HUD.", 20f, 2);
            try
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "hud-error.log"),
                    System.DateTime.Now + "\n" + detail + "\n");
            }
            catch
            {
                // A read-only persistent path must not break the fallback itself.
            }
        }

        /// <summary>Cycles the HUD between comfortable and compact spacing, and rebuilds it in place.</summary>
        public void ToggleHudDensity()
        {
            HudStyle.Density = HudStyle.Compact ? HudDensity.Comfortable : HudDensity.Compact;
            HudStyle.Save();
            RebuildHudForStyle();
            SetStatus("HUD density: " + HudStyle.DensityLabel + "  (F2 cycles)", 3f, 1);
        }

        /// <summary>Toggles the high-contrast palette used for reading the HUD over bright snow.</summary>
        public void ToggleHudContrast()
        {
            HudStyle.HighContrast = !HudStyle.HighContrast;
            HudStyle.Save();
            RebuildHudForStyle();
            SetStatus("HUD contrast: " + HudStyle.ContrastLabel + "  (F4 toggles)", 3f, 1);
        }

        /// <summary>
        /// Engages or releases the automatic high-contrast boost. Contrast is baked into the widgets
        /// when the HUD is built, so this rebuilds the tree - the sensor debounces hard for that reason.
        /// The player's own contrast choice is never touched.
        /// </summary>
        public void SetHudAutoContrast(bool engaged)
        {
            if (HudStyle.AutoContrastActive == engaged)
                return;

            HudStyle.AutoContrastActive = engaged;
            if (!engaged)
                HudAutoContrast.Reset();

            RebuildHudForStyle();
            SetStatus(engaged
                ? "Sun on the snow - the HUD raised itself to high contrast."
                : "Glare eased - the HUD is back to your contrast setting.", 4.5f, 1);
        }

        /// <summary>Allows or forbids the automatic boost, and remembers the answer.</summary>
        public void ToggleHudAutoContrast()
        {
            HudStyle.SetAutoContrast(!HudStyle.AutoContrast);
            HudAutoContrast.Reset();
            RebuildHudForStyle();
            SetStatus("HUD auto contrast in sunlight: " + HudStyle.AutoContrastLabel, 4f, 1);
        }

        private void RebuildHudForStyle()
        {
            ResortHudUgui hud = Hud as ResortHudUgui;
            if (hud != null)
            {
                hud.RebuildForStyle();
                return;
            }

            // The IMGUI fallback reads the same style values; it rebuilds its styles on the next OnGUI.
            ResortHud legacy = Hud as ResortHud;
            if (legacy != null)
                legacy.ApplyHudStyle();
        }

        /// <summary>Rebuilds the HUD at the current style without changing any setting.</summary>
        public void RefreshHudStyle()
        {
            RebuildHudForStyle();
        }

        /// <summary>Switches between the uGUI panels and the IMGUI overlay, and remembers the choice.</summary>
        public void ToggleHudRenderer()
        {
            bool useLegacy = !(Hud is ResortHud);
            PlayerPrefs.SetInt("gr_hud_legacy", useLegacy ? 1 : 0);
            PlayerPrefs.Save();

            MonoBehaviour old = Hud as MonoBehaviour;
            if (old != null)
                Destroy(old);
            Hud = null;

            CreateHud();
            if (Hud != null)
                Hud.ResetUi();
        }

        private void SetupSky()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                Material sky = new Material(skyShader);
                sky.name = "Alpine sky";
                _skyMaterial = sky;
                if (sky.HasProperty("_SkyTint"))
                    sky.SetColor("_SkyTint", new Color(0.42f, 0.58f, 0.86f));
                if (sky.HasProperty("_GroundColor"))
                    sky.SetColor("_GroundColor", new Color(0.72f, 0.78f, 0.86f));
                if (sky.HasProperty("_AtmosphereThickness"))
                    sky.SetFloat("_AtmosphereThickness", 0.82f);
                if (sky.HasProperty("_Exposure"))
                    sky.SetFloat("_Exposure", 1.15f);
                if (sky.HasProperty("_SunDisk"))
                    sky.SetFloat("_SunDisk", 2f);
                if (sky.HasProperty("_SunSize"))
                    sky.SetFloat("_SunSize", 0.045f);
                RenderSettings.skybox = sky;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.58f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.48f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.34f, 0.4f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.92f);
            RenderSettings.fogStartDistance = 1800f;
            RenderSettings.fogEndDistance = 8200f;
            // The mountain is 2.4 km wide, so shadows have to reach a lot further than the default.
            QualitySettings.shadowDistance = 900f;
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
            main.maxParticles = 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.06f;

            ParticleSystem.EmissionModule emission = _snowfall.emission;
            emission.rateOverTime = 900f;

            ParticleSystem.ShapeModule shape = _snowfall.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1500f, 1f, 1500f);
            shape.position = new Vector3(0f, 460f, -160f);

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = _snowfall.colorOverLifetime;
            colorOverLifetime.enabled = false;

            // Wind, so the snow falls at an angle and drifts across the mountain instead of straight down.
            ParticleSystem.VelocityOverLifetimeModule velocity = _snowfall.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-9f, -2f);
            velocity.z = new ParticleSystem.MinMaxCurve(-2f, 3f);

            ParticleSystemRenderer renderer = _snowfall.GetComponent<ParticleSystemRenderer>();
            // Real flake sprites instead of soft squares.
            renderer.material = GraphicsKit.Transparent(GraphicsKit.Flake(32), new Color(1f, 1f, 1f, 0.9f), false, "snowfall");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        /// <summary>Faint backwards-drifting ice crystals that make the air feel cold.</summary>
        private void CreateSparkle()
        {
            GameObject sparkleObject = new GameObject("Snow sparkle");
            sparkleObject.transform.SetParent(GameCamera != null ? GameCamera.transform : transform, false);
            _sparkle = sparkleObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = _sparkle.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 2.6f;
            main.startSpeed = 0.6f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.26f);
            main.maxParticles = 260;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = -0.015f;
            main.startColor = new Color(0.92f, 0.96f, 1f, 0.55f);

            ParticleSystem.EmissionModule emission = _sparkle.emission;
            emission.rateOverTime = 42f;

            ParticleSystem.ShapeModule shape = _sparkle.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(170f, 90f, 170f);
            shape.position = new Vector3(0f, 20f, 40f);

            ParticleSystemRenderer renderer = _sparkle.GetComponent<ParticleSystemRenderer>();
            renderer.material = GraphicsKit.Transparent(GraphicsKit.Glow(32, 0.25f, 1.8f), new Color(1f, 1f, 1f, 0.6f), true, "sparkle");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void SetSparkles(bool enabled)
        {
            SparklesEnabled = enabled;
            if (_sparkle != null)
                _sparkle.gameObject.SetActive(enabled);
        }

        private void CreatePreviewObjects()
        {
            GameObject preview = new GameObject("Build preview");
            preview.transform.SetParent(transform, false);
            _previewLine = preview.AddComponent<LineRenderer>();
            _previewGood = MeshKit.Unlit(new Color(0.25f, 0.95f, 0.5f));
            _previewBad = MeshKit.Unlit(new Color(0.95f, 0.28f, 0.28f));
            _previewLine.material = _previewGood;
            _previewLine.widthMultiplier = 1.6f;
            _previewLine.useWorldSpace = true;
            _previewLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _previewLine.positionCount = 0;

            _firstMarker = MeshKit.Create("Start marker", BuildMarkerMesh(), _previewGood, transform);
            _cursorMarker = MeshKit.Create("Cursor marker", BuildMarkerMesh(), _previewGood, transform);
            _firstMarker.SetActive(false);
            _cursorMarker.SetActive(false);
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
            Vector3 summit = FindSummit(new Vector3(78f, 0f, -442f), 290f);
            Vector3 basePoint = new Vector3(summit.x - 10f, 0f, 330f);
            basePoint.y = AlpineTerrain.SampleHeight(basePoint.x, basePoint.z);

            float length, vertical, steepness;
            List<Vector3> liftPath = Visuals.BuildPath(basePoint, summit);
            ResortVisuals.MeasurePath(liftPath, out length, out vertical, out steepness);

            Lift lift;
            string error;
            if (Sim.TryBuildLift(LiftKind.Chair4, basePoint.x, basePoint.z, summit.x, summit.z, length, vertical, true, out lift, out error))
                Visuals.AddLift(lift);
            else
                Debug.LogWarning("Could not seed the starting lift: " + error);

            SeedRun(summit, new Vector3(summit.x - 18f, 0f, 250f), 1);
            // The second piste drops from a shoulder just under the summit so the two lines are not a narrow V.
            Vector3 shoulder = new Vector3(summit.x + 78f, 0f, summit.z + 42f);
            shoulder.y = AlpineTerrain.SampleHeight(shoulder.x, shoulder.z);
            SeedRun(shoulder, new Vector3(summit.x + 235f, 0f, 285f), 2);
            Sim.RefreshServedRuns();
        }

        private void SeedRun(Vector3 top, Vector3 bottom, int index)
        {
            bottom.y = 0f;
            List<Vector3> path = Visuals.BuildPath(top, bottom);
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
                Visuals.AddRun(run);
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

        private void Update()
        {
            if (Sim == null || !Ready)
                return;

            HudAutoContrast.Tick(this, Time.unscaledDeltaTime);
            ReadGlobalInput();
            UpdateBuildPreview();
            ApplySky(false);
            PruneToasts();

            if (Post != null)
            {
                float skiSpeed = Skier != null && Skier.Active ? Mathf.Clamp01(Skier.SpeedKmh / 110f) : 0f;
                bool photo = Hud != null && Hud.PhotoMode;
                Post.Sync(Hour, DayFactor(Hour), Sim.CurrentWeather, IsNight, skiSpeed, photo, Paused);
            }
            if (_audio != null)
                _audio.UpdateMix(Sim, Hour, Paused || (Skier != null && Skier.Active));
            if (_sparkle != null)
            {
                ParticleSystem.EmissionModule sparkleEmission = _sparkle.emission;
                sparkleEmission.rateOverTime = SparklesEnabled ? 42f : 0f;
            }

            bool skiing = Skier != null && Skier.Active;
            if (Orbit != null)
            {
                bool photoMode = Hud != null && Hud.PhotoMode;
                Orbit.InputEnabled = photoMode || (!skiing && !Hud.PointerOverUi);
                Orbit.PanEnabled = !photoMode && Tool == BuildTool.None;
                Orbit.CinematicOrbit = photoMode;
            }

            if (skiing)
                return;

            if (!Paused && !Sim.SeasonComplete && !Sim.Bankruptcy)
            {
                DayProgress += Time.unscaledDeltaTime * Speed / Mathf.Max(1f, DaySeconds);
                if (DayProgress >= 1f)
                    AdvanceDay();
            }

            if (Visuals != null)
                Visuals.UpdateVisuals(Time.unscaledDeltaTime, Sim);
        }

        public void AdvanceDay()
        {
            DayProgress = 0f;
            Sim.Tick();
            TerrainPaint.SetSeasonDay(Sim.Day);
            if (Terrain != null)
                Terrain.RefreshSeasonPaint();
            Visuals.SyncResort(Sim, false);
            Visuals.SetSnowmaking(Sim.SnowmakingEnabled && Sim.Temperature <= -1.0);
            ApplyWeatherLook();
            if (!string.IsNullOrEmpty(Sim.Message) && !Sim.SeasonComplete && !Sim.Bankruptcy)
                SetStatus(Sim.Message, 8f, 0);
            if (Sim.Bankruptcy)
                SetStatus("Bankrupt. The bank has taken the mountain.", 999f, 2);
            SaveSeason("day autosave");
        }

        private void ReadGlobalInput()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (Hud != null && Hud.IsTyping)
                return;
            bool overUi = Hud != null && Hud.PointerOverUi;

            if (keyboard.spaceKey.wasPressedThisFrame && !overUi && !(Skier != null && Skier.Active))
                TogglePause();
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
                else if (Tool != BuildTool.None)
                    CancelTool();
                else if (Hud != null)
                    Hud.HandleEscape();
            }
            if (keyboard.f1Key.wasPressedThisFrame && Hud != null)
                Hud.ToggleHelp();
            if (keyboard.hKey.wasPressedThisFrame && Hud != null)
                Hud.TogglePhotoMode();
            if (keyboard.f5Key.wasPressedThisFrame)
                SaveNow();
            if (keyboard.f3Key.wasPressedThisFrame)
                CycleQuality();
            if (keyboard.f2Key.wasPressedThisFrame)
                ToggleHudDensity();
            if (keyboard.f4Key.wasPressedThisFrame)
                ToggleHudContrast();
            if (keyboard.nKey.wasPressedThisFrame && !Paused)
                AdvanceDay();
#endif
        }

        /// <summary>The snowmaking plant is owned from day one; this idles or restarts the whole battery.</summary>
        public void ToggleSnowmaking()
        {
            Sim.SnowmakingEnabled = !Sim.SnowmakingEnabled;
            if (Visuals != null)
                Visuals.SetSnowmaking(Sim.SnowmakingEnabled);
            SetStatus(Sim.SnowmakingEnabled
                ? "Snowmaking plant running: cannons keep thin cover topped up on cold nights."
                : "Snowmaking plant idle: no cannons, no snowmaking bill.", 6f);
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
            SetStatus(message, seconds, 0);
        }

        /// <summary>kind: 0 = neutral, 1 = good news, 2 = warning. Toasts stack and expire on their own.</summary>
        public void SetStatus(string message, float seconds, int kind)
        {
            if (string.IsNullOrEmpty(message))
                return;
            Status = message;
            StatusUntil = Time.unscaledTime + seconds;

            for (int i = Toasts.Count - 1; i >= 0; i--)
            {
                if (Toasts[i].Message == message)
                    Toasts.RemoveAt(i);
            }
            Toasts.Add(new StatusToast { Message = message, Until = Time.unscaledTime + seconds, Kind = kind });
            while (Toasts.Count > 3)
                Toasts.RemoveAt(0);
        }

        public bool StatusVisible
        {
            get
            {
                for (int i = Toasts.Count - 1; i >= 0; i--)
                    if (Time.unscaledTime < Toasts[i].Until && !string.IsNullOrEmpty(Toasts[i].Message))
                        return true;
                return false;
            }
        }

        public void PruneToasts()
        {
            for (int i = Toasts.Count - 1; i >= 0; i--)
                if (Time.unscaledTime >= Toasts[i].Until)
                    Toasts.RemoveAt(i);
        }

        // ---- Season flow ------------------------------------------------------

        /// <summary>Wipes the save and rebuilds the resort without reloading the scene or the terrain.</summary>
        public void StartNewSeason(DifficultyPreset difficulty = DifficultyPreset.Standard)
        {
            if (Skier != null && Skier.Active)
                ExitSkiMode();
            CancelTool();
            SaveSystem.Delete();
            _saveFailureReported = false;

            Sim = new ResortSim(1, difficulty);
            TerrainPaint.SetSeasonDay(Sim.Day);
            if (Terrain != null)
                Terrain.RefreshSeasonPaint();
            _loadedSave = false;
            SelectedRunId = -1;
            DayProgress = 0f;
            Paused = false;
            Speed = 1f;

            if (Visuals != null)
                Destroy(Visuals.gameObject);
            if (Terrain != null)
                Terrain.ClearForest();
            GameObject visualsObject = new GameObject("Resort");
            visualsObject.transform.SetParent(transform, false);
            Visuals = visualsObject.AddComponent<ResortVisuals>();
            Visuals.Initialize(Terrain);
            SeedStartingResort();
            Visuals.SyncResort(Sim, false);
            Visuals.SetSnowmaking(Sim.SnowmakingEnabled && Sim.Temperature <= -1.0);
            if (_sceneryRoutine != null)
            {
                StopCoroutine(_sceneryRoutine);
                _sceneryRoutine = null;
            }
            _streamedSceneryStarted = false;
            StartSceneryStreaming();

            Toasts.Clear();
            _nightApplied = false;
            _litApplied = false;
            ApplyWeatherLook();
            if (Orbit != null)
                Orbit.ResetView();
            if (Hud != null)
                Hud.ResetUi();
            SetStatus("A new " + DifficultyPresets.Name(Sim.Difficulty) + " season opens at Glacier Ridge. Day one: two pistes, one chair, snow cannons running.", 9f, 1);
            SaveSeason("new season");
        }


        // ---- Clock, sky and weather -----------------------------------------

        /// <summary>Visual clock: the ski day starts at 07:00 and rolls straight through the night.</summary>
        public float Hour
        {
            get
            {
                float raw = 7f + Mathf.Repeat(DayProgress, 1f) * 24f;
                return raw >= 24f ? raw - 24f : raw;
            }
        }

        public string ClockText
        {
            get
            {
                float hour = Hour;
                int h = Mathf.FloorToInt(hour);
                int m = Mathf.FloorToInt((hour - h) * 60f / 10f) * 10;
                return (h < 10 ? "0" : "") + h + ":" + (m < 10 ? "0" : "") + m;
            }
        }

        public bool IsNight
        {
            get { return Hour >= 18.6f || Hour < 6.4f; }
        }

        private static float DayFactor(float hour)
        {
            float sunrise = Mathf.Clamp01((hour - 5.6f) / 2.2f);
            float sunset = 1f - Mathf.Clamp01((hour - 17.2f) / 2.4f);
            return Mathf.SmoothStep(0f, 1f, sunrise) * Mathf.SmoothStep(0f, 1f, sunset);
        }

        /// <summary>Weather supplies the base mood; the clock then moves the sun and turns the lights on.</summary>
        private void ApplyWeatherLook()
        {
            if (Sim == null)
                return;
            WeatherKind weather = Sim.CurrentWeather;
            switch (weather)
            {
                case WeatherKind.Clear:
                    _weatherIntensity = 1.35f;
                    _weatherSunColor = new Color(1f, 0.95f, 0.86f);
                    break;
                case WeatherKind.Flurries:
                    _weatherIntensity = 1.02f;
                    _weatherSunColor = new Color(0.92f, 0.94f, 1f);
                    break;
                case WeatherKind.PowderDump:
                    _weatherIntensity = 0.82f;
                    _weatherSunColor = new Color(0.88f, 0.92f, 1f);
                    break;
                case WeatherKind.Overcast:
                    _weatherIntensity = 0.86f;
                    _weatherSunColor = new Color(0.86f, 0.9f, 0.98f);
                    break;
                case WeatherKind.WarmSpell:
                    _weatherIntensity = 1.28f;
                    _weatherSunColor = new Color(1f, 0.86f, 0.68f);
                    break;
                case WeatherKind.Storm:
                    _weatherIntensity = 0.55f;
                    _weatherSunColor = new Color(0.75f, 0.8f, 0.92f);
                    break;
                default:
                    _weatherIntensity = 0.72f;
                    _weatherSunColor = new Color(0.8f, 0.85f, 0.9f);
                    break;
            }

            switch (weather)
            {
                // Distances are scaled for the 2.4 km mountain; they were tuned when the map was 900 m wide.
                case WeatherKind.Storm:
                    _weatherFogStart = 160f;
                    _weatherFogEnd = 1800f;
                    break;
                case WeatherKind.Rain:
                    _weatherFogStart = 310f;
                    _weatherFogEnd = 2900f;
                    break;
                case WeatherKind.PowderDump:
                    _weatherFogStart = 900f;
                    _weatherFogEnd = 7000f;
                    break;
                case WeatherKind.Flurries:
                    _weatherFogStart = 1400f;
                    _weatherFogEnd = 9000f;
                    break;
                case WeatherKind.Overcast:
                    _weatherFogStart = 1900f;
                    _weatherFogEnd = 11000f;
                    break;
                default:
                    // Far enough out to reveal the three ranges on the horizon.
                    _weatherFogStart = 2600f;
                    _weatherFogEnd = 13000f;
                    break;
            }
            _weatherFogColor = weather == WeatherKind.Storm
                ? new Color(0.74f, 0.78f, 0.85f)
                : new Color(0.75f, 0.82f, 0.92f);

            ApplySky(true);

            if (_detailFx != null)
                _detailFx.SetWeather(weather, DayFactor(Hour), Sim.SnowmakingEnabled);

            if (_snowfall != null)
            {
                ParticleSystem.EmissionModule emission = _snowfall.emission;
                switch (weather)
                {
                    case WeatherKind.PowderDump:
                        emission.rateOverTime = 2600f;
                        break;
                    case WeatherKind.Flurries:
                        emission.rateOverTime = 900f;
                        break;
                    case WeatherKind.Storm:
                        emission.rateOverTime = 3200f;
                        break;
                    case WeatherKind.Overcast:
                        emission.rateOverTime = 160f;
                        break;
                    default:
                        emission.rateOverTime = 0f;
                        break;
                }
            }
        }

        /// <summary>Moves the sun with the clock and cross-fades into moonlit night with lit pistes.</summary>
        private void ApplySky(bool refreshWeather)
        {
            if (_sun == null)
                return;

            float hour = Hour;
            float day = DayFactor(hour);
            float dusk = Mathf.Clamp01(1f - Mathf.Abs(hour - 18.1f) / 2.0f);

            // Sun arcs from east to west, highest at midday.
            float arc = Mathf.Clamp01((hour - 5.5f) / 13.5f);
            float elevation = Mathf.Sin(arc * Mathf.PI) * 54f + 3f;
            float azimuth = Mathf.Lerp(74f, 292f, arc);
            _sun.transform.rotation = Quaternion.Euler(elevation, azimuth, 0f);

            Color daySun = Color.Lerp(_weatherSunColor, new Color(1f, 0.68f, 0.42f), dusk * 0.55f);
            Color nightSun = new Color(0.5f, 0.62f, 0.88f);
            _sun.color = Color.Lerp(nightSun, daySun, day);
            _sun.intensity = Mathf.Lerp(0.1f, _weatherIntensity, day) + dusk * 0.1f;
            _sun.shadowStrength = Mathf.Lerp(0.35f, 0.85f, day);

            if (_skyMaterial != null)
            {
                if (_skyMaterial.HasProperty("_SkyTint"))
                    _skyMaterial.SetColor("_SkyTint", Color.Lerp(new Color(0.045f, 0.07f, 0.16f), new Color(0.42f, 0.58f, 0.86f), day));
                if (_skyMaterial.HasProperty("_GroundColor"))
                    _skyMaterial.SetColor("_GroundColor", Color.Lerp(new Color(0.03f, 0.04f, 0.07f), new Color(0.72f, 0.78f, 0.86f), day));
                if (_skyMaterial.HasProperty("_AtmosphereThickness"))
                    _skyMaterial.SetFloat("_AtmosphereThickness", Mathf.Lerp(0.18f, 0.82f, day));
                if (_skyMaterial.HasProperty("_Exposure"))
                    _skyMaterial.SetFloat("_Exposure", Mathf.Lerp(0.55f, 1.15f, day));
                if (_skyMaterial.HasProperty("_SunDisk"))
                    _skyMaterial.SetFloat("_SunDisk", Mathf.Lerp(0f, 2f, day));
            }

            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.08f, 0.11f, 0.2f), new Color(0.5f, 0.58f, 0.72f), day);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.06f, 0.08f, 0.14f), new Color(0.42f, 0.48f, 0.58f), day);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.03f, 0.04f, 0.07f), new Color(0.3f, 0.34f, 0.4f), day);

            RenderSettings.fogColor = Color.Lerp(new Color(0.05f, 0.07f, 0.15f), _weatherFogColor, day);
            RenderSettings.fogStartDistance = Mathf.Lerp(_weatherFogStart * 0.55f, _weatherFogStart, day);
            RenderSettings.fogEndDistance = Mathf.Lerp(_weatherFogEnd * 0.7f, _weatherFogEnd, day);

            bool night = day < 0.42f;
            bool lit = Sim != null && Sim.NightSkiing;
            if (refreshWeather || night != _nightApplied || lit != _litApplied)
            {
                _nightApplied = night;
                _litApplied = lit;
                if (Visuals != null)
                    Visuals.SetNight(night, lit);
                if (_landmarks != null)
                    _landmarks.SetNight(night);
                if (_detailFx != null && Sim != null)
                    _detailFx.SetWeather(Sim.CurrentWeather, day, Sim.SnowmakingEnabled);
            }

            if (Sky != null)
                Sky.Sync(hour, day, Sim != null ? Sim.CurrentWeather : WeatherKind.Clear, night, daySun, GameCamera);
        }

        // ---- Build tools -----------------------------------------------------

        public void ArmRunTool()
        {
            Tool = BuildTool.Run;
            HasFirstPoint = false;
            PendingWarning = "";
            SetStatus("Click the TOP of the new run on the mountain.", 8f);
        }

        public void ArmLiftTool(LiftKind kind)
        {
            Tool = BuildTool.Lift;
            ToolLiftKind = kind;
            HasFirstPoint = false;
            PendingWarning = "";
            SetStatus("Click the BASE station, then the TOP station for your " + LiftSpec.Get(kind).Name + ".", 8f);
        }

        public void CancelTool()
        {
            Tool = BuildTool.None;
            HasFirstPoint = false;
            PendingWarning = "";
            if (_previewLine != null)
                _previewLine.positionCount = 0;
            if (_firstMarker != null)
                _firstMarker.SetActive(false);
            if (_cursorMarker != null)
                _cursorMarker.SetActive(false);
        }

        private void UpdateBuildPreview()
        {
            if (Tool == BuildTool.None)
            {
                if (_cursorMarker != null)
                    _cursorMarker.SetActive(false);
                return;
            }

            CursorOnTerrain = TryGetCursorPoint(out CursorPoint);

            if (CursorOnTerrain)
            {
                _cursorMarker.SetActive(true);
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

            if (HasFirstPoint && CursorOnTerrain)
            {
                List<Vector3> path = Visuals.BuildPath(FirstPoint, CursorPoint, 18);
                _previewLine.positionCount = path.Count;
                _previewLine.SetPositions(path.ToArray());

                float length, vertical, steepness;
                ResortVisuals.MeasurePath(path, out length, out vertical, out steepness);
                if (Tool == BuildTool.Run)
                {
                    PendingCost = (float)(length * 24.0 + vertical * 42.0 + 8000.0);
                    PendingWarning = vertical < 18f
                        ? "Too flat: needs 18 m of vertical drop."
                        : length < 90f ? "Too short: needs 90 m of length." : "";
                }
                else
                {
                    PendingCost = (float)LiftSpec.Get(ToolLiftKind).BuildCost(length);
                    PendingWarning = vertical < 25f
                        ? "The top station must be 25 m above the base."
                        : ToolLiftKind == LiftKind.Gondola && !Sim.Tech.CanBuildLift(ToolLiftKind) ? "Gondola needs research."
                        : ToolLiftKind == LiftKind.HighSpeedQuad && !Sim.Tech.CanBuildLift(ToolLiftKind) ? "Express quad needs research." : "";
                }

                bool affordable = PendingCost <= Sim.Cash && PendingWarning.Length == 0;
                Material material = affordable ? _previewGood : _previewBad;
                _previewLine.material = material;
                _firstMarker.GetComponent<MeshRenderer>().sharedMaterial = material;
                _cursorMarker.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            else
            {
                _previewLine.positionCount = 0;
            }

            if (CursorOnTerrain && WasPrimaryClicked() && !Hud.PointerOverUi)
            {
                if (!HasFirstPoint)
                {
                    FirstPoint = CursorPoint;
                    HasFirstPoint = true;
                    SetStatus(Tool == BuildTool.Run ? "Now click the BOTTOM of the run." : "Now click the TOP station.", 8f);
                }
                else
                {
                    CommitBuild(CursorPoint);
                }
            }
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
            Ray ray = GameCamera.ScreenPointToRay(screen);
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 5000f))
                return false;
            point = hit.point;
            return true;
        }

        private void CommitBuild(Vector3 second)
        {
            float length, vertical, steepness;
            List<Vector3> path = Visuals.BuildPath(FirstPoint, second);
            ResortVisuals.MeasurePath(path, out length, out vertical, out steepness);

            string error;
            if (Tool == BuildTool.Run)
            {
                Run run;
                if (!Sim.TryBuildRun(FirstPoint.x, FirstPoint.z, second.x, second.z, length, vertical, steepness, false, out run, out error))
                {
                    SetStatus(error, 6f);
                    return;
                }
                Visuals.AddRun(run);
                Visuals.SyncResort(Sim, true);
                SelectedRunId = run.Id;
                SetStatus("Opened " + run.Name + " (" + run.DifficultyLabel + ").", 6f);
            }
            else
            {
                Lift lift;
                if (!Sim.TryBuildLift(ToolLiftKind, FirstPoint.x, FirstPoint.z, second.x, second.z, length, vertical, false, out lift, out error))
                {
                    SetStatus(error, 6f);
                    return;
                }
                Visuals.AddLift(lift);
                Visuals.SyncResort(Sim, false);
                SetStatus("Built " + lift.Name + ".", 6f);
            }

            CancelTool();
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
            Paused = true;
            Orbit.enabled = false;
            Orbit.ScreenShift = 0f;
            Vector3 bottom = new Vector3(chosen.BottomX, 0f, chosen.BottomZ);
            Skier.Launch(path, bottom, chosen.Id);
            Hud.SkiMode = true;
            SetStatus("Skiing " + chosen.Name + ". A/D to turn, W to tuck, S to brake, Space to jump, F to exit.", 6f);
        }

        public void ExitSkiMode()
        {
            if (Skier == null)
                return;
            Skier.Stop();
            Orbit.enabled = true;
            Orbit.ScreenShift = 0.3f;
            Orbit.Snap();
            if (GameCamera != null)
                GameCamera.fieldOfView = 55f;
            Paused = false;
            if (Hud != null)
                Hud.SkiMode = false;
        }

        private void OnSkiRunCompleted()
        {
            string result = Skier.Result;
            int runId = Skier.RunId;
            float elapsed = Skier.Elapsed;
            Run run = Sim.FindRun(runId);
            if (run != null && elapsed > 3f)
            {
                if (run.BestTimeSeconds <= 0.0 || elapsed < run.BestTimeSeconds)
                {
                    run.BestTimeSeconds = elapsed;
                    run.BestSpeedKmh = Skier.TopSpeedKmh;
                    result += " \nNew personal best on " + run.Name + ": " + FormatTime(elapsed) + ".";
                }
                else
                {
                    result += " \nBest on " + run.Name + " is " + FormatTime(run.BestTimeSeconds) + ".";
                }
                string saveError;
                SaveSystem.Save(Sim, out saveError);
            }
            ExitSkiMode();
            if (!string.IsNullOrEmpty(result))
                SetStatus(result, 9f, 1);
        }

        public static string FormatTime(double seconds)
        {
            int minutes = Mathf.FloorToInt((float)seconds / 60f);
            float rest = (float)seconds - minutes * 60f;
            return minutes > 0 ? minutes + ":" + rest.ToString("00.0") : rest.ToString("0.0") + "s";
        }
    }
}
