using System.Collections.Generic;
using AlpineResort.Graphics;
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
    }

    /// <summary>Creates every visible object for the resort and animates the guest traffic.</summary>
    public sealed class ResortVisuals : MonoBehaviour
    {
        private AlpineTerrain _terrain;
        private Transform _runRoot;
        private Transform _liftRoot;
        private Transform _crowdRoot;
        private Transform _baseRoot;
        private Transform _facilityRoot;

        private readonly Dictionary<int, RunVisual> _runs = new Dictionary<int, RunVisual>();
        private readonly Dictionary<int, LiftVisual> _lifts = new Dictionary<int, LiftVisual>();
        private readonly List<SkierAgent> _agents = new List<SkierAgent>();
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
        private Material _woodMaterial;
        private Material _roofMaterial;
        private Material _glassMaterial;
        private Material _concreteMaterial;
        private Material _snowGunMaterial;
        private Material[] _jackets;
        private Mesh _skierMesh;
        private Mesh _snowCannonMesh;
        private readonly List<GameObject> _snowCannonRoots = new List<GameObject>();
        private readonly Dictionary<int, GameObject> _facilityById = new Dictionary<int, GameObject>();
        private readonly List<MeshRenderer> _facilityWindows = new List<MeshRenderer>();
        private readonly List<GameObject> _pisteLights = new List<GameObject>();
        private readonly List<GameObject> _villageLights = new List<GameObject>();
        private readonly List<GameObject> _pisteGlows = new List<GameObject>();
        private VillageDetails _village;
        private bool _snowmakingOn = true;
        private bool _nightOn;
        private bool _litPistes;
        private float _crowdTimer;
        private Material _lampMaterial;
        private Material _glassNight;
        private MeshRenderer _baseWindows;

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
            SkiKicker.Clear();
            _runRoot = new GameObject("Runs").transform;
            _runRoot.SetParent(transform, false);
            _liftRoot = new GameObject("Lifts").transform;
            _liftRoot.SetParent(transform, false);
            _crowdRoot = new GameObject("Skiers").transform;
            _crowdRoot.SetParent(transform, false);
            _baseRoot = new GameObject("Base area").transform;
            _baseRoot.SetParent(transform, false);
            _facilityRoot = new GameObject("Facilities").transform;
            _facilityRoot.SetParent(transform, false);

            // Groomed snow reads cooler and slightly deeper than untouched powder, which is what makes pistes legible from above.
            Texture2D corduroy = MeshKit.StripeTexture("Corduroy", new Color(0.7f, 0.79f, 0.93f), new Color(0.86f, 0.92f, 1f), 64, 14, 5);
            // Groomed snow is glossy: a normal map along the corduroy plus real specular is what makes
            // a piste catch the light and separate from the untouched powder beside it.
            _ribbonMaterial = GraphicsKit.Pbr(corduroy, GraphicsKit.NoiseNormal(256, 31, 1.1f, 12f),
                new Color(1f, 1f, 1f), 0.45f, 0f, new Vector2(3f, 3f), "piste ribbon", new Vector2(1f, 12f));
            _postGreen = MeshKit.Unlit(new Color(0.18f, 0.75f, 0.33f));
            _postBlue = MeshKit.Unlit(new Color(0.2f, 0.45f, 0.95f));
            _postBlack = MeshKit.Unlit(new Color(0.09f, 0.09f, 0.11f));
            _postDouble = MeshKit.Unlit(new Color(0.55f, 0.1f, 0.12f));
            _towerMaterial = MeshKit.Lit(new Color(0.42f, 0.45f, 0.5f), 0.45f, 0.55f);
            _chairMaterial = MeshKit.Lit(new Color(0.82f, 0.17f, 0.2f), 0.35f, 0.15f);
            _cableMaterial = MeshKit.Unlit(new Color(0.22f, 0.24f, 0.27f));
            _pisteEdgeMaterial = MeshKit.Unlit(new Color(0.18f, 0.25f, 0.36f));
            _woodMaterial = MeshKit.Lit(new Color(0.36f, 0.24f, 0.16f), 0.05f);
            _roofMaterial = MeshKit.Lit(new Color(0.24f, 0.11f, 0.1f), 0.08f);
            _glassMaterial = MeshKit.Lit(new Color(0.3f, 0.45f, 0.55f), 0.75f, 0.1f);
            _concreteMaterial = MeshKit.Lit(new Color(0.4f, 0.41f, 0.43f), 0.05f);
            _snowGunMaterial = MeshKit.Lit(new Color(0.9f, 0.92f, 0.96f), 0.4f, 0.15f);
            _lampMaterial = MeshKit.Unlit(new Color(1f, 0.9f, 0.62f));
            _glassNight = MeshKit.Unlit(new Color(1f, 0.84f, 0.5f));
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
            BuildBaseArea();

            // Everything that dresses the base area: car park, vehicles, lamps, terracing and signs.
            _village = _baseRoot.gameObject.AddComponent<VillageDetails>();
            _village.Build();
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
            length = 0f;
            for (int i = 1; i < path.Count; i++)
                length += Vector3.Distance(path[i - 1], path[i]);
            // Endpoints can be given in either order (lift tools are placed base-first), so drop is absolute.
            vertical = Mathf.Abs(path[0].y - path[path.Count - 1].y);
            Vector3 flat = path[path.Count - 1] - path[0];
            flat.y = 0f;
            steepness = flat.magnitude < 0.5f ? 0f : Mathf.Atan2(vertical, flat.magnitude) * Mathf.Rad2Deg;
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
                Width = Mathf.Lerp(34f, 22f, (float)run.Difficulty)
            };
            visual.Root = new GameObject("Run " + run.Name);
            visual.Root.transform.SetParent(_runRoot, false);

            Mesh ribbon = BuildRibbon(path, visual.Width);
            GameObject ribbonObject = MeshKit.Create("Ribbon", ribbon, _ribbonMaterial, visual.Root.transform);
            visual.Ribbon = ribbonObject.GetComponent<MeshRenderer>();

            Mesh edges = BuildEdgeStrips(path, visual.Width);
            GameObject edgeObject = MeshKit.Create("Piste edges", edges, _pisteEdgeMaterial, visual.Root.transform);
            edgeObject.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Mesh posts = BuildPosts(path, visual.Width);
            Material postMaterial = PostMaterial(run.DifficultyLabel);
            GameObject postObject = MeshKit.Create("Markers", posts, postMaterial, visual.Root.transform);
            postObject.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _runs[run.Id] = visual;
            _paths.Add(path);
            UpdateRunAppearance(visual);
            BuildSnowCannons(visual);
            BuildRunLamps(visual);

            GameObject glows;
            PisteDetails.Build(visual, visual.Root.transform, out glows);
            if (glows != null)
                _pisteGlows.Add(glows);
        }

        /// <summary>Lamp posts down one edge of the piste. Switched on at night once night skiing is owned.</summary>
        private void BuildRunLamps(RunVisual visual)
        {
            MeshBuilder posts = new MeshBuilder();
            MeshBuilder heads = new MeshBuilder();
            float[] fractions = { 0.18f, 0.38f, 0.58f, 0.78f };
            for (int i = 0; i < fractions.Length; i++)
            {
                int index = Mathf.Clamp(Mathf.RoundToInt(fractions[i] * (visual.Path.Count - 1)), 1, visual.Path.Count - 1);
                Vector3 point = visual.Path[index];
                Vector3 forward = visual.Path[index] - visual.Path[index - 1];
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.01f)
                    continue;
                forward.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, forward) * (visual.Width * 0.5f + 3.4f) * (i % 2 == 0 ? 1f : -1f);
                Vector3 foot = point + side;
                foot.y = AlpineTerrain.SampleHeight(foot.x, foot.z);
                posts.AddCylinder(foot, 0.24f, 9.5f, 6);
                posts.AddBox(foot + Vector3.up * 9.4f, new Vector3(2.6f, 0.34f, 0.75f));
                heads.AddBox(foot + Vector3.up * 9.0f, new Vector3(1.35f, 0.26f, 0.5f));
            }
            if (posts.Triangles.Count == 0)
                return;

            GameObject lamps = new GameObject("Piste lights");
            lamps.transform.SetParent(visual.Root.transform, false);
            MeshKit.Create("Lamp posts", posts.ToMesh("Lamp posts"), _towerMaterial, lamps.transform);
            MeshKit.Create("Lamp heads", heads.ToMesh("Lamp heads"), _lampMaterial, lamps.transform);
            lamps.SetActive(_nightOn);
            _pisteLights.Add(lamps);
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

            BuildCable(visual, basePosition, topPosition);
            BuildTowers(visual, basePosition, topPosition);
            BuildStations(visual, basePosition, topPosition);
            BuildStationLights(visual, basePosition, topPosition);

            Mesh chairMesh = LiftDetails.ChairMesh(lift.Kind);
            Mesh passengerMesh = LiftDetails.PassengerMesh(true);
            for (int i = 0; i < 8; i++)
            {
                GameObject chair = MeshKit.Create("Chair", chairMesh, _chairMaterial, visual.Root.transform);
                visual.Chairs.Add(chair.transform);
                // Two thirds of the chairs carry somebody, which makes the lift line feel busy.
                if (lift.Kind != LiftKind.Gondola && i % 3 != 2)
                {
                    for (int seat = 0; seat < 2; seat++)
                    {
                        GameObject person = MeshKit.Create("Passenger", passengerMesh,
                            MeshKit.Lit(LiftDetails.JacketColour(i * 2 + seat), 0.25f), chair.transform);
                        person.transform.localPosition = new Vector3((seat == 0 ? -0.5f : 0.5f), 0.18f, 0.1f);
                        person.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }
            LiftDetails.Decorate(visual, visual.Root.transform, _towerMaterial, _woodMaterial, _lampMaterial);
            visual.ChairPhase = (lift.Id % 7) * 0.11f;
            _lifts[lift.Id] = visual;
        }

        // ---- Snowmaking -------------------------------------------------------

        public bool SnowmakingOn
        {
            get { return _snowmakingOn; }
        }

        /// <summary>Turns the cannon fans on and off across every run.</summary>
        public void SetSnowmaking(bool on)
        {
            _snowmakingOn = on;
            for (int i = _snowCannonRoots.Count - 1; i >= 0; i--)
            {
                if (_snowCannonRoots[i] == null)
                {
                    _snowCannonRoots.RemoveAt(i);
                    continue;
                }
                _snowCannonRoots[i].SetActive(on);
            }
        }

        /// <summary>Fan guns along the edge of a piste, the way a real resort pipes its water.</summary>
        private void BuildSnowCannons(RunVisual visual)
        {
            if (_snowCannonMesh == null)
                _snowCannonMesh = BuildSnowCannonMesh();

            GameObject root = new GameObject("Snow cannons");
            root.transform.SetParent(visual.Root.transform, false);
            _snowCannonRoots.Add(root);
            root.SetActive(_snowmakingOn);

            // A line of guns down the piste; they are scaled up so they still read from the management camera.
            float[] fractions = { 0.12f, 0.27f, 0.42f, 0.57f, 0.72f, 0.87f };
            for (int i = 0; i < fractions.Length; i++)
            {
                int index = Mathf.Clamp(Mathf.RoundToInt(fractions[i] * (visual.Path.Count - 1)), 1, visual.Path.Count - 1);
                Vector3 point = visual.Path[index];
                Vector3 forward = visual.Path[index] - visual.Path[index - 1];
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.01f)
                    continue;
                forward.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, forward) * (visual.Width * 0.62f + 2.5f) * (i % 2 == 0 ? 1f : -1f);
                Vector3 position = point + side;
                position.y = AlpineTerrain.SampleHeight(position.x, position.z);

                GameObject gun = MeshKit.Create("Snow cannon", _snowCannonMesh, _snowGunMaterial, root.transform);
                gun.transform.position = position;
                gun.transform.rotation = Quaternion.LookRotation(-side.normalized, Vector3.up);
                gun.transform.localScale = Vector3.one * 1.8f;
            }

            BuildSnowSpray(root, visual);
        }

        /// <summary>A single spray plume per piste so running the cannons is visible from the management camera.</summary>
        private void BuildSnowSpray(GameObject parent, RunVisual visual)
        {
            if (visual.Path == null || visual.Path.Count < 4)
                return;
            int index = Mathf.Clamp(Mathf.RoundToInt(0.3f * (visual.Path.Count - 1)), 1, visual.Path.Count - 2);
            Vector3 point = visual.Path[index];
            Vector3 forward = visual.Path[index] - visual.Path[index - 1];
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.forward;
            forward.Normalize();

            GameObject sprayObject = new GameObject("Snow spray");
            sprayObject.transform.SetParent(parent.transform, false);
            sprayObject.transform.position = point + Vector3.up * 4.2f;
            sprayObject.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            ParticleSystem spray = sprayObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = spray.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 2.4f;
            main.startSpeed = 7.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            main.maxParticles = 500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.05f;
            main.startColor = new Color(1f, 1f, 1f, 0.55f);

            ParticleSystem.EmissionModule emission = spray.emission;
            emission.rateOverTime = 90f;

            ParticleSystem.ShapeModule shape = spray.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 16f;
            shape.radius = 0.7f;

            ParticleSystemRenderer renderer = spray.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            Material material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.45f));
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", new Color(1f, 1f, 1f, 0.45f));
            renderer.material = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private Mesh BuildSnowCannonMesh()
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddBox(new Vector3(0f, 0.2f, 0f), new Vector3(1.6f, 0.4f, 1.6f));
            builder.AddCylinder(new Vector3(0f, 0.4f, 0f), 0.24f, 2.5f, 6);
            builder.AddCylinder(new Vector3(0f, 2.9f, 0f), 0.66f, 1.2f, 10, Quaternion.Euler(-18f, 0f, 0f));
            builder.AddCone(new Vector3(0f, 4.05f, -0.1f), 0.5f, 0.9f, 8, Quaternion.Euler(180f, 0f, 0f));
            return builder.ToMesh("Snow cannon");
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
            switch (label)
            {
                case "Green": return _postGreen;
                case "Blue": return _postBlue;
                case "Black": return _postBlack;
                default: return _postDouble;
            }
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
                Vector3 center = path[i] + Vector3.up * 0.42f;
                left.Add(center - rightVector);
                right.Add(center + rightVector);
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
                Vector3 lift = Vector3.up * 0.46f;
                Vector3 aLeftInner = a - right * inner + lift;
                Vector3 aLeftOuter = a - right * outer + lift;
                Vector3 bLeftInner = b - right * inner + lift;
                Vector3 bLeftOuter = b - right * outer + lift;
                builder.AddQuad(aLeftOuter, aLeftInner, bLeftInner, bLeftOuter, Vector3.up, new Vector2(1f, 1f));
                Vector3 aRightInner = a + right * inner + lift;
                Vector3 aRightOuter = a + right * outer + lift;
                Vector3 bRightInner = b + right * inner + lift;
                Vector3 bRightOuter = b + right * outer + lift;
                builder.AddQuad(aRightInner, aRightOuter, bRightOuter, bRightInner, Vector3.up, new Vector2(1f, 1f));
            }
            return builder.ToMesh("Piste edges");
        }

        private Mesh BuildPosts(List<Vector3> path, float width)
        {
            MeshBuilder builder = new MeshBuilder();
            float half = width * 0.5f;
            for (int i = 2; i < path.Count; i += 4)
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
            line.y = Mathf.Lerp(basePosition.y, topPosition.y, t) + 9.5f;
            // Rope hangs in a catenary between towers instead of running dead straight.
            line.y -= LiftDetails.Sag(basePosition.x, basePosition.z, topPosition.x, topPosition.z, t);
            float ground = AlpineTerrain.SampleHeight(line.x, line.z);
            line.y = Mathf.Max(line.y, ground + 8.0f);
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
                float height = Mathf.Max(9f, cable.y - foot.y + 1.0f);
                builder.AddCylinder(foot, 0.7f, height, 6);
                Vector3 armCenter = foot + Vector3.up * (height - 1.2f);
                Vector3 direction = topPosition - basePosition;
                direction.y = 0f;
                direction.Normalize();
                Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
                builder.AddBox(armCenter, new Vector3(5.4f, 0.6f, 1.1f), rotation);
                builder.AddBox(armCenter + Vector3.up * 1.1f, new Vector3(1.1f, 1.8f, 1.1f), rotation);
            }
            MeshKit.Create("Towers", builder.ToMesh("Lift towers"), _towerMaterial, visual.Root.transform);
        }

        /// <summary>Warm globes over both stations, part of the always-on village lighting.</summary>
        private void BuildStationLights(LiftVisual visual, Vector3 basePosition, Vector3 topPosition)
        {
            GameObject lights = new GameObject("Station lights");
            lights.transform.SetParent(visual.Root.transform, false);
            MeshBuilder builder = new MeshBuilder();
            for (int i = 0; i < 2; i++)
            {
                Vector3 position = i == 0 ? basePosition : topPosition;
                builder.AddBox(position + Vector3.up * 8.4f, new Vector3(2.4f, 0.5f, 2.4f));
            }
            MeshKit.Create("Lamp globes", builder.ToMesh("Station lights"), _lampMaterial, lights.transform);
            lights.SetActive(_nightOn);
            _villageLights.Add(lights);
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
            MeshBuilder walls = new MeshBuilder();
            MeshBuilder roofs = new MeshBuilder();
            MeshBuilder glass = new MeshBuilder();
            MeshBuilder concrete = new MeshBuilder();
            MeshBuilder detailSnow = new MeshBuilder();
            MeshBuilder detailIce = new MeshBuilder();
            MeshBuilder detailTrim = new MeshBuilder();

            // Laid out around the base pad at (26, 430); the offsets are the old metrics scaled to the bigger mountain.
            Vector3 lodge = new Vector3(-0.4f, 0f, 458.6f);
            lodge.y = AlpineTerrain.SampleHeight(lodge.x, lodge.z);
            AddBuilding(walls, roofs, glass, lodge, new Vector3(49f, 13f, 30f), 0f);
            BuildingDetail.Decorate(detailSnow, detailIce, detailTrim, lodge, new Vector3(49f, 13f, 30f), 0f);

            Vector3 ticket = new Vector3(78.8f, 0f, 419f);
            ticket.y = AlpineTerrain.SampleHeight(ticket.x, ticket.z);
            AddBuilding(walls, roofs, glass, ticket, new Vector3(19f, 8f, 15f), 18f);
            BuildingDetail.Decorate(detailSnow, detailIce, detailTrim, ticket, new Vector3(19f, 8f, 15f), 18f);

            Vector3 rental = new Vector3(-70.8f, 0f, 414.6f);
            rental.y = AlpineTerrain.SampleHeight(rental.x, rental.z);
            AddBuilding(walls, roofs, glass, rental, new Vector3(23f, 9f, 17f), -12f);
            BuildingDetail.Decorate(detailSnow, detailIce, detailTrim, rental, new Vector3(23f, 9f, 17f), -12f);

            Vector3 chalet = new Vector3(105.2f, 0f, 498.2f);
            chalet.y = AlpineTerrain.SampleHeight(chalet.x, chalet.z);
            AddBuilding(walls, roofs, glass, chalet, new Vector3(26f, 12f, 22f), 30f);
            BuildingDetail.Decorate(detailSnow, detailIce, detailTrim, chalet, new Vector3(26f, 12f, 22f), 30f);

            // Car park
            Vector3 park = new Vector3(12.8f, 0f, 546.6f);
            park.y = AlpineTerrain.SampleHeight(park.x, park.z) + 0.05f;
            concrete.AddBox(park, new Vector3(150f, 0.3f, 70f));

            // Snow banks lining the access road
            for (int i = 0; i < 14; i++)
            {
                float x = -97.2f + i * 15.4f;
                float z = 515.8f + Mathf.Sin(i * 1.7f) * 3.3f;
                float y = AlpineTerrain.SampleHeight(x, z);
                concrete.AddBox(new Vector3(x, y + 0.5f, z), new Vector3(12f, 2.2f, 3.5f));
            }

            MeshKit.Create("Lodge walls", walls.ToMesh("Resort buildings"), _woodMaterial, _baseRoot);
            MeshKit.Create("Lodge roofs", roofs.ToMesh("Resort roofs"), _roofMaterial, _baseRoot);
            _baseWindows = MeshKit.Create("Windows", glass.ToMesh("Windows"), _glassMaterial, _baseRoot).GetComponent<MeshRenderer>();
            MeshKit.Create("Car park", concrete.ToMesh("Car park"), _concreteMaterial, _baseRoot);

            Material detailSnowMaterial = GraphicsKit.Pbr(TerrainPaint.Macro(), null, Color.white, 0.3f, 0f, Vector2.one, "building snow");
            Material detailIceMaterial = GraphicsKit.Pbr(GraphicsKit.Ice(128), null, Color.white, 0.75f, 0f, Vector2.one, "building ice");
            GameObject roofSnow = MeshKit.Create("Roof snow", detailSnow.ToMesh("Roof snow"), detailSnowMaterial, _baseRoot);
            roofSnow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshKit.Create("Icicles", detailIce.ToMesh("Icicles"), detailIceMaterial, _baseRoot);
            MeshKit.Create("Building trim", detailTrim.ToMesh("Building trim"), _woodMaterial, _baseRoot);
        }

        private static void AddBuilding(MeshBuilder walls, MeshBuilder roofs, MeshBuilder glass, Vector3 ground, Vector3 size, float yaw)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 center = ground + Vector3.up * (size.y * 0.5f);
            walls.AddBox(center, size, rotation);

            // Shallow gable: two slanted slabs meeting at a ridge.
            float slope = 18f;
            float halfWidth = size.x * 0.5f;
            float roofHeight = size.y + 1.4f;
            Vector3 ridgeOffset = Vector3.up * roofHeight;
            for (int side = -1; side <= 1; side += 2)
            {
                Quaternion tilt = Quaternion.Euler(-slope * side, yaw, 0f);
                Vector3 offset = rotation * new Vector3(side * halfWidth * 0.55f, 0f, 0f) + ridgeOffset;
                roofs.AddBox(ground + offset, new Vector3(size.x * 0.62f, 0.4f, size.z + 1.6f), tilt);
            }

            // Strip of windows along the sunny face.
            int windows = Mathf.Max(2, Mathf.RoundToInt(size.x / 4f));
            for (int i = 0; i < windows; i++)
            {
                float t = (i + 0.5f) / windows - 0.5f;
                Vector3 local = new Vector3(t * (size.x - 2f), size.y * 0.18f, -size.z * 0.5f - 0.08f);
                glass.AddBox(ground + rotation * local, new Vector3(1.9f, 1.5f, 0.16f), rotation);
            }
        }

        // ---- Facilities ------------------------------------------------------

        private static readonly Vector3[] FacilityPads =
        {
            new Vector3(152f, 0f, 468f),
            new Vector3(-152f, 0f, 476f),
            new Vector3(136f, 0f, 556f),
            new Vector3(-88f, 0f, 544f),
            new Vector3(216f, 0f, 466f),
            new Vector3(-204f, 0f, 506f)
        };

        private static readonly float[] FacilityYaw = { 12f, -22f, 4f, -8f, 44f, -38f };

        public static Vector3 TerrainParkCenter
        {
            get
            {
                Vector3 pad = FacilityPads[3];
                pad.y = AlpineTerrain.SampleHeight(pad.x, pad.z);
                return pad;
            }
        }

        public static float TerrainParkYaw { get { return FacilityYaw[3]; } }

        public static Vector3 FacilityPad(int slot)
        {
            return FacilityPads[Mathf.Clamp(slot, 0, FacilityPads.Length - 1)];
        }

        /// <summary>Destroys and redraws every facility, used after an upgrade changes a building.</summary>
        public void RebuildFacilityVisuals(ResortSim sim)
        {
            foreach (KeyValuePair<int, GameObject> pair in _facilityById)
                if (pair.Value != null)
                    Destroy(pair.Value);
            _facilityById.Clear();
            _facilityWindows.Clear();
            SyncFacilities(sim);
        }

        private static Vector3 FacilitySize(FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Restaurant: return new Vector3(24f, 10f, 18f);
                case FacilityKind.Rental: return new Vector3(20f, 9f, 16f);
                case FacilityKind.Lodge: return new Vector3(32f, 13f, 22f);
                case FacilityKind.Hotel: return new Vector3(38f, 20f, 26f);
                case FacilityKind.Spa: return new Vector3(28f, 12f, 20f);
                default: return new Vector3(26f, 6f, 20f);
            }
        }

        private static Material FacilityMaterial(FacilityKind kind, Material timber)
        {
            switch (kind)
            {
                case FacilityKind.Restaurant: return MeshKit.Lit(new Color(0.44f, 0.29f, 0.19f), 0.06f);
                case FacilityKind.Rental: return MeshKit.Lit(new Color(0.3f, 0.4f, 0.5f), 0.22f);
                case FacilityKind.Hotel: return MeshKit.Lit(new Color(0.55f, 0.53f, 0.5f), 0.08f);
                case FacilityKind.Spa: return MeshKit.Lit(new Color(0.62f, 0.67f, 0.71f), 0.28f);
                default: return timber;
            }
        }

        public void SyncFacilities(ResortSim sim)
        {
            bool built = false;
            for (int i = 0; i < sim.Facilities.Count; i++)
            {
                Facility facility = sim.Facilities[i];
                if (_facilityById.ContainsKey(facility.Id))
                    continue;
                BuildFacilityVisual(facility);
                built = true;
            }

            if (_facilityById.Count != sim.Facilities.Count)
            {
                List<int> stale = new List<int>();
                foreach (KeyValuePair<int, GameObject> pair in _facilityById)
                {
                    bool found = false;
                    for (int i = 0; i < sim.Facilities.Count; i++)
                    {
                        if (sim.Facilities[i].Id == pair.Key)
                        {
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                        stale.Add(pair.Key);
                }
                for (int i = 0; i < stale.Count; i++)
                {
                    GameObject root = _facilityById[stale[i]];
                    _facilityById.Remove(stale[i]);
                    if (root != null)
                        Destroy(root);
                }
            }

            if (built && _nightOn)
                SetNight(true, _litPistes);
        }

        private void BuildFacilityVisual(Facility facility)
        {
            FacilitySpec spec = facility.Spec;
            Vector3 pad = FacilityPads[Mathf.Clamp(facility.Slot, 0, FacilityPads.Length - 1)];
            float yaw = FacilityYaw[Mathf.Clamp(facility.Slot, 0, FacilityYaw.Length - 1)];
            Vector3 ground = new Vector3(pad.x, AlpineTerrain.SampleHeight(pad.x, pad.z), pad.z);

            GameObject root = new GameObject(spec.Name);
            root.transform.SetParent(_facilityRoot, false);
            _facilityById[facility.Id] = root;

            MeshBuilder walls = new MeshBuilder();
            MeshBuilder roofs = new MeshBuilder();
            MeshBuilder glass = new MeshBuilder();

            if (facility.Kind == FacilityKind.TerrainPark)
                BuildTerrainPark(walls, roofs, glass, ground, yaw);
            else
            {
                Vector3 facilitySize = FacilitySize(facility.Kind);
                AddBuilding(walls, roofs, glass, ground, facilitySize, yaw);
                MeshBuilder facilitySnow = new MeshBuilder();
                MeshBuilder facilityIce = new MeshBuilder();
                MeshBuilder facilityTrim = new MeshBuilder();
                BuildingDetail.Decorate(facilitySnow, facilityIce, facilityTrim, ground, facilitySize, yaw);
                MeshKit.Create("Roof snow", facilitySnow.ToMesh("Facility roof snow"),
                    GraphicsKit.Pbr(TerrainPaint.Macro(), null, Color.white, 0.3f, 0f, Vector2.one, "building snow"), root.transform);
                MeshKit.Create("Icicles", facilityIce.ToMesh("Facility icicles"),
                    GraphicsKit.Pbr(GraphicsKit.Ice(128), null, Color.white, 0.75f, 0f, Vector2.one, "building ice"), root.transform);
                MeshKit.Create("Trim", facilityTrim.ToMesh("Facility trim"), _woodMaterial, root.transform);
            }

            MeshKit.Create("Walls", walls.ToMesh(spec.Name + " walls"), FacilityMaterial(facility.Kind, _woodMaterial), root.transform);
            MeshKit.Create("Roof", roofs.ToMesh(spec.Name + " roof"), _roofMaterial, root.transform);
            MeshRenderer windows = MeshKit.Create("Windows", glass.ToMesh(spec.Name + " windows"),
                _nightOn ? _glassNight : _glassMaterial, root.transform).GetComponent<MeshRenderer>();
            if (windows != null)
                _facilityWindows.Add(windows);
        }

        /// <summary>The terrain park is a fenced deck with kickers and a rail rather than a building.</summary>
        private static void BuildTerrainPark(MeshBuilder walls, MeshBuilder roofs, MeshBuilder glass, Vector3 ground, float yaw)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            walls.AddBox(ground + Vector3.up * 2.4f, new Vector3(28f, 4.8f, 20f), rotation);
            roofs.AddBox(ground + Vector3.up * 5.0f, new Vector3(29f, 0.5f, 21f), rotation);
            for (int i = 0; i < 3; i++)
            {
                float kickerZ = -13f + i * 8f;
                Vector3 offset = rotation * new Vector3(-8f + i * 8f, 0f, kickerZ);
                float rampAngle = i == 1 ? -14f : i == 2 ? -22f : -6f;
                Quaternion ramp = Quaternion.Euler(rampAngle, yaw, 0f);
                Vector3 kickerPosition = ground + offset + Vector3.up * 1.6f;
                glass.AddBox(kickerPosition, new Vector3(6.5f, 3.2f, 10f), ramp);
                AddKickerMarker(kickerPosition, rotation * Vector3.forward, rampAngle, i);
            }
            for (int i = 0; i < 4; i++)
            {
                Vector3 offset = rotation * new Vector3(-14f + i * 9f, 0f, 6f);
                glass.AddBox(ground + offset + Vector3.up * 0.9f, new Vector3(0.4f, 1.8f, 7f), rotation);
            }
        }

        private static void AddKickerMarker(Vector3 center, Vector3 parkForward, float rampAngle, int index)
        {
            // Register the final metres of each visible ramp as its takeoff lip.
            Vector3 start = center + parkForward * 1.2f;
            Vector3 takeoff = center + parkForward * 5f + Vector3.up * (Mathf.Tan(-rampAngle * Mathf.Deg2Rad) * 3.8f);
            SkiKicker.Register(start, takeoff, 6f, 6.1f + index * 0.45f,
                index == 0 ? "Small kicker" : index == 1 ? "Tabletop kicker" : "Big kicker");
        }

        // ---- Night ----------------------------------------------------------

        /// <summary>Village lights come on at dusk; piste lamps only once night skiing is unlocked.</summary>
        public void SetNight(bool night, bool litPistes)
        {
            _nightOn = night;
            _litPistes = litPistes;
            for (int i = 0; i < _pisteLights.Count; i++)
                if (_pisteLights[i] != null)
                    _pisteLights[i].SetActive(night && litPistes);
            for (int i = 0; i < _pisteGlows.Count; i++)
                if (_pisteGlows[i] != null)
                    _pisteGlows[i].SetActive(night && litPistes);
            if (_village != null)
                _village.SetNight(night);
            for (int i = 0; i < _villageLights.Count; i++)
                if (_villageLights[i] != null)
                    _villageLights[i].SetActive(night);
            for (int i = _facilityWindows.Count - 1; i >= 0; i--)
            {
                MeshRenderer window = _facilityWindows[i];
                if (window == null)
                {
                    _facilityWindows.RemoveAt(i);
                    continue;
                }
                window.sharedMaterial = night ? _glassNight : _glassMaterial;
            }
            if (_baseWindows != null)
                _baseWindows.sharedMaterial = night ? _glassNight : _glassMaterial;

            // Lit pistes read as pale warm ribbons at night.
            foreach (KeyValuePair<int, RunVisual> pair in _runs)
                UpdateRunAppearance(pair.Value);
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

            SyncFacilities(sim);

            if (addedRun && rebuildForest && _terrain != null)
                _terrain.ScatterTrees(_paths);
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

            if (_nightOn && run.IsOpen)
                colour = Color.Lerp(colour, new Color(1f, 0.94f, 0.8f), 0.24f);

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", colour);
            block.SetColor("_Color", colour);
            visual.Ribbon.SetPropertyBlock(block);
        }

        public void UpdateVisuals(float delta, ResortSim sim)
        {
            AnimateLifts(delta);
            UpdateCrowd(delta, sim);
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
                    // Chairs rock gently on the rope; cabins barely move.
                    float sway = Mathf.Sin(Time.unscaledTime * 1.4f + i * 1.7f) * (lift.Kind == LiftKind.Gondola ? 0.9f : 2.6f);
                    chair.rotation *= Quaternion.Euler(0f, 0f, sway);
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
                while (_agents.Count < desired)
                    SpawnAgent(sim);
                while (_agents.Count > desired)
                {
                    int index = _agents.Count - 1;
                    if (_agents[index].Transform != null)
                        Destroy(_agents[index].Transform.gameObject);
                    _agents.RemoveAt(index);
                }
            }

            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                SkierAgent agent = _agents[i];
                if (agent.Transform == null || (agent.Run == null && agent.Lift == null))
                {
                    _agents.RemoveAt(i);
                    continue;
                }
                AnimateAgent(agent, delta, sim);
            }
        }

        private void SpawnAgent(ResortSim sim)
        {
            List<RunVisual> usable = new List<RunVisual>();
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                if (!run.IsOpen || !run.Served || run.SnowQuality < 25.0)
                    continue;
                RunVisual visual;
                if (_runs.TryGetValue(run.Id, out visual))
                    usable.Add(visual);
            }
            if (usable.Count == 0)
                return;

            RunVisual chosen = usable[_random.Next(usable.Count)];
            GameObject agentObject = MeshKit.Create("Skier", _skierMesh, _jackets[_random.Next(_jackets.Length)], _crowdRoot);
            agentObject.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // A short powder trail behind every skier, so the piste looks skied rather than pristine.
            TrailRenderer trail = agentObject.AddComponent<TrailRenderer>();
            trail.time = 0.9f;
            trail.startWidth = 0.5f;
            trail.endWidth = 0.04f;
            trail.minVertexDistance = 0.6f;
            trail.material = GraphicsKit.Transparent(GraphicsKit.Glow(32, 0.6f, 1.4f), new Color(1f, 1f, 1f, 0.32f), false, "skier trail");
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.numCapVertices = 1;
            SkierAgent agent = new SkierAgent
            {
                Transform = agentObject.transform,
                Run = chosen,
                State = 0,
                Progress = (float)_random.NextDouble() * 0.8f,
                Speed = Mathf.Lerp(24f, 38f, (float)chosen.Run.Difficulty) * (0.85f + (float)_random.NextDouble() * 0.3f),
                Lane = (float)(_random.NextDouble() - 0.5) * chosen.Width * 0.55f
            };
            agent.Transform.position = SampleRun(chosen, agent.Progress, agent.Lane);
            agent.Transform.rotation = Quaternion.Euler(0f, _random.Next(360), 0f);
            _agents.Add(agent);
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
            List<RunVisual> usable = new List<RunVisual>();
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
                    usable.Add(visual);
            }
            if (usable.Count == 0)
                return null;
            return usable[_random.Next(usable.Count)];
        }

        private void PruneAgents()
        {
            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                bool runGone = _agents[i].Run != null && !_runs.ContainsKey(_agents[i].Run.Run.Id);
                bool liftGone = _agents[i].Lift != null && !_lifts.ContainsKey(_agents[i].Lift.Lift.Id);
                if (runGone || liftGone)
                {
                    if (_agents[i].Transform != null)
                        Destroy(_agents[i].Transform.gameObject);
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
