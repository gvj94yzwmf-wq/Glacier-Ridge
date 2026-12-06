using System.Collections.Generic;
using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.Game
{
    public sealed class RunVisual
    {
        public Run Run;
        public List<Vector3> Path;
        public GameObject Root;
        public MeshRenderer Ribbon;
        public MeshRenderer Posts;
        public MeshRenderer Edges;
        public float Width;
    }

    public sealed class LiftVisual
    {
        public Lift Lift;
        public GameObject Root;
        public readonly List<Transform> Chairs = new List<Transform>();
        public readonly List<Vector3> Cable = new List<Vector3>();
        public readonly List<float> CableDistance = new List<float>();
        public float TotalLength;
        public float ChairPhase;
    }

    internal sealed class SnowCannonVisual
    {
        public SnowCannon Cannon;
        public ParticleSystem Spray;
        public Transform SnowPile;
    }

    internal sealed class SnowcatVisual
    {
        public Transform Root;
        public float Progress;
        public int RunId = -1;
    }

    internal sealed class SkierAgent
    {
        public Transform Transform;
        public RunVisual Run;
        public LiftVisual Lift;
        public int State; // 0 = skiing, 1 = walking, 2 = riding
        public float Progress;
        public float Speed;
        public float Lane;
        public float WalkProgress;
        public int Style;
    }

    /// <summary>Creates every visible object for the resort and animates the guest traffic.</summary>
    public sealed class ResortVisuals : MonoBehaviour
    {
        private AlpineTerrain _terrain;
        private float _snowCoverage = 1f;
        private Transform _runRoot;
        private Transform _liftRoot;
        private Transform _crowdRoot;
        private Transform _baseRoot;
        private Transform _snowCannonRoot;
        private Transform _snowCoverageRoot;
        private Material _coverageMaterial;
        private Transform _networkOverlayRoot;
        private Material _networkOverlayMaterial;
        private bool _networkOverlayEnabled;

        private readonly Dictionary<int, RunVisual> _runs = new Dictionary<int, RunVisual>();
        private readonly Dictionary<int, LiftVisual> _lifts = new Dictionary<int, LiftVisual>();
        private readonly Dictionary<int, SnowCannonVisual> _snowCannons = new Dictionary<int, SnowCannonVisual>();
        private readonly List<SnowcatVisual> _groomers = new List<SnowcatVisual>();
        private readonly List<SkierAgent> _agents = new List<SkierAgent>();
        private readonly Stack<GameObject> _skierPool = new Stack<GameObject>();
        private readonly List<RunVisual> _usableRunScratch = new List<RunVisual>(32);
        private readonly List<List<Vector3>> _paths = new List<List<Vector3>>();
        private readonly System.Random _random = new System.Random(2027);

        private Material _ribbonMaterial;
        private Material _postGreen;
        private Material _postBlue;
        private Material _postBlack;
        private Material _postDouble;
        private Material _towerMaterial;
        private Material _chairMaterial;
        private Material _cableMaterial;
        private Material _pisteEdgeMaterial;
        private Material[] _jackets;
        private Mesh _skierMesh;
        private Mesh _chairMesh;
        private float _crowdTimer;

        public int RunCount
        {
            get { return _runs.Count; }
        }

        public IReadOnlyDictionary<int, RunVisual> Runs
        {
            get { return _runs; }
        }

        public IReadOnlyDictionary<int, LiftVisual> Lifts
        {
            get { return _lifts; }
        }

        public IReadOnlyList<List<Vector3>> RunPaths
        {
            get { return _paths; }
        }

        public void Initialize(AlpineTerrain terrain)
        {
            _terrain = terrain;
            _runRoot = new GameObject("Runs").transform;
            _runRoot.SetParent(transform, false);
            _liftRoot = new GameObject("Lifts").transform;
            _liftRoot.SetParent(transform, false);
            _crowdRoot = new GameObject("Skiers").transform;
            _crowdRoot.SetParent(transform, false);
            _baseRoot = new GameObject("Base area").transform;
            _baseRoot.SetParent(transform, false);
            _snowCannonRoot = new GameObject("Snow cannons").transform;
            _snowCannonRoot.SetParent(transform, false);

            // Groomed snow reads cooler and slightly deeper than untouched powder, which is what makes pistes legible from above.
            Texture2D corduroy = MeshKit.StripeTexture("Corduroy", new Color(0.7f, 0.79f, 0.93f), new Color(0.86f, 0.92f, 1f), 64, 14, 5);
            _ribbonMaterial = MeshKit.Textured(corduroy, Color.white, 0.55f, new Vector2(3f, 3f));
            _postGreen = MeshKit.Unlit(new Color(0.18f, 0.75f, 0.33f));
            _postBlue = MeshKit.Unlit(new Color(0.2f, 0.45f, 0.95f));
            _postBlack = MeshKit.Unlit(new Color(0.09f, 0.09f, 0.11f));
            _postDouble = MeshKit.Unlit(new Color(0.55f, 0.1f, 0.12f));
            _towerMaterial = MeshKit.Lit(new Color(0.42f, 0.45f, 0.5f), 0.45f, 0.55f);
            _chairMaterial = MeshKit.Lit(new Color(0.82f, 0.17f, 0.2f), 0.35f, 0.15f);
            _chairMaterial.enableInstancing = true;
            _cableMaterial = MeshKit.Unlit(new Color(0.22f, 0.24f, 0.27f));
            _pisteEdgeMaterial = MeshKit.Unlit(new Color(0.18f, 0.25f, 0.36f));
            _jackets = new[]
            {
                MeshKit.Lit(new Color(0.95f, 0.42f, 0.14f), 0.2f),
                MeshKit.Lit(new Color(0.16f, 0.48f, 0.9f), 0.2f),
                MeshKit.Lit(new Color(0.93f, 0.78f, 0.12f), 0.2f),
                MeshKit.Lit(new Color(0.65f, 0.18f, 0.68f), 0.2f),
                MeshKit.Lit(new Color(0.12f, 0.72f, 0.62f), 0.2f),
                MeshKit.Lit(new Color(0.9f, 0.9f, 0.92f), 0.2f)
            };

            _skierMesh = BuildSkierMesh();
            _chairMesh = BuildChairMesh();
            BuildBaseArea();
        }

        // ---- Run and lift construction ---------------------------------------

        /// <summary>Deterministic path between two points, curved with a gentle S and draped on the terrain.</summary>
        public List<Vector3> BuildPath(Vector3 top, Vector3 bottom, int samples = 30)
        {
            List<Vector3> path = new List<Vector3>(samples + 1);
            Vector3 flat = bottom - top;
            flat.y = 0f;
            Vector3 direction = flat.sqrMagnitude < 0.01f ? Vector3.forward : flat.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            // Derived from the endpoints so measuring a line and drawing it always agree.
            float phase = (top.x * 0.11f + top.z * 0.07f) % 6.28f;
            for (int i = 0; i <= samples; i++)
            {
                float t = (float)i / samples;
                Vector3 point = Vector3.Lerp(top, bottom, t);
                float wobble = Mathf.Sin(t * Mathf.PI * 1.7f + phase) * 16f * Mathf.Sin(t * Mathf.PI);
                point += right * wobble;
                point.y = AlpineTerrain.SampleHeight(point.x, point.z);
                path.Add(point);
            }
            return path;
        }

        public static void MeasurePath(List<Vector3> path, out float length, out float vertical, out float steepness)
        {
            float worldToMeters = AlpineTerrain.ActiveProfile == MountainProfile.Stratton
                ? AlpineTerrain.StrattonWorldToMeters : 1f;
            length = 0f;
            for (int i = 1; i < path.Count; i++)
                length += Vector3.Distance(path[i - 1], path[i]);
            // Endpoints can be given in either order (lift tools are placed base-first), so drop is absolute.
            length *= worldToMeters;
            vertical = Mathf.Abs(path[0].y - path[path.Count - 1].y) * worldToMeters;
            Vector3 flat = path[path.Count - 1] - path[0];
            flat.y = 0f;
            float flatMeters = flat.magnitude * worldToMeters;
            steepness = flatMeters < 0.5f ? 0f : Mathf.Atan2(vertical, flatMeters) * Mathf.Rad2Deg;
        }

        public List<Vector3> BuildLiftRoute(Vector3 basePoint, Vector3 topPoint, int samples = 30)
        {
            List<Vector3> route = new List<Vector3>(samples + 1);
            basePoint.y = AlpineTerrain.SampleHeight(basePoint.x, basePoint.z);
            topPoint.y = AlpineTerrain.SampleHeight(topPoint.x, topPoint.z);
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector3 point = Vector3.Lerp(basePoint, topPoint, t);
                point.y = AlpineTerrain.SampleHeight(point.x, point.z);
                route.Add(point);
            }
            return route;
        }

        public static void MeasureLiftLine(Vector3 basePoint, Vector3 topPoint, out float length, out float rise, out float steepness)
        {
            float worldToMeters = AlpineTerrain.ActiveProfile == MountainProfile.Stratton
                ? AlpineTerrain.StrattonWorldToMeters : 1f;
            basePoint.y = AlpineTerrain.SampleHeight(basePoint.x, basePoint.z);
            topPoint.y = AlpineTerrain.SampleHeight(topPoint.x, topPoint.z);
            Vector3 delta = topPoint - basePoint;
            length = delta.magnitude * worldToMeters;
            rise = delta.y * worldToMeters;
            float horizontal = new Vector2(delta.x, delta.z).magnitude * worldToMeters;
            steepness = horizontal < 0.5f ? 0f : Mathf.Atan2(rise, horizontal) * Mathf.Rad2Deg;
        }

        public static List<Vector3> BuildLiftCable(Vector3 basePoint, Vector3 topPoint, int samples = 24)
        {
            basePoint.y = AlpineTerrain.SampleHeight(basePoint.x, basePoint.z);
            topPoint.y = AlpineTerrain.SampleHeight(topPoint.x, topPoint.z);
            List<Vector3> cable = new List<Vector3>(samples + 1);
            for (int i = 0; i <= samples; i++)
                cable.Add(CablePoint(basePoint, topPoint, i / (float)samples, 0f));
            return cable;
        }

        public void AddRun(Run run)
        {
            if (_runs.ContainsKey(run.Id))
                return;
            // Dense sampling keeps the ribbon hugging the slope instead of chording through it.
            List<Vector3> path = BuildPath(
                new Vector3(run.TopX, 0f, run.TopZ),
                new Vector3(run.BottomX, 0f, run.BottomZ), 90);
            RunVisual visual = new RunVisual
            {
                Run = run,
                Path = path,
                Width = Mathf.Lerp(13f, 8f, (float)run.Difficulty)
            };
            visual.Root = new GameObject("Run " + run.Name);
            visual.Root.transform.SetParent(_runRoot, false);

            Mesh ribbon = BuildRibbon(path, visual.Width);
            GameObject ribbonObject = MeshKit.Create("Ribbon", ribbon, _ribbonMaterial, visual.Root.transform);
            visual.Ribbon = ribbonObject.GetComponent<MeshRenderer>();

            Mesh edges = BuildEdgeStrips(path, visual.Width);
            GameObject edgeObject = MeshKit.Create("Piste edges", edges, _pisteEdgeMaterial, visual.Root.transform);
            visual.Edges = edgeObject.GetComponent<MeshRenderer>();
            visual.Edges.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Mesh posts = BuildPosts(path, visual.Width);
            Material postMaterial = PostMaterial(run.DifficultyLabel);
            GameObject postObject = MeshKit.Create("Markers", posts, postMaterial, visual.Root.transform);
            postObject.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _runs[run.Id] = visual;
            _paths.Add(path);
            UpdateRunAppearance(visual);
        }

        public void AddLift(Lift lift)
        {
            if (_lifts.ContainsKey(lift.Id))
                return;
            LiftVisual visual = new LiftVisual { Lift = lift };
            visual.Root = new GameObject("Lift " + lift.Name);
            visual.Root.transform.SetParent(_liftRoot, false);

            Vector3 basePosition = new Vector3(lift.BaseX, AlpineTerrain.SampleHeight(lift.BaseX, lift.BaseZ), lift.BaseZ);
            Vector3 topPosition = new Vector3(lift.TopX, AlpineTerrain.SampleHeight(lift.TopX, lift.TopZ), lift.TopZ);

            try
            {
                BuildCable(visual, basePosition, topPosition);
                BuildTowers(visual, basePosition, topPosition);
                BuildStations(visual, basePosition, topPosition);

                for (int i = 0; i < 8; i++)
                {
                    GameObject chair = MeshKit.Create("Chair", _chairMesh, _chairMaterial, visual.Root.transform);
                    visual.Chairs.Add(chair.transform);
                }
                visual.ChairPhase = (lift.Id % 7) * 0.11f;
                _lifts[lift.Id] = visual;
            }
            catch
            {
                if (Application.isPlaying) Destroy(visual.Root);
                else DestroyImmediate(visual.Root);
                throw;
            }
        }

        public void RemoveLift(int liftId)
        {
            if (!_lifts.TryGetValue(liftId, out LiftVisual visual))
                return;
            _lifts.Remove(liftId);
            if (visual.Root != null)
            {
                if (Application.isPlaying) Destroy(visual.Root);
                else DestroyImmediate(visual.Root);
            }
        }

        public void AddSnowCannon(SnowCannon cannon)
        {
            if (cannon == null || _snowCannons.ContainsKey(cannon.Id))
                return;
            Vector3 ground = new Vector3(cannon.X, AlpineTerrain.SampleHeight(cannon.X, cannon.Z), cannon.Z);
            SnowGunSpec spec = SnowGunSpec.Get(cannon.Type);
            GameObject root = new GameObject(spec.Name + " " + cannon.Id);
            root.transform.SetParent(_snowCannonRoot, false);
            root.transform.position = ground;
            root.transform.rotation = Quaternion.Euler(0f, cannon.Yaw, 0f);

            float sprayHeight;
            float sprayDepth;
            if (cannon.Type == SnowGunType.FanGun)
            {
                BuildFanGun(root.transform);
                sprayHeight = 3.5f;
                sprayDepth = 1.48f;
            }
            else
            {
            MeshBuilder frame = new MeshBuilder();
            MeshBuilder head = new MeshBuilder();
            MeshBuilder nozzles = new MeshBuilder();
            MeshBuilder hoses = new MeshBuilder();
            frame.AddCylinder(Vector3.zero, 1.0f, 0.28f, 12);
            frame.AddCylinder(new Vector3(0f, 0.24f, 0f), 0.18f, 7.25f, 12);
            frame.AddBox(new Vector3(0f, 0.34f, 0f), new Vector3(2.3f, 0.22f, 2.3f));

            // Braced galvanized mast, ladder, and water/air risers give the lance its tall profile.
            for (int support = 0; support < 3; support++)
            {
                float angle = support * Mathf.PI * 2f / 3f;
                Vector3 foot = new Vector3(Mathf.Cos(angle) * 1.12f, 0.42f, Mathf.Sin(angle) * 1.12f);
                Vector3 braceTop = new Vector3(Mathf.Cos(angle) * 0.18f, 4.75f, Mathf.Sin(angle) * 0.18f);
                AddRod(frame, foot, braceTop, 0.075f, 8);
                frame.AddBox(foot, new Vector3(0.38f, 0.12f, 0.55f), Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                AddRod(frame, new Vector3(side * 0.31f, 0.6f, -0.13f), new Vector3(side * 0.31f, 7.25f, -0.13f), 0.045f, 6);
                AddRod(frame, new Vector3(side * 0.32f, 0.62f, -0.22f), new Vector3(side * 0.32f, 7.22f, -0.22f), 0.055f, 6);
                for (int rung = 0; rung < 12; rung++)
                    frame.AddBox(new Vector3(0f, 0.85f + rung * 0.52f, -0.12f), new Vector3(0.68f, 0.055f, 0.09f));
            }
            for (int side = -1; side <= 1; side += 2)
                AddRod(hoses, new Vector3(side * 0.43f, 0.38f, -1.4f), new Vector3(side * 0.43f, 7.28f, 0.12f), 0.07f, 8);

            head.AddBox(new Vector3(0f, 7.58f, 0.27f), new Vector3(0.95f, 0.42f, 0.72f));
            head.AddBox(new Vector3(0f, 7.32f, 0.12f), new Vector3(1.3f, 0.14f, 0.92f));
            Quaternion nozzleAxis = Quaternion.Euler(90f, 0f, 0f);
            for (int row = -1; row <= 1; row++)
            {
                for (int column = -1; column <= 1; column++)
                {
                    Vector3 nozzle = new Vector3(column * 0.29f, 7.56f + row * 0.13f, 0.65f);
                    nozzles.AddCylinder(nozzle, 0.07f, 0.2f, 7, nozzleAxis);
                }
            }
            head.AddBox(new Vector3(-0.7f, 7.0f, -0.12f), new Vector3(0.24f, 0.52f, 0.34f));
            MeshKit.Create("Lance mast, ladder and braces", frame.ToMesh("Snow lance tower"),
                MeshKit.Lit(new Color(0.58f, 0.65f, 0.7f), 0.28f, 0.55f), root.transform);
            MeshKit.Create("Nozzle head and weather sensor", head.ToMesh("Snow lance head"),
                MeshKit.Lit(new Color(0.9f, 0.52f, 0.1f), 0.32f, 0.28f), root.transform);
            MeshKit.Create("Water nozzles and nucleators", nozzles.ToMesh("Snow lance nozzle cluster"),
                MeshKit.Lit(new Color(0.75f, 0.69f, 0.52f), 0.42f, 0.58f), root.transform);
            MeshKit.Create("Water and air supply risers", hoses.ToMesh("Snow lance risers"),
                MeshKit.Lit(new Color(0.07f, 0.12f, 0.16f), 0.22f), root.transform);
            sprayHeight = 7.55f;
            sprayDepth = 0.72f;
            }

            GameObject spray = new GameObject("Snow spray");
            spray.transform.SetParent(root.transform, false);
            spray.transform.localPosition = new Vector3(0f, sprayHeight, sprayDepth);
            spray.transform.localRotation = Quaternion.Euler(cannon.Type == SnowGunType.FanGun ? -22f : 60f, 0f, 0f);
            ParticleSystem particles = spray.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.startLifetime = 3.4f;
            main.startSpeed = cannon.Type == SnowGunType.FanGun
                ? new ParticleSystem.MinMaxCurve(17f, 30f) : new ParticleSystem.MinMaxCurve(12f, 22f);
            main.startSize = cannon.Type == SnowGunType.FanGun
                ? new ParticleSystem.MinMaxCurve(0.045f, 0.29f) : new ParticleSystem.MinMaxCurve(0.035f, 0.24f);
            main.startColor = new Color(0.82f, 0.94f, 1f, 0.72f);
            main.maxParticles = cannon.Type == SnowGunType.FanGun ? 1100 : 760;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = cannon.Type == SnowGunType.FanGun ? 28f : 20f;
            shape.radius = cannon.Type == SnowGunType.FanGun ? 0.26f : 0.12f;
            ParticleSystemRenderer sprayRenderer = spray.GetComponent<ParticleSystemRenderer>();
            sprayRenderer.material = MeshKit.Unlit(new Color(0.78f, 0.91f, 1f, 0.78f));
            sprayRenderer.renderMode = ParticleSystemRenderMode.Billboard;

            GameObject pile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pile.name = "Fresh snow pile in " + spec.Name.ToLowerInvariant() + " plume";
            pile.transform.SetParent(root.transform, false);
            pile.transform.localPosition = new Vector3(0f, 0.12f, cannon.Type == SnowGunType.FanGun ? 10f : 8f);
            pile.transform.localScale = Vector3.zero;
            Collider pileCollider = pile.GetComponent<Collider>();
            if (pileCollider != null)
                Destroy(pileCollider);
            Renderer pileRenderer = pile.GetComponent<Renderer>();
            pileRenderer.sharedMaterial = MeshKit.Lit(new Color(0.95f, 0.975f, 1f), 0.08f);
            pile.SetActive(cannon.SnowStockCm > 0.0);
            _snowCannons[cannon.Id] = new SnowCannonVisual { Cannon = cannon, Spray = particles, SnowPile = pile.transform };
        }

        public void SetSnowCoverageOverlay(bool visible, ResortSim sim)
        {
            if (_snowCoverageRoot != null)
            {
                if (Application.isPlaying) Destroy(_snowCoverageRoot.gameObject);
                else DestroyImmediate(_snowCoverageRoot.gameObject);
                _snowCoverageRoot = null;
            }
            if (!visible || sim == null)
                return;
            GameObject overlay = new GameObject("Snowmaking coverage overlay");
            overlay.transform.SetParent(transform, false);
            _snowCoverageRoot = overlay.transform;
            if (_coverageMaterial == null)
                _coverageMaterial = MeshKit.Unlit(Color.white);
            for (int i = 0; i < sim.SnowCannons.Count; i++)
            {
                SnowCannon cannon = sim.SnowCannons[i];
                float radius = (float)(cannon.CoverageRangeM > 0.0 ? cannon.CoverageRangeM : 105.0);
                Run covered = sim.GetSnowGunCoveredRun(cannon);
                Color coverageColor = covered != null ? new Color(0.35f, 0.88f, 1f, 0.95f) : new Color(1f, 0.62f, 0.28f, 0.95f);
                LineRenderer ring = CreateCoverageLine("Coverage range " + cannon.Id, 49, 1.25f, _coverageMaterial);
                ring.startColor = coverageColor;
                ring.endColor = coverageColor;
                for (int point = 0; point < 49; point++)
                {
                    float angle = point / 48f * Mathf.PI * 2f;
                    float x = cannon.X + Mathf.Cos(angle) * radius;
                    float z = cannon.Z + Mathf.Sin(angle) * radius;
                    ring.SetPosition(point, new Vector3(x, AlpineTerrain.SampleHeight(x, z) + 0.55f, z));
                }
                if (covered != null)
                {
                    LineRenderer link = CreateCoverageLine("Served piste " + cannon.Id, 2, 1.8f, _coverageMaterial);
                    link.startColor = new Color(0.45f, 0.96f, 0.82f, 1f);
                    link.endColor = link.startColor;
                    float runX = (covered.TopX + covered.BottomX) * 0.5f;
                    float runZ = (covered.TopZ + covered.BottomZ) * 0.5f;
                    link.SetPosition(0, new Vector3(cannon.X, AlpineTerrain.SampleHeight(cannon.X, cannon.Z) + 1.8f, cannon.Z));
                    link.SetPosition(1, new Vector3(runX, AlpineTerrain.SampleHeight(runX, runZ) + 1.5f, runZ));
                }
            }
        }

        public void SetResortNetworkOverlay(bool visible, ResortSim sim)
        {
            _networkOverlayEnabled = visible;
            RebuildResortNetworkOverlay(sim);
        }

        private void RebuildResortNetworkOverlay(ResortSim sim)
        {
            if (_networkOverlayRoot != null)
            {
                if (Application.isPlaying) Destroy(_networkOverlayRoot.gameObject);
                else DestroyImmediate(_networkOverlayRoot.gameObject);
                _networkOverlayRoot = null;
            }
            if (!_networkOverlayEnabled || sim == null)
                return;

            GameObject root = new GameObject("Lift and trail network overlay");
            root.transform.SetParent(transform, false);
            _networkOverlayRoot = root.transform;
            if (_networkOverlayMaterial == null)
                _networkOverlayMaterial = MeshKit.Unlit(Color.white);

            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                RunVisual visual;
                if (!_runs.TryGetValue(run.Id, out visual) || visual.Path == null || visual.Path.Count < 2)
                    continue;
                Color color = !run.IsOpen ? new Color(0.55f, 0.58f, 0.62f, 0.94f)
                    : run.Served ? new Color(0.28f, 0.94f, 0.56f, 0.98f)
                    : new Color(1f, 0.64f, 0.23f, 0.98f);
                CreateNetworkLine("Trail " + run.Name, visual.Path, run.IsOpen ? 5f : 3.5f, color);
            }

            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                List<Vector3> cable = BuildLiftCable(
                    new Vector3(lift.BaseX, 0f, lift.BaseZ), new Vector3(lift.TopX, 0f, lift.TopZ), 24);
                Color color = lift.IsOpen ? new Color(0.28f, 0.78f, 1f, 0.98f) : new Color(0.55f, 0.58f, 0.62f, 0.94f);
                CreateNetworkLine("Lift " + lift.Name, cable, lift.IsOpen ? 3.2f : 2.2f, color);
            }
        }

        private void CreateNetworkLine(string objectName, List<Vector3> points, float width, Color color)
        {
            if (points == null || points.Count < 2)
                return;
            GameObject lineObject = new GameObject(objectName);
            lineObject.transform.SetParent(_networkOverlayRoot, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = points.Count;
            line.SetPositions(points.ToArray());
            line.widthMultiplier = width;
            line.material = _networkOverlayMaterial;
            line.startColor = color;
            line.endColor = color;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
        }

        private LineRenderer CreateCoverageLine(string objectName, int pointCount, float width, Material material)
        {
            GameObject lineObject = new GameObject(objectName);
            lineObject.transform.SetParent(_snowCoverageRoot, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = false;
            line.positionCount = pointCount;
            line.widthMultiplier = width;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = material;
            return line;
        }

        private static void BuildFanGun(Transform root)
        {
            MeshBuilder frame = new MeshBuilder();
            MeshBuilder housing = new MeshBuilder();
            MeshBuilder grille = new MeshBuilder();
            MeshBuilder hoses = new MeshBuilder();

            // Compact access tower, transport chassis, and four service wheels.
            frame.AddBox(new Vector3(0f, 0.78f, 0f), new Vector3(2.9f, 0.28f, 2.2f));
            frame.AddBox(new Vector3(0f, 2.45f, -0.1f), new Vector3(2.65f, 0.2f, 2.0f));
            frame.AddBox(new Vector3(0f, 0.44f, 0f), new Vector3(2.25f, 0.22f, 1.45f));
            for (int side = -1; side <= 1; side += 2)
            {
                AddRod(frame, new Vector3(side * 1.22f, 0.5f, -0.72f), new Vector3(side * 0.86f, 2.36f, -0.62f), 0.12f, 9);
                AddRod(frame, new Vector3(side * 1.22f, 0.5f, 0.72f), new Vector3(side * 0.86f, 2.36f, 0.62f), 0.12f, 9);
                AddRod(frame, new Vector3(side * 0.9f, 0.92f, -0.55f), new Vector3(side * 0.72f, 2.35f, 0.35f), 0.07f, 7);
                for (int axle = -1; axle <= 1; axle += 2)
                {
                    Vector3 wheelStart = new Vector3(side * 1.18f, 0.5f, axle * 0.64f);
                    Vector3 wheelEnd = wheelStart + Vector3.right * (side * 0.26f);
                    AddRod(frame, wheelStart, wheelEnd, 0.42f, 12);
                }
            }
            AddRod(frame, new Vector3(-0.72f, 2.55f, -0.25f), new Vector3(-0.72f, 3.28f, 0.35f), 0.1f, 8);
            AddRod(frame, new Vector3(0.72f, 2.55f, -0.25f), new Vector3(0.72f, 3.28f, 0.35f), 0.1f, 8);
            frame.AddBox(new Vector3(0f, 3.22f, 0.25f), new Vector3(1.9f, 0.28f, 1.0f));

            // Barrel and rim face the rotated plume direction. Fan vanes and a safety grille make the head read as machinery.
            Quaternion barrelAxis = Quaternion.Euler(90f, 0f, 0f);
            housing.AddCylinder(new Vector3(0f, 3.62f, 0.62f), 1.02f, 1.48f, 20, barrelAxis);
            housing.AddCylinder(new Vector3(0f, 3.62f, 1.38f), 1.08f, 0.2f, 20, barrelAxis);
            housing.AddCylinder(new Vector3(0f, 3.62f, -0.18f), 0.82f, 0.24f, 16, barrelAxis);
            housing.AddCylinder(new Vector3(0f, 3.62f, 1.5f), 0.22f, 0.18f, 12, barrelAxis);
            for (int vane = 0; vane < 7; vane++)
            {
                float angle = vane * Mathf.PI * 2f / 7f;
                Vector3 center = new Vector3(Mathf.Cos(angle) * 0.57f, 3.62f + Mathf.Sin(angle) * 0.57f, 1.52f);
                grille.AddBox(center, new Vector3(0.72f, 0.095f, 0.055f), Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg + 24f));
            }
            // Outer nozzle ring and weather/control boxes are separate, restrained materials.
            for (int nozzle = 0; nozzle < 8; nozzle++)
            {
                float angle = nozzle * Mathf.PI * 2f / 8f;
                Vector3 center = new Vector3(Mathf.Cos(angle) * 0.89f, 3.62f + Mathf.Sin(angle) * 0.89f, 1.55f);
                grille.AddCylinder(center, 0.055f, 0.18f, 7, barrelAxis);
            }
            grille.AddBox(new Vector3(-0.9f, 3.16f, -0.28f), new Vector3(0.38f, 0.54f, 0.42f));
            grille.AddBox(new Vector3(0.82f, 3.0f, -0.38f), new Vector3(0.24f, 0.64f, 0.32f));

            // Flexible water/electric hoses visibly connect the head and frame to the snow line.
            AddRod(hoses, new Vector3(-0.95f, 0.42f, -0.85f), new Vector3(-0.75f, 2.62f, -0.35f), 0.075f, 8);
            AddRod(hoses, new Vector3(0.95f, 0.42f, -0.85f), new Vector3(0.76f, 2.62f, -0.32f), 0.07f, 8);
            hoses.AddBox(new Vector3(0f, 0.19f, -1.02f), new Vector3(0.9f, 0.2f, 0.65f));

            MeshKit.Create("Fan-gun access tower and chassis", frame.ToMesh("Fan gun tower chassis"),
                MeshKit.Lit(new Color(0.45f, 0.53f, 0.58f), 0.3f, 0.5f), root);
            MeshKit.Create("Fan housing and motor", housing.ToMesh("Fan gun housing"),
                MeshKit.Lit(new Color(0.15f, 0.34f, 0.33f), 0.4f, 0.32f), root);
            MeshKit.Create("Fan grille, vanes and nozzles", grille.ToMesh("Fan gun grille and nozzles"),
                MeshKit.Lit(new Color(0.78f, 0.82f, 0.81f), 0.48f, 0.42f), root);
            MeshKit.Create("Fan water and power connections", hoses.ToMesh("Fan gun hose connections"),
                MeshKit.Lit(new Color(0.075f, 0.12f, 0.15f), 0.2f), root);
        }

        private static void AddRod(MeshBuilder builder, Vector3 start, Vector3 end, float radius, int sides)
        {
            Vector3 direction = end - start;
            if (direction.sqrMagnitude > 0.0001f)
                AddRod(builder, start, end, radius, sides,
                    Quaternion.FromToRotation(Vector3.up, direction.normalized));
        }

        private static void AddRod(MeshBuilder builder, Vector3 start, Vector3 end, float radius, int sides, Quaternion orientation)
        {
            Vector3 direction = end - start;
            if (direction.sqrMagnitude > 0.0001f)
                builder.AddCylinder(start, radius, direction.magnitude, sides, orientation);
        }

        public void RemoveRunVisual(int runId)
        {
            RunVisual visual;
            if (!_runs.TryGetValue(runId, out visual))
                return;
            if (visual.Path != null)
                _paths.Remove(visual.Path);
            _runs.Remove(runId);
            if (visual.Root != null)
                Destroy(visual.Root);
            PruneAgents();
        }

        public void RemoveLiftVisual(int liftId)
        {
            LiftVisual visual;
            if (!_lifts.TryGetValue(liftId, out visual))
                return;
            _lifts.Remove(liftId);
            if (visual.Root != null)
                Destroy(visual.Root);
            PruneAgents();
        }

        private Material PostMaterial(string label)
        {
            if (label.StartsWith("Green")) return _postGreen;
            if (label.StartsWith("Blue")) return _postBlue;
            if (label == "Black" || label == "Black Diamond") return _postBlack;
            return _postDouble;
        }

        private Mesh BuildRibbon(List<Vector3> path, float width)
        {
            MeshBuilder builder = new MeshBuilder();
            float half = width * 0.5f;
            List<Vector3> left = new List<Vector3>();
            List<Vector3> right = new List<Vector3>();
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 forward = i < path.Count - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1];
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                    forward = Vector3.forward;
                forward.Normalize();
                Vector3 rightVector = Vector3.Cross(Vector3.up, forward) * half;
                Vector3 l = path[i] - rightVector;
                Vector3 r = path[i] + rightVector;
                l.y = AlpineTerrain.SampleHeight(l.x, l.z) + 0.035f;
                r.y = AlpineTerrain.SampleHeight(r.x, r.z) + 0.035f;
                left.Add(l);
                right.Add(r);
            }

            for (int i = 0; i < left.Count - 1; i++)
            {
                Vector3 a = left[i];
                Vector3 b = right[i];
                Vector3 c = right[i + 1];
                Vector3 d = left[i + 1];
                float v0 = i * 0.5f;
                builder.AddTriangle(a, c, b, Vector3.up, new Vector2(0f, v0), new Vector2(1f, v0 + 0.5f), new Vector2(0f, v0 + 0.5f));
                builder.AddTriangle(a, d, c, Vector3.up, new Vector2(0f, v0), new Vector2(1f, v0), new Vector2(1f, v0 + 0.5f));
            }
            return builder.ToMesh("Run ribbon");
        }

        /// <summary>A darker groomed edge band on both sides keeps the piste readable against snow.</summary>
        private Mesh BuildEdgeStrips(List<Vector3> path, float width)
        {
            MeshBuilder builder = new MeshBuilder();
            float inner = width * 0.5f;
            float outer = width * 0.5f + 1.8f;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 a = path[i];
                Vector3 b = path[i + 1];
                Vector3 fa = b - a;
                fa.y = 0f;
                if (fa.sqrMagnitude < 0.0001f)
                    continue;
                fa.Normalize();
                Vector3 forward = fa;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                Vector3 aLeftInner = a - right * inner;
                Vector3 aLeftOuter = a - right * outer;
                Vector3 bLeftInner = b - right * inner;
                Vector3 bLeftOuter = b - right * outer;
                aLeftInner.y = AlpineTerrain.SampleHeight(aLeftInner.x, aLeftInner.z) + 0.045f;
                aLeftOuter.y = AlpineTerrain.SampleHeight(aLeftOuter.x, aLeftOuter.z) + 0.045f;
                bLeftInner.y = AlpineTerrain.SampleHeight(bLeftInner.x, bLeftInner.z) + 0.045f;
                bLeftOuter.y = AlpineTerrain.SampleHeight(bLeftOuter.x, bLeftOuter.z) + 0.045f;
                builder.AddQuad(aLeftOuter, aLeftInner, bLeftInner, bLeftOuter, Vector3.up, new Vector2(1f, 1f));
                Vector3 aRightInner = a + right * inner;
                Vector3 aRightOuter = a + right * outer;
                Vector3 bRightInner = b + right * inner;
                Vector3 bRightOuter = b + right * outer;
                aRightInner.y = AlpineTerrain.SampleHeight(aRightInner.x, aRightInner.z) + 0.045f;
                aRightOuter.y = AlpineTerrain.SampleHeight(aRightOuter.x, aRightOuter.z) + 0.045f;
                bRightInner.y = AlpineTerrain.SampleHeight(bRightInner.x, bRightInner.z) + 0.045f;
                bRightOuter.y = AlpineTerrain.SampleHeight(bRightOuter.x, bRightOuter.z) + 0.045f;
                builder.AddQuad(aRightInner, aRightOuter, bRightOuter, bRightInner, Vector3.up, new Vector2(1f, 1f));
            }
            return builder.ToMesh("Piste edges");
        }

        private Mesh BuildPosts(List<Vector3> path, float width)
        {
            MeshBuilder builder = new MeshBuilder();
            float half = width * 0.5f;
            // Wider spacing keeps trail edges legible from the management camera instead of reading as a fence.
            for (int i = 2; i < path.Count; i += 7)
            {
                Vector3 forward = path[i] - path[i - 1];
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                    continue;
                forward.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, forward) * half;
                Vector3 centre = path[i];
                AddPost(builder, centre - right);
                AddPost(builder, centre + right);
            }
            return builder.ToMesh("Run markers");
        }

        private static void AddPost(MeshBuilder builder, Vector3 foot)
        {
            Vector3 basePosition = foot + Vector3.up * 0.1f;
            builder.AddCylinder(basePosition, 0.12f, 2.1f, 5);
            builder.AddBox(basePosition + Vector3.up * 2.1f, new Vector3(0.5f, 0.7f, 0.08f));
        }

        private void BuildCable(LiftVisual visual, Vector3 basePosition, Vector3 topPosition)
        {
            visual.Cable.Clear();
            visual.CableDistance.Clear();
            const int steps = 24;
            float accumulated = 0f;
            Vector3 previous = Vector3.zero;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Vector3 point = CablePoint(basePosition, topPosition, t, 0f);
                visual.Cable.Add(point);
                if (i > 0)
                    accumulated += Vector3.Distance(previous, point);
                visual.CableDistance.Add(accumulated);
                previous = point;
            }
            visual.TotalLength = accumulated;

            LineRenderer line = visual.Root.AddComponent<LineRenderer>();
            line.material = _cableMaterial;
            line.widthMultiplier = 0.22f;
            line.positionCount = visual.Cable.Count;
            line.useWorldSpace = false;
            line.SetPositions(visual.Cable.ToArray());
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.numCapVertices = 2;
        }

        public static Vector3 CablePoint(Vector3 basePosition, Vector3 topPosition, float t, float lateral)
        {
            Vector3 line = Vector3.Lerp(basePosition, topPosition, t);
            line.y = Mathf.Lerp(basePosition.y, topPosition.y, t) + 6.2f;
            float ground = AlpineTerrain.SampleHeight(line.x, line.z);
            line.y = Mathf.Max(line.y, ground + 5.8f);
            Vector3 direction = topPosition - basePosition;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector3.forward;
            direction.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            return line + right * lateral;
        }

        private void BuildTowers(LiftVisual visual, Vector3 basePosition, Vector3 topPosition)
        {
            MeshBuilder builder = new MeshBuilder();
            int count = Mathf.Max(2, Mathf.RoundToInt((float)visual.Lift.LengthM / 48f));
            for (int i = 1; i <= count; i++)
            {
                float t = (float)i / (count + 1);
                Vector3 cable = CablePoint(basePosition, topPosition, t, 0f);
                Vector3 foot = new Vector3(cable.x, AlpineTerrain.SampleHeight(cable.x, cable.z), cable.z);
                Vector3 direction = topPosition - basePosition;
                direction.y = 0f;
                direction.Normalize();
                Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
                Vector3 across = rotation * Vector3.right;
                float height = Mathf.Clamp(cable.y - foot.y + 0.35f, 4.8f, 7.2f);
                Vector3 armCenter = foot + Vector3.up * (height - 0.5f);
                // Compact twin-leg steel portal: a single oversized pole made the towers dwarf the chairs.
                for (int leg = -1; leg <= 1; leg += 2)
                {
                    Vector3 legFoot = foot + across * (leg * 1.0f);
                    Vector3 legTop = armCenter + across * (leg * 1.65f);
                    Vector3 legAxis = legTop - legFoot;
                    builder.AddCylinder(legFoot, 0.24f, legAxis.magnitude, 10,
                        Quaternion.FromToRotation(Vector3.up, legAxis.normalized));
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 braceStart = foot + across * (side * 0.88f) + Vector3.up * 1.35f;
                    Vector3 braceEnd = armCenter + across * (side * 1.5f) - Vector3.up * 0.85f;
                    Vector3 brace = braceEnd - braceStart;
                    builder.AddCylinder(braceStart, 0.075f, brace.magnitude, 8,
                        Quaternion.FromToRotation(Vector3.up, brace.normalized));
                }
                builder.AddBox(armCenter, new Vector3(5.4f, 0.6f, 1.1f), rotation);
                builder.AddBox(armCenter + Vector3.up * 1.1f, new Vector3(1.1f, 1.8f, 1.1f), rotation);
                // Sheave bank and crossbar detail make the tower read as lift hardware at a distance.
                builder.AddCylinder(armCenter + Vector3.up * 0.48f, 0.29f, 5.8f, 12,
                    Quaternion.FromToRotation(Vector3.up, across));
            }
            MeshKit.Create("Towers", builder.ToMesh("Lift towers"), _towerMaterial, visual.Root.transform);
        }

        private void BuildStations(LiftVisual visual, Vector3 basePosition, Vector3 topPosition)
        {
            MeshBuilder builder = new MeshBuilder();
            AddStation(builder, basePosition, topPosition);
            AddStation(builder, topPosition, basePosition);
            MeshKit.Create("Stations", builder.ToMesh("Lift stations"), _towerMaterial, visual.Root.transform);
        }

        private static void AddStation(MeshBuilder builder, Vector3 position, Vector3 toward)
        {
            Vector3 direction = toward - position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector3.forward;
            direction.Normalize();
            Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
            builder.AddBox(position + Vector3.up * 2.4f, new Vector3(9.0f, 4.8f, 7.5f), rotation);
            builder.AddBox(position + Vector3.up * 5.1f, new Vector3(10.0f, 0.6f, 8.5f), rotation);
            builder.AddBox(position + Vector3.up * 6.9f, new Vector3(6.4f, 2.8f, 4.2f), rotation);
        }

        private Mesh BuildChairMesh()
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddBox(new Vector3(0f, 0f, 0f), new Vector3(2.4f, 0.25f, 1.1f));
            builder.AddBox(new Vector3(0f, 0.55f, -0.45f), new Vector3(2.4f, 1.0f, 0.22f));
            builder.AddBox(new Vector3(-1.08f, 0.43f, -0.12f), new Vector3(0.16f, 0.88f, 0.76f));
            builder.AddBox(new Vector3(1.08f, 0.43f, -0.12f), new Vector3(0.16f, 0.88f, 0.76f));
            builder.AddBox(new Vector3(0f, 1.06f, -0.72f), new Vector3(2.42f, 0.1f, 0.12f));
            builder.AddBox(new Vector3(-0.42f, 0.09f, 0.65f), new Vector3(0.12f, 0.08f, 0.58f));
            builder.AddBox(new Vector3(0.42f, 0.09f, 0.65f), new Vector3(0.12f, 0.08f, 0.58f));
            builder.AddCylinder(new Vector3(0f, 0.1f, 0f), 0.12f, 2.4f, 10);
            builder.AddCylinder(new Vector3(0f, 1.6f, -0.55f), 0.08f, 1.2f, 8);
            return builder.ToMesh("Chair");
        }

        private Mesh BuildSkierMesh()
        {
            MeshBuilder builder = new MeshBuilder();
            // Skis
            builder.AddBox(new Vector3(-0.22f, 0.04f, 0.15f), new Vector3(0.12f, 0.05f, 1.7f));
            builder.AddBox(new Vector3(0.22f, 0.04f, 0.15f), new Vector3(0.12f, 0.05f, 1.7f));
            // Body, leaning forward slightly
            builder.AddBox(new Vector3(0f, 0.75f, 0.05f), new Vector3(0.54f, 1.05f, 0.42f));
            // Arms
            builder.AddBox(new Vector3(-0.38f, 0.85f, 0.15f), new Vector3(0.16f, 0.7f, 0.16f));
            builder.AddBox(new Vector3(0.38f, 0.85f, 0.15f), new Vector3(0.16f, 0.7f, 0.16f));
            // Helmet
            builder.AddBox(new Vector3(0f, 1.5f, 0.02f), new Vector3(0.42f, 0.4f, 0.44f));
            return builder.ToMesh("Skier");
        }

        private void BuildBaseArea()
        {
            VillageArtKit.Build(_baseRoot);
        }

        // ---- Per-frame updates -----------------------------------------------

        public void SyncResort(ResortSim sim, bool rebuildForest)
        {
            bool addedRun = false;
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                if (!_runs.ContainsKey(run.Id))
                {
                    AddRun(run);
                    addedRun = true;
                }
                UpdateRunAppearance(_runs[run.Id]);
            }

            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                if (!_lifts.ContainsKey(lift.Id))
                    AddLift(lift);
                LiftVisual visual;
                if (_lifts.TryGetValue(lift.Id, out visual) && visual.Root != null)
                    visual.Root.SetActive(lift.IsOpen);
            }

            if (addedRun && rebuildForest && _terrain != null)
                _terrain.ScatterTrees(_paths);
            if (_networkOverlayEnabled)
                RebuildResortNetworkOverlay(sim);
        }

        private void UpdateRunAppearance(RunVisual visual)
        {
            if (visual == null || visual.Ribbon == null)
                return;
            Run run = visual.Run;
            Color colour;
            if (!run.IsOpen)
                colour = new Color(0.5f, 0.53f, 0.58f, 1f);
            else if (!run.Served)
                colour = new Color(0.63f, 0.67f, 0.74f, 1f);
            else if (run.SnowQuality > 75.0)
                colour = new Color(0.84f, 0.9f, 1f, 1f);
            else if (run.SnowQuality > 45.0)
                colour = new Color(0.74f, 0.81f, 0.93f, 1f);
            else
                colour = new Color(0.62f, 0.68f, 0.78f, 1f);
            Color summerGround = new Color(0.35f, 0.31f, 0.22f, 1f);
            colour = Color.Lerp(summerGround, colour, _snowCoverage);

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", colour);
            block.SetColor("_Color", colour);
            visual.Ribbon.SetPropertyBlock(block);
        }

        public void SetSeasonalState(float snowCoverage)
        {
            _snowCoverage = Mathf.Clamp01(snowCoverage);
            foreach (KeyValuePair<int, RunVisual> pair in _runs)
                UpdateRunAppearance(pair.Value);
        }

        public void UpdateVisuals(float delta, ResortSim sim)
        {
            AnimateLifts(delta);
            UpdateCrowd(delta, sim);
            UpdateSnowCannons(sim);
            UpdateGroomers(delta, sim);
        }

        private void UpdateGroomers(float delta, ResortSim sim)
        {
            Transform parent = transform.Find("Snow groomers");
            if (parent == null)
            {
                GameObject group = new GameObject("Snow groomers");
                group.transform.SetParent(transform, false);
                parent = group.transform;
            }

            int desired = Mathf.Clamp(sim.GroomerUnits, 1, 8);
            while (_groomers.Count < desired)
                _groomers.Add(CreateSnowcat(parent, _groomers.Count));
            while (_groomers.Count > desired)
            {
                SnowcatVisual last = _groomers[_groomers.Count - 1];
                if (last.Root != null)
                    Destroy(last.Root.gameObject);
                _groomers.RemoveAt(_groomers.Count - 1);
            }

            if (_runs.Count == 0)
            {
                for (int i = 0; i < _groomers.Count; i++)
                    _groomers[i].Root.position = new Vector3(13f + i * 5f,
                        AlpineTerrain.SampleHeight(13f + i * 5f, 166f), 166f);
                return;
            }

            List<RunVisual> routes = new List<RunVisual>(_runs.Values);
            for (int i = 0; i < _groomers.Count; i++)
            {
                SnowcatVisual cat = _groomers[i];
                RunVisual route = routes[i % routes.Count];
                if (route.Path == null || route.Path.Count < 2)
                    continue;
                cat.Progress = Mathf.Repeat(cat.Progress + delta * 0.0045f, 1f);
                float pathPosition = cat.Progress * (route.Path.Count - 1);
                int index = Mathf.Clamp(Mathf.FloorToInt(pathPosition), 0, route.Path.Count - 2);
                float t = pathPosition - index;
                Vector3 position = Vector3.Lerp(route.Path[index], route.Path[index + 1], t);
                Vector3 direction = route.Path[index + 1] - route.Path[index];
                direction.y = 0f;
                cat.Root.position = position + Vector3.up * 0.15f;
                if (direction.sqrMagnitude > 0.001f)
                    cat.Root.rotation = Quaternion.LookRotation(direction.normalized, AlpineTerrain.SampleNormal(position.x, position.z));
                cat.RunId = route.Run.Id;
            }
        }

        private SnowcatVisual CreateSnowcat(Transform parent, int index)
        {
            GameObject root = new GameObject("Tracked snowcat " + (index + 1));
            root.transform.SetParent(parent, false);
            MeshBuilder chassis = new MeshBuilder();
            MeshBuilder tracks = new MeshBuilder();
            MeshBuilder blade = new MeshBuilder();
            MeshBuilder glass = new MeshBuilder();
            tracks.AddBox(new Vector3(0f, 0.38f, 0f), new Vector3(3.45f, 0.72f, 5.1f));
            chassis.AddBox(new Vector3(0f, 1.08f, -0.12f), new Vector3(2.8f, 1.0f, 3.5f));
            chassis.AddBox(new Vector3(0f, 1.75f, -0.7f), new Vector3(2.2f, 1.35f, 1.85f));
            chassis.AddBox(new Vector3(0f, 1.35f, -2.1f), new Vector3(1.6f, 0.45f, 0.9f));
            glass.AddBox(new Vector3(0f, 1.92f, 0.26f), new Vector3(1.72f, 0.78f, 0.08f));
            blade.AddBox(new Vector3(0f, 0.68f, 2.78f), new Vector3(4.3f, 0.48f, 0.38f), Quaternion.Euler(0f, -7f, -4f));
            blade.AddBox(new Vector3(-2.02f, 0.85f, 2.62f), new Vector3(0.22f, 0.9f, 0.3f), Quaternion.Euler(0f, 0f, -12f));
            blade.AddBox(new Vector3(2.02f, 0.85f, 2.62f), new Vector3(0.22f, 0.9f, 0.3f), Quaternion.Euler(0f, 0f, 12f));
            MeshKit.Create("Rubber tracks", tracks.ToMesh("Snowcat tracks"), MeshKit.Lit(new Color(0.075f, 0.09f, 0.105f), 0.18f), root.transform);
            MeshKit.Create("Groomer cab and chassis", chassis.ToMesh("Snowcat chassis"), MeshKit.Lit(new Color(0.9f, 0.28f, 0.07f), 0.24f, 0.06f), root.transform);
            MeshKit.Create("Snow pusher blade", blade.ToMesh("Snowcat blade"), MeshKit.Lit(new Color(0.48f, 0.55f, 0.61f), 0.36f, 0.45f), root.transform);
            MeshKit.Create("Cab glazing", glass.ToMesh("Snowcat windshield"), MeshKit.Lit(new Color(0.22f, 0.57f, 0.72f), 0.72f, 0.22f), root.transform);
            return new SnowcatVisual { Root = root.transform, Progress = index * 0.21f };
        }

        private void UpdateSnowCannons(ResortSim sim)
        {
            foreach (KeyValuePair<int, SnowCannonVisual> pair in _snowCannons)
            {
                SnowCannonVisual visual = pair.Value;
                if (visual.Spray != null)
                {
                    ParticleSystem.EmissionModule emission = visual.Spray.emission;
                    emission.rateOverTime = visual.Cannon.IsOperating
                        ? visual.Cannon.Type == SnowGunType.FanGun ? 195f : 92f
                        : 0f;
                }
                if (visual.SnowPile != null)
                {
                    double maxStock = SnowGunSpec.Get(visual.Cannon.Type).MaxSnowStockCm;
                    float stock = Mathf.Clamp01((float)(visual.Cannon.SnowStockCm / maxStock));
                    visual.SnowPile.gameObject.SetActive(stock > 0.01f);
                    float baseOffset = visual.Cannon.Type == SnowGunType.FanGun ? 10f : 8f;
                    float spread = visual.Cannon.Type == SnowGunType.FanGun ? 1.3f : 1.0f;
                    visual.SnowPile.localPosition = new Vector3(0f, 0.08f + stock * 0.5f, baseOffset + stock * 4.2f);
                    visual.SnowPile.localScale = new Vector3((0.7f + stock * 7.5f) * spread, 0.18f + stock * 2.0f,
                        0.9f + stock * 8.0f);
                }
            }
        }

        private void AnimateLifts(float delta)
        {
            foreach (KeyValuePair<int, LiftVisual> pair in _lifts)
            {
                LiftVisual visual = pair.Value;
                Lift lift = visual.Lift;
                if (visual.Chairs.Count == 0 || visual.Cable.Count < 2)
                    continue;
                float speed = (float)(lift.RidersPerHour / 400.0) * 5.5f;
                visual.ChairPhase = Mathf.Repeat(visual.ChairPhase + delta * speed / Mathf.Max(1f, visual.TotalLength), 1f);
                float spacing = 1f / visual.Chairs.Count;
                for (int i = 0; i < visual.Chairs.Count; i++)
                {
                    float phase = Mathf.Repeat(visual.ChairPhase + i * spacing, 1f);
                    bool goingUp = phase < 0.5f;
                    float t = goingUp ? phase * 2f : (1f - phase) * 2f;
                    Vector3 point = SampleCable(visual, t, goingUp ? 1.8f : -1.8f);
                    Transform chair = visual.Chairs[i];
                    Vector3 direction = Vector3.up;
                    chair.position = point - Vector3.up * 3.1f;
                    chair.rotation = Quaternion.LookRotation(
                        (new Vector3(lift.TopX, 0f, lift.TopZ) - new Vector3(lift.BaseX, 0f, lift.BaseZ)).normalized,
                        direction);
                }
            }
        }

        public Vector3 SampleCable(LiftVisual visual, float t, float lateral)
        {
            Lift lift = visual.Lift;
            Vector3 basePosition = new Vector3(lift.BaseX, AlpineTerrain.SampleHeight(lift.BaseX, lift.BaseZ), lift.BaseZ);
            Vector3 topPosition = new Vector3(lift.TopX, AlpineTerrain.SampleHeight(lift.TopX, lift.TopZ), lift.TopZ);
            return CablePoint(basePosition, topPosition, Mathf.Clamp01(t), lateral);
        }

        private void UpdateCrowd(float delta, ResortSim sim)
        {
            int desired = Mathf.Clamp(Mathf.RoundToInt((float)sim.Last.Guests / 4f), 0, 70);
            if (sim.SkiableRuns == 0)
                desired = 0;

            _crowdTimer -= delta;
            if (_crowdTimer <= 0f)
            {
                _crowdTimer = 0.35f;
                while (_agents.Count < desired && SpawnAgent(sim)) { }
                while (_agents.Count > desired)
                {
                    int index = _agents.Count - 1;
                    ReturnAgentToPool(_agents[index]);
                    _agents.RemoveAt(index);
                }
            }

            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                SkierAgent agent = _agents[i];
                if (agent.Transform == null || (agent.Run == null && agent.Lift == null))
                {
                    ReturnAgentToPool(agent);
                    _agents.RemoveAt(i);
                    continue;
                }
                AnimateAgent(agent, delta, sim);
            }
        }

        private bool SpawnAgent(ResortSim sim)
        {
            _usableRunScratch.Clear();
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                if (!run.IsOpen || !run.Served || run.SnowQuality < 25.0)
                    continue;
                RunVisual visual;
                if (_runs.TryGetValue(run.Id, out visual))
                    _usableRunScratch.Add(visual);
            }
            if (_usableRunScratch.Count == 0)
                return false;

            RunVisual chosen = _usableRunScratch[_random.Next(_usableRunScratch.Count)];
            int style = _random.Next(6);
            GameObject agentObject = AcquireSkierObject(style);
            SkierAgent agent = new SkierAgent
            {
                Transform = agentObject.transform,
                Run = chosen,
                State = 0,
                Progress = (float)_random.NextDouble() * 0.8f,
                Speed = Mathf.Lerp(24f, 38f, (float)chosen.Run.Difficulty) * (0.85f + (float)_random.NextDouble() * 0.3f),
                Lane = (float)(_random.NextDouble() - 0.5) * chosen.Width * 0.55f,
                Style = style
            };
            agent.Transform.localScale = style == 1 ? new Vector3(0.82f, 0.82f, 0.82f)
                : style == 4 ? new Vector3(1.12f, 1.08f, 1.12f) : Vector3.one;
            agent.Transform.position = SampleRun(chosen, agent.Progress, agent.Lane);
            agent.Transform.rotation = Quaternion.Euler(0f, _random.Next(360), 0f);
            _agents.Add(agent);
            return true;
        }

        private GameObject AcquireSkierObject(int style)
        {
            while (_skierPool.Count > 0)
            {
                GameObject pooled = _skierPool.Pop();
                if (pooled == null)
                    continue;
                pooled.SetActive(true);
                pooled.GetComponent<MeshRenderer>().sharedMaterial = _jackets[style % _jackets.Length];
                return pooled;
            }

            GameObject created = MeshKit.Create("Skier", _skierMesh, _jackets[style % _jackets.Length], _crowdRoot);
            created.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return created;
        }

        private void ReturnAgentToPool(SkierAgent agent)
        {
            if (agent == null || agent.Transform == null)
                return;
            GameObject skier = agent.Transform.gameObject;
            skier.SetActive(false);
            skier.transform.SetParent(_crowdRoot, false);
            skier.transform.localPosition = Vector3.zero;
            skier.transform.localRotation = Quaternion.identity;
            _skierPool.Push(skier);
        }

        private static Vector3 SampleRun(RunVisual visual, float t, float lane)
        {
            List<Vector3> path = visual.Path;
            if (path == null || path.Count == 0)
                return Vector3.zero;
            float scaled = Mathf.Clamp01(t) * (path.Count - 1);
            int index = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, path.Count - 2);
            float local = scaled - index;
            Vector3 point = Vector3.Lerp(path[index], path[index + 1], local);
            Vector3 forward = path[index + 1] - path[index];
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f)
                point += Vector3.Cross(Vector3.up, forward.normalized) * lane;
            point.y = AlpineTerrain.SampleHeight(point.x, point.z) + 0.42f;
            return point;
        }

        private void AnimateAgent(SkierAgent agent, float delta, ResortSim sim)
        {
            if (agent.State == 0)
            {
                float pathLength = Mathf.Max(1f, agent.Run.Path != null ? agent.Run.Path.Count * 20f : 400f);
                agent.Progress += delta * agent.Speed / pathLength;
                Vector3 next = SampleRun(agent.Run, Mathf.Clamp01(agent.Progress), agent.Lane);
                Vector3 move = next - agent.Transform.position;
                ApplyMovement(agent, move);
                if (agent.Progress >= 1f)
                {
                    agent.State = 1;
                    agent.WalkProgress = 0f;
                    double best = double.MaxValue;
                    foreach (KeyValuePair<int, LiftVisual> pair in _lifts)
                    {
                        LiftVisual lift = pair.Value;
                        if (!lift.Lift.IsOpen)
                            continue;
                        float dx = lift.Lift.BaseX - agent.Transform.position.x;
                        float dz = lift.Lift.BaseZ - agent.Transform.position.z;
                        double distance = dx * dx + dz * dz;
                        if (distance < best)
                        {
                            best = distance;
                            agent.Lift = lift;
                        }
                    }
                }
            }
            else if (agent.State == 1)
            {
                if (agent.Lift == null)
                {
                    agent.State = 0;
                    agent.Progress = 0f;
                    return;
                }
                agent.WalkProgress += delta * 0.45f;
                Vector3 target = new Vector3(
                    agent.Lift.Lift.BaseX,
                    AlpineTerrain.SampleHeight(agent.Lift.Lift.BaseX, agent.Lift.Lift.BaseZ),
                    agent.Lift.Lift.BaseZ);
                Vector3 move = target - agent.Transform.position;
                ApplyMovement(agent, move);
                agent.Transform.position = Vector3.MoveTowards(agent.Transform.position, target + Vector3.up * 0.42f, delta * 26f);
                if (agent.WalkProgress >= 1f)
                {
                    agent.State = 2;
                    agent.Progress = 0f;
                }
            }
            else
            {
                if (agent.Lift == null)
                {
                    agent.State = 0;
                    agent.Progress = 0f;
                    return;
                }
                agent.Progress += delta * 0.055f;
                if (agent.Progress >= 1f)
                {
                    agent.State = 0;
                    agent.Progress = 0f;
                    agent.Run = PickRunFromTop(sim, agent.Lift.Lift);
                    if (agent.Run == null)
                    {
                        agent.Progress = 0f;
                        return;
                    }
                }
                Vector3 point = SampleCable(agent.Lift, Mathf.Clamp01(agent.Progress), 0.9f) - Vector3.up * 3.1f;
                agent.Transform.position = point;
            }
        }

        private static void ApplyMovement(SkierAgent agent, Vector3 move)
        {
            if (move.sqrMagnitude < 0.0001f)
                return;
            Vector3 direction = move;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                agent.Transform.rotation = Quaternion.Slerp(
                    agent.Transform.rotation,
                    Quaternion.LookRotation(direction.normalized, Vector3.up),
                    0.25f);
            }
            agent.Transform.position += move;
        }

        private RunVisual PickRunFromTop(ResortSim sim, Lift lift)
        {
            _usableRunScratch.Clear();
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                if (!run.IsOpen || !run.Served || run.SnowQuality < 25.0)
                    continue;
                float dx = run.TopX - lift.TopX;
                float dz = run.TopZ - lift.TopZ;
                if (dx * dx + dz * dz > 160f * 160f)
                    continue;
                RunVisual visual;
                if (_runs.TryGetValue(run.Id, out visual))
                    _usableRunScratch.Add(visual);
            }
            if (_usableRunScratch.Count == 0)
                return null;
            return _usableRunScratch[_random.Next(_usableRunScratch.Count)];
        }

        private void PruneAgents()
        {
            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                bool runGone = _agents[i].Run != null && !_runs.ContainsKey(_agents[i].Run.Run.Id);
                bool liftGone = _agents[i].Lift != null && !_lifts.ContainsKey(_agents[i].Lift.Lift.Id);
                if (runGone || liftGone)
                {
                    ReturnAgentToPool(_agents[i]);
                    _agents.RemoveAt(i);
                }
            }
        }

        public bool TryGetRunPath(int runId, out List<Vector3> path)
        {
            RunVisual visual;
            if (_runs.TryGetValue(runId, out visual) && visual.Path != null)
            {
                path = visual.Path;
                return true;
            }
            path = null;
            return false;
        }

        public Vector3 RunTop(int runId, ResortSim sim)
        {
            RunVisual visual;
            if (_runs.TryGetValue(runId, out visual) && visual.Path.Count > 0)
                return visual.Path[0];
            Run run = sim.FindRun(runId);
            if (run == null)
                return Vector3.zero;
            return new Vector3(run.TopX, AlpineTerrain.SampleHeight(run.TopX, run.TopZ), run.TopZ);
        }
    }
}
