using System.Collections.Generic;
using UnityEngine;

namespace AlpineResort.Game
{
    public enum MountainProfile
    {
        Stratton,
        DenverFrontRange,
        WhistlerBlackcomb
    }

    /// <summary>The mountain itself: analytic height field plus a generated mesh, trees and backdrop peaks.</summary>
    public sealed class AlpineTerrain : MonoBehaviour
    {
        public const float Size = 1400f;
        // World X/Z are projected from the DEM in metres so its geographic latitude
        // spacing does not squash the mountain north-to-south.
        public const float StrattonWorldToMeters = 4f;
        // Calibrated to approximately 2,000 ft from the base to the summit on the DEM.
        public const float StrattonVerticalScale = 0.27637f;
        // A tighter grid keeps the long ridges and run edges smooth in the close resort camera.
        // The visual surface remains dense enough to hold the DEM contour at normal zoom,
        // while the collider gets its own coarser grid for faster PhysX cooking and raycasts.
        public const int Cells = 512;
        // 254 cells keeps the collider below Unity's 16-bit mesh index limit.
        private const int ColliderCells = 254;
        public static MountainProfile ActiveProfile = MountainProfile.Stratton;
        // Full-mountain starts let the forest run right up to the piste edge; the
        // starter layout keeps a wide cleared corridor around its two trails.
        public static bool BorderTrails = true;
        private static int _forestCandidates = 18000;
        private static int _visualCells = 212;

        public static void SetDetailLevel(int graphicsPreset)
        {
            _forestCandidates = graphicsPreset <= 0 ? 12000
                : graphicsPreset == 1 ? 18000
                : 24000;
            _visualCells = graphicsPreset <= 0 ? 96
                : graphicsPreset == 1 ? 128
                : 160;
        }

        private Mesh _mesh;
        private Mesh _collisionMesh;
        private MeshCollider _collider;
        private MeshRenderer _terrainRenderer;
        private Material _terrainMaterial;
        private Texture2D _seasonalTexture;
        private Color32[] _winterPixels;
        private Color32[] _summerPixels;
        private Color32[] _seasonalPixels;
        private float _lastSnowCoverage = -1f;
        private const int ForestChunkSide = 4;
        private Transform[] _forestChunks;
        private bool _forestBuilt;
        private readonly List<MeshRenderer> _treeSnowRenderers = new List<MeshRenderer>();
        private readonly List<MeshRenderer> _treeSnowLodRenderers = new List<MeshRenderer>();
        private readonly List<Vector2> _treeSpots = new List<Vector2>();
        private static Texture2D _snowTexture;
        private static Texture2D _standardSnowTexture;
        private static Texture2D _whistlerSnowTexture;
        private static Color[] _whistlerSummerPixels;
        private static Texture2D _snowNormalTexture;
        private static Texture2D _rangeTexture;
        // USGS 3DEP bare-earth DEM, resampled from the Stratton Mountain, Vermont area.
        // Stored as little-endian decimetres with a 300 m offset in Resources/Stratton_DEM.bytes.
        private const int StrattonDemSide = 640;
        private const float DemWest = -72.944654f;
        private const float DemEast = -72.872654f;
        private const float DemSouth = 43.068183f;
        private const float DemNorth = 43.140183f;
        private const float BaseLongitude = -72.90814f;
        private const float BaseLatitude = 43.11344f;
        private static ushort[] _strattonDem;

        // Whistler Blackcomb is a real 12.8 km x 12.2 km piece of the Fitzsimmons
        // Range. These bounds contain both summits, the village and the base areas.
        // The DEM is stored as 10 cm decimetres, north-up, 1024 x 1024.
        private const int WhistlerDemSide = 1024;
        private const float WhistlerWest = -123.04f;
        private const float WhistlerEast = -122.86f;
        private const float WhistlerSouth = 50.04f;
        private const float WhistlerNorth = 50.15f;
        private const float WhistlerBaseElevation = 653f;
        // 1,528 m of real relief becomes 163 world units: 1 world unit vertically
        // and horizontally both represent about 9 m, so the DEM is not exaggerated.
        private const float WhistlerVerticalScale = 0.107f;
        // 12.8 km across 1,400 world units, with a little latitude compression;
        // 9 m/unit is the working conversion used by runs, lifts and the skier.
        public const float WhistlerHorizontalMetersPerWorldUnit = 9f;
        private static ushort[] _whistlerDem;

        public static float HorizontalWorldToMeters
        {
            get
            {
                if (ActiveProfile == MountainProfile.WhistlerBlackcomb) return WhistlerHorizontalMetersPerWorldUnit;
                return ActiveProfile == MountainProfile.Stratton ? StrattonWorldToMeters : 1f;
            }
        }

        public static float VerticalWorldToMeters
        {
            get
            {
                if (ActiveProfile == MountainProfile.WhistlerBlackcomb) return 1f / WhistlerVerticalScale;
                return HorizontalWorldToMeters;
            }
        }

        public Mesh TerrainMesh
        {
            get { return _mesh; }
        }

        public Collider SurfaceCollider
        {
            get { return _collider; }
        }

        public static float SampleHeight(float x, float z)
        {
            if (ActiveProfile == MountainProfile.WhistlerBlackcomb)
                return SampleWhistlerHeight(x, z);
            if (ActiveProfile == MountainProfile.Stratton && TrySampleStrattonHeight(x, z, out float strattonHeight))
                return strattonHeight;

            // Analytic fallback when the Stratton DEM resource is unavailable.
            // Neighboring peaks live in the distant range mesh so playable trails
            // cannot accidentally run over them.
            float centerX = ActiveProfile == MountainProfile.Stratton ? 10f : -270f;
            float centerZ = ActiveProfile == MountainProfile.Stratton ? -450f : -520f;
            float radiusX = ActiveProfile == MountainProfile.Stratton ? 535f : 650f;
            float radiusZ = ActiveProfile == MountainProfile.Stratton ? 500f : 620f;
            float dx = (x - centerX) / radiusX;
            float dz = (z - centerZ) / radiusZ;
            float distance = Mathf.Sqrt(dx * dx + dz * dz);
            float shape = Mathf.Clamp01(1f - distance);
            shape = shape * shape * (3f - 2f * shape);
            float summitHeight = ActiveProfile == MountainProfile.Stratton ? 152.4f : 760f;
            float height = summitHeight * Mathf.Pow(shape, 1.32f);

            // Stepped foothills / base plain. The east-facing apron is kept low, clear,
            // and physically separate from the backcountry ridges.
            float valley = ActiveProfile == MountainProfile.Stratton
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(65f, 235f, z))
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(50f, 285f, z));
            height *= Mathf.Lerp(1f, 0.008f, valley);

            // Wind-carved ridgelines and glacial bowls are layered at several scales.
            float elevation = Mathf.Clamp01(height / 120f);
            float broadRidges = (Fbm(x * 0.0032f + 13.7f, z * 0.0032f + 4.1f, 5) - 0.5f) * 58f;
            float glacialRibs = (Fbm(x * 0.009f + 41.3f, z * 0.009f + 22.9f, 4) - 0.5f) * 27f;
            float microRelief = (Fbm(x * 0.027f + 2.5f, z * 0.027f + 9.5f, 3) - 0.5f) * 7f;
            height += (broadRidges + glacialRibs + microRelief) * elevation;

            // Flattened pad where the base area sits.
            float padDx = x - 10f;
            float padDz = z - 165f;
            float pad = Mathf.Clamp01(1f - Mathf.Sqrt(padDx * padDx + padDz * padDz) / 105f);
            pad = pad * pad * (3f - 2f * pad);
            height = Mathf.Lerp(height, 3.5f, pad * 0.92f);

            return Mathf.Max(0f, height);
        }

        /// <summary>
        /// Samples the real Whistler Blackcomb DEM. World X/Z is a direct
        /// equirectangular projection of 50.04..50.15 N, 123.04..122.86 W, so the
        /// summits land at their actual relative positions: Whistler south-west of
        /// the village and Blackcomb north-east of it.
        /// </summary>
        private static float SampleWhistlerHeight(float x, float z)
        {
            float height;
            if (!TrySampleWhistlerHeight(x, z, out height))
            {
                // Resource-missing fallback. It still uses the real summit anchors
                // instead of the old invented center, so a broken import degrades
                // visibly rather than silently becoming a different mountain.
                const float scale = WhistlerVerticalScale;
                float whistler = Massif(x, z, -58f, -456f, 390f, 350f,
                    (2181f - WhistlerBaseElevation) * scale, 1.08f);
                float blackcomb = Massif(x, z, 616f, -173f, 380f, 340f,
                    (2436f - WhistlerBaseElevation) * scale, 1.10f);
                height = Mathf.Max(whistler, blackcomb);
            }

            // Flat pads for the two village bases. Everything between them stays
            // as real ski terrain; flattening the whole valley would erase the
            // Fitzsimmons Creek profile that makes the layout recognizable.
            height = FlattenPad(height, x, z, 0f, 300f, 150f, 2.4f);
            // Creekside is the second real Whistler portal at the south end.
            height = FlattenPad(height, x, z, -301f, -17f, 110f, 2.0f);
            // Upper Village / Blackcomb base shares the same valley bench.
            height = FlattenPad(height, x, z, 20f, 260f, 105f, 1.6f);
            return Mathf.Max(0f, height);
        }

        private static bool TrySampleWhistlerHeight(float x, float z, out float height)
        {
            height = 0f;
            if (_whistlerDem == null)
            {
                TextAsset asset = Resources.Load<TextAsset>("Whistler_DEM");
                if (asset == null || asset.bytes.Length != WhistlerDemSide * WhistlerDemSide * 2)
                    return false;
                byte[] bytes = asset.bytes;
                _whistlerDem = new ushort[WhistlerDemSide * WhistlerDemSide];
                for (int i = 0; i < _whistlerDem.Length; i++)
                    _whistlerDem[i] = (ushort)(bytes[i * 2] | (bytes[i * 2 + 1] << 8));
            }

            float longitude = WhistlerWest + (x + Size * 0.5f) / Size * (WhistlerEast - WhistlerWest);
            float latitude = WhistlerSouth + (z + Size * 0.5f) / Size * (WhistlerNorth - WhistlerSouth);
            float u = Mathf.Clamp01(Mathf.InverseLerp(WhistlerWest, WhistlerEast, longitude)) * (WhistlerDemSide - 1);
            float v = (1f - Mathf.Clamp01(Mathf.InverseLerp(WhistlerSouth, WhistlerNorth, latitude))) * (WhistlerDemSide - 1);
            int x0 = Mathf.FloorToInt(u);
            int z0 = Mathf.FloorToInt(v);
            int x1 = Mathf.Min(x0 + 1, WhistlerDemSide - 1);
            int z1 = Mathf.Min(z0 + 1, WhistlerDemSide - 1);
            float fx = u - x0;
            float fz = v - z0;
            float h00 = _whistlerDem[z0 * WhistlerDemSide + x0] * 0.1f;
            float h10 = _whistlerDem[z0 * WhistlerDemSide + x1] * 0.1f;
            float h01 = _whistlerDem[z1 * WhistlerDemSide + x0] * 0.1f;
            float h11 = _whistlerDem[z1 * WhistlerDemSide + x1] * 0.1f;
            float elevation = Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fz);
            height = (elevation - WhistlerBaseElevation) * WhistlerVerticalScale;
            return true;
        }

        private static float Massif(float x, float z, float centerX, float centerZ,
            float radiusX, float radiusZ, float summitHeight, float power)
        {
            float dx = (x - centerX) / radiusX;
            float dz = (z - centerZ) / radiusZ;
            float distance = Mathf.Sqrt(dx * dx + dz * dz);
            float shape = Mathf.Clamp01(1f - distance);
            shape = shape * shape * (3f - 2f * shape);
            return summitHeight * Mathf.Pow(shape, power);
        }

        private static float FlattenPad(float height, float x, float z, float centerX, float centerZ,
            float radius, float padHeight)
        {
            float dx = x - centerX;
            float dz = z - centerZ;
            float pad = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dz * dz) / radius);
            pad = pad * pad * (3f - 2f * pad);
            return Mathf.Lerp(height, padHeight, pad * 0.92f);
        }

        private static bool TrySampleStrattonHeight(float x, float z, out float height)
        {
            height = 0f;
            if (_strattonDem == null)
            {
                TextAsset asset = Resources.Load<TextAsset>("Stratton_DEM");
                if (asset == null || asset.bytes.Length != StrattonDemSide * StrattonDemSide * 2)
                    return false;
                byte[] bytes = asset.bytes;
                _strattonDem = new ushort[StrattonDemSide * StrattonDemSide];
                for (int i = 0; i < _strattonDem.Length; i++)
                    _strattonDem[i] = (ushort)(bytes[i * 2] | (bytes[i * 2 + 1] << 8));
            }

            // Anchor the known Stratton base-lodge coordinate to the existing in-game
            // plaza. Convert horizontal world metres to local east/north distances;
            // mapping the full lat/lon rectangle to a square had compressed the
            // summit-to-base north/south profile and made the mountain too steep.
            const float MetersPerDegreeLatitude = 111132f;
            float longitudeMetersPerDegree = 111320f * Mathf.Cos(BaseLatitude * Mathf.Deg2Rad);
            float longitude = BaseLongitude + (x - 10f) * StrattonWorldToMeters / longitudeMetersPerDegree;
            float latitude = BaseLatitude + (z - 180f) * StrattonWorldToMeters / MetersPerDegreeLatitude;
            float u = Mathf.Clamp01(Mathf.InverseLerp(DemWest, DemEast, longitude)) * (StrattonDemSide - 1);
            float v = (1f - Mathf.Clamp01(Mathf.InverseLerp(DemSouth, DemNorth, latitude))) * (StrattonDemSide - 1);
            int x0 = Mathf.FloorToInt(u);
            int z0 = Mathf.FloorToInt(v);
            int x1 = Mathf.Min(x0 + 1, StrattonDemSide - 1);
            int z1 = Mathf.Min(z0 + 1, StrattonDemSide - 1);
            float fx = u - x0;
            float fz = v - z0;
            float h00 = _strattonDem[z0 * StrattonDemSide + x0] * 0.1f - 300f;
            float h10 = _strattonDem[z0 * StrattonDemSide + x1] * 0.1f - 300f;
            float h01 = _strattonDem[z1 * StrattonDemSide + x0] * 0.1f - 300f;
            float h11 = _strattonDem[z1 * StrattonDemSide + x1] * 0.1f - 300f;
            float elevation = Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fz);

            // Convert the DEM into an approximately 2,000 ft playable vertical while retaining
            // its real contour and horizontal footprint.
            height = (elevation - 649f) * StrattonVerticalScale;
            float padDx = x - 10f;
            float padDz = z - 180f;
            float pad = Mathf.Clamp01(1f - Mathf.Sqrt(padDx * padDx + padDz * padDz) / 88f);
            pad = pad * pad * (3f - 2f * pad);
            height = Mathf.Lerp(height, 0.7f, pad * 0.9f);
            return true;
        }

        public static bool IsOnPlayableSlope(float x, float z)
        {
            if (ActiveProfile == MountainProfile.WhistlerBlackcomb)
            {
                float peakX = (x - 170f) / 680f;
                float peakZ = (z + 100f) / 620f;
                bool mountain = peakX * peakX + peakZ * peakZ <= 1.05f && SampleHeight(x, z) > 1.1f;
                float villageX = x / 190f;
                float villageZ = (z - 300f) / 150f;
                float creekX = (x + 60f) / 125f;
                float creekZ = (z - 110f) / 115f;
                float blackX = (x - 20f) / 155f;
                float blackZ = (z - 260f) / 135f;
                return mountain || villageX * villageX + villageZ * villageZ <= 1f
                    || creekX * creekX + creekZ * creekZ <= 1f
                    || blackX * blackX + blackZ * blackZ <= 1f;
            }
            if (ActiveProfile == MountainProfile.Stratton)
            {
                float slopeDx = (x + 150f) / 565f;
                float slopeDz = (z + 75f) / 650f;
                float apronX = (x - 10f) / 185f;
                float apronZ = (z - 180f) / 160f;
                bool baseApronArea = apronX * apronX + apronZ * apronZ <= 1f;
                return baseApronArea || (slopeDx * slopeDx + slopeDz * slopeDz <= 1.04f && SampleHeight(x, z) > 0.8f);
            }
            float centerX = ActiveProfile == MountainProfile.Stratton ? 10f : -270f;
            float centerZ = ActiveProfile == MountainProfile.Stratton ? -450f : -520f;
            float radiusX = ActiveProfile == MountainProfile.Stratton ? 560f : 670f;
            float radiusZ = ActiveProfile == MountainProfile.Stratton ? 530f : 650f;
            float dx = (x - centerX) / radiusX;
            float dz = (z - centerZ) / radiusZ;
            float baseX = x - 10f;
            float baseZ = z - 165f;
            bool baseApron = baseX * baseX / (190f * 190f) + baseZ * baseZ / (175f * 175f) <= 1f;
            return (dx * dx + dz * dz <= 1.02f && SampleHeight(x, z) > 1.5f) || baseApron;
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
            BuildBackdrop();
            // The forest is built after the lift/run network exists. Doing it here
            // and again after seeding doubled the most expensive load step.
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh);
                else DestroyImmediate(_mesh);
            }
            if (_collisionMesh != null)
            {
                if (Application.isPlaying) Destroy(_collisionMesh);
                else DestroyImmediate(_collisionMesh);
            }
            if (_seasonalTexture != null)
            {
                if (Application.isPlaying) Destroy(_seasonalTexture);
                else DestroyImmediate(_seasonalTexture);
            }
        }

        private void BuildMesh()
        {
            int side = _visualCells + 1;
            Vector3[] vertices = new Vector3[side * side];
            Vector2[] uvs = new Vector2[side * side];
            float half = Size * 0.5f;
            float step = Size / _visualCells;

            for (int z = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++)
                {
                    float wx = -half + x * step;
                    float wz = -half + z * step;
                    float height = SampleHeight(wx, wz);
                    vertices[z * side + x] = new Vector3(wx, height, wz);
                    uvs[z * side + x] = ActiveProfile == MountainProfile.WhistlerBlackcomb
                        ? new Vector2((wx + Size * 0.5f) / Size, (wz + Size * 0.5f) / Size)
                        : new Vector2(wx / 26f, wz / 26f);
                }
            }

            List<int> snowTriangles = new List<int>(_visualCells * _visualCells * 6);
            for (int z = 0; z < _visualCells; z++)
            {
                for (int x = 0; x < _visualCells; x++)
                {
                    int i0 = z * side + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + side;
                    int i3 = i2 + 1;
                    snowTriangles.Add(i0);
                    snowTriangles.Add(i2);
                    snowTriangles.Add(i1);
                    snowTriangles.Add(i1);
                    snowTriangles.Add(i2);
                    snowTriangles.Add(i3);
                }
            }

            _mesh = new Mesh();
            _mesh.name = "Alpine Terrain Mesh";
            _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.vertices = vertices;
            _mesh.uv = uvs;
            _mesh.subMeshCount = 1;
            _mesh.SetTriangles(snowTriangles, 0, false);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();

            MeshFilter filter = gameObject.GetComponent<MeshFilter>();
            if (filter == null)
                filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = _mesh;

            MeshRenderer renderer = gameObject.GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = gameObject.AddComponent<MeshRenderer>();
            _terrainRenderer = renderer;
            Color[] generatedSummer = null;
            if (ActiveProfile == MountainProfile.WhistlerBlackcomb)
            {
                if (_whistlerSnowTexture == null)
                    _whistlerSnowTexture = CreateWhistlerGroundTexture(out _whistlerSummerPixels);
                _snowTexture = _whistlerSnowTexture;
                generatedSummer = _whistlerSummerPixels;
            }
            else
            {
                if (_standardSnowTexture == null)
                    _standardSnowTexture = CreateSnowAlbedoTexture();
                _snowTexture = _standardSnowTexture;
            }
            if (_snowNormalTexture == null)
                _snowNormalTexture = CreateSnowNormalTexture();
            // Whistler's UVs are already normalized to the playable mesh, so keep the
            // sampled DEM albedo exactly registered to the terrain (no 10% stretch).
            Vector2 terrainTiling = ActiveProfile == MountainProfile.WhistlerBlackcomb
                ? Vector2.one : new Vector2(1.1f, 1.1f);
            Material snowMaterial = MeshKit.Textured(_snowTexture, Color.white, 0.24f, terrainTiling);
            _terrainMaterial = snowMaterial;
            // A smaller seasonal blend texture keeps the daily colour update quick. The
            // terrain albedo uses this blend texture, so its size sets close-up grain detail.
            int preset = Mathf.Clamp(PlayerPrefs.GetInt("GlacierRidge.GraphicsPreset", 1), 0, 2);
            int seasonalSize = ActiveProfile == MountainProfile.WhistlerBlackcomb ? 512
                : preset <= 0 ? 320 : preset == 1 ? 512 : 768;
            Color[] winterSource = _snowTexture.GetPixels();
            Color[] winterColors = ResampleGroundPixels(winterSource, _snowTexture.width, seasonalSize);
            Color[] summerColors = generatedSummer != null && generatedSummer.Length == seasonalSize * seasonalSize
                ? generatedSummer : ResampleGroundPixels(
                    generatedSummer ?? CreateSummerGroundPixels(_snowTexture.width, _snowTexture.height),
                    _snowTexture.width, seasonalSize);
            _winterPixels = ToColor32(winterColors);
            _summerPixels = ToColor32(summerColors);
            _seasonalPixels = new Color32[_winterPixels.Length];
            _seasonalTexture = new Texture2D(seasonalSize, seasonalSize, TextureFormat.RGBA32, true, true);
            _seasonalTexture.name = "Seasonal alpine ground and snow";
            _seasonalTexture.wrapMode = ActiveProfile == MountainProfile.WhistlerBlackcomb
                ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            _seasonalTexture.filterMode = FilterMode.Trilinear;
            _seasonalTexture.anisoLevel = 12;
            snowMaterial.mainTexture = _seasonalTexture;
            if (snowMaterial.HasProperty("_BumpMap"))
            {
                snowMaterial.SetTexture("_BumpMap", _snowNormalTexture);
                if (ActiveProfile == MountainProfile.WhistlerBlackcomb)
                    snowMaterial.SetTextureScale("_BumpMap", new Vector2(24f, 24f));
                if (snowMaterial.HasProperty("_BumpScale"))
                    // Keep fine snow grain visible without making every gentle slope look rocky.
                    snowMaterial.SetFloat("_BumpScale", 0.18f);
                snowMaterial.EnableKeyword("_NORMALMAP");
            }
            renderer.sharedMaterial = snowMaterial;
            renderer.sharedMaterial.enableInstancing = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;

            _collider = GetComponent<MeshCollider>();
            if (_collider == null)
                _collider = gameObject.AddComponent<MeshCollider>();
            _collider.sharedMesh = null;
            _collisionMesh = BuildCollisionMesh(ColliderCells);
            _collider.sharedMesh = _collisionMesh;
        }

        private static Mesh BuildCollisionMesh(int cells)
        {
            int side = cells + 1;
            float half = Size * 0.5f;
            float step = Size / cells;
            Vector3[] vertices = new Vector3[side * side];
            int[] triangles = new int[cells * cells * 6];
            for (int z = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++)
                {
                    float wx = -half + x * step;
                    float wz = -half + z * step;
                    vertices[z * side + x] = new Vector3(wx, SampleHeight(wx, wz), wz);
                }
            }

            int index = 0;
            for (int z = 0; z < cells; z++)
            {
                for (int x = 0; x < cells; x++)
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

            Mesh mesh = new Mesh();
            mesh.name = "Alpine Terrain Collision Mesh";
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        public void SetSeasonalSnowCoverage(float coverage)
        {
            if (_terrainMaterial == null || _seasonalTexture == null || _winterPixels == null || _summerPixels == null)
                return;
            coverage = Mathf.Clamp01(coverage);
            if (_lastSnowCoverage >= 0f && Mathf.Abs(coverage - _lastSnowCoverage) < 0.025f)
                return;
            _lastSnowCoverage = coverage;
            bool showTreeSnow = coverage >= 0.22f;
            for (int i = 0; i < _treeSnowRenderers.Count; i++)
                if (_treeSnowRenderers[i] != null && _treeSnowRenderers[i].gameObject.activeSelf != showTreeSnow)
                    _treeSnowRenderers[i].gameObject.SetActive(showTreeSnow);
            for (int i = 0; i < _treeSnowLodRenderers.Count; i++)
                if (_treeSnowLodRenderers[i] != null && _treeSnowLodRenderers[i].gameObject.activeSelf != showTreeSnow)
                    _treeSnowLodRenderers[i].gameObject.SetActive(showTreeSnow);
            int blend = Mathf.RoundToInt(coverage * 256f);
            int inverse = 256 - blend;
            for (int i = 0; i < _seasonalPixels.Length; i++)
            {
                Color32 winter = _winterPixels[i];
                Color32 summer = _summerPixels[i];
                _seasonalPixels[i] = new Color32(
                    (byte)((summer.r * inverse + winter.r * blend + 128) >> 8),
                    (byte)((summer.g * inverse + winter.g * blend + 128) >> 8),
                    (byte)((summer.b * inverse + winter.b * blend + 128) >> 8),
                    255);
            }
            _seasonalTexture.SetPixels32(_seasonalPixels);
            _seasonalTexture.Apply(true, false);
            _terrainMaterial.mainTexture = _seasonalTexture;
        }

        private static Color32[] ToColor32(Color[] colors)
        {
            Color32[] converted = new Color32[colors.Length];
            for (int i = 0; i < colors.Length; i++)
                converted[i] = colors[i];
            return converted;
        }

        private static Color[] ResampleGroundPixels(Color[] source, int sourceSize, int targetSize)
        {
            if (source == null || sourceSize == targetSize)
                return source;
            Color[] target = new Color[targetSize * targetSize];
            for (int y = 0; y < targetSize; y++)
            {
                int sy = Mathf.Min(sourceSize - 1, y * sourceSize / targetSize);
                for (int x = 0; x < targetSize; x++)
                {
                    int sx = Mathf.Min(sourceSize - 1, x * sourceSize / targetSize);
                    target[y * targetSize + x] = source[sy * sourceSize + sx];
                }
            }
            return target;
        }

        private static Color[] CreateSummerGroundPixels(int width, int height)
        {
            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)height;
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width;
                    float broad = TileNoise(u, v, 6f, 29f);
                    float grass = TileNoise(u, v, 31f, 11f);
                    float rock = TileNoise(u, v, 89f, 47f);
                    float blend = Mathf.Clamp01((broad * 0.6f + grass * 0.4f - 0.34f) * 1.8f);
                    Color soil = new Color(0.22f, 0.19f, 0.14f);
                    Color vegetation = new Color(0.22f, 0.29f, 0.16f);
                    Color ground = Color.Lerp(soil, vegetation, blend);
                    ground *= 0.82f + grass * 0.28f;
                    ground = Color.Lerp(ground, new Color(0.39f, 0.37f, 0.34f), Mathf.Clamp01((rock - 0.56f) * 2f));
                    pixels[y * width + x] = ground;
                }
            }
            return pixels;
        }

        private static Texture2D CreateSnowNormalTexture()
        {
            const int size = 512;
            const float normalStrength = 2.8f;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            texture.name = "Fine wind-packed snow normal";
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 8;
            float[] heights = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    heights[y * size + x] = (TileNoise(u, v, 7f, 3f) * 0.58f +
                        TileNoise(u, v, 23f, 17f) * 0.29f + TileNoise(u, v, 61f, 41f) * 0.13f);
                }
            }
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                int ym = ((y - 1 + size) % size) * size;
                int yp = ((y + 1) % size) * size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (heights[y * size + xp] - heights[y * size + xm]) * normalStrength;
                    float dy = (heights[yp + x] - heights[ym + x]) * normalStrength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f,
                        n.z * 0.5f + 0.5f, 1f);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        /// <summary>
        /// Bakes the real DEM into the terrain albedo. The old texture was tileable
        /// noise stretched over the mesh, which made every mountain read the same;
        /// this one follows Whistler's real ridge lines and cliff bands.
        /// </summary>
        private static Texture2D CreateWhistlerGroundTexture(out Color[] summerPixels)
        {
            // 512² is enough for the 1,400-unit terrain tile and cuts the DEM
            // bake to a quarter of the pixels; the 1024² DEM still drives geometry.
            const int size = 512;
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            Color[] winterPixels;
            CreateWhistlerGroundPixels(size, out winterPixels, out summerPixels);

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            texture.name = "Whistler Blackcomb real elevation snow";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 12;
            texture.SetPixels(winterPixels);
            texture.Apply(true, false);
            watch.Stop();
            Debug.Log("[terrain] baked Whistler DEM albedo in " + watch.ElapsedMilliseconds + " ms");
            return texture;
        }

        private static void CreateWhistlerGroundPixels(int size, out Color[] winterPixels, out Color[] summerPixels)
        {
            winterPixels = new Color[size * size];
            summerPixels = new Color[size * size];
            float half = Size * 0.5f;
            float step = Size / size;
            Color winterSnow = new Color(0.88f, 0.93f, 0.99f);
            Color winterShade = new Color(0.70f, 0.80f, 0.90f);
            Color rock = new Color(0.29f, 0.29f, 0.31f);
            Color meadow = new Color(0.24f, 0.34f, 0.18f);
            Color alpine = new Color(0.42f, 0.42f, 0.36f);
            Color summerSnow = new Color(0.88f, 0.91f, 0.94f);

            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                float z = -half + v * Size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float wx = -half + u * Size;
                    float height = SampleWhistlerHeight(wx, z);
                    float dx = (SampleWhistlerHeight(wx + step, z) - SampleWhistlerHeight(wx - step, z)) / (2f * step);
                    float dz = (SampleWhistlerHeight(wx, z + step) - SampleWhistlerHeight(wx, z - step)) / (2f * step);
                    float slope = Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
                    float altitude = Mathf.Clamp01(height / 165f);
                    float cliff = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(31f, 53f, slope));
                    float upperCliff = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(105f, 160f, height)) * 0.32f;
                    float rockMask = Mathf.Clamp01(cliff * 0.92f + upperCliff * cliff);
                    float grain = (TileNoise(u, v, 96f, 43f) - 0.5f) * 0.055f +
                        (TileNoise(u, v, 19f, 7f) - 0.5f) * 0.035f;

                    Color winter = Color.Lerp(winterSnow, winterShade, (1f - altitude) * 0.38f);
                    winter = Color.Lerp(winter, rock, rockMask);
                    winter.r = Mathf.Clamp01(winter.r + grain);
                    winter.g = Mathf.Clamp01(winter.g + grain);
                    winter.b = Mathf.Clamp01(winter.b + grain * 0.7f);
                    winter.a = 1f;
                    winterPixels[y * size + x] = winter;

                    float green = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(78f, 176f, height));
                    Color summer = Color.Lerp(alpine, meadow, green);
                    summer = Color.Lerp(summer, rock, rockMask * 0.85f);
                    float highSnow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(132f, 163f, height)) * 0.55f;
                    summer = Color.Lerp(summer, summerSnow, highSnow);
                    summer.r = Mathf.Clamp01(summer.r + grain * 0.5f);
                    summer.g = Mathf.Clamp01(summer.g + grain * 0.5f);
                    summer.b = Mathf.Clamp01(summer.b + grain * 0.5f);
                    summer.a = 1f;
                    summerPixels[y * size + x] = summer;
                }
            }
        }

        private static Texture2D CreateSnowAlbedoTexture()
        {
            int preset = PlayerPrefs.GetInt("GlacierRidge.GraphicsPreset", 1);
            const int fullSize = 1024;
            int size = preset <= 0 ? 512 : preset == 1 ? 768 : fullSize;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            texture.name = "Layered wind-packed alpine snow";
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 12;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float broad = TileNoise(u, v, 5f, 19f);
                    float grains = TileNoise(u, v, 23f, 43f);
                    float crystals = TileNoise(u, v, 83f, 7f);
                    float warpedU = Mathf.Repeat(u + broad * 0.025f, 1f);
                    float warpedV = Mathf.Repeat(v + broad * 0.012f, 1f);
                    float windWarp = TileNoise(warpedU, warpedV, 37f, 31f);
                    float windStrata = Mathf.Sin((v * 94f + windWarp * 7f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float detail = (broad - 0.5f) * 0.10f + (grains - 0.5f) * 0.045f +
                        (crystals - 0.5f) * 0.025f + (windStrata - 0.5f) * 0.012f;
                    float blueShade = Mathf.Clamp01(0.5f + (0.5f - broad) * 0.45f);
                    // Neutral/cool whites prevent warm renderer lighting from turning snow yellow.
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(0.94f + detail * 0.72f),
                        Mathf.Clamp01(0.965f + detail * 0.72f),
                        Mathf.Clamp01(0.995f + detail * 0.72f + blueShade * 0.008f), 1f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static float TileNoise(float u, float v, float frequency, float seed)
        {
            float fu = u * frequency;
            float fv = v * frequency;
            float tx = u * u * (3f - 2f * u);
            float ty = v * v * (3f - 2f * v);
            float a = Mathf.Lerp(Mathf.PerlinNoise(fu + seed, fv + seed), Mathf.PerlinNoise(fu - frequency + seed, fv + seed), tx);
            float b = Mathf.Lerp(Mathf.PerlinNoise(fu + seed, fv - frequency + seed), Mathf.PerlinNoise(fu - frequency + seed, fv - frequency + seed), tx);
            return Mathf.Lerp(a, b, ty);
        }

        /// <summary>A surrounding range built from ridged noise, so the horizon isn't a row of triangles.</summary>
        private void BuildBackdrop()
        {
            GameObject backdrop = new GameObject("Distant range");
            backdrop.transform.SetParent(transform, false);

            const int side = 90;
            const float extent = 4600f;
            Vector3[] vertices = new Vector3[(side + 1) * (side + 1)];
            Vector2[] uvs = new Vector2[(side + 1) * (side + 1)];

            for (int z = 0; z <= side; z++)
            {
                for (int x = 0; x <= side; x++)
                {
                    float wx = -extent * 0.5f + extent * x / side;
                    float wz = -extent * 0.5f + extent * z / side;
                    float distance = Mathf.Sqrt(wx * wx + wz * wz);
                    float ridgeNoise = 1f - Mathf.Abs(Fbm(wx * 0.0016f + 31f, wz * 0.0016f + 17f, 5) * 2f - 1f);
                    float swell = Fbm(wx * 0.0007f + 5f, wz * 0.0007f + 9f, 3);
                    float mask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(700f, 1500f, distance));
                    float height = mask * (ridgeNoise * 145f - 16f + swell * 52f);
                    if (distance < 700f)
                        height = -80f;
                    vertices[z * (side + 1) + x] = new Vector3(wx, height, wz);
                    uvs[z * (side + 1) + x] = new Vector2(wx / 420f, wz / 420f);
                }
            }

            int[] triangles = new int[side * side * 6];
            int index = 0;
            int stride = side + 1;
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
            mesh.name = "Distant range";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            if (_rangeTexture == null)
                _rangeTexture = MeshKit.NoiseTexture("Distant blue snow", new Color(0.74f, 0.82f, 0.93f), new Color(0.98f, 0.995f, 1f), 128, 3.8f, 11, 0.7f);
            Material rangeMaterial = MeshKit.Textured(_rangeTexture, new Color(0.91f, 0.95f, 1f), 0.01f, Vector2.one);
            MeshKit.Create("Range", mesh, rangeMaterial, backdrop.transform);
        }

        /// <summary>
        /// Rebuilds the pine forest, keeping clear of the given run corridors. A normal
        /// slot load rebuilds every chunk once; later player-built runs pass the new
        /// path and only the four-by-four chunks it crosses are regenerated.
        /// </summary>
        public void ScatterTrees(System.Collections.Generic.IReadOnlyList<List<Vector3>> runPaths,
            System.Collections.Generic.IReadOnlyList<List<Vector3>> changedPaths = null)
        {
            System.Diagnostics.Stopwatch scatterWatch = System.Diagnostics.Stopwatch.StartNew();
            bool incremental = _forestBuilt && changedPaths != null && _forestChunks != null;
            if (!incremental)
            {
                _treeSnowRenderers.Clear();
                _treeSnowLodRenderers.Clear();
            }
            EnsureTreeSpots();

            List<Vector2> candidates = new List<Vector2>(_treeSpots.Count + 9000);
            candidates.AddRange(_treeSpots);
            if (BorderTrails && runPaths != null)
                AddTrailEdgeSpots(candidates, runPaths);
            RunProximityGrid proximity = runPaths != null ? new RunProximityGrid(runPaths, 40f) : null;

            Transform forest = EnsureForestRoot();
            EnsureForestChunks(forest);
            bool[] dirty = BuildDirtyChunkSet(incremental ? changedPaths : null);
            int planted = 0;
            int rebuilt = 0;
            for (int chunk = 0; chunk < _forestChunks.Length; chunk++)
            {
                if (!dirty[chunk])
                    continue;
                ClearForestChunk(_forestChunks[chunk]);
                planted += BuildForestChunk(chunk, _forestChunks[chunk], candidates, runPaths, proximity);
                rebuilt++;
            }

            if (!incremental)
            {
                // Rock shelves are static decoration; rebuilding them with every
                // player-built trail would reintroduce the hitch the chunks avoid.
                BuildRockOutcrops(runPaths, proximity);
                _forestBuilt = true;
            }
            RefreshSnowRenderers(forest);
            scatterWatch.Stop();
            Debug.Log("[terrain] planted " + planted + " trees from " + candidates.Count +
                " candidates in " + rebuilt + " chunks in " + scatterWatch.ElapsedMilliseconds +
                " ms (" + (incremental ? "incremental" : "full") + ")");

            if (planted == 0)
                Debug.LogWarning("AlpineTerrain: no trees were planted; check the height field.");
        }

        private void EnsureTreeSpots()
        {
            if (_treeSpots.Count > 0)
                return;
            System.Random random = new System.Random(4711);
            // More deterministic candidates make the forest read as a continuous alpine belt.
            for (int i = 0; i < _forestCandidates; i++)
            {
                float x = (float)(random.NextDouble() * Size - Size * 0.5f);
                float z = (float)(random.NextDouble() * Size - Size * 0.5f);
                _treeSpots.Add(new Vector2(x, z));
            }
        }

        private Transform EnsureForestRoot()
        {
            Transform forest = transform.Find("Forest");
            if (forest == null)
            {
                GameObject forestObject = new GameObject("Forest");
                forestObject.transform.SetParent(transform, false);
                forest = forestObject.transform;
            }
            return forest;
        }

        private void EnsureForestChunks(Transform forest)
        {
            int chunkCount = ForestChunkSide * ForestChunkSide;
            if (_forestChunks != null && _forestChunks.Length == chunkCount)
                return;
            for (int i = forest.childCount - 1; i >= 0; i--)
            {
                GameObject child = forest.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
            _forestChunks = new Transform[chunkCount];
            for (int i = 0; i < chunkCount; i++)
            {
                GameObject chunkObject = new GameObject("Forest chunk " + i);
                chunkObject.transform.SetParent(forest, false);
                _forestChunks[i] = chunkObject.transform;
            }
            _forestBuilt = false;
        }

        private bool[] BuildDirtyChunkSet(System.Collections.Generic.IReadOnlyList<List<Vector3>> changedPaths)
        {
            int chunkCount = ForestChunkSide * ForestChunkSide;
            bool[] dirty = new bool[chunkCount];
            if (changedPaths == null)
            {
                for (int i = 0; i < chunkCount; i++)
                    dirty[i] = true;
                return dirty;
            }
            const float padding = 60f;
            for (int r = 0; r < changedPaths.Count; r++)
            {
                List<Vector3> path = changedPaths[r];
                if (path == null)
                    continue;
                for (int i = 0; i < path.Count; i++)
                {
                    Vector3 point = path[i];
                    int minX = ChunkIndex(point.x - padding);
                    int maxX = ChunkIndex(point.x + padding);
                    int minZ = ChunkIndex(point.z - padding);
                    int maxZ = ChunkIndex(point.z + padding);
                    for (int z = minZ; z <= maxZ; z++)
                        for (int x = minX; x <= maxX; x++)
                            dirty[z * ForestChunkSide + x] = true;
                }
            }
            return dirty;
        }

        private static int ChunkIndex(float coordinate)
        {
            float chunkSize = Size / ForestChunkSide;
            return Mathf.Clamp(Mathf.FloorToInt((coordinate + Size * 0.5f) / chunkSize), 0, ForestChunkSide - 1);
        }

        private void ClearForestChunk(Transform chunk)
        {
            for (int i = chunk.childCount - 1; i >= 0; i--)
            {
                GameObject child = chunk.GetChild(i).gameObject;
                MeshFilter filter = child.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null)
                {
                    if (Application.isPlaying)
                        Destroy(filter.sharedMesh);
                    else
                        DestroyImmediate(filter.sharedMesh);
                }
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
            LODGroup lod = chunk.GetComponent<LODGroup>();
            if (lod != null)
                lod.enabled = false;
        }

        private int BuildForestChunk(int chunkIndex, Transform chunkRoot, List<Vector2> candidates,
            System.Collections.Generic.IReadOnlyList<List<Vector3>> runPaths, RunProximityGrid proximity)
        {
            float chunkSize = Size / ForestChunkSide;
            int chunkX = chunkIndex % ForestChunkSide;
            int chunkZ = chunkIndex / ForestChunkSide;
            float centerX = -Size * 0.5f + (chunkX + 0.5f) * chunkSize;
            float centerZ = -Size * 0.5f + (chunkZ + 0.5f) * chunkSize;

            MeshBuilder trunks = new MeshBuilder(3200);
            MeshBuilder foliageDeep = new MeshBuilder(14000);
            MeshBuilder foliagePine = new MeshBuilder(14000);
            MeshBuilder foliageSun = new MeshBuilder(14000);
            MeshBuilder snowCaps = new MeshBuilder(14000);
            MeshBuilder distantTrees = new MeshBuilder(3200);
            MeshBuilder distantSnow = new MeshBuilder(3200);
            int planted = 0;
            float corridor = BorderTrails ? 6.4f : 22f;

            for (int i = 0; i < candidates.Count; i++)
            {
                Vector2 spot = candidates[i];
                if (ChunkIndex(spot.x) != chunkX || ChunkIndex(spot.y) != chunkZ)
                    continue;
                float height = SampleHeight(spot.x, spot.y);
                float treeLine = ActiveProfile == MountainProfile.WhistlerBlackcomb ? 123f : 145f;
                if (height < 1.5f || height > treeLine)
                    continue;
                if (SlopeDegrees(spot.x, spot.y) > 34f)
                    continue;
                float padDx = spot.x - 0f;
                float padDz = spot.y - 300f;
                if (padDx * padDx + padDz * padDz < 150f * 150f)
                    continue;
                float creekDx = spot.x + 301f;
                float creekDz = spot.y + 17f;
                if (creekDx * creekDx + creekDz * creekDz < 110f * 110f)
                    continue;
                if (proximity != null ? proximity.IsNear(spot.x, spot.y, corridor) : IsNearRuns(runPaths, spot.x, spot.y, corridor))
                    continue;

                float variation = Hash(i * 31 + 17, i * 19 + 5);
                float scale = (0.78f + variation * 0.62f) * 0.5f;
                Vector3 basePosition = new Vector3(spot.x, height - 0.4f, spot.y);
                trunks.AddCylinder(basePosition, 0.32f * scale, 1.85f * scale, 5);

                MeshBuilder foliage = i % 3 == 0 ? foliageDeep : (i % 3 == 1 ? foliagePine : foliageSun);
                float width = 0.88f + Hash(i * 13 + 3, i * 7 + 29) * 0.32f;
                float crownStart = 1.15f * scale;
                Quaternion branchTurn = Quaternion.Euler(0f, variation * 360f, 0f);
                foliage.AddCone(basePosition + Vector3.up * crownStart, 2.65f * scale * width, 4.45f * scale, 5, branchTurn);
                foliage.AddCone(basePosition + Vector3.up * (3.2f * scale), 2.0f * scale * width, 4.0f * scale, 5, branchTurn);
                foliage.AddCone(basePosition + Vector3.up * (5.15f * scale), 1.35f * scale * width, 3.5f * scale, 5, branchTurn);
                distantTrees.AddCylinder(basePosition, 0.28f * scale, 1.75f * scale, 4);
                distantTrees.AddCone(basePosition + Vector3.up * (0.8f * scale), 2.25f * scale * width, 7.1f * scale, 5, branchTurn);
                snowCaps.AddCone(basePosition + Vector3.up * (crownStart + 2.15f * scale), 1.35f * scale * width, 2.35f * scale, 5, branchTurn);
                snowCaps.AddCone(basePosition + Vector3.up * (4.25f * scale), 1.05f * scale * width, 2.0f * scale, 5, branchTurn);
                snowCaps.AddCone(basePosition + Vector3.up * (6.25f * scale), 0.86f * scale * width, 1.95f * scale, 5, branchTurn);
                distantSnow.AddCone(basePosition + Vector3.up * (3.7f * scale), 1.28f * scale * width, 2.8f * scale, 5, branchTurn);
                planted++;
            }

            if (trunks.Triangles.Count == 0)
                return 0;

            var detailedRenderers = new List<Renderer>(5);
            var trunkObject = MeshKit.Create("Trunks", trunks.ToMesh("Tree trunks"),
                MeshKit.Lit(new Color(0.27f, 0.16f, 0.105f), 0.01f), chunkRoot);
            detailedRenderers.Add(trunkObject.GetComponent<Renderer>());
            var deepObject = MeshKit.Create("Pines deep green", foliageDeep.ToMesh("Pines deep green"),
                MeshKit.Lit(new Color(0.055f, 0.19f, 0.17f), 0.01f), chunkRoot);
            detailedRenderers.Add(deepObject.GetComponent<Renderer>());
            var pineObject = MeshKit.Create("Pines alpine green", foliagePine.ToMesh("Pines alpine green"),
                MeshKit.Lit(new Color(0.075f, 0.30f, 0.22f), 0.01f), chunkRoot);
            detailedRenderers.Add(pineObject.GetComponent<Renderer>());
            var sunObject = MeshKit.Create("Pines sunlit green", foliageSun.ToMesh("Pines sunlit green"),
                MeshKit.Lit(new Color(0.14f, 0.36f, 0.26f), 0.01f), chunkRoot);
            detailedRenderers.Add(sunObject.GetComponent<Renderer>());
            GameObject snowCrowns = MeshKit.Create("Fresh snow on pine crowns", snowCaps.ToMesh("Snowy pine crowns"),
                MeshKit.Lit(new Color(0.82f, 0.9f, 1f), 0.01f), chunkRoot);
            MeshRenderer snowRenderer = snowCrowns.GetComponent<MeshRenderer>();
            snowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            snowRenderer.receiveShadows = false;
            _treeSnowRenderers.Add(snowRenderer);
            detailedRenderers.Add(snowRenderer);
            if (_lastSnowCoverage >= 0f)
                snowRenderer.gameObject.SetActive(_lastSnowCoverage >= 0.22f);

            GameObject distantPines = MeshKit.Create("Distant forest silhouettes", distantTrees.ToMesh("Distant forest silhouettes"),
                MeshKit.Lit(new Color(0.065f, 0.23f, 0.19f), 0.01f), chunkRoot);
            MeshRenderer distantPineRenderer = distantPines.GetComponent<MeshRenderer>();
            distantPineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            distantPineRenderer.receiveShadows = false;
            GameObject distantSnowCaps = MeshKit.Create("Distant snow crowns", distantSnow.ToMesh("Distant snow crowns"),
                MeshKit.Lit(new Color(0.82f, 0.9f, 1f), 0.01f), chunkRoot);
            MeshRenderer distantSnowRenderer = distantSnowCaps.GetComponent<MeshRenderer>();
            _treeSnowLodRenderers.Add(distantSnowRenderer);
            distantSnowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            distantSnowRenderer.receiveShadows = false;
            if (_lastSnowCoverage >= 0f)
                distantSnowRenderer.gameObject.SetActive(_lastSnowCoverage >= 0.22f);

            LODGroup forestLod = chunkRoot.GetComponent<LODGroup>();
            if (forestLod == null)
                forestLod = chunkRoot.gameObject.AddComponent<LODGroup>();
            forestLod.enabled = true;
            forestLod.localReferencePoint = new Vector3(centerX, 46f, centerZ);
            forestLod.fadeMode = LODFadeMode.CrossFade;
            forestLod.animateCrossFading = true;
            forestLod.SetLODs(new[]
            {
                new LOD(0.38f, detailedRenderers.ToArray()),
                new LOD(0.015f, new Renderer[] { distantPineRenderer, distantSnowRenderer })
            });
            forestLod.RecalculateBounds();
            forestLod.size = 280f;
            return planted;
        }

        private void RefreshSnowRenderers(Transform forest)
        {
            _treeSnowRenderers.Clear();
            _treeSnowLodRenderers.Clear();
            MeshRenderer[] renderers = forest.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer renderer = renderers[i];
                if (renderer.gameObject.name == "Fresh snow on pine crowns")
                {
                    _treeSnowRenderers.Add(renderer);
                    if (_lastSnowCoverage >= 0f)
                        renderer.gameObject.SetActive(_lastSnowCoverage >= 0.22f);
                }
                else if (renderer.gameObject.name == "Distant snow crowns")
                {
                    _treeSnowLodRenderers.Add(renderer);
                    if (_lastSnowCoverage >= 0f)
                        renderer.gameObject.SetActive(_lastSnowCoverage >= 0.22f);
                }
            }
        }

        private static void AddTrailEdgeSpots(List<Vector2> spots, System.Collections.Generic.IReadOnlyList<List<Vector3>> runPaths)
        {
            for (int r = 0; r < runPaths.Count; r++)
            {
                List<Vector3> path = runPaths[r];
                if (path == null)
                    continue;
                for (int i = 0; i < path.Count - 2; i += 2)
                {
                    Vector3 forward = path[i + 1] - path[i];
                    forward.y = 0f;
                    if (forward.sqrMagnitude < 0.001f)
                        continue;
                    forward.Normalize();
                    Vector3 right = Vector3.Cross(Vector3.up, forward);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (float distance = 7.5f; distance <= 16f; distance += 4.2f)
                        {
                            Vector3 point = path[i] + right * (side * distance);
                            spots.Add(new Vector2(point.x, point.z));
                        }
                    }
                }
            }
        }

        private void BuildRockOutcrops(System.Collections.Generic.IReadOnlyList<List<Vector3>> runPaths,
            RunProximityGrid proximity)
        {
            Transform oldRocks = transform.Find("Rock outcrops");
            if (oldRocks != null)
            {
                if (Application.isPlaying)
                    Destroy(oldRocks.gameObject);
                else
                    DestroyImmediate(oldRocks.gameObject);
            }

            Transform root = new GameObject("Rock outcrops").transform;
            root.SetParent(transform, false);
            MeshBuilder slate = new MeshBuilder();
            MeshBuilder blueGranite = new MeshBuilder();
            MeshBuilder warmGranite = new MeshBuilder();
            System.Random random = new System.Random(9137);

            // Place clustered, faceted rock shelves on steep exposed ground and away from ski corridors.
            float profileX = ActiveProfile == MountainProfile.Stratton ? -155f
                : ActiveProfile == MountainProfile.WhistlerBlackcomb ? 170f : -270f;
            float profileZ = ActiveProfile == MountainProfile.Stratton ? -80f
                : ActiveProfile == MountainProfile.WhistlerBlackcomb ? -100f : -520f;
            for (int i = 0; i < 8500; i++)
            {
                float x = profileX + (float)(random.NextDouble() * 900.0 - 450.0);
                float z = profileZ + (float)(random.NextDouble() * 900.0 - 450.0);
                float height = SampleHeight(x, z);
                if (height < 22f || height > 780f || SlopeDegrees(x, z) < 29f)
                    continue;
                if (proximity != null ? proximity.IsNear(x, z, 38f) : IsNearRuns(runPaths, x, z, 38f))
                    continue;
                if (random.NextDouble() > 0.105)
                    continue;

                MeshBuilder batch = i % 3 == 0 ? slate : (i % 3 == 1 ? blueGranite : warmGranite);
                int stones = 2 + random.Next(3);
                for (int stone = 0; stone < stones; stone++)
                {
                    float ox = (float)(random.NextDouble() * 13.0 - 6.5);
                    float oz = (float)(random.NextDouble() * 13.0 - 6.5);
                    float rx = 2.8f + (float)random.NextDouble() * 5.4f;
                    float rz = 2.2f + (float)random.NextDouble() * 4.6f;
                    float ry = 2.0f + (float)random.NextDouble() * 4.2f;
                    float rockY = SampleHeight(x + ox, z + oz) - 0.8f;
                    AddFacetedRock(batch, new Vector3(x + ox, rockY, z + oz), rx, ry, rz,
                        (float)random.NextDouble() * 360f, random.Next());
                }
            }

            if (slate.Triangles.Count > 0)
                MeshKit.Create("Dark slate shelves", slate.ToMesh("Dark slate shelves"),
                    MeshKit.Lit(new Color(0.27f, 0.32f, 0.39f), 0.03f), root);
            if (blueGranite.Triangles.Count > 0)
                MeshKit.Create("Blue granite shelves", blueGranite.ToMesh("Blue granite shelves"),
                    MeshKit.Lit(new Color(0.36f, 0.43f, 0.52f), 0.025f), root);
            if (warmGranite.Triangles.Count > 0)
                MeshKit.Create("Warm granite shelves", warmGranite.ToMesh("Warm granite shelves"),
                    MeshKit.Lit(new Color(0.43f, 0.39f, 0.36f), 0.02f), root);
        }

        private static void AddFacetedRock(MeshBuilder mesh, Vector3 basePoint, float rx, float ry, float rz, float yaw, int seed)
        {
            const int sides = 7;
            Vector3[] lower = new Vector3[sides];
            Vector3[] middle = new Vector3[sides];
            Vector3[] upper = new Vector3[sides];
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            System.Random random = new System.Random(seed);
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                float irregularity = 0.78f + (float)random.NextDouble() * 0.38f;
                float x = Mathf.Cos(angle) * rx * irregularity;
                float z = Mathf.Sin(angle) * rz * irregularity;
                lower[i] = basePoint + rotation * new Vector3(x * 0.68f, 0.12f * ry, z * 0.68f);
                middle[i] = basePoint + rotation * new Vector3(x, 0.48f * ry, z);
                upper[i] = basePoint + rotation * new Vector3(x * 0.58f, 0.82f * ry, z * 0.58f);
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Vector3 outward = new Vector3(middle[i].x + middle[next].x - 2f * basePoint.x, 0.1f,
                    middle[i].z + middle[next].z - 2f * basePoint.z);
                mesh.AddQuad(lower[i], lower[next], middle[next], middle[i], outward, Vector2.one);
                mesh.AddQuad(middle[i], middle[next], upper[next], upper[i], outward + Vector3.up * ry * 0.25f, Vector2.one);
                Vector3 peak = basePoint + rotation * new Vector3(0f, ry, 0f);
                mesh.AddTriangle(upper[i], upper[next], peak, Vector3.up + outward * 0.05f,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 1f));
            }
        }

        /// <summary>Spatial hash of trail segments used by the tree and rock scatter passes.</summary>
        private sealed class RunProximityGrid
        {
            private const float CellSize = 48f;
            private readonly int _side;
            private readonly List<int>[] _cells;
            private readonly Vector2[] _start;
            private readonly Vector2[] _end;

            public RunProximityGrid(System.Collections.Generic.IReadOnlyList<List<Vector3>> runPaths, float maxClearance)
            {
                _side = Mathf.CeilToInt(Size / CellSize);
                _cells = new List<int>[_side * _side];
                List<Vector2> starts = new List<Vector2>(2048);
                List<Vector2> ends = new List<Vector2>(2048);
                for (int r = 0; r < runPaths.Count; r++)
                {
                    List<Vector3> path = runPaths[r];
                    if (path == null)
                        continue;
                    for (int i = 0; i < path.Count - 1; i++)
                    {
                        Vector2 a = new Vector2(path[i].x, path[i].z);
                        Vector2 b = new Vector2(path[i + 1].x, path[i + 1].z);
                        int segment = starts.Count;
                        starts.Add(a);
                        ends.Add(b);
                        int minX = CellIndex(Mathf.Min(a.x, b.x) - maxClearance);
                        int maxX = CellIndex(Mathf.Max(a.x, b.x) + maxClearance);
                        int minZ = CellIndex(Mathf.Min(a.y, b.y) - maxClearance);
                        int maxZ = CellIndex(Mathf.Max(a.y, b.y) + maxClearance);
                        for (int z = minZ; z <= maxZ; z++)
                            for (int x = minX; x <= maxX; x++)
                            {
                                int cell = z * _side + x;
                                if (_cells[cell] == null)
                                    _cells[cell] = new List<int>(4);
                                _cells[cell].Add(segment);
                            }
                    }
                }
                _start = starts.ToArray();
                _end = ends.ToArray();
            }

            public bool IsNear(float x, float z, float clearance)
            {
                List<int> candidates = _cells[CellIndex(z) * _side + CellIndex(x)];
                if (candidates == null)
                    return false;
                float limit = clearance * clearance;
                Vector2 point = new Vector2(x, z);
                for (int i = 0; i < candidates.Count; i++)
                {
                    int index = candidates[i];
                    Vector2 a = _start[index];
                    Vector2 segment = _end[index] - a;
                    float t = segment.sqrMagnitude < 0.001f ? 0f
                        : Mathf.Clamp01(Vector2.Dot(point - a, segment) / segment.sqrMagnitude);
                    if ((a + segment * t - point).sqrMagnitude < limit)
                        return true;
                }
                return false;
            }

            private int CellIndex(float value)
            {
                return Mathf.Clamp(Mathf.FloorToInt((value + Size * 0.5f) / CellSize), 0, _side - 1);
            }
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
