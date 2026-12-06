using AlpineResort.Game;
using UnityEngine;

namespace AlpineResort.Graphics
{
    /// <summary>
    /// Paints the mountain. A single tiling noise texture made every square metre of snow look the
    /// same, which is why the terrain read as a white dome. This bakes one mountain-wide map from
    /// height, slope and aspect: bright wind-packed snow on the ridges, blue ice in the shaded
    /// hollows, strata-broken rock on anything steep enough to shed snow, forest floor under the
    /// treeline and warm gravel around the village.
    /// </summary>
    public static class TerrainPaint
    {
        public const int Size = 1024;
        private const int GridResolution = 512;

        private static Texture2D _macro;
        private static Texture2D _macroNormal;
        private static Texture2D _range;
        private static int _seasonDay = 1;
        private static int _builtDay = -1;
        private static float[] _heights;
        private static float _gridStep;

        /// <summary>World height grid shared by the painter, so it is only sampled once.</summary>
        private static void BuildGrid()
        {
            if (_heights != null)
                return;
            int side = GridResolution + 1;
            _heights = new float[side * side];
            _gridStep = AlpineTerrain.Size / GridResolution;
            float half = AlpineTerrain.Size * 0.5f;
            for (int z = 0; z < side; z++)
            {
                float wz = -half + z * _gridStep;
                for (int x = 0; x < side; x++)
                    _heights[z * side + x] = AlpineTerrain.SampleHeight(-half + x * _gridStep, wz);
            }
        }

        private static float GridHeight(float x, float z)
        {
            int side = GridResolution + 1;
            float half = AlpineTerrain.Size * 0.5f;
            float gx = (x + half) / _gridStep;
            float gz = (z + half) / _gridStep;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(gx), 0, side - 2);
            int z0 = Mathf.Clamp(Mathf.FloorToInt(gz), 0, side - 2);
            float fx = Mathf.Clamp01(gx - x0);
            float fz = Mathf.Clamp01(gz - z0);
            float h00 = _heights[z0 * side + x0];
            float h10 = _heights[z0 * side + x0 + 1];
            float h01 = _heights[(z0 + 1) * side + x0];
            float h11 = _heights[(z0 + 1) * side + x0 + 1];
            return Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fz);
        }

        private static float GridSlope(float x, float z)
        {
            const float e = 6f;
            float hL = GridHeight(x - e, z);
            float hR = GridHeight(x + e, z);
            float hD = GridHeight(x, z - e);
            float hU = GridHeight(x, z + e);
            float dx = (hR - hL) / (2f * e);
            float dz = (hU - hD) / (2f * e);
            return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
        }

        /// <summary>Aspect: -1 north facing (shaded, keeps snow), +1 south facing (sun scoured).</summary>
        private static float Aspect(float x, float z)
        {
            const float e = 6f;
            float hL = GridHeight(x - e, z);
            float hR = GridHeight(x + e, z);
            float hD = GridHeight(x, z - e);
            float hU = GridHeight(x, z + e);
            Vector3 normal = new Vector3(hL - hR, 2f * e, hD - hU).normalized;
            return -normal.z;
        }

        /// <summary>Sets the current season day and rebuilds the single terrain paint map only when needed.</summary>
        public static void SetSeasonDay(int day)
        {
            int clampedDay = Mathf.Clamp(day, 1, 150);
            int normalizedDay = clampedDay == 150 ? 150 : ((clampedDay - 1) / 5) * 5 + 1;
            if (_seasonDay == normalizedDay)
                return;
            _seasonDay = normalizedDay;
        }

        public static Texture2D Macro()
        {
            if (_macro != null && _builtDay == _seasonDay)
                return _macro;
            BuildGrid();

            const int size = Size;
            Texture2D texture = _macro != null ? _macro : new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = "Mountain paint";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 8;
            Color[] pixels = new Color[size * size];

            Color deepSnow = new Color(0.94f, 0.965f, 1f);
            Color windSnow = new Color(0.86f, 0.895f, 0.95f);
            Color iceBlue = new Color(0.68f, 0.82f, 0.95f);
            Color rockDark = new Color(0.27f, 0.27f, 0.3f);
            Color rockLight = new Color(0.47f, 0.455f, 0.47f);
            Color forestFloor = new Color(0.4f, 0.47f, 0.47f);
            Color gravel = new Color(0.45f, 0.42f, 0.37f);
            Color scrub = new Color(0.5f, 0.5f, 0.44f);
            float thaw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(76f, 150f, _seasonDay));
            float autumn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(112f, 150f, _seasonDay));
            Color autumnRock = new Color(0.48f, 0.31f, 0.2f);
            Color meltSlush = new Color(0.47f, 0.56f, 0.56f);
            Color meltwater = new Color(0.16f, 0.46f, 0.57f);

            for (int py = 0; py < size; py++)
            {
                float wz = (py + 0.5f) / size * AlpineTerrain.Size - AlpineTerrain.Size * 0.5f;
                for (int px = 0; px < size; px++)
                {
                    float wx = (px + 0.5f) / size * AlpineTerrain.Size - AlpineTerrain.Size * 0.5f;
                    float height = GridHeight(wx, wz);
                    float slope = GridSlope(wx, wz);
                    float aspect = Aspect(wx, wz);

                    float micro = GraphicsKit.Fbm(wx * 0.012f + 5f, wz * 0.012f + 9f, 4);
                    float banding = GraphicsKit.Fbm(wx * 0.0055f + 21f, wz * 0.0055f + 3f, 3);
                    float grit = GraphicsKit.Fbm(wx * 0.08f, wz * 0.08f, 2);

                    Color colour = deepSnow;
                    // Wind strips the windward ridges, so they read grey-blue rather than pure white.
                    float scour = Mathf.Clamp01((banding - 0.45f) * 2.2f) * Mathf.Clamp01(1f - slope / 45f);
                    colour = Color.Lerp(colour, windSnow, scour * 0.7f);

                    // Exposed rock grows with slope, and abruptly above 40 degrees.
                    float rockMask = Mathf.Clamp01((slope - 27f) / 22f);
                    rockMask = Mathf.Pow(rockMask, 1.35f);
                    // Strata: rock is laid down in bands, so break the mask into layers.
                    float strata = Mathf.Abs(Mathf.Sin(height * 0.085f + banding * 3.4f));
                    Color rock = Color.Lerp(rockDark, rockLight, Mathf.Clamp01(strata * 0.7f + grit * 0.5f));
                    colour = Color.Lerp(colour, rock, Mathf.Clamp01(rockMask * (0.6f + strata * 0.5f)));
                    // As the 150-day season winds down, exposed slopes warm to autumnal ochre and umber.
                    float seasonalRock = Mathf.Clamp01(rockMask * (0.35f + grit * 0.65f)) * autumn;
                    colour = Color.Lerp(colour, autumnRock, seasonalRock * 0.82f);

                    // North-facing bowls never get sun: they hold blue ice and old snow.
                    float iceMask = Mathf.Clamp01(aspect * 1.4f) * Mathf.Clamp01((height - 190f) / 200f) * Mathf.Clamp01(1f - slope / 34f);
                    colour = Color.Lerp(colour, iceBlue, iceMask * (0.25f + micro * 0.3f));

                    // Treeline: below ~330 m the forest canopy shows through the snow.
                    float treeline = Mathf.Clamp01((330f - height) / 90f) * Mathf.Clamp01(1f - slope / 36f);
                    float canopy = Mathf.Clamp01((micro - 0.42f) * 2.6f);
                    colour = Color.Lerp(colour, forestFloor, treeline * canopy * 0.55f);

                    // The valley floor is ploughed and salted: warm, dirty gravel and scrub.
                    float valley = Mathf.Clamp01((wz - 470f) / 190f) * Mathf.Clamp01(1f - height / 90f);
                    float pad = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(wx, wz), new Vector2(20f, 470f)) / 240f);
                    float village = Mathf.Clamp01(Mathf.Max(valley * 0.8f, pad));
                    Color ground = Color.Lerp(gravel, scrub, micro);
                    colour = Color.Lerp(colour, ground, village * 0.72f);

                    // Spring thaw appears first in sunny, low bowls; wet slush becomes exposed ground with season progress.
                    float sunny = Mathf.Clamp01(0.5f + aspect * 0.5f);
                    float lowSlope = Mathf.Clamp01(1f - slope / 38f);
                    float thawZone = Mathf.Clamp01((300f - height) / 220f) * lowSlope * (0.3f + sunny * 0.7f);
                    float patch = Mathf.Clamp01((micro * 0.7f + banding * 0.3f - 0.38f) * 2.1f);
                    float bareMask = thawZone * patch * thaw * (0.18f + autumn * 0.62f);
                    float slushMask = thawZone * (1f - patch * 0.65f) * thaw;
                    colour = Color.Lerp(colour, meltSlush, slushMask * 0.62f);
                    colour = Color.Lerp(colour, ground, bareMask * 0.78f);

                    // Narrow blue meltwater ribbons follow low points of the terrain, in the same mountain texture.
                    float drainage = Mathf.Abs(Mathf.Sin(wx * 0.012f + wz * 0.007f + banding * 5f));
                    float stream = Mathf.Clamp01((0.12f - drainage) * 18f) * thawZone * thaw * (1f - village);
                    colour = Color.Lerp(colour, meltwater, stream * 0.72f);

                    // Snow that has sat in shadow all winter turns a little greener and duller.
                    float stale = Mathf.Clamp01((micro - 0.55f) * 3f) * Mathf.Clamp01(1f - slope / 30f) * 0.12f;
                    colour = Color.Lerp(colour, new Color(0.82f, 0.86f, 0.85f), stale);

                    // Fine sparkle at texel scale keeps large fields from looking painted.
                    float sparkle = Mathf.Clamp01(grit * 0.22f);
                    colour = Color.Lerp(colour, Color.white, sparkle * 0.5f);

                    pixels[py * size + px] = colour;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            _macro = texture;
            _builtDay = _seasonDay;
            return texture;
        }

        /// <summary>Wind-carved snow detail that tiles across the whole mountain at a metre or two.</summary>
        public static Texture2D MacroNormal()
        {
            if (_macroNormal != null)
                return _macroNormal;
            _macroNormal = GraphicsKit.NoiseNormal(512, 17, 1.6f, 9f);
            _macroNormal.wrapMode = TextureWrapMode.Repeat;
            _macroNormal.filterMode = FilterMode.Bilinear;
            return _macroNormal;
        }

        /// <summary>The distant range: rock at the bottom, snowfields higher up, haze at the foot.</summary>
        public static Texture2D Range()
        {
            if (_range != null)
                return _range;
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = "Range gradient";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            Color foot = new Color(0.63f, 0.68f, 0.76f);
            Color mid = new Color(0.72f, 0.76f, 0.83f);
            Color snow = new Color(0.92f, 0.95f, 1f);
            Color crest = new Color(0.98f, 0.99f, 1f);
            for (int y = 0; y < size; y++)
            {
                float t = (float)y / (size - 1);
                Color colour = Color.Lerp(foot, mid, Mathf.Clamp01(t / 0.35f));
                colour = Color.Lerp(colour, snow, Mathf.Clamp01((t - 0.3f) / 0.35f));
                colour = Color.Lerp(colour, crest, Mathf.Clamp01((t - 0.7f) / 0.3f));
                // A little horizontal breakup so the gradient is not a flat wash.
                for (int x = 0; x < size; x++)
                {
                    float jitter = (Mathf.PerlinNoise(x * 0.13f, y * 0.09f) - 0.5f) * 0.06f;
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(colour.r + jitter),
                        Mathf.Clamp01(colour.g + jitter),
                        Mathf.Clamp01(colour.b + jitter),
                        1f);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            _range = texture;
            return texture;
        }
    }
}
