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
        public float MinX, MaxX, MinZ, MaxZ;
    }

    public sealed class LiftVisual
    {
        public Lift Lift;
        public GameObject Root;
        public readonly List<Transform> Chairs = new List<Transform>();
        public readonly List<GameObject> Passengers = new List<GameObject>();
        public bool CarriersShown = true;
        public bool PassengersShown = true;
        public readonly List<Vector3> Cable = new List<Vector3>();
        public readonly List<float> CableDistance = new List<float>();
        public float TotalLength;
        public float ChairPhase;
        public LiftSurvey Survey;
        public readonly List<Vector3> TowerFeet = new List<Vector3>();
        public readonly List<float> TowerHeights = new List<float>();
        public float BaseNodeHeight = 6.2f;
        public float TopNodeHeight = 6.2f;
        public Vector3 BaseWorld;
        public Vector3 TopWorld;
        public float DisplaySpacingM = 18f;
        public bool IsSurfaceTow;
        public bool IsGondola;
        public Transform StatusBeacon;
        public Renderer StatusBeaconRenderer;
        public Transform Windsock;
        public float WindsockYaw;
    }

    internal sealed class SnowCannonVisual
    {
        public SnowCannon Cannon;
        public ParticleSystem Spray;
        public Transform SnowPile;
        public Transform StatusBeacon;
        public Renderer StatusBeaconRenderer;
        public Transform Hydrant;
    }

    internal sealed class SnowcatVisual
    {
        public Transform Root;
        public LineRenderer GroomTrack;
        public readonly List<Vector3> GroomPoints = new List<Vector3>(320);
        public float Progress;
        public int RunId = -1;
    }

    internal sealed class SkierAgent
    {
        public Transform Transform;
        public MeshRenderer Renderer;
        public RunVisual Run;
        public LiftVisual Lift;
        public int State; // 0 = skiing, 1 = walking, 2 = riding
        public float Progress;
        public float Speed;
        public float Lane;
        public float WalkProgress;
        public int Style;
        public int Seed;
        public int FamilyId;
        public int FamilyRole;
        public Transform LeashTarget;
        public LineRenderer Leash;
        public LineRenderer SkiTrack;
        public SkiTracks Tracks;
        public readonly List<Vector3> SkiTrackPoints = new List<Vector3>(180);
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
        private Transform _facilityRoot;
        private Transform _snowCannonRoot;
        private Transform _snowCoverageRoot;
        private Transform _networkOverlayRoot;
        private bool _networkOverlayEnabled;
        private Transform _analysisOverlayRoot;
        private MapOverlay _analysisOverlay = MapOverlay.None;

        private readonly Dictionary<int, RunVisual> _runs = new Dictionary<int, RunVisual>();
        private readonly Dictionary<int, LiftVisual> _lifts = new Dictionary<int, LiftVisual>();
        private readonly Dictionary<int, GameObject> _facilities = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, SnowCannonVisual> _snowCannons = new Dictionary<int, SnowCannonVisual>();
        private readonly List<SnowcatVisual> _groomers = new List<SnowcatVisual>();
        private readonly List<SkierAgent> _agents = new List<SkierAgent>();
        private readonly Stack<GameObject> _skierPool = new Stack<GameObject>();
        private readonly List<RunVisual> _usableRunScratch = new List<RunVisual>(32);
        private readonly List<RunVisual> _groomerRunScratch = new List<RunVisual>(32);
        private readonly List<List<Vector3>> _paths = new List<List<Vector3>>();
        private readonly System.Random _random = new System.Random(2027);
        private MaterialPropertyBlock _beaconBlock;
        private MaterialPropertyBlock _runBlock;
        private Material _beaconMaterial;

        private Material _ribbonMaterial;
        private Material _ribbonPowder;
        private Material _ribbonPacked;
        private Material _ribbonIce;
        private Material _packedSnowMaterial;
        private Transform _groomerParent;
        private Material _postGreen;
        private Material _postBlue;
        private Material _postBlack;
        private Material _postDouble;
        private Material _towerMaterial;
        private Material _chairMaterial;
        private Material _cableMaterial;
        private Material _pisteEdgeMaterial;
        private Material _cabinMaterial;
        private Material _tbarMaterial;
        private Material _steelDarkMaterial;
        private Material _concreteMaterial;
        private Material _glassMaterial;
        private Material _signMaterial;
        private Material _queueMaterial;
        private Material _snowFenceMaterial;
        private Material[] _jackets;
        private Mesh _skierMesh;
        private Mesh _chairMesh;
        private Mesh _chair4Mesh;
        private Mesh _gondolaMesh;
        private Mesh _tbarMesh;
        private Mesh _chairPassengerMesh;
        private float _crowdTimer;
        private float _groomerTimer;
        private float _snowCannonTimer;
        private const float CarrierVisibleDistance = 520f;
        private const float PassengerVisibleDistance = 420f;
        private const float VisibilityHysteresis = 80f;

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
            _facilityRoot = new GameObject("Guest facilities").transform;
            _facilityRoot.SetParent(transform, false);
            _snowCannonRoot = new GameObject("Snow cannons").transform;
            _snowCannonRoot.SetParent(transform, false);

            // Groomed snow reads cooler and slightly deeper than untouched powder, which is what makes pistes legible from above.
            Texture2D corduroy = MeshKit.StripeTexture("Corduroy", new Color(0.7f, 0.79f, 0.93f), new Color(0.86f, 0.92f, 1f), 64, 14, 5);
            _ribbonMaterial = MeshKit.Textured(corduroy, Color.white, 0.55f, new Vector2(3f, 3f));
            Texture2D powder = MeshKit.NoiseTexture("Windblown powder", new Color(0.86f, 0.91f, 0.98f),
                new Color(1f, 1f, 1f), 128, 7.5f, 31, 0.55f);
            _ribbonPowder = MeshKit.Textured(powder, Color.white, 0.9f, new Vector2(1.4f, 1.4f));
            Texture2D packed = MeshKit.NoiseTexture("Packed chalk", new Color(0.7f, 0.77f, 0.86f),
                new Color(0.9f, 0.94f, 1f), 128, 19f, 17, 0.7f);
            _ribbonPacked = MeshKit.Textured(packed, Color.white, 0.42f, new Vector2(2.6f, 2.6f));
            Texture2D ice = MeshKit.NoiseTexture("Wind-scoured ice", new Color(0.44f, 0.56f, 0.7f),
                new Color(0.78f, 0.86f, 0.95f), 128, 11f, 53, 0.9f);
            _ribbonIce = MeshKit.Textured(ice, Color.white, 0.82f, new Vector2(1.8f, 1.8f));
            _packedSnowMaterial = MeshKit.Lit(new Color(0.82f, 0.88f, 0.96f), 0.72f, 0.08f);
            _postGreen = MeshKit.Unlit(new Color(0.18f, 0.75f, 0.33f));
            _postBlue = MeshKit.Unlit(new Color(0.2f, 0.45f, 0.95f));
            _postBlack = MeshKit.Unlit(new Color(0.09f, 0.09f, 0.11f));
            _postDouble = MeshKit.Unlit(new Color(0.55f, 0.1f, 0.12f));
            _beaconBlock = new MaterialPropertyBlock();
            _runBlock = new MaterialPropertyBlock();
            _beaconMaterial = MeshKit.Lit(Color.white, 0.3f);
            _towerMaterial = MeshKit.Lit(new Color(0.42f, 0.45f, 0.5f), 0.45f, 0.55f);
            _steelDarkMaterial = MeshKit.Lit(new Color(0.24f, 0.26f, 0.29f), 0.55f, 0.65f);
            _chairMaterial = MeshKit.Lit(new Color(0.82f, 0.17f, 0.2f), 0.35f, 0.15f);
            _chairMaterial.enableInstancing = true;
            _cabinMaterial = MeshKit.Lit(new Color(0.88f, 0.62f, 0.16f), 0.35f, 0.2f);
            _cabinMaterial.enableInstancing = true;
            _tbarMaterial = MeshKit.Lit(new Color(0.93f, 0.78f, 0.16f), 0.3f, 0.3f);
            _tbarMaterial.enableInstancing = true;
            _cableMaterial = MeshKit.Unlit(new Color(0.22f, 0.24f, 0.27f));
            _pisteEdgeMaterial = MeshKit.Unlit(new Color(0.18f, 0.25f, 0.36f));
            _concreteMaterial = MeshKit.Lit(new Color(0.56f, 0.58f, 0.6f), 0.08f);
            _glassMaterial = MeshKit.Lit(new Color(0.12f, 0.2f, 0.28f), 0.75f, 0.25f);
            _signMaterial = MeshKit.Unlit(new Color(0.94f, 0.94f, 0.9f));
            _queueMaterial = MeshKit.Lit(new Color(0.25f, 0.43f, 0.6f), 0.3f);
            _snowFenceMaterial = MeshKit.Lit(new Color(0.72f, 0.46f, 0.22f), 0.15f);
            _jackets = new[]
            {
                MeshKit.Lit(new Color(0.95f, 0.42f, 0.14f), 0.2f),
                MeshKit.Lit(new Color(0.16f, 0.48f, 0.9f), 0.2f),
                MeshKit.Lit(new Color(0.93f, 0.78f, 0.12f), 0.2f),
                MeshKit.Lit(new Color(0.65f, 0.18f, 0.68f), 0.2f),
                MeshKit.Lit(new Color(0.12f, 0.72f, 0.62f), 0.2f),
                MeshKit.Lit(new Color(0.9f, 0.9f, 0.92f), 0.2f),
                MeshKit.Lit(new Color(0.16f, 0.68f, 0.34f), 0.24f),
                MeshKit.Lit(new Color(0.92f, 0.22f, 0.32f), 0.24f),
                MeshKit.Lit(new Color(0.24f, 0.75f, 0.88f), 0.22f),
                MeshKit.Lit(new Color(0.86f, 0.52f, 0.76f), 0.22f),
                MeshKit.Lit(new Color(0.42f, 0.28f, 0.82f), 0.22f),
                MeshKit.Lit(new Color(0.18f, 0.22f, 0.28f), 0.28f)
            };

            _skierMesh = BuildSkierMesh();
            _chairMesh = BuildChairMesh(2);
            _chair4Mesh = BuildChairMesh(4);
            _chairPassengerMesh = BuildChairPassengerMesh();
            _gondolaMesh = BuildGondolaMesh();
            _tbarMesh = BuildTBarMesh();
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
            float horizontalScale = AlpineTerrain.HorizontalWorldToMeters;
            float verticalScale = AlpineTerrain.VerticalWorldToMeters;
            length = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 step = path[i] - path[i - 1];
                float run = new Vector2(step.x, step.z).magnitude * horizontalScale;
                float rise = step.y * verticalScale;
                length += Mathf.Sqrt(run * run + rise * rise);
            }
            // Endpoints can be given in either order (lift tools are placed base-first), so drop is absolute.
            vertical = Mathf.Abs(path[0].y - path[path.Count - 1].y) * verticalScale;
            Vector3 flat = path[path.Count - 1] - path[0];
            flat.y = 0f;
            float flatMeters = new Vector2(flat.x, flat.z).magnitude * horizontalScale;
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
            float horizontalScale = AlpineTerrain.HorizontalWorldToMeters;
            float verticalScale = AlpineTerrain.VerticalWorldToMeters;
            basePoint.y = AlpineTerrain.SampleHeight(basePoint.x, basePoint.z);
            topPoint.y = AlpineTerrain.SampleHeight(topPoint.x, topPoint.z);
            Vector3 delta = topPoint - basePoint;
            rise = delta.y * verticalScale;
            float horizontal = new Vector2(delta.x, delta.z).magnitude * horizontalScale;
            length = Mathf.Sqrt(horizontal * horizontal + rise * rise);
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
            AddRun(run, null);
        }

        /// <summary>Adds a run; a real-coordinate path can be supplied by the network seed.</summary>
        public void AddRun(Run run, List<Vector3> suppliedPath)
        {
            if (_runs.ContainsKey(run.Id))
                return;
            // Dense sampling keeps the ribbon hugging the slope instead of chording through it.
            List<Vector3> path = suppliedPath ?? BuildPath(
                new Vector3(run.TopX, 0f, run.TopZ),
                new Vector3(run.BottomX, 0f, run.BottomZ), 90);
            RunVisual visual = new RunVisual
            {
                Run = run,
                Path = path,
                Width = Mathf.Lerp(13f, 8f, (float)run.Difficulty),
                MinX = float.MaxValue, MaxX = float.MinValue,
                MinZ = float.MaxValue, MaxZ = float.MinValue
            };
            for (int i = 0; i < path.Count; i++)
            {
                visual.MinX = Mathf.Min(visual.MinX, path[i].x);
                visual.MaxX = Mathf.Max(visual.MaxX, path[i].x);
                visual.MinZ = Mathf.Min(visual.MinZ, path[i].z);
                visual.MaxZ = Mathf.Max(visual.MaxZ, path[i].z);
            }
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
            visual.IsSurfaceTow = lift.Kind == LiftKind.Drag;
            visual.IsGondola = lift.Kind == LiftKind.Gondola;
            visual.Root = new GameObject("Lift " + lift.Name);
            visual.Root.transform.SetParent(_liftRoot, false);

            Vector3 basePosition = new Vector3(lift.BaseX, AlpineTerrain.SampleHeight(lift.BaseX, lift.BaseZ), lift.BaseZ);
            Vector3 topPosition = new Vector3(lift.TopX, AlpineTerrain.SampleHeight(lift.TopX, lift.TopZ), lift.TopZ);
            visual.BaseWorld = basePosition;
            visual.TopWorld = topPosition;

            try
            {
                // Towers are always placed from a live terrain survey, even for lifts that
                // arrive from a save, so footings and span heights match the mountain.
                visual.Survey = LiftAlignment.SurveyLift(lift);
                LiftAlignment.Apply(lift, visual.Survey);
                PrepareTowerNodes(visual, basePosition, topPosition);

                BuildCable(visual, basePosition, topPosition);
                BuildTowers(visual, basePosition, topPosition);
                BuildStations(visual, basePosition, topPosition);
                BuildLiftStatus(visual, basePosition, topPosition);

                Mesh carrierMesh = CarrierMeshFor(lift.Kind);
                Material carrierMaterial = CarrierMaterialFor(lift.Kind);
                // A long line can need more than a hundred carriers; render a representative
                // subset at the real spacing rather than every grip or the object count explodes.
                visual.DisplaySpacingM = Mathf.Max((float)lift.CarrierSpacingM, (float)lift.LengthM / 34f);
                int visible = Mathf.Clamp(Mathf.RoundToInt((float)(lift.LengthM * 2f /
                    Mathf.Max(8f, visual.DisplaySpacingM))), 4, 44);
                for (int i = 0; i < visible; i++)
                {
                    string carrierName = lift.Kind == LiftKind.Gondola ? "Cabin"
                        : lift.Kind == LiftKind.Drag ? "T-bar" : "Chair";
                    GameObject chair = MeshKit.Create(carrierName, carrierMesh, carrierMaterial, visual.Root.transform);
                    Renderer carrierRenderer = chair.GetComponent<Renderer>();
                    if (carrierRenderer != null)
                        carrierRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    visual.Chairs.Add(chair.transform);

                    if (lift.Kind == LiftKind.Gondola)
                    {
                        for (int rider = 0; rider < 8; rider++)
                        {
                            if ((i * 3 + rider) % 2 == 0)
                                continue;
                            float x = rider < 4 ? -0.72f : 0.72f;
                            float z = -0.82f + (rider % 4) * 0.54f;
                            GameObject passenger = MeshKit.Create("Gondola passenger",
                                _chairPassengerMesh, _jackets[(i * 5 + rider) % _jackets.Length], chair.transform);
                            passenger.transform.localPosition = new Vector3(x, 1.12f, z);
                            passenger.transform.localScale = new Vector3(0.48f, 0.48f, 0.48f);
                            passenger.transform.localRotation = Quaternion.Euler(0f, x < 0f ? 90f : -90f, 0f);
                            Renderer passengerRenderer = passenger.GetComponent<Renderer>();
                            if (passengerRenderer != null)
                                passengerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            visual.Passengers.Add(passenger);
                        }
                    }

                    if (lift.Kind == LiftKind.Chair2 || lift.Kind == LiftKind.HighSpeedQuad)
                    {
                        int seats = lift.Kind == LiftKind.HighSpeedQuad ? 4 : 2;
                        Mesh passengerMesh = _chairPassengerMesh;
                        for (int seat = 0; seat < seats; seat++)
                        {
                            if ((i * 2 + seat) % 2 == 0)
                                continue;
                            float width = seats == 4 ? 3.8f : 2.4f;
                            float x = -width * 0.5f + width * (seat + 0.5f) / seats;
                            GameObject passenger = MeshKit.Create("Chairlift passenger",
                                passengerMesh, _jackets[(i * seats + seat) % _jackets.Length], chair.transform);
                            passenger.transform.localPosition = new Vector3(x, 0.95f, -0.08f);
                            passenger.transform.localRotation = Quaternion.identity;
                            Renderer passengerRenderer = passenger.GetComponent<Renderer>();
                            if (passengerRenderer != null)
                                passengerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            visual.Passengers.Add(passenger);
                        }
                    }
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
            head.AddBox(new Vector3(0f, 7.82f, 0.35f), new Vector3(0.42f, 0.16f, 0.26f));
            for (int bolt = -2; bolt <= 2; bolt++)
            {
                nozzles.AddCylinder(new Vector3(bolt * 0.31f, 7.78f, 0.62f), 0.022f, 0.11f, 8,
                    Quaternion.FromToRotation(Vector3.up, Vector3.forward));
            }
            frame.AddCylinder(new Vector3(0.72f, 6.88f, -0.05f), 0.09f, 0.08f, 12,
                Quaternion.FromToRotation(Vector3.up, Vector3.forward));
            MeshKit.Create("Lance mast, ladder and braces", frame.ToMesh("Snow lance tower", 100000),
                MeshKit.Lit(new Color(0.58f, 0.65f, 0.7f), 0.28f, 0.55f), root.transform);
            MeshKit.Create("Nozzle head and weather sensor", head.ToMesh("Snow lance head", 100000),
                MeshKit.Lit(new Color(0.9f, 0.52f, 0.1f), 0.32f, 0.28f), root.transform);
            MeshKit.Create("Water nozzles and nucleators", nozzles.ToMesh("Snow lance nozzle cluster", 100000),
                MeshKit.Lit(new Color(0.75f, 0.69f, 0.52f), 0.42f, 0.58f), root.transform);
            MeshKit.Create("Water and air supply risers", hoses.ToMesh("Snow lance risers", 100000),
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
            int preset = Mathf.Clamp(PlayerPrefs.GetInt("GlacierRidge.GraphicsPreset", 1), 0, 2);
            main.maxParticles = preset == 0
                ? (cannon.Type == SnowGunType.FanGun ? 320 : 220)
                : preset == 1
                    ? (cannon.Type == SnowGunType.FanGun ? 620 : 420)
                    : (cannon.Type == SnowGunType.FanGun ? 820 : 560);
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

            // A hydrant and status lamp make each gun read as connected plant, not a
            // floating prop. The lamp turns green while the gun is actually making snow.
            MeshBuilder hydrant = new MeshBuilder();
            hydrant.AddCylinder(new Vector3(0f, 0.1f, -1.7f), 0.22f, 1.2f, 10);
            hydrant.AddBox(new Vector3(0f, 1.32f, -1.7f), new Vector3(0.55f, 0.18f, 0.55f));
            MeshKit.Create("Snowmaking hydrant", hydrant.ToMesh("Snowmaking hydrant"),
                MeshKit.Lit(new Color(0.72f, 0.2f, 0.12f), 0.3f, 0.2f), root.transform);
            GameObject beacon = MeshKit.Create("Gun status lamp", BuildStatusLampMesh(),
                _beaconMaterial, root.transform);
            beacon.transform.localPosition = new Vector3(0.72f, 2.15f, -0.62f);
            _snowCannons[cannon.Id] = new SnowCannonVisual
            {
                Cannon = cannon,
                Spray = particles,
                SnowPile = pile.transform,
                StatusBeacon = beacon.transform,
                StatusBeaconRenderer = beacon.GetComponent<Renderer>(),
                Hydrant = root.transform
            };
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
            for (int i = 0; i < sim.SnowCannons.Count; i++)
            {
                SnowCannon cannon = sim.SnowCannons[i];
                float radius = (float)(cannon.CoverageRangeM > 0.0 ? cannon.CoverageRangeM : 105.0);
                Run covered = sim.GetSnowGunCoveredRun(cannon);
                Color coverageColor = covered != null ? new Color(0.35f, 0.88f, 1f, 0.95f) : new Color(1f, 0.62f, 0.28f, 0.95f);
                LineRenderer ring = CreateCoverageLine("Coverage range " + cannon.Id, 49, 1.25f, coverageColor);
                for (int point = 0; point < 49; point++)
                {
                    float angle = point / 48f * Mathf.PI * 2f;
                    float x = cannon.X + Mathf.Cos(angle) * radius;
                    float z = cannon.Z + Mathf.Sin(angle) * radius;
                    ring.SetPosition(point, new Vector3(x, AlpineTerrain.SampleHeight(x, z) + 0.55f, z));
                }
                if (covered != null)
                {
                    LineRenderer link = CreateCoverageLine("Served piste " + cannon.Id, 2, 1.8f, new Color(0.45f, 0.96f, 0.82f, 1f));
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

            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                RunVisual visual;
                if (!_runs.TryGetValue(run.Id, out visual) || visual.Path == null || visual.Path.Count < 2)
                    continue;
                Color color = !run.IsOpen ? new Color(0.55f, 0.58f, 0.62f, 0.94f)
                    : run.Served ? new Color(0.28f, 0.94f, 0.56f, 0.98f)
                    : new Color(1f, 0.64f, 0.23f, 0.98f);
                CreateNetworkLine("Trail " + run.Name, RaisedPath(visual.Path, 0.75f), run.IsOpen ? 5f : 3.5f, color);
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
            CreateOverlayLine(_networkOverlayRoot, objectName, points, width, color);
        }

        private void CreateOverlayLine(Transform parent, string objectName, List<Vector3> points, float width, Color color)
        {
            if (parent == null || points == null || points.Count < 2)
                return;
            GameObject lineObject = new GameObject(objectName);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = points.Count;
            line.SetPositions(points.ToArray());
            line.widthMultiplier = width;
            // URP Unlit ignores LineRenderer vertex colours, so tint a shared material instead.
            line.sharedMaterial = OverlayLineMaterial(color);
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
        }

        /// <summary>Lifts the line clear of the piste ribbon so the overlay colour stays visible.</summary>
        private static List<Vector3> RaisedPath(List<Vector3> path, float height)
        {
            List<Vector3> raised = new List<Vector3>(path.Count);
            for (int i = 0; i < path.Count; i++)
                raised.Add(path[i] + Vector3.up * height);
            return raised;
        }

        /// <summary>Quantised tint keeps the shared material cache small as daily numbers change.</summary>
        private static Material OverlayLineMaterial(Color color)
        {
            const float steps = 8f;
            return MeshKit.Unlit(new Color(
                Mathf.Round(color.r * steps) / steps,
                Mathf.Round(color.g * steps) / steps,
                Mathf.Round(color.b * steps) / steps,
                Mathf.Round(color.a * steps) / steps));
        }

        /// <summary>Draws the guest flow, snow surface or build risk layer over trails and lifts.</summary>
        public void SetAnalysisOverlay(MapOverlay overlay, ResortSim sim)
        {
            _analysisOverlay = overlay;
            RebuildAnalysisOverlay(sim);
        }

        private void RebuildAnalysisOverlay(ResortSim sim)
        {
            if (_analysisOverlayRoot != null)
            {
                if (Application.isPlaying) Destroy(_analysisOverlayRoot.gameObject);
                else DestroyImmediate(_analysisOverlayRoot.gameObject);
                _analysisOverlayRoot = null;
            }
            if (sim == null || (_analysisOverlay != MapOverlay.GuestFlow
                && _analysisOverlay != MapOverlay.SnowSurface && _analysisOverlay != MapOverlay.BuildRisk))
                return;

            GameObject root = new GameObject("Mountain analysis overlay");
            root.transform.SetParent(transform, false);
            _analysisOverlayRoot = root.transform;

            Color closed = new Color(0.46f, 0.5f, 0.56f, 0.85f);
            double busiestVisits = ResortAnalysis.BusiestRunVisits(sim.Runs);
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                RunVisual visual;
                if (!_runs.TryGetValue(run.Id, out visual) || visual.Path == null || visual.Path.Count < 2)
                    continue;
                float width = 5f;
                Color color;
                if (_analysisOverlay == MapOverlay.SnowSurface)
                {
                    color = SurfaceOverlayColor(run);
                }
                else if (_analysisOverlay == MapOverlay.GuestFlow)
                {
                    double pressure = run.IsOpen ? ResortAnalysis.RunFlowPressure(run, busiestVisits) : 0.0;
                    color = run.IsOpen
                        ? Color.Lerp(new Color(0.24f, 0.36f, 0.48f, 0.92f), new Color(0.42f, 0.96f, 0.92f, 1f), (float)pressure)
                        : closed;
                    width = 3.5f + 2.5f * (float)pressure;
                }
                else
                {
                    color = run.IsOpen ? RiskOverlayColor(ResortAnalysis.RunBuildRisk(run)) : closed;
                }
                CreateOverlayLine(_analysisOverlayRoot, "Trail " + run.Name, RaisedPath(visual.Path, 0.75f), width, color);
            }

            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                List<Vector3> cable = BuildLiftCable(
                    new Vector3(lift.BaseX, 0f, lift.BaseZ), new Vector3(lift.TopX, 0f, lift.TopZ), 24);
                float width = 2.6f;
                Color color;
                if (_analysisOverlay == MapOverlay.SnowSurface)
                {
                    color = new Color(0.48f, 0.58f, 0.68f, lift.IsOpen ? 0.75f : 0.4f);
                    width = 1.8f;
                }
                else if (_analysisOverlay == MapOverlay.GuestFlow)
                {
                    double pressure = lift.IsOpen ? ResortAnalysis.LiftQueuePressure(lift) : 0.0;
                    color = lift.IsOpen
                        ? Color.Lerp(new Color(0.36f, 0.84f, 1f, 0.95f), new Color(1f, 0.42f, 0.32f, 1f), (float)pressure)
                        : closed;
                    width = 2.4f + 2.2f * (float)pressure;
                }
                else
                {
                    color = lift.IsOpen ? RiskOverlayColor(ResortAnalysis.LiftRiskScore(lift)) : closed;
                }
                CreateOverlayLine(_analysisOverlayRoot, "Lift " + lift.Name, cable, width, color);
            }
        }

        private static Color SurfaceOverlayColor(Run run)
        {
            if (run == null || !run.IsOpen)
                return new Color(0.46f, 0.5f, 0.56f, 0.85f);
            switch (run.Surface)
            {
                case SnowSurface.Powder: return new Color(0.98f, 0.99f, 1f, 0.98f);
                case SnowSurface.Groomed: return new Color(0.3f, 0.93f, 0.72f, 0.98f);
                case SnowSurface.Packed: return new Color(1f, 0.78f, 0.3f, 0.98f);
                default: return new Color(1f, 0.36f, 0.34f, 0.98f);
            }
        }

        private static Color RiskOverlayColor(double risk)
        {
            Color low = new Color(0.32f, 0.9f, 0.55f, 0.98f);
            Color mid = new Color(1f, 0.72f, 0.26f, 0.98f);
            Color high = new Color(1f, 0.33f, 0.3f, 0.98f);
            float value = Mathf.Clamp01((float)risk);
            return value < 0.5f ? Color.Lerp(low, mid, value * 2f) : Color.Lerp(mid, high, (value - 0.5f) * 2f);
        }

        private LineRenderer CreateCoverageLine(string objectName, int pointCount, float width, Color color)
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
            line.sharedMaterial = OverlayLineMaterial(color);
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
            for (int vent = 0; vent < 9; vent++)
            {
                float y = 3.12f + vent * 0.12f;
                frame.AddBox(new Vector3(-0.9f, y, -0.5f), new Vector3(0.24f, 0.025f, 0.025f));
            }
            for (int bolt = 0; bolt < 12; bolt++)
            {
                float angle = bolt * Mathf.PI * 2f / 12f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 1.02f, 3.62f + Mathf.Sin(angle) * 1.02f, 1.64f);
                grille.AddCylinder(position, 0.028f, 0.06f, 8, barrelAxis);
            }
            for (int spoke = 0; spoke < 6; spoke++)
            {
                float angle = spoke * Mathf.PI * 2f / 6f;
                AddRod(grille,
                    new Vector3(Mathf.Cos(angle) * 0.2f, 3.62f + Mathf.Sin(angle) * 0.2f, 1.54f),
                    new Vector3(Mathf.Cos(angle) * 0.52f, 3.62f + Mathf.Sin(angle) * 0.52f, 1.54f),
                    0.018f, 6);
            }

            // Flexible water/electric hoses visibly connect the head and frame to the snow line.
            AddRod(hoses, new Vector3(-0.95f, 0.42f, -0.85f), new Vector3(-0.75f, 2.62f, -0.35f), 0.075f, 8);
            AddRod(hoses, new Vector3(0.95f, 0.42f, -0.85f), new Vector3(0.76f, 2.62f, -0.32f), 0.07f, 8);
            hoses.AddBox(new Vector3(0f, 0.19f, -1.02f), new Vector3(0.9f, 0.2f, 0.65f));
            for (int coupling = -1; coupling <= 1; coupling += 2)
            {
                AddRod(hoses, new Vector3(coupling * 0.95f, 0.42f, -0.85f),
                    new Vector3(coupling * 0.95f, 0.42f, -1.28f), 0.15f, 12);
                grille.AddCylinder(new Vector3(coupling * 0.95f, 0.42f, -1.32f), 0.18f, 0.12f, 12,
                    Quaternion.Euler(90f, 0f, 0f));
            }

            MeshKit.Create("Fan-gun access tower and chassis", frame.ToMesh("Fan gun tower chassis", 100000),
                MeshKit.Lit(new Color(0.45f, 0.53f, 0.58f), 0.3f, 0.5f), root);
            MeshKit.Create("Fan housing and motor", housing.ToMesh("Fan gun housing", 100000),
                MeshKit.Lit(new Color(0.15f, 0.34f, 0.33f), 0.4f, 0.32f), root);
            MeshKit.Create("Fan grille, vanes and nozzles", grille.ToMesh("Fan gun grille and nozzles", 100000),
                MeshKit.Lit(new Color(0.78f, 0.82f, 0.81f), 0.48f, 0.42f), root);
            MeshKit.Create("Fan water and power connections", hoses.ToMesh("Fan gun hose connections", 100000),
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

        private void BuildLiftStatus(LiftVisual visual, Vector3 basePosition, Vector3 topPosition)
        {
            Vector3 direction = topPosition - basePosition;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector3.forward;
            direction.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            Vector3 position = basePosition - direction * 5.5f + right * 5.2f;
            GameObject root = new GameObject("Lift status station");
            root.transform.SetParent(visual.Root.transform, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

            MeshBuilder pole = new MeshBuilder();
            pole.AddCylinder(Vector3.zero, 0.12f, 5.2f, 8);
            MeshKit.Create("Status mast", pole.ToMesh("Lift status mast"),
                MeshKit.Lit(new Color(0.55f, 0.6f, 0.64f), 0.35f), root.transform);
            GameObject beacon = MeshKit.Create("Lift status beacon", BuildStatusLampMesh(),
                _beaconMaterial, root.transform);
            beacon.transform.localPosition = new Vector3(0f, 5.3f, 0f);
            visual.StatusBeacon = beacon.transform;
            visual.StatusBeaconRenderer = beacon.GetComponent<Renderer>();

            MeshBuilder sock = new MeshBuilder();
            sock.AddCone(Vector3.zero, 0.38f, 1.7f, 10, Quaternion.Euler(0f, 0f, -90f));
            GameObject windsock = MeshKit.Create("Windsock", sock.ToMesh("Lift windsock"),
                MeshKit.Lit(new Color(0.95f, 0.5f, 0.1f), 0.2f), root.transform);
            windsock.transform.localPosition = new Vector3(0f, 4.55f, 0f);
            visual.Windsock = windsock.transform;
            visual.WindsockYaw = (visual.Lift.Id * 37f) % 360f;
        }

        private static Mesh BuildStatusLampMesh()
        {
            MeshBuilder lamp = new MeshBuilder();
            lamp.AddCylinder(new Vector3(0f, -0.18f, 0f), 0.3f, 0.42f, 10);
            lamp.AddCylinder(new Vector3(0f, 0.18f, 0f), 0.2f, 0.12f, 10);
            return lamp.ToMesh("Status lamp");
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
            // A two-vertex-wide strip chords across bumps and can dip below the slope.
            // Sampling across the piste as well as along it keeps every vertex on the
            // mountain surface, which is what stops trails cutting into the terrain.
            const int across = 6;
            MeshBuilder builder = new MeshBuilder();
            float half = width * 0.5f;
            Vector3[,] grid = new Vector3[path.Count, across + 1];
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 forward = i < path.Count - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1];
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                    forward = Vector3.forward;
                forward.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                for (int j = 0; j <= across; j++)
                {
                    float lateral = -half + width * j / across;
                    Vector3 point = path[i] + right * lateral;
                    point.y = AlpineTerrain.SampleHeight(point.x, point.z) + 0.055f;
                    grid[i, j] = point;
                }
            }

            for (int i = 0; i < path.Count - 1; i++)
            {
                for (int j = 0; j < across; j++)
                {
                    Vector3 a = grid[i, j];
                    Vector3 b = grid[i, j + 1];
                    Vector3 c = grid[i + 1, j + 1];
                    Vector3 d = grid[i + 1, j];
                    Vector2 ua = new Vector2(j / (float)across, i * 0.5f);
                    Vector2 ub = new Vector2((j + 1) / (float)across, i * 0.5f);
                    Vector2 uc = new Vector2((j + 1) / (float)across, (i + 1) * 0.5f);
                    Vector2 ud = new Vector2(j / (float)across, (i + 1) * 0.5f);
                    builder.AddTriangle(a, d, b, Vector3.up, ua, ud, ub);
                    builder.AddTriangle(b, d, c, Vector3.up, ub, ud, uc);
                }
            }
            return builder.ToMesh("Run ribbon");
        }

        /// <summary>A darker groomed edge band on both sides keeps the piste readable against snow.</summary>
        private Mesh BuildEdgeStrips(List<Vector3> path, float width)
        {
            MeshBuilder builder = new MeshBuilder();
            float inner = width * 0.5f;
            float outer = width * 0.5f + 1.8f;
            // Subdivide each path segment so the narrow edge band follows convex
            // rolls instead of chording straight through them.
            const int along = 3;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 segmentStart = path[i];
                Vector3 segmentEnd = path[i + 1];
                Vector3 fa = segmentEnd - segmentStart;
                fa.y = 0f;
                if (fa.sqrMagnitude < 0.0001f)
                    continue;
                fa.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, fa);

                for (int side = 0; side < 2; side++)
                {
                    float sign = side == 0 ? -1f : 1f;
                    for (int step = 0; step < along; step++)
                    {
                        float t0 = step / (float)along;
                        float t1 = (step + 1) / (float)along;
                        Vector3 a = Vector3.Lerp(segmentStart, segmentEnd, t0);
                        Vector3 b = Vector3.Lerp(segmentStart, segmentEnd, t1);
                        Vector3 aInner = a + right * inner * sign;
                        Vector3 aOuter = a + right * outer * sign;
                        Vector3 bInner = b + right * inner * sign;
                        Vector3 bOuter = b + right * outer * sign;
                        aInner.y = AlpineTerrain.SampleHeight(aInner.x, aInner.z) + 0.045f;
                        aOuter.y = AlpineTerrain.SampleHeight(aOuter.x, aOuter.z) + 0.045f;
                        bInner.y = AlpineTerrain.SampleHeight(bInner.x, bInner.z) + 0.045f;
                        bOuter.y = AlpineTerrain.SampleHeight(bOuter.x, bOuter.z) + 0.045f;
                        if (side == 0)
                            builder.AddQuad(aOuter, aInner, bInner, bOuter, Vector3.up, new Vector2(1f, 1f));
                        else
                            builder.AddQuad(aInner, aOuter, bOuter, bInner, Vector3.up, new Vector2(1f, 1f));
                    }
                }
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

        /// <summary>Node heights for the cable: base station, every surveyed tower, top station.</summary>
        private void PrepareTowerNodes(LiftVisual visual, Vector3 basePosition, Vector3 topPosition)
        {
            visual.TowerFeet.Clear();
            visual.TowerHeights.Clear();
            Lift lift = visual.Lift;
            // Carrier meshes and their seat drops are built in world units, so station
            // clearance must stay in those units or the carrier origin passes under the
            // terrain at the endpoints on profiles with a vertical scale.
            float baseClearance = lift.Kind == LiftKind.Drag ? 4.8f : lift.Kind == LiftKind.Gondola ? 7.4f : 6.2f;
            visual.BaseNodeHeight = baseClearance;
            visual.TopNodeHeight = baseClearance;

            LiftTower[] plan = lift.Towers;
            if (plan != null && plan.Length > 0)
            {
                double length = Mathf.Max(1f, (float)lift.LengthM);
                for (int i = 0; i < plan.Length; i++)
                {
                    float t = Mathf.Clamp01((float)(plan[i].DistanceM / length));
                    Vector3 point = Vector3.Lerp(basePosition, topPosition, t);
                    point.y = AlpineTerrain.SampleHeight(point.x, point.z);
                    visual.TowerFeet.Add(point);
                    float towerHeightWorld = (float)plan[i].HeightM / AlpineTerrain.VerticalWorldToMeters;
                    float height = Mathf.Clamp(towerHeightWorld * 0.9f + 0.6f, 3.2f, 10.5f);
                    visual.TowerHeights.Add(height);
                }
                return;
            }

            int count = Mathf.Max(2, Mathf.RoundToInt((float)lift.LengthM / 48f));
            for (int i = 1; i <= count; i++)
            {
                float t = (float)i / (count + 1);
                Vector3 point = Vector3.Lerp(basePosition, topPosition, t);
                point.y = AlpineTerrain.SampleHeight(point.x, point.z);
                visual.TowerFeet.Add(point);
                visual.TowerHeights.Add(Mathf.Clamp(baseClearance + 0.4f, 4.8f, 7.2f));
            }
        }

        /// <summary>Cable point across the whole line, including span sag and lateral offset.</summary>
        public Vector3 SampleLiftCable(LiftVisual visual, float t, float lateral)
        {
            Lift lift = visual.Lift;
            // The terminals stay fixed for the life of the lift; reuse their terrain height
            // instead of sampling the DEM for every chair on every frame.
            Vector3 basePosition = visual.BaseWorld;
            Vector3 topPosition = visual.TopWorld;
            int nodes = visual.TowerFeet.Count + 2;
            float scaled = Mathf.Clamp01(t) * (nodes - 1);
            int index = Mathf.Clamp(Mathf.FloorToInt(scaled), 0, nodes - 2);
            float local = scaled - index;
            Vector3 a = CableNode(visual, basePosition, topPosition, index);
            Vector3 b = CableNode(visual, basePosition, topPosition, index + 1);
            Vector3 point = Vector3.Lerp(a, b, local);
            float span = Vector3.Distance(a, b);
            float sag = Mathf.Min(1.7f, span * 0.013f) * (visual.IsSurfaceTow ? 0.45f : 1f);
            point.y -= Mathf.Sin(Mathf.PI * local) * sag;

            Vector3 direction = topPosition - basePosition;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector3.forward;
            direction.Normalize();
            return point + Vector3.Cross(Vector3.up, direction) * lateral;
        }

        private static Vector3 CableNode(LiftVisual visual, Vector3 basePosition, Vector3 topPosition, int index)
        {
            int towers = visual.TowerFeet.Count;
            if (index <= 0)
                return basePosition + Vector3.up * visual.BaseNodeHeight;
            if (index >= towers + 1)
                return topPosition + Vector3.up * visual.TopNodeHeight;
            return visual.TowerFeet[index - 1] + Vector3.up * visual.TowerHeights[index - 1];
        }

        private void BuildCable(LiftVisual visual, Vector3 basePosition, Vector3 topPosition)
        {
            visual.Cable.Clear();
            visual.CableDistance.Clear();
            int steps = Mathf.Clamp(visual.TowerFeet.Count * 4, 32, 160);
            float accumulated = 0f;
            Vector3 previous = Vector3.zero;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Vector3 point = SampleLiftCable(visual, t, 0f);
                point = visual.Root.transform.InverseTransformPoint(point);
                visual.Cable.Add(point);
                if (i > 0)
                    accumulated += Vector3.Distance(previous, point);
                visual.CableDistance.Add(accumulated);
                previous = point;
            }
            visual.TotalLength = accumulated;

            LineRenderer line = visual.Root.AddComponent<LineRenderer>();
            line.material = _cableMaterial;
            line.widthMultiplier = 0.2f;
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
            MeshBuilder steel = new MeshBuilder();
            MeshBuilder concrete = new MeshBuilder();
            MeshBuilder markings = new MeshBuilder();
            Vector3 direction = topPosition - basePosition;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector3.forward;
            direction.Normalize();
            Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
            Vector3 across = rotation * Vector3.right;

            for (int i = 0; i < visual.TowerFeet.Count; i++)
            {
                Vector3 foot = visual.TowerFeet[i];
                float height = visual.TowerHeights[i];
                Vector3 armCenter = foot + Vector3.up * (height - 0.55f);

                // Concrete pad and grout block give the footing a believable footprint.
                concrete.AddBox(foot + Vector3.up * 0.16f, new Vector3(3.3f, 0.32f, 3.3f), rotation);
                concrete.AddBox(foot + Vector3.up * 0.42f, new Vector3(1.5f, 0.42f, 1.5f), rotation);

                // Tapered twin-leg portal.
                for (int leg = -1; leg <= 1; leg += 2)
                {
                    Vector3 legFoot = foot + across * (leg * 1.1f);
                    Vector3 legTop = armCenter + across * (leg * 1.7f);
                    Vector3 legAxis = legTop - legFoot;
                    steel.AddCylinder(legFoot, 0.23f, legAxis.magnitude, 10,
                        Quaternion.FromToRotation(Vector3.up, legAxis.normalized));
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 braceStart = foot + across * (side * 0.95f) + Vector3.up * 1.25f;
                    Vector3 braceEnd = armCenter + across * (side * 1.55f) - Vector3.up * 0.85f;
                    Vector3 brace = braceEnd - braceStart;
                    steel.AddCylinder(braceStart, 0.07f, brace.magnitude, 8,
                        Quaternion.FromToRotation(Vector3.up, brace.normalized));
                    Vector3 rungStart = foot + across * (side * 1.0f) + Vector3.up * (1.5f + side * 0.2f);
                    Vector3 rungEnd = armCenter + across * (side * 1.62f) - Vector3.up * 1.5f;
                    Vector3 rung = rungEnd - rungStart;
                    steel.AddCylinder(rungStart, 0.045f, rung.magnitude, 6,
                        Quaternion.FromToRotation(Vector3.up, rung.normalized));
                }

                // Crossarm, sheave train and cable catcher.
                steel.AddBox(armCenter, new Vector3(5.2f, 0.52f, 1.0f), rotation);
                steel.AddBox(armCenter + Vector3.up * 0.95f, new Vector3(1.0f, 1.7f, 1.0f), rotation);
                for (int sheave = -3; sheave <= 3; sheave++)
                {
                    Vector3 sheaveCenter = armCenter + across * (sheave * 0.72f) + Vector3.up * 0.42f;
                    steel.AddCylinder(sheaveCenter, 0.24f, 0.55f, 8,
                        Quaternion.FromToRotation(Vector3.up, across));
                    steel.AddBox(sheaveCenter + Vector3.up * 0.3f, new Vector3(0.18f, 0.55f, 0.18f), rotation);
                }
                steel.AddCylinder(armCenter + Vector3.up * 0.78f, 0.1f, 5.2f, 8,
                    Quaternion.FromToRotation(Vector3.up, across));

                // Ladder up the downhill face, with rungs every half metre.
                Vector3 ladderBase = foot + direction * 1.35f + across * 0.5f;
                int rungs = Mathf.Clamp(Mathf.RoundToInt(height / 0.55f), 4, 18);
                for (int rung = 0; rung <= rungs; rung++)
                {
                    Vector3 p = ladderBase + Vector3.up * (0.4f + rung * 0.55f);
                    steel.AddBox(p, new Vector3(0.9f, 0.055f, 0.055f), rotation);
                }
                steel.AddBox(ladderBase + Vector3.up * (height * 0.5f), new Vector3(0.06f, height, 0.06f), rotation);
                steel.AddBox(ladderBase + across * 0.9f + Vector3.up * (height * 0.5f), new Vector3(0.06f, height, 0.06f), rotation);

                // Number plate and tower identification band.
                Vector3 plate = foot + direction * 1.55f + Vector3.up * 1.8f;
                markings.AddBox(plate, new Vector3(0.75f, 0.85f, 0.06f), rotation);
                markings.AddBox(armCenter + Vector3.up * 0.15f + direction * 0.55f, new Vector3(0.9f, 0.3f, 0.08f), rotation);
                for (int row = -2; row <= 2; row++)
                {
                    for (int col = -1; col <= 1; col++)
                    {
                        Vector3 rivet = plate + across * (col * 0.22f) + Vector3.up * (row * 0.13f);
                        steel.AddCylinder(rivet, 0.035f, 0.018f, 10,
                            Quaternion.FromToRotation(Vector3.up, direction));
                    }
                }
                Vector3 centralSheave = armCenter + Vector3.up * 0.42f;
                for (int ring = 0; ring < 12; ring++)
                {
                    float angle = ring * Mathf.PI * 2f / 12f;
                    Vector3 rivet = centralSheave + across * (Mathf.Cos(angle) * 0.32f) + direction * (Mathf.Sin(angle) * 0.32f);
                    steel.AddCylinder(rivet, 0.028f, 0.028f, 8,
                        Quaternion.FromToRotation(Vector3.up, across));
                }
                for (int bolt = -1; bolt <= 1; bolt += 2)
                {
                    steel.AddCylinder(foot + across * bolt * 0.48f + Vector3.up * 0.22f, 0.055f, 0.12f, 10);
                    steel.AddCylinder(centralSheave + across * bolt * 0.22f, 0.035f, 0.04f, 8,
                        Quaternion.FromToRotation(Vector3.up, across));
                }
                steel.AddBox(armCenter + across * 0.72f + Vector3.up * 0.82f,
                    new Vector3(0.12f, 1.2f, 0.12f), rotation);
                steel.AddBox(armCenter - across * 0.72f + Vector3.up * 0.82f,
                    new Vector3(0.12f, 1.2f, 0.12f), rotation);

                // Orange snow fence guards the downhill side of every third tower.
                if (i % 3 == 0)
                {
                    Vector3 fence = foot + direction * 2.4f;
                    for (int post = -2; post <= 2; post++)
                    {
                        Vector3 p = fence + across * (post * 0.75f);
                        steel.AddBox(p + Vector3.up * 0.5f, new Vector3(0.08f, 1.0f, 0.08f));
                    }
                    markings.AddBox(fence + Vector3.up * 0.72f, new Vector3(3.3f, 0.16f, 0.06f), rotation);
                    markings.AddBox(fence + Vector3.up * 0.38f, new Vector3(3.3f, 0.16f, 0.06f), rotation);
                }
            }

            MeshKit.Create("Tower steel", steel.ToMesh("Lift towers", 100000), _towerMaterial, visual.Root.transform);
            MeshKit.Create("Tower footings", concrete.ToMesh("Lift footings", 100000), _concreteMaterial, visual.Root.transform);
            MeshKit.Create("Tower markings", markings.ToMesh("Lift markings", 100000), _snowFenceMaterial, visual.Root.transform);
        }

        private void BuildStations(LiftVisual visual, Vector3 basePosition, Vector3 topPosition)
        {
            MeshBuilder concrete = new MeshBuilder();
            MeshBuilder steel = new MeshBuilder();
            MeshBuilder glass = new MeshBuilder();
            MeshBuilder signs = new MeshBuilder();
            MeshBuilder queue = new MeshBuilder();
            AddStation(concrete, steel, glass, signs, queue, basePosition, topPosition, true, visual.Lift.Kind);
            AddStation(concrete, steel, glass, signs, queue, topPosition, basePosition, false, visual.Lift.Kind);
            MeshKit.Create("Station buildings", concrete.ToMesh("Lift stations", 100000), _concreteMaterial, visual.Root.transform);
            MeshKit.Create("Station machinery", steel.ToMesh("Lift machinery", 100000), _steelDarkMaterial, visual.Root.transform);
            MeshKit.Create("Station glazing", glass.ToMesh("Lift glazing", 100000), _glassMaterial, visual.Root.transform);
            MeshKit.Create("Station signs", signs.ToMesh("Lift signs", 100000), _signMaterial, visual.Root.transform);
            MeshKit.Create("Queue maze", queue.ToMesh("Lift queue", 100000), _queueMaterial, visual.Root.transform);
        }

        private static void AddStation(MeshBuilder concrete, MeshBuilder steel, MeshBuilder glass, MeshBuilder signs,
            MeshBuilder queue, Vector3 position, Vector3 toward, bool isBase, LiftKind kind)
        {
            Vector3 direction = toward - position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector3.forward;
            direction.Normalize();
            Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
            Vector3 across = rotation * Vector3.right;
            bool surface = kind == LiftKind.Drag;
            bool gondola = kind == LiftKind.Gondola;
            float width = gondola ? 11.0f : 8.4f;
            float depth = gondola ? 9.0f : 7.2f;

            // Platform and apron.
            concrete.AddBox(position + Vector3.up * 0.3f, new Vector3(width + 2.2f, 0.6f, depth + 2.6f), rotation);
            concrete.AddBox(position + Vector3.up * 0.62f, new Vector3(width, 0.18f, depth), rotation);

            if (surface)
            {
                // Surface tow: open gantry with a return wheel rather than a terminal building.
                for (int side = -1; side <= 1; side += 2)
                    steel.AddBox(position + across * (side * 1.8f) + Vector3.up * 2.6f,
                        new Vector3(0.3f, 5.2f, 0.3f), rotation);
                steel.AddBox(position + Vector3.up * 5.1f, new Vector3(4.2f, 0.4f, 0.9f), rotation);
                steel.AddCylinder(position + Vector3.up * 4.6f, 1.35f, 0.38f, 14,
                    Quaternion.FromToRotation(Vector3.up, across));
                signs.AddBox(position + across * 3.2f + Vector3.up * 2.3f, new Vector3(1.6f, 1.1f, 0.08f), rotation);
                return;
            }

            float buildingHeight = gondola ? 6.0f : 4.6f;
            concrete.AddBox(position + Vector3.up * (buildingHeight * 0.5f + 0.7f),
                new Vector3(width, buildingHeight, depth), rotation);
            concrete.AddBox(position + Vector3.up * (buildingHeight + 1.2f),
                new Vector3(width + 1.4f, 0.5f, depth + 1.2f), rotation);
            // Real terminal massing: timber-clad eaves, gables, an entry hall and raised roof services.
            concrete.AddBox(position - direction * (depth * 0.5f + 1.1f) + Vector3.up * 2.1f,
                new Vector3(width + 2.4f, 0.28f, 2.2f), rotation);
            concrete.AddBox(position - direction * (depth * 0.5f + 2.3f) + Vector3.up * 1.15f,
                new Vector3(width + 3.2f, 0.32f, 2.2f), rotation);
            for (int side = -1; side <= 1; side += 2)
            {
                concrete.AddBox(position + across * (side * (width * 0.5f + 0.2f)) + Vector3.up * (buildingHeight * 0.58f),
                    new Vector3(0.42f, buildingHeight * 0.9f, depth + 0.6f), rotation);
            }
            for (int column = -3; column <= 3; column++)
            {
                float x = column * (width / 7f);
                steel.AddBox(position + across * x - direction * (depth * 0.5f + 0.5f) + Vector3.up * 1.55f,
                    new Vector3(0.12f, 3.1f, 0.12f), rotation);
                for (int rivetRow = 0; rivetRow < 6; rivetRow++)
                {
                    steel.AddCylinder(position + across * x - direction * (depth * 0.5f + 0.58f) + Vector3.up * (0.55f + rivetRow * 0.48f),
                        0.032f, 0.025f, 8, Quaternion.FromToRotation(Vector3.up, direction));
                }
            }
            // Pitched roof panels read as a mountain terminal from above.
            for (int side = -1; side <= 1; side += 2)
                concrete.AddBox(position + across * (side * width * 0.25f) + Vector3.up * (buildingHeight + 2.0f),
                    new Vector3(width * 0.56f, 0.28f, depth + 1.6f), rotation * Quaternion.Euler(0f, 0f, side * 14f));

            // Glazed operator office facing the line.
            glass.AddBox(position + direction * (depth * 0.5f + 0.03f) + Vector3.up * (buildingHeight - 0.2f),
                new Vector3(width * 0.7f, 1.3f, 0.08f), rotation);
            for (int pane = -3; pane <= 3; pane++)
            {
                glass.AddBox(position + across * pane * 1.15f + direction * (depth * 0.5f + 0.09f) + Vector3.up * (buildingHeight - 0.2f),
                    new Vector3(0.055f, 1.38f, 0.08f), rotation);
            }
            for (int door = -1; door <= 1; door += 2)
            {
                signs.AddBox(position + across * (door * width * 0.24f) - direction * (depth * 0.5f + 0.12f) + Vector3.up * 1.55f,
                    new Vector3(1.05f, 2.2f, 0.08f), rotation);
                glass.AddBox(position + across * (door * width * 0.24f) - direction * (depth * 0.5f + 0.17f) + Vector3.up * 2.05f,
                    new Vector3(0.72f, 0.62f, 0.035f), rotation);
            }
            glass.AddBox(position + across * (width * 0.5f + 0.03f) + Vector3.up * (buildingHeight - 1.0f),
                new Vector3(0.08f, 1.0f, depth * 0.45f), rotation);

            // Bullwheel, drive housing and maintenance crane rail.
            steel.AddCylinder(position + Vector3.up * 2.1f, 2.35f, 1.0f, 16,
                Quaternion.FromToRotation(Vector3.up, across));
            steel.AddBox(position + across * (width * 0.42f) + Vector3.up * 1.6f,
                new Vector3(2.3f, 1.7f, 2.6f), rotation);
            steel.AddBox(position + across * (width * 0.42f) + Vector3.up * 2.7f,
                new Vector3(1.3f, 0.55f, 1.4f), rotation);
            steel.AddBox(position + Vector3.up * (buildingHeight + 1.55f), new Vector3(width + 1.0f, 0.18f, 0.18f), rotation);

            // Gantry sign with the lift identity band.
            Vector3 signPosition = position + across * (width * 0.5f + 2.0f) + Vector3.up * 3.4f;
            for (int side = -1; side <= 1; side += 2)
                steel.AddBox(signPosition + across * (side * 1.1f) - Vector3.up * 1.7f,
                    new Vector3(0.14f, 3.4f, 0.14f), rotation);
            signs.AddBox(signPosition, new Vector3(2.8f, 1.25f, 0.1f), rotation);
            signs.AddBox(signPosition + Vector3.up * 0.42f, new Vector3(2.6f, 0.16f, 0.12f), rotation);
            signs.AddBox(signPosition - Vector3.up * 0.42f, new Vector3(2.6f, 0.16f, 0.12f), rotation);
            for (int side = -1; side <= 1; side += 2)
            {
                steel.AddBox(position + across * (side * (width * 0.5f + 0.32f)) + direction * 0.1f + Vector3.up * 1.2f,
                    new Vector3(0.16f, 2.4f, 0.16f), rotation);
                signs.AddBox(position + across * (side * (width * 0.5f - 0.12f)) + direction * (depth * 0.5f + 0.08f) + Vector3.up * 2.4f,
                    new Vector3(0.55f, 0.85f, 0.08f), rotation);
            }
            for (int vent = -2; vent <= 2; vent++)
            {
                steel.AddBox(position + across * (vent * 0.75f) + Vector3.up * (buildingHeight + 2.28f) + direction * 0.15f,
                    new Vector3(0.38f, 0.08f, 0.38f), rotation);
            }

            if (isBase)
            {
                // Base terminal: ticket kiosk, entrance canopy, loading signage and roadside apron.
                signs.AddBox(position - direction * (depth * 0.5f + 2.9f) + Vector3.up * 2.9f,
                    new Vector3(3.8f, 1.15f, 0.12f), rotation);
                for (int canopySide = -1; canopySide <= 1; canopySide += 2)
                    steel.AddBox(position + across * (canopySide * (width * 0.5f - 0.4f)) - direction * (depth * 0.5f + 1.2f) + Vector3.up * 3.5f,
                        new Vector3(0.16f, 2.8f, 0.16f), rotation);
                for (int lamp = -2; lamp <= 2; lamp++)
                    signs.AddCylinder(position + across * lamp * 1.35f - direction * (depth * 0.5f + 1.75f) + Vector3.up * 3.15f,
                        0.12f, 0.08f, 12, Quaternion.FromToRotation(Vector3.up, direction));
            }
            else
            {
                // Summit terminal: high snow-cap, weather station and unloading gantry marker.
                concrete.AddBox(position + Vector3.up * (buildingHeight + 2.55f),
                    new Vector3(width * 0.82f, 0.18f, depth * 0.82f), rotation);
                steel.AddCylinder(position + across * (width * 0.42f) + Vector3.up * (buildingHeight + 2.8f),
                    0.08f, 2.3f, 10);
                signs.AddBox(position + across * (width * 0.42f) + Vector3.up * (buildingHeight + 4.0f),
                    new Vector3(0.72f, 0.46f, 0.12f), rotation);
            }

            if (isBase)
            {
                // Switchback queue maze with rope rails and loading gates.
                Vector3 queueOrigin = position - direction * (depth * 0.5f + 3.2f);
                for (int lane = 0; lane < 3; lane++)
                {
                    for (int post = 0; post < 4; post++)
                    {
                        Vector3 p = queueOrigin + across * ((lane - 1) * 1.5f) + direction * (post * 1.35f);
                        queue.AddBox(p + Vector3.up * 0.55f, new Vector3(0.1f, 1.1f, 0.1f));
                    }
                    queue.AddBox(queueOrigin + across * ((lane - 1) * 1.5f) + direction * 2.0f + Vector3.up * 0.95f,
                        new Vector3(0.06f, 0.06f, 4.1f), rotation);
                    queue.AddBox(queueOrigin + across * ((lane - 1) * 1.5f) + direction * 2.0f + Vector3.up * 0.55f,
                        new Vector3(0.06f, 0.06f, 4.1f), rotation);
                }
                // Loading gates where riders board.
                for (int gate = -1; gate <= 1; gate += 2)
                    steel.AddBox(position - direction * 2.1f + across * (gate * 1.35f) + Vector3.up * 1.0f,
                        new Vector3(0.12f, 2.0f, 0.12f), rotation);
            }
            else
            {
                // Unloading deck rails and a small patrol hut beside the top station.
                for (int side = -1; side <= 1; side += 2)
                    steel.AddBox(position - direction * 4.2f + across * (side * (width * 0.5f)),
                        new Vector3(0.12f, 1.1f, 3.0f), rotation);
                concrete.AddBox(position + across * (width * 0.5f + 2.4f) + Vector3.up * 1.35f,
                    new Vector3(2.0f, 2.7f, 2.0f), rotation);
                glass.AddBox(position + across * (width * 0.5f + 2.4f) + Vector3.up * 1.9f,
                    new Vector3(1.2f, 0.7f, 0.08f), rotation);
            }
        }

        private Mesh BuildChairMesh(int seats)
        {
            MeshBuilder builder = new MeshBuilder();
            float width = seats > 2 ? 3.8f : 2.4f;
            builder.AddBox(new Vector3(0f, 0f, 0f), new Vector3(width, 0.22f, 1.18f));
            builder.AddBox(new Vector3(0f, 0.12f, 0.04f), new Vector3(width, 0.16f, 0.96f));
            builder.AddBox(new Vector3(0f, 0.64f, -0.48f), new Vector3(width, 0.86f, 0.18f));
            builder.AddBox(new Vector3(0f, 1.11f, -0.48f), new Vector3(width + 0.08f, 0.12f, 0.24f));
            for (int slat = -3; slat <= 3; slat++)
            {
                float x = slat * width / 7f;
                builder.AddBox(new Vector3(x, 0.66f, -0.60f), new Vector3(0.055f, 0.72f, 0.055f));
            }
            builder.AddBox(new Vector3(-width * 0.45f, 0.43f, -0.12f), new Vector3(0.16f, 0.88f, 0.76f));
            builder.AddBox(new Vector3(width * 0.45f, 0.43f, -0.12f), new Vector3(0.16f, 0.88f, 0.76f));
            builder.AddBox(new Vector3(0f, 1.06f, -0.72f), new Vector3(width + 0.02f, 0.1f, 0.12f));
            // Seat dividers and individual footrests.
            int dividers = seats - 1;
            for (int i = 1; i <= dividers; i++)
            {
                float x = -width * 0.5f + width * i / seats;
                builder.AddBox(new Vector3(x, 0.35f, -0.05f), new Vector3(0.08f, 0.55f, 0.8f));
            }
            for (int i = 0; i < seats; i++)
            {
                float x = -width * 0.5f + width * (i + 0.5f) / seats;
                builder.AddBox(new Vector3(x, 0.1f, 0.64f), new Vector3(Mathf.Max(0.1f, width / seats * 0.35f), 0.07f, 0.55f));
            }
            // Safety bar, hanger arm and grip housing.
            builder.AddBox(new Vector3(0f, 0.86f, 0.52f), new Vector3(width + 0.05f, 0.1f, 0.1f));
            for (int side = -1; side <= 1; side += 2)
            {
                builder.AddCylinder(new Vector3(side * width * 0.5f, 0.54f, 0.48f), 0.055f, 0.72f, 10,
                    Quaternion.FromToRotation(Vector3.up, Vector3.forward));
                builder.AddCylinder(new Vector3(side * width * 0.5f, 0.16f, 0.52f), 0.055f, 0.18f, 10,
                    Quaternion.FromToRotation(Vector3.up, Vector3.up));
                builder.AddBox(new Vector3(side * width * 0.5f, 0.46f, 0.82f), new Vector3(0.24f, 0.26f, 0.18f));
            }
            builder.AddCylinder(new Vector3(0f, 0.1f, 0f), 0.12f, 2.2f, 12);
            builder.AddBox(new Vector3(0f, 2.15f, 0f), new Vector3(0.55f, 0.4f, 0.9f));
            builder.AddCylinder(new Vector3(0f, 2.55f, 0f), 0.09f, 0.28f, 12,
                Quaternion.FromToRotation(Vector3.up, Vector3.right));
            for (int hangerBolt = -2; hangerBolt <= 2; hangerBolt++)
                builder.AddCylinder(new Vector3(hangerBolt * 0.12f, 2.18f, -0.56f), 0.025f, 0.035f, 8);
            builder.AddCylinder(new Vector3(0f, 2.0f, -0.55f), 0.07f, 1.0f, 12);
            builder.AddCylinder(new Vector3(0f, 2.42f, 0f), 0.16f, 0.18f, 16,
                Quaternion.FromToRotation(Vector3.up, Vector3.right));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int seat = 0; seat < seats; seat++)
                {
                    float x = -width * 0.5f + width * (seat + 0.5f) / seats;
                    builder.AddCylinder(new Vector3(x, 0.14f, -0.58f), 0.025f, 0.08f, 8);
                    builder.AddBox(new Vector3(x, 0.25f, 0.58f), new Vector3(Mathf.Max(0.08f, width / seats * 0.18f), 0.035f, 0.38f));
                    builder.AddCylinder(new Vector3(x - 0.12f, -0.06f, 0.72f), 0.035f, 0.72f, 8,
                        Quaternion.FromToRotation(Vector3.up, Vector3.forward));
                    builder.AddCylinder(new Vector3(x + 0.12f, -0.06f, 0.72f), 0.035f, 0.72f, 8,
                        Quaternion.FromToRotation(Vector3.up, Vector3.forward));
                }
            }
            return builder.ToMesh(seats > 2 ? "Quad chair" : "Double chair", 60000);
        }

        private Mesh BuildGondolaMesh()
        {
            MeshBuilder builder = new MeshBuilder();
            // Enclosed cabin: floor, roof, glazing band and hanger.
            builder.AddBox(new Vector3(0f, 0f, 0f), new Vector3(2.3f, 0.24f, 2.7f));
            builder.AddBox(new Vector3(0f, 1.7f, 0f), new Vector3(2.3f, 0.28f, 2.7f));
            builder.AddBox(new Vector3(0f, 0.95f, -1.3f), new Vector3(2.2f, 1.5f, 0.12f));
            builder.AddBox(new Vector3(0f, 0.95f, 1.3f), new Vector3(2.2f, 1.5f, 0.12f));
            builder.AddBox(new Vector3(-1.1f, 0.95f, 0f), new Vector3(0.12f, 1.5f, 2.5f));
            builder.AddBox(new Vector3(1.1f, 0.95f, 0f), new Vector3(0.12f, 1.5f, 2.5f));
            builder.AddBox(new Vector3(0f, 1.62f, 1.32f), new Vector3(0.55f, 0.9f, 0.06f));
            builder.AddBox(new Vector3(0f, 1.62f, -1.32f), new Vector3(0.55f, 0.9f, 0.06f));
            // Twin entry doors, handles, glass rails and boarding bumpers.
            for (int side = -1; side <= 1; side += 2)
            {
                builder.AddBox(new Vector3(side * 0.72f, 0.96f, 1.36f), new Vector3(0.62f, 1.38f, 0.075f));
                builder.AddBox(new Vector3(side * 0.72f, 0.96f, 1.42f), new Vector3(0.025f, 1.2f, 0.04f));
                builder.AddCylinder(new Vector3(side * 0.42f, 0.92f, 1.46f), 0.035f, 0.18f, 10,
                    Quaternion.FromToRotation(Vector3.up, Vector3.forward));
                builder.AddCylinder(new Vector3(side * 1.0f, 0.18f, 1.45f), 0.16f, 0.24f, 12,
                    Quaternion.FromToRotation(Vector3.up, Vector3.forward));
            }
            // Roof rain gutters, ventilation hatch and emergency beacon.
            builder.AddBox(new Vector3(0f, 1.88f, 0f), new Vector3(1.72f, 0.16f, 2.42f));
            builder.AddBox(new Vector3(0f, 2.02f, 0f), new Vector3(0.72f, 0.12f, 0.72f));
            builder.AddCylinder(new Vector3(0.86f, 1.95f, 0f), 0.09f, 0.12f, 12,
                Quaternion.FromToRotation(Vector3.up, Vector3.right));
            builder.AddCylinder(new Vector3(-0.86f, 1.95f, 0f), 0.09f, 0.12f, 12,
                Quaternion.FromToRotation(Vector3.up, Vector3.right));
            // Ski racks under the bench line.
            for (int rack = -2; rack <= 2; rack++)
            {
                builder.AddBox(new Vector3(rack * 0.38f, 0.18f, 1.12f), new Vector3(0.055f, 0.28f, 1.22f));
                builder.AddBox(new Vector3(rack * 0.38f, 0.23f, -1.12f), new Vector3(0.055f, 0.28f, 1.22f));
            }
            // Bench seats and ski rack.
            builder.AddBox(new Vector3(0f, 0.44f, -0.55f), new Vector3(1.9f, 0.18f, 0.7f));
            builder.AddBox(new Vector3(0f, 0.44f, 0.55f), new Vector3(1.9f, 0.18f, 0.7f));
            builder.AddBox(new Vector3(0f, 0.75f, 1.4f), new Vector3(1.7f, 1.1f, 0.08f));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int mullion = -2; mullion <= 2; mullion++)
                    builder.AddBox(new Vector3(side * 1.12f, 0.95f, mullion * 0.5f), new Vector3(0.045f, 1.32f, 0.035f));
                builder.AddCylinder(new Vector3(side * 0.96f, 0.08f, 1.08f), 0.035f, 0.24f, 8);
            }
            for (int rib = -3; rib <= 3; rib++)
                builder.AddBox(new Vector3(rib * 0.32f, 1.73f, 0f), new Vector3(0.035f, 0.035f, 2.45f));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int bolt = -2; bolt <= 2; bolt++)
                    builder.AddCylinder(new Vector3(side * 1.16f, 0.95f, bolt * 0.5f), 0.035f, 0.025f, 8,
                        Quaternion.FromToRotation(Vector3.up, Vector3.right));
            }
            builder.AddBox(new Vector3(-0.82f, 1.58f, 1.34f), new Vector3(0.18f, 0.56f, 0.08f));
            builder.AddBox(new Vector3(0.82f, 1.58f, -1.34f), new Vector3(0.18f, 0.56f, 0.08f));
            // Hanger and grip.
            builder.AddCylinder(new Vector3(0f, 1.9f, 0f), 0.1f, 1.4f, 8);
            builder.AddBox(new Vector3(0f, 3.3f, 0f), new Vector3(0.55f, 0.4f, 0.9f));
            builder.AddBox(new Vector3(0f, 3.6f, 0f), new Vector3(0.9f, 0.18f, 0.28f));
            builder.AddCylinder(new Vector3(0f, 3.72f, 0f), 0.1f, 0.22f, 12);
            builder.AddBox(new Vector3(-0.38f, 3.7f, 0f), new Vector3(0.08f, 0.09f, 0.24f));
            builder.AddBox(new Vector3(0.38f, 3.7f, 0f), new Vector3(0.08f, 0.09f, 0.24f));
            return builder.ToMesh("Gondola cabin", 80000);
        }

        private Mesh BuildTBarMesh()
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddBox(new Vector3(0f, 2.2f, 0f), new Vector3(0.5f, 0.35f, 0.8f));
            builder.AddCylinder(new Vector3(0f, 0.55f, 0f), 0.06f, 1.7f, 8);
            builder.AddBox(new Vector3(0f, 2.1f, 0f), new Vector3(2.6f, 0.12f, 0.12f));
            builder.AddBox(new Vector3(-1.25f, 2.0f, 0f), new Vector3(0.16f, 0.3f, 0.16f));
            builder.AddBox(new Vector3(1.25f, 2.0f, 0f), new Vector3(0.16f, 0.3f, 0.16f));
            builder.AddBox(new Vector3(-0.55f, 0.32f, 0.15f), new Vector3(0.7f, 0.08f, 0.5f));
            builder.AddBox(new Vector3(0.55f, 0.32f, 0.15f), new Vector3(0.7f, 0.08f, 0.5f));
            return builder.ToMesh("T-bar", 30000);
        }

        private Mesh CarrierMeshFor(LiftKind kind)
        {
            switch (kind)
            {
                case LiftKind.Drag: return _tbarMesh;
                case LiftKind.Chair2: return _chairMesh;
                case LiftKind.Gondola: return _gondolaMesh;
                default: return _chair4Mesh;
            }
        }

        private Material CarrierMaterialFor(LiftKind kind)
        {
            if (kind == LiftKind.Drag) return _tbarMaterial;
            if (kind == LiftKind.Gondola) return _cabinMaterial;
            return _chairMaterial;
        }

        private Mesh BuildSkierMesh()
        {
            MeshBuilder builder = new MeshBuilder();
            // Skis, bindings and ski tips.
            builder.AddBox(new Vector3(-0.22f, 0.04f, 0.15f), new Vector3(0.12f, 0.05f, 1.75f));
            builder.AddBox(new Vector3(0.22f, 0.04f, 0.15f), new Vector3(0.12f, 0.05f, 1.75f));
            builder.AddBox(new Vector3(-0.22f, 0.11f, -0.05f), new Vector3(0.18f, 0.08f, 0.24f));
            builder.AddBox(new Vector3(0.22f, 0.11f, -0.05f), new Vector3(0.18f, 0.08f, 0.24f));
            // Boots and trousers.
            builder.AddBox(new Vector3(-0.22f, 0.28f, 0f), new Vector3(0.24f, 0.38f, 0.34f));
            builder.AddBox(new Vector3(0.22f, 0.28f, 0f), new Vector3(0.24f, 0.38f, 0.34f));
            builder.AddBox(new Vector3(-0.16f, 0.54f, 0.08f), new Vector3(0.18f, 0.55f, 0.22f));
            builder.AddBox(new Vector3(0.16f, 0.54f, 0.08f), new Vector3(0.18f, 0.55f, 0.22f));
            // Jacket, gloves and bent arms.
            builder.AddBox(new Vector3(0f, 0.82f, 0.05f), new Vector3(0.54f, 0.92f, 0.42f));
            builder.AddBox(new Vector3(-0.38f, 0.82f, 0.18f), new Vector3(0.16f, 0.68f, 0.16f));
            builder.AddBox(new Vector3(0.38f, 0.82f, 0.18f), new Vector3(0.16f, 0.68f, 0.16f));
            builder.AddBox(new Vector3(-0.46f, 0.48f, 0.42f), new Vector3(0.14f, 0.14f, 0.14f));
            builder.AddBox(new Vector3(0.46f, 0.48f, 0.42f), new Vector3(0.14f, 0.14f, 0.14f));
            // Poles and grips.
            builder.AddCylinder(new Vector3(-0.48f, 0.48f, 0.52f), 0.018f, 1.2f, 8);
            builder.AddCylinder(new Vector3(0.48f, 0.48f, 0.52f), 0.018f, 1.2f, 8);
            builder.AddCylinder(new Vector3(-0.48f, 1.08f, 0.52f), 0.05f, 0.08f, 10);
            builder.AddCylinder(new Vector3(0.48f, 1.08f, 0.52f), 0.05f, 0.08f, 10);
            // Helmet, goggles, face opening and backpack.
            builder.AddCylinder(new Vector3(0f, 1.5f, 0.02f), 0.28f, 0.34f, 16);
            builder.AddBox(new Vector3(0f, 1.51f, -0.23f), new Vector3(0.38f, 0.12f, 0.035f));
            builder.AddBox(new Vector3(0f, 1.38f, -0.25f), new Vector3(0.22f, 0.07f, 0.035f));
            builder.AddBox(new Vector3(0f, 0.95f, 0.36f), new Vector3(0.36f, 0.46f, 0.16f));
            builder.AddBox(new Vector3(-0.19f, 1.12f, 0.36f), new Vector3(0.04f, 0.42f, 0.04f));
            builder.AddBox(new Vector3(0.19f, 1.12f, 0.36f), new Vector3(0.04f, 0.42f, 0.04f));
            return builder.ToMesh("Skier", 16000);
        }

        private Mesh BuildChairPassengerMesh()
        {
            MeshBuilder builder = new MeshBuilder();
            // Seated skier on a detachable chair, with skis folded forward.
            builder.AddBox(new Vector3(0f, -0.18f, 0.2f), new Vector3(0.42f, 0.18f, 0.62f));
            builder.AddBox(new Vector3(-0.18f, -0.62f, 0.3f), new Vector3(0.16f, 0.75f, 0.18f));
            builder.AddBox(new Vector3(0.18f, -0.62f, 0.3f), new Vector3(0.16f, 0.75f, 0.18f));
            builder.AddBox(new Vector3(-0.18f, -0.98f, 0.58f), new Vector3(0.24f, 0.12f, 0.62f));
            builder.AddBox(new Vector3(0.18f, -0.98f, 0.58f), new Vector3(0.24f, 0.12f, 0.62f));
            builder.AddBox(new Vector3(0f, 0.28f, 0.05f), new Vector3(0.52f, 0.82f, 0.38f));
            builder.AddBox(new Vector3(-0.38f, 0.15f, 0.2f), new Vector3(0.14f, 0.58f, 0.14f));
            builder.AddBox(new Vector3(0.38f, 0.15f, 0.2f), new Vector3(0.14f, 0.58f, 0.14f));
            builder.AddBox(new Vector3(-0.43f, -0.12f, 0.32f), new Vector3(0.12f, 0.12f, 0.12f));
            builder.AddBox(new Vector3(0.43f, -0.12f, 0.32f), new Vector3(0.12f, 0.12f, 0.12f));
            builder.AddCylinder(new Vector3(0f, 0.82f, 0.02f), 0.27f, 0.32f, 16);
            builder.AddBox(new Vector3(0f, 0.82f, -0.22f), new Vector3(0.38f, 0.11f, 0.035f));
            builder.AddBox(new Vector3(0f, 0.5f, 0.29f), new Vector3(0.34f, 0.38f, 0.14f));
            return builder.ToMesh("Chairlift passenger", 20000);
        }

        private void BuildBaseArea()
        {
            VillageArtKit.Build(_baseRoot);
        }

        // ---- Per-frame updates -----------------------------------------------

        public void SyncResort(ResortSim sim, bool rebuildForest,
            System.Collections.Generic.IReadOnlyList<List<Vector3>> changedPaths = null,
            System.Func<Run, List<Vector3>> pathResolver = null)
        {
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                if (!_runs.ContainsKey(run.Id))
                    AddRun(run, pathResolver != null ? pathResolver(run) : null);
                UpdateRunAppearance(_runs[run.Id]);
            }

            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                if (!_lifts.ContainsKey(lift.Id))
                    AddLift(lift);
                LiftVisual visual;
                if (_lifts.TryGetValue(lift.Id, out visual) && visual.Root != null)
                    visual.Root.SetActive(true);
            }

            for (int i = 0; i < sim.Facilities.Count; i++)
            {
                Facility facility = sim.Facilities[i];
                if (facility != null && !_facilities.ContainsKey(facility.Id))
                    AddFacility(facility);
            }

            // Rebuild when requested even if the caller already added its run;
            // the normal build tool adds the visual first, then calls this method.
            if (rebuildForest && _terrain != null)
                _terrain.ScatterTrees(_paths, changedPaths);
            if (_networkOverlayEnabled)
                RebuildResortNetworkOverlay(sim);
            if (_analysisOverlay == MapOverlay.GuestFlow || _analysisOverlay == MapOverlay.SnowSurface
                || _analysisOverlay == MapOverlay.BuildRisk)
                RebuildAnalysisOverlay(sim);
            if (_snowCoverageRoot != null)
                SetSnowCoverageOverlay(true, sim);
        }

        /// <summary>Adds a guest-service building on a village-edge lot beside the base area.</summary>
        public void AddFacility(Facility facility)
        {
            if (facility == null || _facilities.ContainsKey(facility.Id) || _facilityRoot == null)
                return;
            FacilitySpec spec = FacilitySpec.Get(facility.Kind);
            Vector3[] lots =
            {
                new Vector3(78f, 0f, 172f), new Vector3(96f, 0f, 190f), new Vector3(-80f, 0f, 188f),
                new Vector3(82f, 0f, 216f), new Vector3(-94f, 0f, 206f), new Vector3(104f, 0f, 172f),
                new Vector3(-62f, 0f, 224f)
            };
            Vector3 lot = lots[Mathf.Abs((int)facility.Kind) % lots.Length];
            float shift = AlpineTerrain.ActiveProfile == MountainProfile.WhistlerBlackcomb ? 86f : 0f;
            float x = lot.x;
            float z = lot.z + shift;
            float y = AlpineTerrain.SampleHeight(x, z);

            float width, height, depth;
            Color wall;
            switch (facility.Kind)
            {
                case FacilityKind.Restaurant: width = 9f; height = 4.2f; depth = 7f; wall = new Color(0.58f, 0.34f, 0.19f); break;
                case FacilityKind.RentalShop: width = 7f; height = 3.2f; depth = 6f; wall = new Color(0.33f, 0.46f, 0.6f); break;
                case FacilityKind.BaseLodge: width = 12f; height = 5.2f; depth = 8f; wall = new Color(0.45f, 0.28f, 0.16f); break;
                case FacilityKind.TerrainPark: width = 8f; height = 2.6f; depth = 6f; wall = new Color(0.78f, 0.36f, 0.2f); break;
                case FacilityKind.Hotel: width = 13f; height = 8.5f; depth = 9f; wall = new Color(0.62f, 0.55f, 0.48f); break;
                case FacilityKind.IceRink: width = 11f; height = 4.2f; depth = 8.5f; wall = new Color(0.4f, 0.62f, 0.8f); break;
                default: width = 10f; height = 4.8f; depth = 8f; wall = new Color(0.48f, 0.55f, 0.58f); break;
            }

            GameObject root = new GameObject(spec.Name + " " + facility.Id);
            root.transform.SetParent(_facilityRoot, false);
            root.transform.position = new Vector3(x, y, z);

            MeshBuilder walls = new MeshBuilder();
            walls.AddBox(new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth));
            MeshKit.Create("Walls", walls.ToMesh(spec.Name + " walls", 12000), MeshKit.Lit(wall, 0.08f), root.transform);
            MeshBuilder roof = new MeshBuilder();
            roof.AddBox(new Vector3(0f, height + 0.32f, 0f), new Vector3(width + 1.2f, 0.5f, depth + 1.2f));
            roof.AddBox(new Vector3(0f, height + 0.72f, 0f), new Vector3(width * 0.72f, 0.32f, depth + 1.4f));
            MeshKit.Create("Snow roof", roof.ToMesh(spec.Name + " roof", 12000), MeshKit.Lit(new Color(0.93f, 0.96f, 1f), 0.2f), root.transform);
            MeshBuilder trim = new MeshBuilder();
            trim.AddBox(new Vector3(0f, height * 0.62f, depth * 0.5f + 0.06f), new Vector3(width * 0.72f, 0.9f, 0.12f));
            trim.AddBox(new Vector3(width * 0.5f + 0.06f, height * 0.6f, 0f), new Vector3(0.12f, 0.8f, depth * 0.66f));
            MeshKit.Create("Sign", trim.ToMesh(spec.Name + " sign", 6000), MeshKit.Lit(new Color(0.96f, 0.68f, 0.25f), 0.3f), root.transform);
            if (facility.Kind == FacilityKind.IceRink)
            {
                MeshBuilder rink = new MeshBuilder();
                rink.AddBox(new Vector3(0f, 0.14f, depth * 0.5f + 4.4f), new Vector3(width * 0.86f, 0.2f, 7f));
                MeshKit.Create("Rink ice", rink.ToMesh(spec.Name + " rink ice", 6000),
                    MeshKit.Lit(new Color(0.55f, 0.78f, 0.92f), 0.35f), root.transform);
            }
            _facilities[facility.Id] = root;
        }

        private void UpdateRunAppearance(RunVisual visual)
        {
            if (visual == null || visual.Ribbon == null)
                return;
            Run run = visual.Run;
            Color colour = SurfaceColour(run.Surface);
            if (!run.IsOpen)
                colour = new Color(0.5f, 0.53f, 0.58f, 1f);
            else if (!run.Served)
                colour = Color.Lerp(colour, new Color(0.63f, 0.67f, 0.74f, 1f), 0.55f);
            Color summerGround = new Color(0.35f, 0.31f, 0.22f, 1f);
            // The season starts on a thin natural base. An open, groomed piste is still
            // snow, not 85% summer dirt, so keep its surface colour legible while the
            // surrounding terrain tells the seasonal story.
            float surfaceCoverage = run.IsOpen ? Mathf.Max(_snowCoverage, 0.88f) : _snowCoverage;
            colour = Color.Lerp(summerGround, colour, surfaceCoverage);

            visual.Ribbon.sharedMaterial = RibbonMaterial(run.Surface);
            _runBlock.SetColor("_BaseColor", colour);
            _runBlock.SetColor("_Color", colour);
            visual.Ribbon.SetPropertyBlock(_runBlock);
        }

        private Material RibbonMaterial(SnowSurface surface)
        {
            switch (surface)
            {
                case SnowSurface.Powder: return _ribbonPowder;
                case SnowSurface.Ice: return _ribbonIce;
                case SnowSurface.Packed: return _ribbonPacked;
                default: return _ribbonMaterial;
            }
        }

        private static Color SurfaceColour(SnowSurface surface)
        {
            switch (surface)
            {
                case SnowSurface.Powder: return new Color(0.97f, 0.985f, 1f, 1f);
                case SnowSurface.Ice: return new Color(0.58f, 0.7f, 0.84f, 1f);
                case SnowSurface.Packed: return new Color(0.76f, 0.82f, 0.91f, 1f);
                default: return new Color(0.84f, 0.9f, 1f, 1f);
            }
        }

        /// <summary>Nearest piste under a world position, used by skier tracks.</summary>
        public RunVisual FindRunAt(float x, float z)
        {
            RunVisual best = null;
            float bestDistance = float.MaxValue;
            foreach (KeyValuePair<int, RunVisual> pair in _runs)
            {
                RunVisual visual = pair.Value;
                if (visual.Path == null)
                    continue;
                float limit = visual.Width * 0.5f + 4f;
                // Cheap broadphase before walking every sampled segment.
                if (x < visual.MinX - limit || x > visual.MaxX + limit ||
                    z < visual.MinZ - limit || z > visual.MaxZ + limit)
                    continue;
                for (int i = 0; i < visual.Path.Count - 1; i++)
                {
                    Vector3 a = visual.Path[i];
                    Vector3 b = visual.Path[i + 1];
                    Vector2 p = new Vector2(x, z);
                    Vector2 start = new Vector2(a.x, a.z);
                    Vector2 end = new Vector2(b.x, b.z);
                    Vector2 segment = end - start;
                    float t = segment.sqrMagnitude < 0.001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - start, segment) / segment.sqrMagnitude);
                    float distance = Vector2.Distance(p, start + segment * t);
                    if (distance < limit && distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = visual;
                    }
                }
            }
            return best;
        }

        public SnowSurface SurfaceAt(float x, float z)
        {
            RunVisual run = FindRunAt(x, z);
            return run != null ? run.Run.Surface : SnowSurface.Powder;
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

            _snowCannonTimer -= delta;
            if (_snowCannonTimer <= 0f)
            {
                _snowCannonTimer = 0.25f;
                UpdateSnowCannons(sim);
            }

            _groomerTimer -= delta;
            if (_groomerTimer <= 0f)
            {
                _groomerTimer = 0.1f;
                UpdateGroomers(_groomerTimer, sim);
            }
        }

        private void UpdateGroomers(float delta, ResortSim sim)
        {
            if (_groomerParent == null)
            {
                Transform foundParent = transform.Find("Snow groomers");
                if (foundParent == null)
                {
                    GameObject group = new GameObject("Snow groomers");
                    group.transform.SetParent(transform, false);
                    foundParent = group.transform;
                }
                _groomerParent = foundParent;
            }
            Transform parent = _groomerParent;

            int groomerLimit = GraphicsPresetForCrowd() == 24 ? 3 : GraphicsPresetForCrowd() == 42 ? 6 : 8;
            int desired = Mathf.Clamp(sim.GroomerUnits, 1, groomerLimit);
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

            _groomerRunScratch.Clear();
            foreach (KeyValuePair<int, RunVisual> pair in _runs)
                _groomerRunScratch.Add(pair.Value);
            List<RunVisual> routes = _groomerRunScratch;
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
                AppendGroomTrack(cat, position);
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

            GameObject trackObject = new GameObject("Fresh groom track");
            trackObject.transform.SetParent(parent, false);
            LineRenderer track = trackObject.AddComponent<LineRenderer>();
            track.positionCount = 0;
            track.useWorldSpace = true;
            track.loop = false;
            track.startWidth = 4.8f;
            track.endWidth = 4.8f;
            track.numCornerVertices = 4;
            track.numCapVertices = 4;
            track.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            track.receiveShadows = false;
            track.sharedMaterial = _ribbonMaterial;

            return new SnowcatVisual { Root = root.transform, GroomTrack = track, Progress = index * 0.21f };
        }

        private static void AppendGroomTrack(SnowcatVisual cat, Vector3 position)
        {
            if (cat.GroomTrack == null)
                return;

            position.y = AlpineTerrain.SampleHeight(position.x, position.z) + 0.075f;
            if (cat.GroomPoints.Count > 0)
            {
                Vector3 last = cat.GroomPoints[cat.GroomPoints.Count - 1];
                Vector3 flatDelta = position - last;
                flatDelta.y = 0f;
                if (flatDelta.sqrMagnitude < 1.44f)
                    return;
            }

            cat.GroomPoints.Add(position);
            const int maxPoints = 320;
            if (cat.GroomPoints.Count > maxPoints)
                cat.GroomPoints.RemoveAt(0);

            cat.GroomTrack.positionCount = cat.GroomPoints.Count;
            for (int i = 0; i < cat.GroomPoints.Count; i++)
                cat.GroomTrack.SetPosition(i, cat.GroomPoints[i]);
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
                if (visual.StatusBeaconRenderer != null)
                {
                    Color colour = visual.Cannon.IsOperating ? new Color(0.2f, 0.88f, 0.38f)
                        : visual.Cannon.SnowStockCm > 0.01 ? new Color(1f, 0.76f, 0.18f)
                        : new Color(0.7f, 0.24f, 0.16f);
                    SetBeaconColour(visual.StatusBeaconRenderer, colour);
                }
                if (visual.SnowPile != null)
                {
                    double maxStock = SnowGunSpec.Get(visual.Cannon.Type).MaxSnowStockCm;
                    float stock = Mathf.Clamp01((float)(visual.Cannon.SnowStockCm / maxStock));
                    bool pileVisible = stock > 0.01f;
                    if (visual.SnowPile.gameObject.activeSelf != pileVisible)
                        visual.SnowPile.gameObject.SetActive(pileVisible);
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
            float worldToMeters = LiftAlignment.WorldToMeters;
            Camera camera = Camera.main;
            bool hasCamera = camera != null;
            Vector3 cameraPosition = hasCamera ? camera.transform.position : Vector3.zero;
            foreach (KeyValuePair<int, LiftVisual> pair in _lifts)
            {
                LiftVisual visual = pair.Value;
                Lift lift = visual.Lift;
                if (visual.Chairs.Count == 0 || visual.Cable.Count < 2)
                    continue;

                UpdateCarrierVisibility(visual, cameraPosition, hasCamera);

                bool moving = lift.IsOpen && !lift.WindHold;
                float speed = (float)(lift.LineSpeedMps / Mathf.Max(1f, worldToMeters)) * 0.85f;
                if (visual.StatusBeaconRenderer != null)
                {
                    Color beaconColour = !lift.IsOpen ? new Color(0.9f, 0.24f, 0.12f)
                        : lift.WindHold ? new Color(1f, 0.52f, 0.12f)
                        : lift.ServiceDue ? new Color(1f, 0.78f, 0.18f)
                        : new Color(0.2f, 0.85f, 0.35f);
                    SetBeaconColour(visual.StatusBeaconRenderer, beaconColour);
                }
                if (visual.Windsock != null)
                {
                    visual.WindsockYaw = Mathf.Repeat(visual.WindsockYaw + delta * (lift.WindHold ? 5f : 24f), 360f);
                    visual.Windsock.localRotation = Quaternion.Euler(0f, visual.WindsockYaw, lift.WindHold ? 28f : 8f);
                }
                if (moving)
                    visual.ChairPhase = Mathf.Repeat(visual.ChairPhase + delta * speed / Mathf.Max(1f, visual.TotalLength), 1f);

                Vector3 lineFlat = new Vector3(lift.TopX - lift.BaseX, 0f, lift.TopZ - lift.BaseZ);
                if (lineFlat.sqrMagnitude < 0.001f)
                    lineFlat = Vector3.forward;
                lineFlat.Normalize();
                float spacing = 1f / visual.Chairs.Count;
                // Align each carrier's grip housing with the haul rope.
                float seatDrop = visual.IsSurfaceTow ? 2.18f : visual.IsGondola ? 3.55f : 2.15f;

                for (int i = 0; i < visual.Chairs.Count; i++)
                {
                    float phase = Mathf.Repeat(visual.ChairPhase + i * spacing, 1f);
                    bool goingUp = phase < 0.5f;
                    float t = goingUp ? phase * 2f : (1f - phase) * 2f;
                    float lateral = visual.IsSurfaceTow ? (goingUp ? 0.55f : -0.55f) : goingUp ? 1.8f : -1.8f;
                    Vector3 point = SampleLiftCable(visual, t, lateral);
                    Transform chair = visual.Chairs[i];
                    chair.position = point - Vector3.up * seatDrop;
                    float sway = Mathf.Sin(Time.time * (lift.WindHold ? 2.4f : 1.2f) + i * 0.7f) *
                        (lift.WindHold ? 4.5f : moving ? 1.4f : 0.3f);
                    chair.rotation = Quaternion.LookRotation(goingUp ? lineFlat : -lineFlat, Vector3.up) *
                        Quaternion.Euler(0f, 0f, visual.IsSurfaceTow ? 0f : sway);
                }
            }
        }

        private static void UpdateCarrierVisibility(LiftVisual visual, Vector3 cameraPosition, bool hasCamera)
        {
            // Chairs, cabins and seated passengers are too small to read on a distant
            // overview and cost one draw call each; show them only near the camera.
            bool showCarriers = visual.CarriersShown;
            bool showPassengers = visual.PassengersShown;
            if (hasCamera)
            {
                Vector3 segment = visual.TopWorld - visual.BaseWorld;
                float lengthSq = segment.sqrMagnitude;
                float t = lengthSq > 0.001f
                    ? Mathf.Clamp01(Vector3.Dot(cameraPosition - visual.BaseWorld, segment) / lengthSq)
                    : 0f;
                float distanceSq = (cameraPosition - (visual.BaseWorld + segment * t)).sqrMagnitude;
                float carrierRange = visual.CarriersShown ? CarrierVisibleDistance : CarrierVisibleDistance - VisibilityHysteresis;
                showCarriers = distanceSq <= carrierRange * carrierRange;
                float passengerRange = visual.PassengersShown ? PassengerVisibleDistance : PassengerVisibleDistance - VisibilityHysteresis;
                showPassengers = showCarriers && distanceSq <= passengerRange * passengerRange;
            }
            if (showCarriers != visual.CarriersShown)
            {
                visual.CarriersShown = showCarriers;
                for (int c = 0; c < visual.Chairs.Count; c++)
                    if (visual.Chairs[c] != null)
                        visual.Chairs[c].gameObject.SetActive(showCarriers);
            }
            if (showPassengers != visual.PassengersShown)
            {
                visual.PassengersShown = showPassengers;
                for (int p = 0; p < visual.Passengers.Count; p++)
                    if (visual.Passengers[p] != null)
                        visual.Passengers[p].SetActive(showPassengers);
            }
        }

        private void SetBeaconColour(Renderer beacon, Color colour)
        {
            if (beacon == null)
                return;
            _beaconBlock.SetColor("_BaseColor", colour);
            _beaconBlock.SetColor("_Color", colour);
            beacon.SetPropertyBlock(_beaconBlock);
        }

        public Vector3 SampleCable(LiftVisual visual, float t, float lateral)
        {
            return SampleLiftCable(visual, Mathf.Clamp01(t), lateral);
        }

        private void UpdateCrowd(float delta, ResortSim sim)
        {
            int maxCrowd = GraphicsPresetForCrowd();
            int desired = Mathf.Clamp(Mathf.RoundToInt((float)sim.Last.Guests / 4f), 0, maxCrowd);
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
                if (agent.Leash != null)
                {
                    Vector3 parentPoint = agent.LeashTarget != null
                        ? agent.LeashTarget.position + Vector3.up * 1.15f
                        : agent.Transform.position + Vector3.up;
                    Vector3 childPoint = agent.Transform.position + Vector3.up * 0.9f;
                    agent.Leash.SetPosition(0, parentPoint);
                    agent.Leash.SetPosition(1, Vector3.Lerp(parentPoint, childPoint, 0.55f) + Vector3.up * 0.18f);
                    agent.Leash.SetPosition(2, childPoint);
                }
            }
        }

        private static int GraphicsPresetForCrowd()
        {
            int preset = Mathf.Clamp(PlayerPrefs.GetInt("GlacierRidge.GraphicsPreset", 1), 0, 2);
            return preset == 0 ? 24 : preset == 1 ? 42 : 56;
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
            GameObject agentObject = AcquireSkierObject(style, chosen.Run.Surface);
            SkierAgent agent = new SkierAgent
            {
                Transform = agentObject.transform,
                Run = chosen,
                State = 0,
                Progress = (float)_random.NextDouble() * 0.8f,
                Speed = Mathf.Lerp(24f, 38f, (float)chosen.Run.Difficulty) * (0.85f + (float)_random.NextDouble() * 0.3f),
                Lane = (float)(_random.NextDouble() - 0.5) * chosen.Width * 0.55f,
                Style = style,
                Tracks = agentObject.GetComponent<SkiTracks>()
            };
            agent.Transform.localScale = style == 1 ? new Vector3(0.82f, 0.82f, 0.82f)
                : style == 4 ? new Vector3(1.12f, 1.08f, 1.12f) : Vector3.one;
            agent.Transform.position = SampleRun(chosen, agent.Progress, agent.Lane);
            agent.Transform.rotation = Quaternion.Euler(0f, _random.Next(360), 0f);
            _agents.Add(agent);
            return true;
        }

        private GameObject AcquireSkierObject(int style, SnowSurface surface)
        {
            return AcquireSkierObject(style, 0, 0, surface);
        }

        private GameObject AcquireSkierObject(int style, int seed, int role, SnowSurface surface)
        {
            while (_skierPool.Count > 0)
            {
                GameObject pooled = _skierPool.Pop();
                if (pooled == null)
                    continue;
                pooled.SetActive(true);
                pooled.GetComponent<MeshRenderer>().sharedMaterial = _jackets[style % _jackets.Length];
                SkiTracks pooledTracks = pooled.GetComponent<SkiTracks>();
                if (pooledTracks != null)
                    pooledTracks.Configure(surface);
                return pooled;
            }

            GameObject created = MeshKit.Create("Skier", _skierMesh, _jackets[style % _jackets.Length], _crowdRoot);
            created.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SkiTracks tracks = SkiTracks.Attach(created, -0.34f);
            if (tracks != null)
                tracks.Configure(surface);
            return created;
        }

        private void ConfigureSkierLook(GameObject skier, int style, int seed, int role)
        {
            Transform oldLook = skier.transform.Find("Skier look");
            if (oldLook != null)
                return;

            System.Random lookRandom = new System.Random(seed);
            GameObject look = new GameObject("Skier look");
            look.transform.SetParent(skier.transform, false);

            Color[] helmetColors =
            {
                new Color(0.98f, 0.74f, 0.12f), new Color(0.12f, 0.42f, 0.86f),
                new Color(0.9f, 0.22f, 0.26f), new Color(0.18f, 0.78f, 0.58f),
                new Color(0.82f, 0.82f, 0.86f), new Color(0.18f, 0.18f, 0.22f)
            };
            Material helmet = MeshKit.Lit(helmetColors[lookRandom.Next(helmetColors.Length)], 0.52f, 0.12f);
            Material goggles = MeshKit.Lit(new Color(0.035f, 0.075f, 0.12f), 0.82f, 0.08f);

            AddSkierPrimitive(look.transform, PrimitiveType.Sphere, new Vector3(0f, 1.69f, 0f),
                new Vector3(0.32f, 0.16f, 0.31f), helmet);
            AddSkierPrimitive(look.transform, PrimitiveType.Cube, new Vector3(0f, 1.61f, -0.265f),
                new Vector3(0.38f, 0.09f, 0.025f), goggles);

            if (lookRandom.Next(4) != 0)
            {
                Color packColor = _jackets[(style + 3) % _jackets.Length].color;
                AddSkierPrimitive(look.transform, PrimitiveType.Cube, new Vector3(0f, 0.92f, 0.37f),
                    new Vector3(0.34f, 0.42f, 0.14f), MeshKit.Lit(packColor, 0.16f));
                for (int strap = -1; strap <= 1; strap += 2)
                    AddSkierPrimitive(look.transform, PrimitiveType.Cube, new Vector3(strap * 0.18f, 1.04f, 0.36f),
                        new Vector3(0.035f, 0.38f, 0.025f), MeshKit.Lit(new Color(0.12f, 0.12f, 0.13f), 0.3f));
            }

            if (lookRandom.Next(3) != 0)
            {
                Material pole = MeshKit.Lit(new Color(0.42f, 0.48f, 0.52f), 0.58f, 0.72f);
                for (int side = -1; side <= 1; side += 2)
                {
                    AddSkierPrimitive(look.transform, PrimitiveType.Cylinder, new Vector3(side * 0.48f, 0.72f, 0.48f),
                        new Vector3(0.018f, 0.68f, 0.018f), pole);
                    AddSkierPrimitive(look.transform, PrimitiveType.Sphere, new Vector3(side * 0.48f, 0.35f, 0.48f),
                        new Vector3(0.08f, 0.025f, 0.08f), pole);
                }
            }

            if (role > 0)
            {
                AddSkierPrimitive(look.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.58f, 0.36f),
                    new Vector3(0.11f, 0.035f, 0.11f), helmet);
                AddSkierPrimitive(look.transform, PrimitiveType.Cube, new Vector3(0f, 0.62f, 0.38f),
                    new Vector3(0.04f, 0.16f, 0.04f), goggles);
            }
        }

        private static void AddSkierPrimitive(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = "Skier gear";
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        private LineRenderer CreateSkiTrack(Vector3 startPosition)
        {
            GameObject trackObject = new GameObject("Packed skier track");
            trackObject.transform.SetParent(_crowdRoot, false);
            LineRenderer track = trackObject.AddComponent<LineRenderer>();
            track.positionCount = 0;
            track.useWorldSpace = true;
            track.loop = false;
            track.startWidth = 1.1f;
            track.endWidth = 1.1f;
            track.numCornerVertices = 3;
            track.numCapVertices = 3;
            track.sharedMaterial = _packedSnowMaterial;
            track.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            track.receiveShadows = false;
            return track;
        }

        private LineRenderer CreateSkiLeash(Transform child)
        {
            GameObject leashObject = new GameObject("Child ski leash");
            leashObject.transform.SetParent(_crowdRoot, false);
            LineRenderer line = leashObject.AddComponent<LineRenderer>();
            line.positionCount = 3;
            line.useWorldSpace = true;
            line.widthMultiplier = 1f;
            line.startWidth = 0.035f;
            line.endWidth = 0.025f;
            line.numCapVertices = 4;
            line.sharedMaterial = MeshKit.Unlit(new Color(0.98f, 0.48f, 0.12f, 0.9f));
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        private void ReturnAgentToPool(SkierAgent agent)
        {
            if (agent == null || agent.Transform == null)
                return;
            if (agent.Leash != null)
            {
                Destroy(agent.Leash.gameObject);
                agent.Leash = null;
            }
            if (agent.SkiTrack != null)
            {
                Destroy(agent.SkiTrack.gameObject);
                agent.SkiTrack = null;
            }
            agent.SkiTrackPoints.Clear();
            agent.LeashTarget = null;
            GameObject skier = agent.Transform.gameObject;
            SkiTracks tracks = skier.GetComponent<SkiTracks>();
            if (tracks != null)
                tracks.Clear();
            skier.SetActive(false);
            skier.transform.SetParent(_crowdRoot, false);
            skier.transform.localPosition = Vector3.zero;
            skier.transform.localRotation = Quaternion.identity;
            _skierPool.Push(skier);
        }

        private static void AppendSkierTrack(SkierAgent agent, Vector3 position)
        {
            if (agent == null || agent.SkiTrack == null)
                return;

            position.y = AlpineTerrain.SampleHeight(position.x, position.z) + 0.095f;
            if (agent.SkiTrackPoints.Count > 0)
            {
                Vector3 last = agent.SkiTrackPoints[agent.SkiTrackPoints.Count - 1];
                Vector3 flatDelta = position - last;
                flatDelta.y = 0f;
                if (flatDelta.sqrMagnitude < 0.36f)
                    return;
            }

            agent.SkiTrackPoints.Add(position);
            if (agent.SkiTrackPoints.Count > 180)
                agent.SkiTrackPoints.RemoveAt(0);

            agent.SkiTrack.positionCount = agent.SkiTrackPoints.Count;
            for (int i = 0; i < agent.SkiTrackPoints.Count; i++)
                agent.SkiTrack.SetPosition(i, agent.SkiTrackPoints[i]);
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
            // The current piste can change surface while the agent is skiing it.
            if (agent.Run != null && agent.Tracks != null && agent.Tracks.Surface != agent.Run.Run.Surface)
                ConfigureAgentTracks(agent, agent.Run.Run.Surface);

            if (agent.State == 0)
            {
                float pathLength = Mathf.Max(1f, agent.Run.Path != null ? agent.Run.Path.Count * 20f : 400f);
                agent.Progress += delta * agent.Speed / pathLength;
                Vector3 next = SampleRun(agent.Run, Mathf.Clamp01(agent.Progress), agent.Lane);
                Vector3 move = next - agent.Transform.position;
                ApplyMovement(agent, move);
                AppendSkierTrack(agent, next);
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
                    ConfigureAgentTracks(agent, agent.Run.Run.Surface);
                }
                Vector3 point = SampleCable(agent.Lift, Mathf.Clamp01(agent.Progress), 0.9f) - Vector3.up * 3.1f;
                agent.Transform.position = point;
            }
        }

        private static void ConfigureAgentTracks(SkierAgent agent, SnowSurface surface)
        {
            if (agent.Tracks != null)
                agent.Tracks.Configure(surface);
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
