using System.Collections.Generic;
using AlpineResort.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlpineResort.Graphics
{
    /// <summary>
    /// Landscape landmarks that give the map a sense of place: a frozen lake in the valley, a hut and
    /// cross on the summit, avalanche fencing on the loaded slopes, fog sitting in the valley floor and
    /// a small hamlet far down the road whose windows light up at dusk.
    /// </summary>
    public sealed class Landmarks : MonoBehaviour
    {
        private readonly List<GameObject> _nightObjects = new List<GameObject>();
        private Material _ice;
        private Material _snow;
        private Material _timber;
        private Material _metal;
        private Material _window;
        private Material _lamp;
        private bool _built;

        public void Build()
        {
            if (_built)
                return;
            _built = true;
            _ice = GraphicsKit.Pbr(GraphicsKit.Ice(256), GraphicsKit.NoiseNormal(256, 23, 1.1f, 7f),
                Color.white, 0.78f, 0f, new Vector2(4f, 4f), "lake ice");
            _snow = GraphicsKit.Pbr(TerrainPaint.Macro(), null, Color.white, 0.3f, 0f, Vector2.one, "landmark snow");
            _timber = GraphicsKit.Pbr(GraphicsKit.Timber(256, 7), GraphicsKit.NoiseNormal(128, 12, 0.9f, 6f),
                new Color(0.92f, 0.86f, 0.78f), 0.12f, 0f, Vector2.one, "landmark timber");
            _metal = GraphicsKit.Pbr(GraphicsKit.Metal(128, 0.42f, 2), null, new Color(0.55f, 0.58f, 0.62f), 0.45f, 0.55f, Vector2.one, "landmark metal");
            _window = GraphicsKit.Pbr(null, null, new Color(1f, 0.85f, 0.55f), 0.4f, 0f, Vector2.one, "hamlet window");
            GraphicsKit.Emission(_window, new Color(2.2f, 1.5f, 0.7f));
            _lamp = GraphicsKit.Pbr(null, null, new Color(1f, 0.9f, 0.7f), 0.5f, 0f, Vector2.one, "landmark lamp");
            GraphicsKit.Emission(_lamp, new Color(2f, 1.6f, 1f));

            BuildFrozenLake();
            BuildSummitHut();
            BuildAvalancheFences();
            SetNight(false);
        }

        public void BuildDistantScenery()
        {
            if (!_built)
                Build();
            BuildValleyFog();
            BuildHamlet();
        }

        // ---- Frozen lake -----------------------------------------------------

        private void BuildFrozenLake()
        {
            Vector3 centre = new Vector3(-40f, 0f, 880f);
            const float halfX = 300f;
            const float halfZ = 220f;

            // Find the lowest ground under the lake and set the ice just above it, so the sheet
            // always sits in the hollow instead of floating over a rise.
            float lowest = float.MaxValue;
            for (float x = centre.x - halfX; x <= centre.x + halfX; x += 20f)
            {
                for (float z = centre.z - halfZ; z <= centre.z + halfZ; z += 20f)
                    lowest = Mathf.Min(lowest, AlpineTerrain.SampleHeight(x, z));
            }
            float surface = lowest + 1.2f;

            MeshBuilder ice = new MeshBuilder();
            ice.AddBox(new Vector3(centre.x, surface - 3f, centre.z), new Vector3(halfX * 2f, 6f, halfZ * 2f));
            GameObject sheet = MeshKit.Create("Frozen lake", ice.ToMesh("Frozen lake"), _ice, transform);
            sheet.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Cracks: long, thin, slightly raised lines of paler ice.
            MeshBuilder cracks = new MeshBuilder();
            System.Random random = new System.Random(903);
            for (int i = 0; i < 26; i++)
            {
                float x = centre.x + (float)(random.NextDouble() - 0.5) * halfX * 1.7f;
                float z = centre.z + (float)(random.NextDouble() - 0.5) * halfZ * 1.7f;
                float length = 18f + (float)random.NextDouble() * 90f;
                float yaw = (float)random.NextDouble() * 360f;
                cracks.AddBox(new Vector3(x, surface + 0.06f, z), new Vector3(length, 0.1f, 0.7f), Quaternion.Euler(0f, yaw, 0f));
            }
            Material crackMaterial = GraphicsKit.Pbr(null, null, new Color(0.93f, 0.97f, 1f), 0.85f, 0f, Vector2.one, "ice crack");
            GameObject crackObject = MeshKit.Create("Ice cracks", cracks.ToMesh("Ice cracks"), crackMaterial, transform);
            crackObject.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Snow banks and boulders along the shore.
            MeshBuilder bank = new MeshBuilder();
            for (int i = 0; i < 44; i++)
            {
                float t = i / 44f * Mathf.PI * 2f;
                float x = centre.x + Mathf.Cos(t) * halfX * 1.02f;
                float z = centre.z + Mathf.Sin(t) * halfZ * 1.02f;
                float ground = AlpineTerrain.SampleHeight(x, z);
                bank.AddCone(new Vector3(x, Mathf.Max(ground, surface - 0.6f), z), 9f, 4.5f, 6);
            }
            GameObject banks = MeshKit.Create("Lake shore", bank.ToMesh("Lake shore"), _snow, transform);
            banks.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---- Summit ----------------------------------------------------------

        private void BuildSummitHut()
        {
            float best = -1f;
            float bestX = 0f;
            float bestZ = 0f;
            for (float x = -700f; x <= 700f; x += 14f)
            {
                for (float z = -800f; z <= 200f; z += 14f)
                {
                    float height = AlpineTerrain.SampleHeight(x, z);
                    if (height > best)
                    {
                        best = height;
                        bestX = x;
                        bestZ = z;
                    }
                }
            }
            if (best <= 0f)
                return;

            Vector3 ground = new Vector3(bestX, best, bestZ);
            MeshBuilder hut = new MeshBuilder();
            hut.AddBox(ground + Vector3.up * 1.8f, new Vector3(6.4f, 3.6f, 5.2f));
            MeshBuilder roof = new MeshBuilder();
            roof.AddBox(ground + Vector3.up * 4.1f, new Vector3(7.2f, 0.5f, 6f), Quaternion.Euler(0f, 18f, 0f));
            MeshKit.Create("Summit hut", hut.ToMesh("Summit hut"), _timber, transform);
            MeshKit.Create("Summit hut roof", roof.ToMesh("Summit hut roof"), _snow, transform);

            // A summit cross, tall enough to see from the base area.
            MeshBuilder cross = new MeshBuilder();
            Vector3 crossBase = ground + new Vector3(9f, 0f, 3f);
            cross.AddCylinder(crossBase, 0.22f, 11f, 6);
            cross.AddBox(crossBase + Vector3.up * 8.4f, new Vector3(5.2f, 0.35f, 0.35f));
            MeshKit.Create("Summit cross", cross.ToMesh("Summit cross"), _metal, transform);

            GameObject crossGlow = GraphicsKit.SpriteObject("Cross light", transform, crossBase + Vector3.up * 9.6f,
                GraphicsKit.Glow(96, 0.05f, 2.4f), new Color(1f, 0.35f, 0.3f, 0.9f), 9f, "cross light", true);
            _nightObjects.Add(crossGlow);

            MeshBuilder flag = new MeshBuilder();
            flag.AddCylinder(ground + new Vector3(-8f, 0f, 0f), 0.14f, 6f, 5);
            flag.AddBox(ground + new Vector3(-7.2f, 5.4f, 0f), new Vector3(2f, 1.3f, 0.08f));
            MeshKit.Create("Summit flag", flag.ToMesh("Summit flag"),
                GraphicsKit.Pbr(null, null, new Color(0.85f, 0.2f, 0.22f), 0.2f, 0f, Vector2.one, "summit flag"), transform);
        }

        // ---- Avalanche control ----------------------------------------------

        private void BuildAvalancheFences()
        {
            MeshBuilder slats = new MeshBuilder();
            MeshBuilder posts = new MeshBuilder();
            System.Random random = new System.Random(611);

            for (int cluster = 0; cluster < 8; cluster++)
            {
                float startX = (float)(random.NextDouble() * 1400.0 - 700.0);
                float startZ = (float)(random.NextDouble() * 700.0 - 760.0);
                float yaw = (float)random.NextDouble() * 360f;
                for (int row = 0; row < 3; row++)
                {
                    for (int i = 0; i < 7; i++)
                    {
                        float x = startX + Mathf.Cos(yaw * Mathf.Deg2Rad) * (i * 7.5f) + row * 6f;
                        float z = startZ + Mathf.Sin(yaw * Mathf.Deg2Rad) * (i * 7.5f) - row * 6f;
                        float height = AlpineTerrain.SampleHeight(x, z);
                        if (height < 140f || height > 470f)
                            continue;
                        float slope = AlpineTerrain.SlopeDegrees(x, z);
                        if (slope < 24f || slope > 52f)
                            continue;
                        Vector3 foot = new Vector3(x, height, z);
                        Quaternion rotation = Quaternion.Euler(0f, yaw + 90f, -14f);
                        // Angled slats, the way a snow bridge is built.
                        for (int s = 0; s < 4; s++)
                            slats.AddBox(foot + Vector3.up * (0.6f + s * 0.55f), new Vector3(0.15f, 0.42f, 6.4f), rotation);
                        posts.AddBox(foot + Vector3.up * 1.1f, new Vector3(0.2f, 2.4f, 0.2f), rotation);
                    }
                }
            }
            if (slats.Triangles.Count == 0)
                return;
            MeshKit.Create("Avalanche fences", slats.ToMesh("Avalanche fencing"), _timber, transform);
            MeshKit.Create("Avalanche posts", posts.ToMesh("Avalanche posts"), _metal, transform);
        }

        // ---- Valley atmosphere ----------------------------------------------

        private void BuildValleyFog()
        {
            Texture2D cloud = GraphicsKit.CloudSheet(256, 55, 0.75f, 0.5f);
            Material material = GraphicsKit.Sprite(cloud, new Color(0.86f, 0.9f, 0.96f, 0.24f), "valley fog");
            for (int i = 0; i < 7; i++)
            {
                float x = -520f + i * 160f;
                float z = 760f + (i % 3) * 90f;
                float y = AlpineTerrain.SampleHeight(x, z) + 26f + i * 3f;
                MeshBuilder builder = new MeshBuilder();
                GraphicsKit.AddBillboard(builder, Vector3.zero, new Vector2(720f, 150f), Color.white);
                GameObject fog = MeshKit.Create("Valley fog bank", builder.ToMesh("Valley fog"), material, transform);
                fog.transform.position = new Vector3(x, y, z);
                fog.AddComponent<Billboarder>().YawOnly = true;
                MeshRenderer renderer = fog.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                fog.AddComponent<Drifter>().Speed = 2.5f + i * 0.4f;
            }
        }

        // ---- Distant hamlet --------------------------------------------------

        private void BuildHamlet()
        {
            MeshBuilder walls = new MeshBuilder();
            MeshBuilder roofs = new MeshBuilder();
            MeshBuilder windows = new MeshBuilder();
            System.Random random = new System.Random(142);
            Vector3 centre = new Vector3(-620f, 0f, 1180f);
            for (int i = 0; i < 22; i++)
            {
                float x = centre.x + (float)(random.NextDouble() - 0.5) * 420f;
                float z = centre.z + (float)(random.NextDouble() - 0.5) * 260f;
                float y = AlpineTerrain.SampleHeight(x, z);
                if (y > 40f)
                    continue;
                float yaw = (float)random.NextDouble() * 360f;
                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                float width = 5f + (float)random.NextDouble() * 4f;
                float depth = 4.5f + (float)random.NextDouble() * 3.5f;
                float height = 3.2f + (float)random.NextDouble() * 1.8f;
                walls.AddBox(new Vector3(x, y + height * 0.5f, z), new Vector3(width, height, depth), rotation);
                roofs.AddBox(new Vector3(x, y + height + 0.35f, z), new Vector3(width + 0.8f, 0.7f, depth + 0.8f), rotation);
                windows.AddBox(new Vector3(x, y + height * 0.55f, z) + rotation * Vector3.forward * (depth * 0.5f + 0.02f),
                    new Vector3(1.1f, 0.9f, 0.06f), rotation);
            }
            MeshKit.Create("Hamlet walls", walls.ToMesh("Hamlet walls"), _timber, transform);
            MeshKit.Create("Hamlet roofs", roofs.ToMesh("Hamlet roofs"), _snow, transform);
            GameObject glow = MeshKit.Create("Hamlet windows", windows.ToMesh("Hamlet windows"), _window, transform);
            glow.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            _nightObjects.Add(glow);

            // A warm wash over the hamlet so it reads from the mountain at night.
            GameObject lightObject = new GameObject("Hamlet glow");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.position = new Vector3(centre.x, 28f, centre.z);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.42f);
            light.range = 420f;
            light.intensity = 2.6f;
            light.shadows = LightShadows.None;
            _nightObjects.Add(lightObject);
        }

        public void SetNight(bool night)
        {
            for (int i = 0; i < _nightObjects.Count; i++)
            {
                if (_nightObjects[i] != null)
                    _nightObjects[i].SetActive(night);
            }
        }
    }

    /// <summary>Slow horizontal drift, used for fog banks and anything else that should not sit still.</summary>
    public sealed class Drifter : MonoBehaviour
    {
        public float Speed = 2f;
        public float Range = 40f;
        private Vector3 _origin;
        private float _phase;

        private void Start()
        {
            _origin = transform.position;
            _phase = Random.value * 10f;
        }

        private void Update()
        {
            _phase += Time.unscaledDeltaTime * 0.05f * Mathf.Max(0.2f, Speed);
            transform.position = _origin + new Vector3(Mathf.Sin(_phase) * Range, 0f, Mathf.Cos(_phase * 0.7f) * Range * 0.4f);
        }
    }
}
