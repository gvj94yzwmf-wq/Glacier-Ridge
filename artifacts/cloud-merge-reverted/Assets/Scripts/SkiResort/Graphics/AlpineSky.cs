using System.Collections.Generic;
using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlpineResort.Graphics
{
    /// <summary>
    /// A hand-built sky. The stock procedural skybox gives one flat gradient and no stars, so at
    /// night the mountain had nothing above it. This adds a painted dome, a sun with halo and a
    /// bloom-bright core, a cratered moon that also drives the night light, a rotating star field
    /// with a milky way, aurora ribbons and drifting cloud banks.
    /// </summary>
    public sealed class AlpineSky : MonoBehaviour
    {
        private const float DomeRadius = 15000f;
        private const float StarRadius = 13800f;

        private Light _sun;
        private Mesh _domeMesh;
        private Vector3[] _domeVertices;
        private Color[] _domeColours;
        private Color _lastDomeDay = new Color(-1f, 0f, 0f, 0f);
        private float _lastDomeGolden = -1f;
        private float _lastDomeSunAzimuth = 0f;
        private bool _hasDomeSunAzimuth;
        private int _skyUpdateMask;
        private readonly MaterialPropertyBlock _spriteProperties = new MaterialPropertyBlock();
        private static readonly int SpriteColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MeshRenderer _sunCoreRenderer;
        private MeshRenderer _sunHaloRenderer;
        private MeshRenderer _moonRenderer;
        private MeshRenderer _moonHaloRenderer;
        private MeshRenderer _cloudBankRenderer;
        private MeshRenderer _auroraRenderer;
        private MeshRenderer _brightStarsRenderer;
        private MeshRenderer _faintStarsRenderer;
        private MeshRenderer _milkyWayRenderer;
        private float _lastVisibleStars = -1f;
        private float _lastMoonStrength = -1f;
        private float _lastAuroraStrength = -1f;
        private float _lastAuroraPulse = -1f;
        private Color _lastAuroraTint;
        private Vector2 _lastAuroraOffset;
        private Color _lastCloudTint;
        private Color _lastSunHaloTint;
        private Color _lastSunCoreTint;
        private readonly List<MeshRenderer> _shootingStarRenderers = new List<MeshRenderer>();
        private readonly Dictionary<GameObject, bool> _visibilityStates = new Dictionary<GameObject, bool>();
        private readonly MaterialPropertyBlock _auroraProperties = new MaterialPropertyBlock();
        private Transform _starRoot;
        private Transform _cloudRoot;
        private Transform _auroraRoot;
        private GameObject _sunCore;
        private GameObject _sunHalo;
        private GameObject _moon;
        private GameObject _moonHalo;
        private GameObject _auroraA;
        private GameObject _auroraB;
        private GameObject _milkyWay;
        private Material _starBright;
        private Material _starFaint;
        private Material _cloudBank;
        private Material _auroraMaterial;

        private readonly List<GameObject> _shootingStars = new List<GameObject>();
        private readonly List<float> _shootTimers = new List<float>();
        private readonly List<Vector3> _shootFrom = new List<Vector3>();
        private readonly List<Vector3> _shootTo = new List<Vector3>();
        private readonly List<float> _shootProgress = new List<float>();

        private float _lastDomeUpdate = -10f;
        private float _lastHour = -1f;
        private float _starTwinkle;
        private float _auroraPhase;
        private float _lastSkyAnimationUpdate = -1f;
        private float _lastStarVisibility = -1f;
        private float _nightFade = 1f;
        private float _cloudFade = 1f;
        private System.Random _random = new System.Random(7);

        public Vector3 SunDirection
        {
            get { return _sun != null ? -_sun.transform.forward : Vector3.up; }
        }

        public void Initialize(Light sun, Camera camera)
        {
            _sun = sun;
            gameObject.name = "Alpine sky";
            transform.SetParent(null, false);

            BuildDome();
            BuildStars();
            BuildMilkyWay();
            BuildSunAndMoon();
            BuildClouds();
            BuildAurora();
            BuildShootingStars();
            Sync(12f, 1f, WeatherKind.Clear, false, new Color(1f, 0.96f, 0.88f), camera);
        }

        // ---- Dome ------------------------------------------------------------

        private void BuildDome()
        {
            _domeMesh = GraphicsKit.Dome(DomeRadius, 40, 72, (azimuth, elevation) => Color.white);
            GameObject dome = new GameObject("Dome");
            dome.transform.SetParent(transform, false);
            dome.AddComponent<MeshFilter>().sharedMesh = _domeMesh;
            _domeVertices = _domeMesh.vertices;
            _domeColours = new Color[_domeVertices.Length];
            MeshRenderer renderer = dome.AddComponent<MeshRenderer>();
            Material domeMaterial = GraphicsKit.Sprite(Texture2D.whiteTexture, Color.white, "skydome");
            renderer.sharedMaterial = domeMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private void RebuildDomeColours(float day, float golden)
        {
            if (_domeMesh == null)
                return;

            Color zenithNight = new Color(0.012f, 0.02f, 0.055f);
            Color zenithDay = new Color(0.13f, 0.3f, 0.62f);
            Color horizonNight = new Color(0.03f, 0.05f, 0.11f);
            Color horizonDay = new Color(0.62f, 0.76f, 0.92f);
            Color groundNight = new Color(0.015f, 0.02f, 0.04f);
            Color groundDay = new Color(0.58f, 0.65f, 0.76f);

            Color zenith = Color.Lerp(zenithNight, zenithDay, day);
            Color horizon = Color.Lerp(horizonNight, horizonDay, day);
            Color ground = Color.Lerp(groundNight, groundDay, day);
            // Golden hour warms the horizon on the sun's side only, which is what makes a real sunset read.
            Color warm = new Color(1f, 0.5f, 0.24f);
            Color sunsetHorizon = Color.Lerp(horizon, warm, golden * 0.85f);
            Vector3 sunDir = -_sun.transform.forward;
            Vector3 sunFlat = new Vector3(sunDir.x, 0f, sunDir.z);
            if (sunFlat.sqrMagnitude < 0.0001f)
                sunFlat = Vector3.right;
            sunFlat.Normalize();
            float sunAzimuth = Mathf.Atan2(sunFlat.z, sunFlat.x) * Mathf.Rad2Deg;

            if (_domeVertices == null || _domeColours == null)
                return;
            for (int i = 0; i < _domeVertices.Length; i++)
            {
                Vector3 vertex = _domeVertices[i];
                float elevation = Mathf.Asin(Mathf.Clamp(vertex.y / DomeRadius, -1f, 1f)) * Mathf.Rad2Deg;
                float azimuth = Mathf.Atan2(vertex.z, vertex.x) * Mathf.Rad2Deg;

                Color sky;
                if (elevation >= 0f)
                {
                    float t = Mathf.Pow(Mathf.Clamp01(elevation / 70f), 0.72f);
                    sky = Color.Lerp(horizon, zenith, t);
                    float goldenBand = Mathf.Exp(-elevation / 16f) * golden;
                    float side = 0.45f + 0.55f * Mathf.Cos((azimuth - sunAzimuth) * Mathf.Deg2Rad);
                    sky = Color.Lerp(sky, sunsetHorizon, goldenBand * side);
                    float sunGlow = Mathf.Exp(-Mathf.Abs(azimuth - sunAzimuth) / 26f) * Mathf.Exp(-elevation / 26f);
                    sky += new Color(1f, 0.72f, 0.42f) * (sunGlow * (0.1f + golden * 0.3f + day * 0.1f));
                }
                else
                {
                    float t = Mathf.Clamp01(-elevation / 12f);
                    sky = Color.Lerp(horizon, ground, t);
                }
                _domeColours[i] = sky;
            }
            _domeMesh.colors = _domeColours;
            _lastDomeDay = new Color(day, 0f, 0f, 0f);
            _lastDomeGolden = golden;
            _lastDomeSunAzimuth = sunAzimuth;
            _hasDomeSunAzimuth = true;
        }

        // ---- Stars -----------------------------------------------------------

        private void BuildStars()
        {
            GameObject root = new GameObject("Stars");
            root.transform.SetParent(transform, false);
            _starRoot = root.transform;

            MeshBuilder bright = new MeshBuilder();
            MeshBuilder faint = new MeshBuilder();
            for (int i = 0; i < 1500; i++)
            {
                float azimuth = (float)_random.NextDouble() * 360f;
                float elevation = Mathf.Lerp(1.5f, 90f, Mathf.Pow((float)_random.NextDouble(), 0.75f));
                bool isBright = i % 5 == 0;
                float size = isBright
                    ? Mathf.Lerp(34f, 60f, (float)_random.NextDouble())
                    : Mathf.Lerp(14f, 32f, (float)_random.NextDouble());
                float tint = (float)_random.NextDouble();
                Color colour = tint > 0.85f
                    ? new Color(1f, 0.86f, 0.72f, 1f)
                    : tint < 0.18f ? new Color(0.76f, 0.85f, 1f, 1f) : Color.white;
                colour.a = Mathf.Lerp(0.35f, 1f, (float)_random.NextDouble());
                AddStar(isBright ? bright : faint, azimuth, elevation, size, colour);
            }
            _starBright = GraphicsKit.Sprite(GraphicsKit.Glow(64, 0.1f, 2.2f), Color.white, "starbright");
            _starFaint = GraphicsKit.Sprite(GraphicsKit.Glow(64, 0.05f, 3.2f), Color.white, "starfaint");
            _starBright.renderQueue = 3010;
            _starFaint.renderQueue = 3011;
            _brightStarsRenderer = CreateSpriteMesh("Stars bright", bright, _starBright, root.transform).GetComponent<MeshRenderer>();
            _faintStarsRenderer = CreateSpriteMesh("Stars faint", faint, _starFaint, root.transform).GetComponent<MeshRenderer>();
        }

        private static void AddStar(MeshBuilder builder, float azimuth, float elevation, float size, Color colour)
        {
            Vector3 dir = GraphicsKit.Direction(azimuth, elevation);
            Vector3 centre = dir * StarRadius;
            Quaternion facing = Quaternion.LookRotation(dir, Vector3.up);
            float h = size * 0.5f;
            Vector3 a = centre + facing * new Vector3(-h, -h, 0f);
            Vector3 b = centre + facing * new Vector3(h, -h, 0f);
            Vector3 c = centre + facing * new Vector3(h, h, 0f);
            Vector3 d = centre + facing * new Vector3(-h, h, 0f);
            int index = builder.Vertices.Count;
            builder.Vertices.Add(a);
            builder.Vertices.Add(b);
            builder.Vertices.Add(c);
            builder.Vertices.Add(d);
            builder.Uvs.Add(new Vector2(0f, 0f));
            builder.Uvs.Add(new Vector2(1f, 0f));
            builder.Uvs.Add(new Vector2(1f, 1f));
            builder.Uvs.Add(new Vector2(0f, 1f));
            builder.Colors.Add(colour);
            builder.Colors.Add(colour);
            builder.Colors.Add(colour);
            builder.Colors.Add(colour);
            builder.Triangles.Add(index);
            builder.Triangles.Add(index + 1);
            builder.Triangles.Add(index + 2);
            builder.Triangles.Add(index);
            builder.Triangles.Add(index + 2);
            builder.Triangles.Add(index + 3);
        }

        /// <summary>The milky way: a dense band of faint stars along a tilted great circle.</summary>
        private void BuildMilkyWay()
        {
            GameObject root = new GameObject("Milky way");
            root.transform.SetParent(transform, false);
            _milkyWay = root;

            MeshBuilder builder = new MeshBuilder();
            for (int i = 0; i < 1100; i++)
            {
                float along = (float)_random.NextDouble() * 360f;
                float spread = (float)(_random.NextDouble() + _random.NextDouble() - 1.0) * 13f;
                float elevation = Mathf.Sin(along * Mathf.Deg2Rad) * 62f + 20f;
                if (elevation < 2f || elevation > 88f)
                    continue;
                float azimuth = along + spread;
                Color colour = new Color(0.86f, 0.9f, 1f, Mathf.Lerp(0.08f, 0.5f, (float)_random.NextDouble()));
                AddStar(builder, azimuth, elevation, Mathf.Lerp(9f, 22f, (float)_random.NextDouble()), colour);
            }
            _milkyWayRenderer = CreateSpriteMesh("Milky way stars", builder, _starFaint, root.transform).GetComponent<MeshRenderer>();
            SetVisible(_milkyWay, false);
        }

        private static GameObject CreateSpriteMesh(string name, MeshBuilder builder, Material material, Transform parent)
        {
            GameObject go = MeshKit.Create(name, builder.ToMesh(name), material, parent);
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        // ---- Sun and moon ----------------------------------------------------

        private void BuildSunAndMoon()
        {
            _sunHalo = GraphicsKit.SpriteObject("Sun halo", transform, Vector3.up * 1000f,
                GraphicsKit.Glow(256, 0.02f, 2.4f), new Color(1f, 0.82f, 0.58f, 0.75f), 2600f, "sunhalo", true);
            _sunHaloRenderer = _sunHalo.GetComponent<MeshRenderer>();
            _sunCore = GraphicsKit.SpriteObject("Sun disc", transform, Vector3.up * 1000f,
                GraphicsKit.Glow(128, 0.62f, 1.2f), new Color(2.4f, 2.1f, 1.6f, 1f), 520f, "suncore", true);
            _sunCoreRenderer = _sunCore.GetComponent<MeshRenderer>();

            _moon = GraphicsKit.SpriteObject("Moon", transform, Vector3.up * 1000f,
                GraphicsKit.MoonDisc(256), new Color(0.92f, 0.95f, 1f, 1f), 240f, "moon", false);
            _moonRenderer = _moon.GetComponent<MeshRenderer>();
            _moonHalo = GraphicsKit.SpriteObject("Moon halo", transform, Vector3.up * 1000f,
                GraphicsKit.Glow(256, 0.05f, 2.8f), new Color(0.6f, 0.72f, 1f, 0.5f), 1400f, "moonhalo", true);
            _moonHaloRenderer = _moonHalo.GetComponent<MeshRenderer>();
        }

        // ---- Clouds ----------------------------------------------------------

        private void BuildClouds()
        {
            GameObject root = new GameObject("Clouds");
            root.transform.SetParent(transform, false);
            _cloudRoot = root.transform;

            BuildHorizonCloudBank(root.transform);

            Texture2D puffTexture = GraphicsKit.CloudSheet(256, 91, 0.55f, 0.35f);
            Material puffMaterial = GraphicsKit.Sprite(puffTexture, new Color(1f, 1f, 1f, 0.55f), "cloudpuff");
            for (int i = 0; i < 16; i++)
            {
                float azimuth = (float)_random.NextDouble() * 360f;
                float distance = Mathf.Lerp(2600f, 7600f, (float)_random.NextDouble());
                float height = Mathf.Lerp(1050f, 1950f, (float)_random.NextDouble());
                Vector3 position = GraphicsKit.Direction(azimuth, 0f) * distance + Vector3.up * height;
                float size = Mathf.Lerp(1500f, 3400f, (float)_random.NextDouble());
                MeshBuilder builder = new MeshBuilder();
                GraphicsKit.AddBillboard(builder, Vector3.zero, new Vector2(size, size * 0.55f), Color.white);
                GameObject puff = MeshKit.Create("Cloud", builder.ToMesh("Cloud"), puffMaterial, root.transform);
                puff.transform.position = position;
                puff.AddComponent<Billboarder>().YawOnly = true;
                MeshRenderer renderer = puff.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        /// <summary>A soft band of cloud sitting on the horizon, the way an alpine valley fills in.</summary>
        private void BuildHorizonCloudBank(Transform parent)
        {
            MeshBuilder builder = new MeshBuilder();
            const int steps = 72;
            for (int i = 0; i < steps; i++)
            {
                float a0 = (float)i / steps * 360f;
                float a1 = (float)(i + 1) / steps * 360f;
                for (int band = 0; band < 2; band++)
                {
                    float low = band == 0 ? 2.5f : 8f;
                    float high = band == 0 ? 9f : 17f;
                    float radius = DomeRadius * 0.92f;
                    float midAzimuth = (a0 + a1) * 0.5f;
                    float envelope = 0.55f + 0.45f * Mathf.Sin(midAzimuth * Mathf.Deg2Rad * 3f + band * 1.7f);
                    if (envelope < 0.35f)
                        continue;
                    Vector3 left = GraphicsKit.Direction(a0, low) * radius;
                    Vector3 right = GraphicsKit.Direction(a1, low) * radius;
                    Vector3 nextLeft = GraphicsKit.Direction(a0, high) * radius;
                    Vector3 nextRight = GraphicsKit.Direction(a1, high) * radius;
                    Color near = new Color(1f, 1f, 1f, 0.42f * envelope);
                    Color far = new Color(1f, 1f, 1f, 0.02f);
                    GraphicsKit.AddStrip(builder, left, right, nextLeft, nextRight, near, far);
                }
            }
            _cloudBank = GraphicsKit.Sprite(GraphicsKit.CloudSheet(256, 33, 0.7f, 0.45f), new Color(1f, 1f, 1f, 0.8f), "cloudbank");
            _cloudBank.renderQueue = 2980;
            GameObject cloudBank = CreateSpriteMesh("Horizon cloud bank", builder, _cloudBank, parent);
            _cloudBankRenderer = cloudBank.GetComponent<MeshRenderer>();
        }

        // ---- Aurora ----------------------------------------------------------

        private void BuildAurora()
        {
            GameObject root = new GameObject("Aurora");
            root.transform.SetParent(transform, false);
            _auroraRoot = root.transform;
            _auroraA = BuildAuroraRibbon(root.transform, 305f, 42f, 0.6f);
            _auroraB = BuildAuroraRibbon(root.transform, 338f, 55f, 0.42f);
        }

        private GameObject BuildAuroraRibbon(Transform parent, float centreAzimuth, float span, float strength)
        {
            MeshBuilder builder = new MeshBuilder();
            const int steps = 40;
            for (int i = 0; i < steps; i++)
            {
                float t0 = (float)i / steps;
                float t1 = (float)(i + 1) / steps;
                float az0 = centreAzimuth + (t0 - 0.5f) * span;
                float az1 = centreAzimuth + (t1 - 0.5f) * span;
                float wave0 = 14f + Mathf.Sin(t0 * Mathf.PI * 3.2f) * 5.5f + Mathf.Sin(t0 * Mathf.PI * 7.1f) * 2.2f;
                float wave1 = 14f + Mathf.Sin(t1 * Mathf.PI * 3.2f) * 5.5f + Mathf.Sin(t1 * Mathf.PI * 7.1f) * 2.2f;
                float radius = DomeRadius * 0.9f;
                float edge = Mathf.Sin(t0 * Mathf.PI);
                Color bottom = new Color(0.35f, 1f, 0.62f, 0.55f * edge * strength);
                Color top = new Color(0.55f, 0.32f, 0.95f, 0f);
                Vector3 leftLow = GraphicsKit.Direction(az0, 6f) * radius;
                Vector3 rightLow = GraphicsKit.Direction(az1, 6f) * radius;
                Vector3 leftHigh = GraphicsKit.Direction(az0, 6f + wave0) * radius;
                Vector3 rightHigh = GraphicsKit.Direction(az1, 6f + wave1) * radius;
                GraphicsKit.AddStrip(builder, leftLow, rightLow, leftHigh, rightHigh, bottom, top);
            }
            _auroraMaterial = GraphicsKit.Sprite(GraphicsKit.CloudSheet(128, 12, 0.6f, 0.5f), Color.white, "aurora");
            _auroraMaterial.renderQueue = 2990;
            GameObject ribbon = MeshKit.Create("Aurora ribbon", builder.ToMesh("Aurora"), _auroraMaterial, parent);
            MeshRenderer renderer = ribbon.GetComponent<MeshRenderer>();
            if (_auroraRenderer == null)
                _auroraRenderer = renderer;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ribbon.SetActive(false);
            return ribbon;
        }

        // ---- Shooting stars --------------------------------------------------

        private void BuildShootingStars()
        {
            for (int i = 0; i < 4; i++)
            {
                GameObject streak = GraphicsKit.SpriteObject("Shooting star", transform, Vector3.up * 5000f,
                    GraphicsKit.Glow(64, 0.1f, 2f), new Color(1f, 1f, 1f, 0f), 260f, "shoot" + i, true);
                streak.SetActive(false);
                _shootingStars.Add(streak);
                _shootingStarRenderers.Add(streak.GetComponent<MeshRenderer>());
                _shootTimers.Add(4f + i * 9f);
                _shootFrom.Add(Vector3.up);
                _shootTo.Add(Vector3.up);
                _shootProgress.Add(0f);
            }
        }

        // ---- Per-frame -------------------------------------------------------

        /// <summary>Drives the whole sky. Called whenever the clock or weather changes.</summary>
        public void Sync(float hour, float day, WeatherKind weather, bool night, Color sunColour, Camera camera)
        {
            if (_sun == null)
                return;

            float dusk = Mathf.Clamp01(1f - Mathf.Abs(hour - 18.0f) / 2.2f);
            float dawn = Mathf.Clamp01(1f - Mathf.Abs(hour - 6.4f) / 2.0f);
            float golden = Mathf.Max(dusk, dawn);

            // Twilight: the dome, stars and aurora fade through 1..0 rather than snapping.
            float starVisibility = Mathf.Clamp01((0.5f - day) / 0.5f);
            _nightFade = Mathf.Lerp(_nightFade, starVisibility, Mathf.Clamp01(Time.unscaledDeltaTime * 2f));

            Vector3 sunDir = -_sun.transform.forward;

            // Moon sits opposite the sun and climbs properly through the night.
            float moonHour = Mathf.Repeat(hour + 12f, 24f);
            float moonArc = Mathf.Clamp01((moonHour - 4.5f) / 15f);
            float moonElevation = Mathf.Sin(moonArc * Mathf.PI) * 46f + 6f;
            float moonAzimuth = Mathf.Lerp(96f, 268f, moonArc);
            Vector3 moonDir = GraphicsKit.Direction(moonAzimuth, moonElevation);

            bool stormy = weather == WeatherKind.Storm || weather == WeatherKind.Rain;
            float cloudCover = 0.35f;
            switch (weather)
            {
                case WeatherKind.Clear: cloudCover = 0.16f; break;
                case WeatherKind.Flurries: cloudCover = 0.55f; break;
                case WeatherKind.PowderDump: cloudCover = 0.82f; break;
                case WeatherKind.Overcast: cloudCover = 0.7f; break;
                case WeatherKind.Storm: cloudCover = 1f; break;
                case WeatherKind.Rain: cloudCover = 0.9f; break;
                case WeatherKind.WarmSpell: cloudCover = 0.4f; break;
            }

            float visibleStars = _nightFade * (1f - cloudCover * 0.92f);
            float animationDelta = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            int nextSkyUpdateMask = (int)Mathf.Round(day * 8f) | ((int)weather << 4) | (night ? 1 << 12 : 0);
            bool updateSkyAnimation = Time.unscaledTime >= _lastSkyAnimationUpdate || nextSkyUpdateMask != _skyUpdateMask;
            _skyUpdateMask = nextSkyUpdateMask;
            if (updateSkyAnimation)
            {
                _lastSkyAnimationUpdate = Time.unscaledTime + 1f / 30f;
                _cloudFade = Mathf.Lerp(_cloudFade, cloudCover, Mathf.Clamp01(animationDelta * 1.5f));
                if (Mathf.Abs(visibleStars - _lastStarVisibility) > 0.01f)
                {
                    _lastStarVisibility = visibleStars;
                    SetBillboardColour(_brightStarsRenderer, new Color(1f, 1f, 1f, visibleStars));
                    SetBillboardColour(_faintStarsRenderer, new Color(1f, 1f, 1f, visibleStars * 0.8f));
                }
                Color cloudTint = CloudTint(day, golden, stormy);
                if (cloudTint != _lastCloudTint)
                {
                    _lastCloudTint = cloudTint;
                    SetBillboardColour(_cloudBankRenderer, cloudTint);
                }
                Color haloTint = new Color(1f, 0.78f + golden * 0.12f, 0.5f + golden * 0.2f,
                    Mathf.Clamp01(day * 0.9f + golden * 0.6f) * (1f - cloudCover * 0.55f) * 0.8f);
                if (haloTint != _lastSunHaloTint)
                {
                    _lastSunHaloTint = haloTint;
                    SetBillboardColour(_sunHaloRenderer, haloTint);
                }
                Color coreTint = new Color(2.6f, 2.2f + golden * 0.4f, 1.5f,
                    Mathf.Clamp01(day + golden * 0.4f) * (1f - cloudCover * 0.85f));
                if (coreTint != _lastSunCoreTint)
                {
                    _lastSunCoreTint = coreTint;
                    SetBillboardColour(_sunCoreRenderer, coreTint);
                }
                _starTwinkle += animationDelta;
            }
            if (_starRoot != null)
            {
                _starRoot.Rotate(Vector3.up, animationDelta * 0.045f, Space.World);
                _starRoot.localScale = Vector3.one * (1f + Mathf.Sin(_starTwinkle * 0.7f) * 0.0012f);
            }
            bool updateStarVisibility = Mathf.Abs(_lastVisibleStars - visibleStars) > 0.01f;
            if (updateStarVisibility)
                _lastVisibleStars = visibleStars;
            SetVisible(_milkyWay, visibleStars > 0.25f);
            if (updateSkyAnimation && updateStarVisibility)
                SetBillboardColour(_milkyWayRenderer, new Color(1f, 1f, 1f, Mathf.Clamp01(visibleStars / 0.25f)));

            // Sun: a warm halo and a very bright core, so bloom smears the disk.
            Vector3 sunPosition = sunDir * (DomeRadius * 0.82f);
            if (_sunHalo != null)
            {
                _sunHalo.transform.position = sunPosition;
                _sunHalo.transform.localScale = Vector3.one * (1f + golden * 0.5f);
            }
            if (_sunCore != null)
                _sunCore.transform.position = sunPosition;

            Vector3 moonPosition = moonDir * (DomeRadius * 0.78f);
            float moonStrength = Mathf.Clamp01((0.55f - day) / 0.55f) * (1f - cloudCover * 0.85f);
            if (_moon != null)
            {
                _moon.transform.position = moonPosition;
                _moon.transform.localScale = Vector3.one * (0.9f + moonElevation * 0.006f);
                SetVisible(_moon, moonStrength > 0.02f);
                if (updateSkyAnimation && Mathf.Abs(moonStrength - _lastMoonStrength) > 0.01f)
                {
                    _lastMoonStrength = moonStrength;
                    SetBillboardColour(_moonRenderer, new Color(0.95f, 0.97f, 1f, moonStrength));
                    SetBillboardColour(_moonHaloRenderer, new Color(0.55f, 0.7f, 1f, moonStrength * 0.55f));
                }
            }
            if (_moonHalo != null)
            {
                _moonHalo.transform.position = moonPosition;

            }

            // Moonlight replaces sunlight after dark so the snow still reads and shadows still fall.
            if (night)
            {
                _sun.transform.rotation = Quaternion.LookRotation(-moonDir, Vector3.up);
                if (updateSkyAnimation)
                {
                    Color moonLight = new Color(0.55f, 0.68f, 1f);
                    _sun.color = Color.Lerp(_sun.color, moonLight, Mathf.Clamp01(animationDelta * 1.8f));
                    float targetIntensity = Mathf.Lerp(0.18f, 0.34f, moonStrength);
                    _sun.intensity = Mathf.Lerp(_sun.intensity, targetIntensity, Mathf.Clamp01(animationDelta * 1.8f));
                    _sun.shadowStrength = Mathf.Lerp(_sun.shadowStrength, 0.4f, Mathf.Clamp01(animationDelta * 1.8f));
                }
            }

            // Clouds: tint with the sky, thicken with the weather, drift slowly.
            if (_cloudRoot != null)
                _cloudRoot.Rotate(Vector3.up, animationDelta * 0.35f, Space.World);

            // Aurora only on clear, cold, dark nights.
            float auroraStrength = (1f - cloudCover) * _nightFade * (weather == WeatherKind.Clear ? 1f : 0.35f);
            if (_auroraA != null)
            {
                bool auroraVisible = auroraStrength > 0.12f;
                SetVisible(_auroraA, auroraVisible);
                SetVisible(_auroraB, auroraVisible);
                _auroraPhase += animationDelta * 0.35f;
                _auroraRoot.localRotation = Quaternion.Euler(0f, Mathf.Sin(_auroraPhase * 0.3f) * 2.5f, 0f);
                if (updateSkyAnimation && Mathf.Abs(auroraStrength - _lastAuroraStrength) > 0.01f)
                {
                    _lastAuroraStrength = auroraStrength;
                    float pulse = 0.55f + 0.45f * Mathf.Sin(_auroraPhase * 1.7f);
                    Color green = Color.Lerp(new Color(0.3f, 1f, 0.55f), new Color(0.5f, 0.9f, 1f), pulse);
                    Color auroraTint = new Color(green.r, green.g, green.b, auroraStrength * (0.5f + pulse * 0.4f));
                    Vector2 offset = new Vector2(Mathf.Repeat(_auroraPhase * 0.05f, 1f), 0f);
                    if (auroraTint != _lastAuroraTint || offset != _lastAuroraOffset || Mathf.Abs(pulse - _lastAuroraPulse) > 0.015f)
                    {
                        _lastAuroraTint = auroraTint;
                        _lastAuroraOffset = offset;
                        _lastAuroraPulse = pulse;
                        _auroraProperties.Clear();
                        _auroraProperties.SetColor(SpriteColorId, auroraTint);
                        _auroraProperties.SetColor(BaseColorId, auroraTint);
                        _auroraProperties.SetVector("_MainTex_ST", new Vector4(1f, 1f, offset.x, offset.y));
                        _auroraProperties.SetVector("_BaseMap_ST", new Vector4(1f, 1f, offset.x, offset.y));
                        _auroraRenderer.SetPropertyBlock(_auroraProperties);
                    }
                }
            }

            UpdateShootingStars(night, visibleStars, animationDelta, updateSkyAnimation);

            Vector3 sunFlat = new Vector3(sunDir.x, 0f, sunDir.z);
            float sunAzimuth = sunFlat.sqrMagnitude < 0.0001f ? 0f : Mathf.Atan2(sunFlat.normalized.z, sunFlat.normalized.x) * Mathf.Rad2Deg;
            bool domeLightingChanged = Mathf.Abs(_lastDomeDay.r - day) > 0.015f
                || Mathf.Abs(_lastDomeGolden - golden) > 0.015f
                || (_hasDomeSunAzimuth && Mathf.Abs(Mathf.DeltaAngle(_lastDomeSunAzimuth, sunAzimuth)) > 0.75f);
            if (_lastHour < 0f || domeLightingChanged || Mathf.Abs(Mathf.DeltaAngle(_lastHour * 15f, hour * 15f)) > 0.3f || Time.unscaledTime - _lastDomeUpdate > 3f)
            {
                _lastHour = hour;
                _lastDomeUpdate = Time.unscaledTime;
                RebuildDomeColours(day, golden);
            }
        }

        private void SetVisible(GameObject target, bool visible)
        {
            if (target == null)
                return;
            bool active;
            if (!_visibilityStates.TryGetValue(target, out active) || active != visible || target.activeSelf != visible)
            {
                _visibilityStates[target] = visible;
                if (target.activeSelf != visible)
                    target.SetActive(visible);
            }
        }

        private void SetBillboardColour(MeshRenderer renderer, Color colour)
        {
            if (renderer == null)
                return;
            _spriteProperties.Clear();
            _spriteProperties.SetColor(SpriteColorId, colour);
            _spriteProperties.SetColor(BaseColorId, colour);
            renderer.SetPropertyBlock(_spriteProperties);
        }

        private Color CloudTint(float day, float golden, bool stormy)
        {
            Color tint = Color.Lerp(new Color(0.24f, 0.3f, 0.45f), new Color(1f, 0.98f, 0.96f), day);
            tint = Color.Lerp(tint, new Color(1f, 0.62f, 0.42f), golden * 0.55f);
            if (stormy)
                tint *= 0.62f;
            tint.a = Mathf.Lerp(0.12f, 0.85f, _cloudFade);
            return tint;
        }

        private void UpdateShootingStars(bool night, float visibleStars, float animationDelta, bool updateSkyAnimation)
        {
            for (int i = 0; i < _shootingStars.Count; i++)
            {
                GameObject streak = _shootingStars[i];
                if (streak == null)
                    continue;

                if (_shootProgress[i] <= 0f)
                {
                    _shootTimers[i] -= animationDelta;
                    if (_shootTimers[i] <= 0f && night && visibleStars > 0.4f)
                    {
                        float azimuth = Mathf.Lerp(200f, 340f, (float)_random.NextDouble());
                        float elevation = Mathf.Lerp(40f, 72f, (float)_random.NextDouble());
                        _shootFrom[i] = GraphicsKit.Direction(azimuth, elevation) * (DomeRadius * 0.8f);
                        _shootTo[i] = _shootFrom[i] + GraphicsKit.Direction(azimuth + 24f, elevation - 22f) * 1900f;
                        _shootProgress[i] = 0.0001f;
                        SetVisible(streak, true);
                    }
                    continue;
                }

                _shootProgress[i] += animationDelta * 1.5f;
                if (_shootProgress[i] >= 1f)
                {
                    _shootProgress[i] = 0f;
                    _shootTimers[i] = Mathf.Lerp(9f, 26f, (float)_random.NextDouble());
                    SetVisible(streak, false);
                    continue;
                }
                float t = _shootProgress[i];
                streak.transform.position = Vector3.Lerp(_shootFrom[i], _shootTo[i], t);
                if (updateSkyAnimation)
                {
                    float fade = Mathf.Sin(t * Mathf.PI);
                    SetBillboardColour(_shootingStarRenderers[i], new Color(1f, 1f, 1f, fade * 0.9f));
                }
                streak.transform.localScale = new Vector3(2.6f, 0.5f, 1f);
            }
        }
    }
}
