using System.Collections.Generic;
using AlpineResort.Graphics;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>The mountain itself: analytic height field plus a generated mesh, trees and backdrop peaks.</summary>
    public sealed class AlpineTerrain : MonoBehaviour
    {
        // ~2.4 km across with a 550 m summit: real alpine scale, so a lift line reads as a long ride.
        public const float Size = 2400f;
        public const int Cells = 560;

        private Mesh _mesh;
        private MeshCollider _collider;
        private GameObject _distantRange;
        private bool _distantSceneryBuilt;
        private readonly List<Vector2> _treeSpots = new List<Vector2>();

        public Mesh TerrainMesh
        {
            get { return _mesh; }
        }

        /// <summary>Refreshes the shared terrain material after the season painter updates its map.</summary>
        public void RefreshSeasonPaint()
        {
            MeshRenderer renderer = GetComponent<MeshRenderer>();
            if (renderer != null && renderer.sharedMaterial != null)
                renderer.sharedMaterial.mainTexture = TerrainPaint.Macro();
        }

        public static float SampleHeight(float x, float z)
        {
            float dx = (x + 26f) / 960f;
            float dz = (z + 650f) / 885f;
            float distance = Mathf.Sqrt(dx * dx + dz * dz);
            float shape = Mathf.Clamp01(1f - distance);
            shape = shape * shape * (3f - 2f * shape);
            float height = 545f * Mathf.Pow(shape, 1.32f);

            // Apron of flat valley in front of the base area.
            float valley = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(180f, 730f, z));
            height *= Mathf.Lerp(1f, 0.05f, valley);

            // Western sister peak.
            float wx = (x + 858f) / 585f;
            float wz = (z + 338f) / 560f;
            float west = Mathf.Clamp01(1f - Mathf.Sqrt(wx * wx + wz * wz));
            height += 470f * Mathf.Pow(west, 2.1f) * (1f - valley * 0.7f);

            // Eastern shoulder.
            float ex = (x - 806f) / 533f;
            float ez = (z + 104f) / 507f;
            float east = Mathf.Clamp01(1f - Mathf.Sqrt(ex * ex + ez * ez));
            height += 395f * Mathf.Pow(east, 2.1f) * (1f - valley * 0.6f);

            // Large rolling features, only really present on the mountain.
            float elevation = Mathf.Clamp01(height / 180f + 0.08f);
            float bumps = (Fbm(x * 0.0028f + 13.7f, z * 0.0028f + 4.1f, 4) - 0.5f) * 118f;
            float ribs = (Fbm(x * 0.0066f + 41.3f, z * 0.0066f + 22.9f, 3) - 0.5f) * 40f;
            height += (bumps + ribs) * elevation;
            height += (Fbm(x * 0.012f + 2.5f, z * 0.012f + 9.5f, 3) - 0.5f) * 9f;

            // Flattened pad where the base area sits.
            float padDx = x - 26f;
            float padDz = z - 430f;
            float pad = Mathf.Clamp01(1f - Mathf.Sqrt(padDx * padDx + padDz * padDz) / 268f);
            pad = pad * pad * (3f - 2f * pad);
            height = Mathf.Lerp(height, 6.5f, pad * 0.92f);

            return Mathf.Max(0f, height);
        }

        public static Vector3 SampleNormal(float x, float z)
        {
            const float e = 1.4f;
            float hL = SampleHeight(x - e, z);
            float hR = SampleHeight(x + e, z);
            float hD = SampleHeight(x, z - e);
            float hU = SampleHeight(x, z + e);
            return new Vector3(hL - hR, 2f * e, hD - hU).normalized;
        }

        public static float SlopeDegrees(float x, float z)
        {
            Vector3 normal = SampleNormal(x, z);
            return Vector3.Angle(normal, Vector3.up);
        }

        public static float Fbm(float x, float y, int octaves)
        {
            float value = 0f;
            float amplitude = 0.5f;
            float total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                value += ValueNoise(x, y) * amplitude;
                total += amplitude;
                x *= 2.02f;
                y *= 2.02f;
                amplitude *= 0.5f;
            }
            return value / Mathf.Max(total, 0.0001f);
        }

        private static float ValueNoise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float xf = x - xi;
            float yf = y - yi;
            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi);
            float b = Hash(xi + 1, yi);
            float c = Hash(xi, yi + 1);
            float d = Hash(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private static float Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFFu) / 16777215f;
        }

        public void Build()
        {
            gameObject.name = "Alpine Terrain";
            transform.position = Vector3.zero;
            BuildMesh();
            BuildSummitMarker();
        }

        /// <summary>Builds scenery that can wait until after the interactive resort has opened.</summary>
        public void BuildDistantBackdrop()
        {
            if (_distantRange != null)
                return;
            if (_distantSceneryBuilt)
                return;
            BuildBackdrop();
        }

        public void BuildRockOutcrops()
        {
            if (_distantSceneryBuilt)
                return;
            ScatterRocks();
            _distantSceneryBuilt = true;
            if (_treeSpots.Count == 0)
                GenerateTreeSpots();
        }

        public void BuildDistantScenery()
        {
            if (_distantSceneryBuilt)
                return;
            BuildDistantBackdrop();
            BuildRockOutcrops();
        }

        public void BeginForestBuild()
        {
            GenerateTreeSpots();
        }

        public void ClearForest()
        {
            Transform forest = transform.Find("Forest");
            if (forest == null)
                return;
            for (int i = forest.childCount - 1; i >= 0; i--)
            {
                GameObject child = forest.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
        }

        private void GenerateTreeSpots()
        {
            if (_treeSpots.Count > 0)
                return;
            System.Random random = new System.Random(4711);
            for (int i = 0; i < 16000; i++)
                _treeSpots.Add(new Vector2((float)(random.NextDouble() * Size - Size * 0.5f),
                    (float)(random.NextDouble() * Size - Size * 0.5f)));
        }

        /// <summary>A flag line on the true summit, so the mountain has a landmark from anywhere on the map.</summary>
        private void BuildSummitMarker()
        {
            float best = -1f;
            float bestX = 0f;
            float bestZ = 0f;
            for (float x = -Size * 0.45f; x <= Size * 0.45f; x += 20f)
            {
                for (float z = -Size * 0.45f; z <= Size * 0.45f; z += 20f)
                {
                    float height = SampleHeight(x, z);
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

            GameObject marker = new GameObject("Summit marker");
            marker.transform.SetParent(transform, false);
            MeshBuilder poles = new MeshBuilder();
            MeshBuilder flags = new MeshBuilder();
            for (int i = 0; i < 3; i++)
            {
                float offset = (i - 1) * 6.5f;
                float x = bestX + offset;
                Vector3 foot = new Vector3(x, SampleHeight(x, bestZ), bestZ);
                poles.AddCylinder(foot, 0.18f, 12f, 5);
                flags.AddBox(foot + Vector3.up * 10.4f + Vector3.right * 1.7f, new Vector3(3.4f, 2.1f, 0.12f));
            }
            MeshKit.Create("Summit poles", poles.ToMesh("Summit poles"),
                MeshKit.Lit(new Color(0.36f, 0.37f, 0.41f), 0.4f, 0.55f), marker.transform);
            MeshKit.Create("Summit flags", flags.ToMesh("Summit flags"),
                MeshKit.Unlit(new Color(0.95f, 0.36f, 0.26f)), marker.transform);
        }

        /// <summary>
        /// Boulder fields, cliff ledges and icefalls. Boulders used to be plain grey boxes; now they
        /// are stratified rock with snow sitting on every top face, which is what sells a snowbound
        /// mountain from a distance.
        /// </summary>
        private void ScatterRocks()
        {
            MeshBuilder rock = new MeshBuilder();
            MeshBuilder snow = new MeshBuilder();
            System.Random random = new System.Random(9137);

            for (int i = 0; i < 1700; i++)
            {
                float x = (float)(random.NextDouble() * Size * 0.9 - Size * 0.45);
                float z = (float)(random.NextDouble() * Size * 0.9 - Size * 0.45);
                float height = SampleHeight(x, z);
                if (height < 30f || height > 500f)
                    continue;
                float slope = SlopeDegrees(x, z);
                if (slope < 16f || slope > 62f)
                    continue;
                float padDx = x - 26f;
                float padDz = z - 430f;
                if (padDx * padDx + padDz * padDz < 310f * 310f)
                    continue;

                float scale = 2.2f + (float)random.NextDouble() * (slope > 40f ? 11f : 6.6f);
                Vector3 normal = SampleNormal(x, z);
                Vector3 center = new Vector3(x, height, z) + normal * scale * 0.2f;
                Quaternion tilt = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, normal, 0.7f));
                Quaternion spin = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                Quaternion rotation = spin * tilt;
                // Squashed, rotated prisms read as fractured rock far better than cubes.
                float width = scale * (1.1f + (float)random.NextDouble() * 0.7f);
                float depth = scale * (0.8f + (float)random.NextDouble() * 0.6f);
                float tall = scale * (0.75f + (float)random.NextDouble() * 0.75f);
                rock.AddBox(center, new Vector3(width, tall, depth), rotation);
                // A slab cap of snow on the upper face.
                Vector3 capCenter = center + rotation * Vector3.up * (tall * 0.52f);
                snow.AddBox(capCenter, new Vector3(width * 0.94f, tall * 0.16f, depth * 0.94f), rotation);
                if (scale > 6f)
                {
                    Vector3 chip = center + rotation * new Vector3(width * 0.5f, -tall * 0.1f, depth * 0.3f);
                    rock.AddBox(chip, new Vector3(width * 0.42f, tall * 0.5f, depth * 0.55f), rotation);
                }
            }

            // Ledge bands across the steep faces: stacked slabs aligned to the slope.
            for (int i = 0; i < 420; i++)
            {
                float x = (float)(random.NextDouble() * Size * 0.82 - Size * 0.41);
                float z = (float)(random.NextDouble() * Size * 0.82 - Size * 0.41);
                float height = SampleHeight(x, z);
                if (height < 120f || height > 500f)
                    continue;
                float slope = SlopeDegrees(x, z);
                if (slope < 38f || slope > 66f)
                    continue;
                Vector3 normal = SampleNormal(x, z);
                Vector3 basePoint = new Vector3(x, height, z);
                Quaternion rotation = Quaternion.LookRotation(
                    Vector3.Cross(normal, Vector3.up).normalized, normal) *
                    Quaternion.Euler(0f, 0f, (float)random.NextDouble() * 18f - 9f);
                int slabs = 2 + random.Next(3);
                for (int s = 0; s < slabs; s++)
                {
                    float offset = s * 1.8f;
                    float span = 9f + (float)random.NextDouble() * 14f;
                    Vector3 centre = basePoint + normal * (offset + 0.4f) - Vector3.up * (offset * 0.35f);
                    rock.AddBox(centre, new Vector3(span, 1.6f + (float)random.NextDouble() * 1.4f, 4.2f), rotation);
                    if (s == slabs - 1)
                        snow.AddBox(centre + normal * 1.1f, new Vector3(span * 0.9f, 0.7f, 3.9f), rotation);
                }
            }

            if (rock.Triangles.Count == 0)
                return;

            GameObject rocks = new GameObject("Rock outcrops");
            rocks.transform.SetParent(transform, false);
            Material rockMaterial = GraphicsKit.Pbr(GraphicsKit.Rock(256, 5), GraphicsKit.NoiseNormal(256, 9, 1.2f, 6f),
                new Color(0.85f, 0.85f, 0.88f), 0.08f, 0f, new Vector2(2f, 2f), "rock face");
            Material snowMaterial = GraphicsKit.Pbr(TerrainPaint.Macro(), null, new Color(1f, 1f, 1f), 0.3f, 0f, Vector2.one, "rock snow");
            MeshKit.Create("Boulders", rock.ToMesh("Boulder field"), rockMaterial, rocks.transform);
            GameObject caps = MeshKit.Create("Snow caps", snow.ToMesh("Boulder snow"), snowMaterial, rocks.transform);
            caps.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            BuildIceFalls(rocks.transform);
        }

        /// <summary>Glacial ice spilling out of the high, shaded bowls, plus the debris cone beneath it.</summary>
        private void BuildIceFalls(Transform parent)
        {
            MeshBuilder ice = new MeshBuilder();
            MeshBuilder debris = new MeshBuilder();
            System.Random random = new System.Random(451);
            int built = 0;
            for (int i = 0; i < 260 && built < 14; i++)
            {
                float x = (float)(random.NextDouble() * Size * 0.7 - Size * 0.35);
                float z = (float)(random.NextDouble() * Size * 0.7 - Size * 0.35);
                float height = SampleHeight(x, z);
                if (height < 260f)
                    continue;
                float slope = SlopeDegrees(x, z);
                if (slope < 44f)
                    continue;
                Vector3 normal = SampleNormal(x, z);
                Vector3 centre = new Vector3(x, height, z);
                Quaternion rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, normal, 0.85f));
                float length = 16f + (float)random.NextDouble() * 26f;
                float width = 5f + (float)random.NextDouble() * 7f;
                // Ice tongue: a thin, tilted slab crawling down the face.
                for (int s = 0; s < 4; s++)
                {
                    float t = s / 4f;
                    Vector3 piece = centre + rotation * new Vector3(0f, -t * length, 0f) + normal * (0.6f + t * 0.4f);
                    ice.AddBox(piece, new Vector3(width * (1f - t * 0.35f), 2.2f, length * 0.34f), rotation);
                }
                Vector3 cone = centre + rotation * new Vector3(0f, -length * 1.02f, 0f);
                debris.AddCone(cone, width * 0.9f, 3.4f, 7, rotation);
                built++;
            }
            if (ice.Triangles.Count == 0)
                return;

            Material iceMaterial = GraphicsKit.Pbr(GraphicsKit.Ice(256), GraphicsKit.NoiseNormal(256, 3, 1.4f, 5f),
                Color.white, 0.72f, 0f, new Vector2(1.5f, 1.5f), "icefall");
            MeshKit.Create("Icefalls", ice.ToMesh("Icefall"), iceMaterial, parent);
            MeshKit.Create("Ice debris", debris.ToMesh("Ice debris"), iceMaterial, parent);
        }

        private void BuildMesh()
        {
            int side = Cells + 1;
            Vector3[] vertices = new Vector3[side * side];
            Vector2[] uvs = new Vector2[side * side];
            float half = Size * 0.5f;
            float step = Size / Cells;

            for (int z = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++)
                {
                    float wx = -half + x * step;
                    float wz = -half + z * step;
                    float height = SampleHeight(wx, wz);
                    vertices[z * side + x] = new Vector3(wx, height, wz);
                    // One world-space UV set: the terrain carries a single painted map, so every texel
                    // lines up with a real place on the mountain.
                    uvs[z * side + x] = new Vector2(wx / Size + 0.5f, wz / Size + 0.5f);
                }
            }

            int[] triangles = new int[Cells * Cells * 6];
            int index = 0;
            for (int z = 0; z < Cells; z++)
            {
                for (int x = 0; x < Cells; x++)
                {
                    int i0 = z * side + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + side;
                    int i3 = i2 + 1;
                    triangles[index++] = i0;
                    triangles[index++] = i2;
                    triangles[index++] = i1;
                    triangles[index++] = i1;
                    triangles[index++] = i2;
                    triangles[index++] = i3;
                }
            }

            _mesh = new Mesh();
            _mesh.name = "Alpine Terrain Mesh";
            _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.vertices = vertices;
            _mesh.uv = uvs;
            _mesh.triangles = triangles;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();

            MeshFilter filter = gameObject.GetComponent<MeshFilter>();
            if (filter == null)
                filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = _mesh;

            MeshRenderer renderer = gameObject.GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GraphicsKit.Pbr(TerrainPaint.Macro(), TerrainPaint.MacroNormal(),
                Color.white, 0.24f, 0f, Vector2.one, "mountain paint", new Vector2(9f, 9f), 1.3f);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;

            _collider = GetComponent<MeshCollider>();
            if (_collider == null)
                _collider = gameObject.AddComponent<MeshCollider>();
            _collider.sharedMesh = null;
            _collider.sharedMesh = _mesh;
        }

        /// <summary>
        /// Three rings of distant peaks. A single ring read as a cardboard cut-out, so each layer is
        /// further away, taller, coarser and paler than the one in front: real aerial perspective.
        /// </summary>
        private void BuildBackdrop()
        {
            GameObject backdrop = new GameObject("Distant range");
            backdrop.transform.SetParent(transform, false);
            _distantRange = backdrop;

            BuildRangeLayer(backdrop.transform, 9000f, 130, 980f, 0.00062f, 31f, new Color(0.9f, 0.93f, 1f), "near range");
            BuildRangeLayer(backdrop.transform, 11800f, 86, 1420f, 0.00044f, 71f, new Color(0.8f, 0.86f, 0.96f), "mid range");
            BuildRangeLayer(backdrop.transform, 14300f, 54, 1950f, 0.0003f, 113f, new Color(0.72f, 0.79f, 0.92f), "far range");
        }

        private static void BuildRangeLayer(Transform parent, float extent, int side, float peakHeight, float frequency, float seed, Color tint, string name)
        {
            int stride = side + 1;
            Vector3[] vertices = new Vector3[stride * stride];
            Vector2[] uvs = new Vector2[stride * stride];

            for (int z = 0; z <= side; z++)
            {
                for (int x = 0; x <= side; x++)
                {
                    float wx = -extent * 0.5f + extent * x / side;
                    float wz = -extent * 0.5f + extent * z / side;
                    float distance = Mathf.Sqrt(wx * wx + wz * wz);
                    float ridge = 1f - Mathf.Abs(Fbm(wx * frequency + seed, wz * frequency + 17f, 5) * 2f - 1f);
                    ridge = Mathf.Pow(ridge, 1.7f);
                    float swell = Fbm(wx * frequency * 0.42f + 5f, wz * frequency * 0.42f + 9f, 3);
                    float detail = (Fbm(wx * frequency * 3.1f + 3f, wz * frequency * 3.1f + 8f, 3) - 0.5f) * peakHeight * 0.09f;
                    // Near field stays buried under the playable terrain, so there is no hole at the seam.
                    float mask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1500f, 3600f, distance));
                    float height = mask * (ridge * peakHeight - 80f + swell * peakHeight * 0.45f + detail) - 40f;
                    vertices[z * stride + x] = new Vector3(wx, height, wz);
                    uvs[z * stride + x] = new Vector2(wx / (extent * 0.09f), Mathf.Clamp01((height + 140f) / (peakHeight * 1.05f)));
                }
            }

            int[] triangles = new int[side * side * 6];
            int index = 0;
            for (int z = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++)
                {
                    int i0 = z * stride + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    triangles[index++] = i0;
                    triangles[index++] = i2;
                    triangles[index++] = i1;
                    triangles[index++] = i1;
                    triangles[index++] = i2;
                    triangles[index++] = i3;
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            Material material = GraphicsKit.Pbr(TerrainPaint.Range(), null, tint, 0.05f, 0f, Vector2.one, name);
            GameObject layer = MeshKit.Create(name, mesh, material, parent);
            layer.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// Rebuilds the forest, keeping clear of the given run corridors. Three conifer species,
        /// saplings, dead snags, low shrubs and frost-whitened trees above the treeline: enough
        /// variety that the slopes stop looking like a single repeated stamp.
        /// </summary>
        public void ScatterTrees(System.Collections.Generic.IReadOnlyList<List<Vector3>> runPaths)
        {
            if (_treeSpots.Count == 0)
                return;

            MeshBuilder trunks = new MeshBuilder();
            MeshBuilder spruce = new MeshBuilder();
            MeshBuilder fir = new MeshBuilder();
            MeshBuilder larch = new MeshBuilder();
            MeshBuilder frostedFoliage = new MeshBuilder();
            MeshBuilder snowCaps = new MeshBuilder();
            MeshBuilder snags = new MeshBuilder();
            MeshBuilder shrubs = new MeshBuilder();
            System.Random attributes = new System.Random(881);

            int planted = 0;
            int cleared = 0;

            for (int i = 0; i < _treeSpots.Count; i++)
            {
                Vector2 spot = _treeSpots[i];
                float height = SampleHeight(spot.x, spot.y);
                if (height < 8f || height > 470f)
                    continue;
                if (SlopeDegrees(spot.x, spot.y) > 36f)
                    continue;
                float padDx = spot.x - 26f;
                float padDz = spot.y - 430f;
                if (padDx * padDx + padDz * padDz < 300f * 300f)
                    continue;
                if (IsNearRuns(runPaths, spot.x, spot.y, 30f))
                    continue;

                // Forest grows in stands, with clearings and avalanche swaths between them.
                float density = Fbm(spot.x * 0.0035f + 11f, spot.y * 0.0035f + 7f, 3);
                float northness = Mathf.Clamp01(-SampleNormal(spot.x, spot.y).z);
                float threshold = 0.44f - northness * 0.08f;
                if (density < threshold)
                {
                    cleared++;
                    continue;
                }

                float altitude = Mathf.Clamp01((height - 60f) / 300f);
                float scale = (0.8f + (float)attributes.NextDouble() * 0.5f) * Mathf.Lerp(1.15f, 0.7f, altitude) * 2.0f;
                Vector3 basePosition = new Vector3(spot.x, height - 0.4f, spot.y);
                float roll = (float)attributes.NextDouble();

                if (roll < 0.06f)
                {
                    // Dead standing timber: trunk plus a few broken branches.
                    float trunkHeight = 3.4f * scale;
                    trunks.AddCylinder(basePosition, 0.22f * scale, trunkHeight, 5);
                    snags.AddCylinder(basePosition, 0.2f * scale, trunkHeight, 5);
                    for (int b = 0; b < 3; b++)
                    {
                        float by = trunkHeight * (0.45f + b * 0.16f);
                        Quaternion yaw = Quaternion.Euler(0f, (float)attributes.NextDouble() * 360f, 0f);
                        snags.AddBox(basePosition + Vector3.up * by + yaw * Vector3.forward * 0.55f * scale,
                            new Vector3(1.1f * scale, 0.14f * scale, 0.14f * scale), yaw);
                    }
                    planted++;
                    continue;
                }

                if (roll < 0.16f)
                {
                    // Low scrub and juniper filling the spaces between the trees.
                    shrubs.AddCone(basePosition + Vector3.up * 0.2f, 1.5f * scale, 1.1f * scale, 6);
                    shrubs.AddCone(basePosition + Vector3.up * 0.55f, 1f * scale, 0.8f * scale, 6);
                    if (attributes.NextDouble() > 0.6)
                        snowCaps.AddCone(basePosition + Vector3.up * 0.95f, 0.75f * scale, 0.4f * scale, 6);
                    planted++;
                    continue;
                }

                if (roll < 0.26f)
                {
                    // Saplings: single narrow cone, no trunk worth drawing.
                    spruce.AddCone(basePosition, 0.75f * scale, 2.6f * scale, 6);
                    if (attributes.NextDouble() > 0.5)
                        snowCaps.AddCone(basePosition + Vector3.up * 1.9f * scale, 0.5f * scale, 0.7f * scale, 6);
                    planted++;
                    continue;
                }

                trunks.AddCylinder(basePosition, 0.26f * scale, 1.5f * scale, 5);
                bool frosted = height > 300f && attributes.NextDouble() > 0.45;
                MeshBuilder needles;
                if (frosted)
                    needles = frostedFoliage;
                else if (roll < 0.55f)
                    needles = spruce;
                else if (roll < 0.82f)
                    needles = fir;
                else
                    needles = larch;

                int tiers = 3;
                for (int tier = 0; tier < tiers; tier++)
                {
                    float tierY = 1.05f + tier * 1.65f;
                    float radius = (2.15f - tier * 0.5f) * scale;
                    float tierHeight = (2.5f - tier * 0.35f) * scale;
                    needles.AddCone(basePosition + Vector3.up * tierY * scale, radius, tierHeight, 6);
                    // Snow load: heavier higher up and on the shaded side of the mountain.
                    float load = Mathf.Lerp(0.5f, 1f, altitude) * (0.55f + northness * 0.6f);
                    if (attributes.NextDouble() < load)
                    {
                        snowCaps.AddCone(
                            basePosition + Vector3.up * (tierY + 0.62f) * scale,
                            radius * 0.72f,
                            tierHeight * 0.52f,
                            6);
                    }
                }
                planted++;
            }

            Transform forest = transform.Find("Forest");
            if (forest == null)
            {
                GameObject forestObject = new GameObject("Forest");
                forestObject.transform.SetParent(transform, false);
                forest = forestObject.transform;
            }
            else
            {
                for (int i = forest.childCount - 1; i >= 0; i--)
                {
                    Transform child = forest.GetChild(i);
                    if (Application.isPlaying)
                        Destroy(child.gameObject);
                    else
                        DestroyImmediate(child.gameObject);
                }
            }

            if (trunks.Triangles.Count > 0)
            {
                Material trunkMaterial = GraphicsKit.Pbr(GraphicsKit.Timber(128, 21), null,
                    new Color(0.62f, 0.55f, 0.48f), 0.02f, 0f, new Vector2(1f, 3f), "tree trunk");
                MeshKit.Create("Trunks", trunks.ToMesh("Tree trunks"), trunkMaterial, forest);
                MeshKit.Create("Spruce", spruce.ToMesh("Spruce foliage"),
                    GraphicsKit.Pbr(null, null, new Color(0.055f, 0.17f, 0.125f), 0.05f, 0f, Vector2.one, "spruce"), forest);
                MeshKit.Create("Fir", fir.ToMesh("Fir foliage"),
                    GraphicsKit.Pbr(null, null, new Color(0.09f, 0.24f, 0.17f), 0.05f, 0f, Vector2.one, "fir"), forest);
                MeshKit.Create("Larch", larch.ToMesh("Larch foliage"),
                    GraphicsKit.Pbr(null, null, new Color(0.2f, 0.29f, 0.16f), 0.05f, 0f, Vector2.one, "larch"), forest);
                MeshKit.Create("Frosted", frostedFoliage.ToMesh("Frosted foliage"),
                    GraphicsKit.Pbr(null, null, new Color(0.62f, 0.72f, 0.72f), 0.12f, 0f, Vector2.one, "frosted"), forest);
                MeshKit.Create("Snags", snags.ToMesh("Dead trees"),
                    GraphicsKit.Pbr(null, null, new Color(0.33f, 0.29f, 0.26f), 0.03f, 0f, Vector2.one, "snag"), forest);
                MeshKit.Create("Shrubs", shrubs.ToMesh("Shrubs"),
                    GraphicsKit.Pbr(null, null, new Color(0.16f, 0.22f, 0.18f), 0.05f, 0f, Vector2.one, "shrub"), forest);
                MeshKit.Create("Snow caps", snowCaps.ToMesh("Tree snow"),
                    GraphicsKit.Pbr(TerrainPaint.Macro(), null, new Color(1f, 1f, 1f), 0.3f, 0f, Vector2.one, "tree snow"), forest);
            }

            if (planted == 0)
                Debug.LogWarning("AlpineTerrain: no trees were planted; check the height field.");

        }

        private static bool IsNearRuns(System.Collections.Generic.IReadOnlyList<List<Vector3>> runPaths, float x, float z, float clearance)
        {
            if (runPaths == null)
                return false;
            float limit = clearance * clearance;
            for (int r = 0; r < runPaths.Count; r++)
            {
                List<Vector3> path = runPaths[r];
                if (path == null)
                    continue;
                for (int i = 0; i < path.Count - 1; i++)
                {
                    Vector3 a = path[i];
                    Vector3 b = path[i + 1];
                    Vector3 point = new Vector3(x, 0f, z);
                    Vector3 start = new Vector3(a.x, 0f, a.z);
                    Vector3 end = new Vector3(b.x, 0f, b.z);
                    Vector3 segment = end - start;
                    float t = segment.sqrMagnitude < 0.001f ? 0f : Mathf.Clamp01(Vector3.Dot(point - start, segment) / segment.sqrMagnitude);
                    Vector3 closest = start + segment * t;
                    if ((closest - point).sqrMagnitude < limit)
                        return true;
                }
            }
            return false;
        }
    }
}
