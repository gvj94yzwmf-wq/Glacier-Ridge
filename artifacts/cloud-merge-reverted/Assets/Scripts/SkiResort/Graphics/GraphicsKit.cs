using System;
using System.Collections.Generic;
using System.Globalization;
using AlpineResort.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlpineResort.Graphics
{
    /// <summary>
    /// Shared building blocks for the visual layer: procedural textures, fog-free sprite
    /// materials for the sky, physically-shaded materials with normal maps, and mesh helpers.
    /// Everything here is generated at runtime because the game has no imported art.
    /// </summary>
    public static class GraphicsKit
    {
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();
        private static readonly MaterialPropertyBlock TintProperties = new MaterialPropertyBlock();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private static string TextureIdentity(Texture texture)
        {
            return texture == null ? "0" : texture.GetInstanceID().ToString(CultureInfo.InvariantCulture);
        }

        private static string FloatKey(float value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        private static string VectorKey(Vector2 value)
        {
            return FloatKey(value.x) + "," + FloatKey(value.y);
        }

        // ---- Materials -------------------------------------------------------

        /// <summary>
        /// A sprite material. Sprites/Default is used deliberately: it is unlit, ignores fog and
        /// takes vertex colours, which is exactly what a sky dome 12 km across needs.
        /// </summary>
        public static Material Sprite(Texture2D texture, Color tint, string key)
        {
            string cacheKey = "spr|" + key + "|" + TextureIdentity(texture) + "|" + ColorUtility.ToHtmlStringRGBA(tint);
            Material cached;
            if (MaterialCache.TryGetValue(cacheKey, out cached) && cached != null)
                return cached;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Transparent");
            if (shader == null)
            {
                Debug.LogError("GraphicsKit: no supported unlit sprite shader is available.");
                return null;
            }
            Material material = new Material(shader);
            material.name = "Sprite " + key;
            if (texture != null)
            {
                if (material.HasProperty("_MainTex"))
                    material.SetTexture("_MainTex", texture);
                if (material.HasProperty("_BaseMap"))
                    material.SetTexture("_BaseMap", texture);
            }
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", tint);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", tint);
            material.renderQueue = 3000;
            MaterialCache[cacheKey] = material;
            return material;
        }

        /// <summary>A transparent URP material that does not write depth. Used for glows and decals.</summary>
        public static Material Transparent(Texture2D texture, Color tint, bool additive, string key)
        {
            string cacheKey = "tr|" + key + "|" + TextureIdentity(texture) + "|" + ColorUtility.ToHtmlStringRGBA(tint) + (additive ? "a" : "b");
            Material cached;
            if (MaterialCache.TryGetValue(cacheKey, out cached) && cached != null)
                return cached;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogError("GraphicsKit: no supported transparent shader is available.");
                return null;
            }
            Material material = new Material(shader);
            material.name = (additive ? "Glow " : "Glass ") + key;
            if (material.HasProperty("_Surface"))
                material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend"))
                material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_SrcBlend"))
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend"))
                material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (material.HasProperty("_ZWrite"))
                material.SetFloat("_ZWrite", 0f);
            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", (float)CullMode.Off);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", tint);
            if (texture != null)
            {
                if (material.HasProperty("_BaseMap"))
                    material.SetTexture("_BaseMap", texture);
                if (material.HasProperty("_MainTex"))
                    material.SetTexture("_MainTex", texture);
            }
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = 3000;
            MaterialCache[cacheKey] = material;
            return material;
        }

        /// <summary>URP/Lit with an optional normal map, so snow and rock catch the light properly.</summary>
        public static Material Pbr(Texture2D albedo, Texture2D normal, Color tint, float smoothness, float metallic, Vector2 tiling, string key, Vector2 normalTiling = default(Vector2), float normalStrength = 1f)
        {
            Vector2 effectiveNormalTiling = normalTiling.sqrMagnitude > 0.0001f ? normalTiling : tiling;
            string cacheKey = "pbr|" + key + "|a:" + TextureIdentity(albedo) + "|n:" + TextureIdentity(normal)
                + "|" + ColorUtility.ToHtmlStringRGBA(tint) + "|s:" + FloatKey(smoothness) + "|m:" + FloatKey(metallic)
                + "|t:" + VectorKey(tiling) + "|nt:" + VectorKey(effectiveNormalTiling) + "|ns:" + FloatKey(normalStrength);
            Material cached;
            if (MaterialCache.TryGetValue(cacheKey, out cached) && cached != null)
                return cached;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
            {
                Debug.LogError("GraphicsKit: neither URP/Lit nor Standard shader is available.");
                return null;
            }
            Material material = new Material(shader);
            material.name = "PBR " + key;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", tint);
            if (albedo != null)
            {
                if (material.HasProperty("_BaseMap"))
                {
                    material.SetTexture("_BaseMap", albedo);
                    material.SetTextureScale("_BaseMap", tiling);
                }
                if (material.HasProperty("_MainTex"))
                {
                    material.SetTexture("_MainTex", albedo);
                    material.SetTextureScale("_MainTex", tiling);
                }
            }
            if (normal != null)
            {
                if (material.HasProperty("_BumpMap"))
                {
                    material.SetTexture("_BumpMap", normal);
                    material.SetTextureScale("_BumpMap", effectiveNormalTiling);
                }
                if (material.HasProperty("_BumpScale"))
                    material.SetFloat("_BumpScale", normalStrength);
                material.EnableKeyword("_NORMALMAP");
            }
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", metallic);
            material.enableInstancing = true;
            MaterialCache[cacheKey] = material;
            return material;
        }

        /// <summary>Adds a self-lit tint on top of a material, which is what lets bloom pick out windows and lamps.</summary>
        public static void Emission(Material material, Color colour)
        {
            if (material == null)
                return;
            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", colour);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
        }

        public static void Tint(Renderer renderer, Color colour)
        {
            if (renderer == null)
                return;
            TintProperties.Clear();
            TintProperties.SetColor(BaseColorId, colour);
            TintProperties.SetColor(ColorId, colour);
            renderer.SetPropertyBlock(TintProperties);
        }

        // ---- Textures --------------------------------------------------------

        private static Texture2D Finish(Texture2D texture, string key, bool mips,
            TextureWrapMode wrapMode = TextureWrapMode.Clamp, bool cache = true)
        {
            texture.name = key;
            texture.wrapMode = wrapMode;
            texture.filterMode = FilterMode.Bilinear;
            texture.anisoLevel = 4;
            texture.Apply(mips, false);
            if (cache)
                TextureCache[key] = texture;
            return texture;
        }

        public static Texture2D Cached(string key)
        {
            Texture2D texture;
            return TextureCache.TryGetValue(key, out texture) && texture != null ? texture : null;
        }

        /// <summary>Soft radial blob: the workhorse for glows, lamp spill, sun halo and particles.</summary>
        public static Texture2D Glow(int size = 128, float hardness = 0.18f, float falloff = 2.6f, bool cached = true)
        {
            size = Mathf.Clamp(size, 2, 2048);
            hardness = Mathf.Clamp01(hardness);
            falloff = Mathf.Max(0.01f, falloff);
            string key = "glow" + size + "_" + FloatKey(hardness) + "_" + FloatKey(falloff);
            Texture2D existing;
            if (cached && TextureCache.TryGetValue(key, out existing))
                return existing;

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float core = 1f - Mathf.SmoothStep(hardness, 1f, r);
                    float alpha = Mathf.Pow(Mathf.Clamp01(core), falloff);
                    // A faint wide skirt keeps glows from ending in a visible disc.
                    alpha += Mathf.Pow(Mathf.Clamp01(1f - r), 6f) * 0.35f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
            }
            texture.SetPixels(pixels);
            return Finish(texture, key, true, TextureWrapMode.Clamp, cached);
        }

        /// <summary>A tiny snowflake / ice crystal sprite.</summary>
        public static Texture2D Flake(int size = 32)
        {
            size = Mathf.Clamp(size, 2, 512);
            string key = "flake" + size;
            Texture2D existing;
            if (TextureCache.TryGetValue(key, out existing) && existing != null)
                return existing;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            System.Random random = new System.Random(77);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Six arms, with a dense core so the flake still reads at distance.
                    float angle = Mathf.Atan2(dy, dx);
                    float arms = Mathf.Abs(Mathf.Cos(angle * 3f));
                    float radius = Mathf.Clamp01(1f - r) * (0.55f + arms * 0.75f);
                    float alpha = Mathf.Pow(radius, 2.2f) + (1f - Mathf.SmoothStep(0f, 0.35f, r));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
            }
            texture.SetPixels(pixels);
            return Finish(texture, key, true);
        }

        /// <summary>Fractal cloud sheet with soft, fully transparent edges.</summary>
        public static Texture2D CloudSheet(int size, int seed, float coverage, float softness)
        {
            size = Mathf.Clamp(size, 2, 1024);
            coverage = Mathf.Clamp01(coverage);
            softness = Mathf.Clamp01(softness);
            string key = "cloud" + size + "_" + seed + "_" + FloatKey(coverage) + "_" + FloatKey(softness);
            Texture2D existing;
            if (TextureCache.TryGetValue(key, out existing) && existing != null)
                return existing;

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];
            float offset = seed * 31.7f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float n = Fbm(u * 5.5f + offset, v * 3.2f + offset * 0.5f, 5);
                    n = Mathf.Clamp01((n - (1f - coverage)) / Mathf.Max(0.05f, coverage));
                    n = Mathf.SmoothStep(0f, 1f, n);
                    // Fade the border so a cloud never shows a straight edge.
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float mask = Mathf.SmoothStep(0f, softness, edge);
                    float alpha = n * mask;
                    float brightness = Mathf.Lerp(0.82f, 1f, n);
                    pixels[y * size + x] = new Color(brightness, brightness, brightness, alpha);
                }
            }
            texture.SetPixels(pixels);
            return Finish(texture, key, true);
        }

        /// <summary>Cratered moon disc with a soft limb, drawn at full phase.</summary>
        public static Texture2D MoonDisc(int size = 256)
        {
            size = Mathf.Clamp(size, 2, 1024);
            string key = "moondisc" + size;
            Texture2D existing;
            if (TextureCache.TryGetValue(key, out existing) && existing != null)
                return existing;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f)
                    {
                        pixels[y * size + x] = new Color(1f, 1f, 1f, 0f);
                        continue;
                    }
                    float limb = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - r) * 8f));
                    float maria = Mathf.PerlinNoise(dx * 5.5f + 9f, dy * 5.5f + 3f);
                    float craters = Mathf.Pow(Mathf.Clamp01(Mathf.PerlinNoise(dx * 22f, dy * 22f)), 3f);
                    float shade = 0.74f + maria * 0.22f - craters * 0.16f;
                    float alpha = limb * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - r));
                    pixels[y * size + x] = new Color(shade, shade * 0.99f, shade * 0.95f, alpha);
                }
            }
            texture.SetPixels(pixels);
            return Finish(texture, key, true);
        }

        /// <summary>Layered, strata-broken rock for cliffs and boulders.</summary>
        public static Texture2D Rock(int size = 256, int seed = 5)
        {
            size = Mathf.Clamp(size, 2, 1024);
            string key = "rock" + size + "_" + seed;
            Texture2D existing;
            if (TextureCache.TryGetValue(key, out existing) && existing != null)
                return existing;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];
            Color dark = new Color(0.22f, 0.23f, 0.26f);
            Color mid = new Color(0.38f, 0.38f, 0.41f);
            Color light = new Color(0.55f, 0.55f, 0.58f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float strata = Mathf.PerlinNoise(u * 3f + seed, v * 40f + seed * 3f);
                    float grit = Mathf.PerlinNoise(u * 26f + seed, v * 26f);
                    float blocky = Fbm(u * 5f + seed * 7f, v * 5f, 4);
                    Color colour = Color.Lerp(dark, mid, Mathf.Clamp01(strata * 0.9f + grit * 0.35f));
                    colour = Color.Lerp(colour, light, Mathf.Clamp01(blocky * 0.5f));
                    // Hairline cracks read as real stone from the management camera.
                    float crack = Mathf.Abs(Mathf.PerlinNoise(u * 9f + 4f, v * 9f + seed) - 0.5f);
                    if (crack < 0.02f)
                        colour *= 0.6f;
                    pixels[y * size + x] = colour;
                }
            }
            texture.SetPixels(pixels);
            return Finish(texture, key, true, TextureWrapMode.Repeat);
        }

        /// <summary>Blue glacial ice with cracks and bubble bands.</summary>
        public static Texture2D Ice(int size = 256)
        {
            size = Mathf.Clamp(size, 2, 1024);
            string key = "ice" + size;
            Texture2D existing;
            if (TextureCache.TryGetValue(key, out existing) && existing != null)
                return existing;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];
            Color shallow = new Color(0.74f, 0.87f, 0.97f);
            Color deep = new Color(0.32f, 0.56f, 0.78f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float vein = Fbm(u * 4f + 2f, v * 15f, 4);
                    Color colour = Color.Lerp(deep, shallow, smooth(vein, 0.35f, 0.7f));
                    float crack = Mathf.Abs(Mathf.PerlinNoise(u * 12f, v * 12f + 5f) - 0.5f);
                    if (crack < 0.015f)
                        colour = Color.Lerp(colour, new Color(0.9f, 0.96f, 1f), 0.7f);
                    pixels[y * size + x] = colour;
                }
            }
            texture.SetPixels(pixels);
            return Finish(texture, key, true, TextureWrapMode.Repeat);
        }

        /// <summary>Lapped timber siding for chalets and lift stations.</summary>
        public static Texture2D Timber(int size = 256, int seed = 3)
        {
            size = Mathf.Clamp(size, 2, 1024);
            string key = "timber" + size + "_" + seed;
            Texture2D existing;
            if (TextureCache.TryGetValue(key, out existing) && existing != null)
                return existing;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];
            Color dark = new Color(0.22f, 0.14f, 0.09f);
            Color light = new Color(0.45f, 0.31f, 0.2f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float plank = Mathf.Repeat(v * 9f, 1f);
                    float gap = Mathf.SmoothStep(0f, 0.06f, plank) * Mathf.SmoothStep(1f, 0.94f, plank);
                    float grain = Mathf.PerlinNoise(u * 6f + seed, v * 90f);
                    Color colour = Color.Lerp(dark, light, grain * 0.7f + 0.2f);
                    colour *= Mathf.Lerp(0.55f, 1f, gap);
                    pixels[y * size + x] = colour;
                }
            }
            texture.SetPixels(pixels);
            return Finish(texture, key, true, TextureWrapMode.Repeat);
        }

        /// <summary>A normal map built from fractal noise, used to give snow a wind-carved surface.</summary>
        public static Texture2D NoiseNormal(int size, int seed, float strength, float scale)
        {
            size = Mathf.Clamp(size, 2, 1024);
            strength = Mathf.Clamp(strength, 0f, 8f);
            scale = Mathf.Clamp(scale, 0.01f, 256f);
            string key = "normal" + size + "_" + seed + "_" + FloatKey(strength) + "_" + FloatKey(scale);
            Texture2D existing;
            if (TextureCache.TryGetValue(key, out existing) && existing != null)
                return existing;

            float[] heights = new float[size * size];
            float offset = seed * 7.3f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    // Stretched along X: that is what wind-packed snow looks like.
                    heights[y * size + x] = Fbm(u * scale + offset, v * scale * 0.4f + offset, 4);
                }
            }

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float left = heights[y * size + (x + size - 1) % size];
                    float right = heights[y * size + (x + 1) % size];
                    float down = heights[((y + size - 1) % size) * size + x];
                    float up = heights[((y + 1) % size) * size + x];
                    Vector3 normal = new Vector3((left - right) * strength, (down - up) * strength, 1f).normalized;
                    pixels[y * size + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
                }
            }
            texture.SetPixels(pixels);
            return Finish(texture, key, true);
        }

        /// <summary>Rough cast-iron / galvanised steel with subtle streaks.</summary>
        public static Texture2D Metal(int size = 128, float baseShade = 0.45f, int seed = 8)
        {
            size = Mathf.Clamp(size, 2, 1024);
            baseShade = Mathf.Clamp01(baseShade);
            string key = "metal" + size + "_" + FloatKey(baseShade) + "_" + seed;
            Texture2D existing;
            if (TextureCache.TryGetValue(key, out existing) && existing != null)
                return existing;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float streak = Mathf.PerlinNoise(u * 2f + seed, v * 30f);
                    float grime = Fbm(u * 8f, v * 8f + seed, 3);
                    float shade = baseShade * (0.8f + streak * 0.25f + grime * 0.15f);
                    pixels[y * size + x] = new Color(shade, shade * 1.01f, shade * 1.04f);
                }
            }
            texture.SetPixels(pixels);
            return Finish(texture, key, true);
        }

        // ---- Mesh helpers ----------------------------------------------------

        /// <summary>Quad on the XY plane facing -Z, centred on the origin.</summary>
        public static void AddBillboard(MeshBuilder builder, Vector3 centre, Vector2 size, Color colour)
        {
            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            Vector3 a = centre + new Vector3(-hx, -hy, 0f);
            Vector3 b = centre + new Vector3(hx, -hy, 0f);
            Vector3 c = centre + new Vector3(hx, hy, 0f);
            Vector3 d = centre + new Vector3(-hx, hy, 0f);
            int index = builder.Vertices.Count;
            builder.Vertices.Add(a);
            builder.Vertices.Add(b);
            builder.Vertices.Add(c);
            builder.Vertices.Add(d);
            builder.Uvs.Add(new Vector2(0f, 0f));
            builder.Uvs.Add(new Vector2(1f, 0f));
            builder.Uvs.Add(new Vector2(1f, 1f));
            builder.Uvs.Add(new Vector2(0f, 1f));
            builder.Triangles.Add(index);
            builder.Triangles.Add(index + 1);
            builder.Triangles.Add(index + 2);
            builder.Triangles.Add(index);
            builder.Triangles.Add(index + 2);
            builder.Triangles.Add(index + 3);
            builder.Colors.Add(colour);
            builder.Colors.Add(colour);
            builder.Colors.Add(colour);
            builder.Colors.Add(colour);
        }

        /// <summary>Flat ribbon between two rails, with per-vertex colours for gradients.</summary>
        public static void AddStrip(MeshBuilder builder, Vector3 left, Vector3 right, Vector3 nextLeft, Vector3 nextRight, Color near, Color far)
        {
            int index = builder.Vertices.Count;
            builder.Vertices.Add(left);
            builder.Vertices.Add(right);
            builder.Vertices.Add(nextRight);
            builder.Vertices.Add(nextLeft);
            builder.Uvs.Add(new Vector2(0f, 0f));
            builder.Uvs.Add(new Vector2(1f, 0f));
            builder.Uvs.Add(new Vector2(1f, 1f));
            builder.Uvs.Add(new Vector2(0f, 1f));
            builder.Colors.Add(near);
            builder.Colors.Add(near);
            builder.Colors.Add(far);
            builder.Colors.Add(far);
            builder.Triangles.Add(index);
            builder.Triangles.Add(index + 1);
            builder.Triangles.Add(index + 2);
            builder.Triangles.Add(index);
            builder.Triangles.Add(index + 2);
            builder.Triangles.Add(index + 3);
        }

        /// <summary>UV sphere with a colour per vertex, for the sky dome.</summary>
        public static Mesh Dome(float radius, int rings, int segments, Func<float, float, Color> colourAt)
        {
            string key = "dome|" + FloatKey(radius) + "|" + rings + "|" + segments;
            Mesh cached;
            if (MeshCache.TryGetValue(key, out cached) && cached != null)
                return cached;
            Mesh mesh = new Mesh();
            mesh.name = "Sky dome";
            mesh.indexFormat = IndexFormat.UInt32;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<Color> colours = new List<Color>();
            List<int> triangles = new List<int>();

            for (int ring = 0; ring <= rings; ring++)
            {
                float v = (float)ring / rings;
                float elevation = Mathf.Lerp(-12f, 90f, v);
                float phi = elevation * Mathf.Deg2Rad;
                float y = Mathf.Sin(phi);
                float r = Mathf.Cos(phi);
                for (int segment = 0; segment <= segments; segment++)
                {
                    float u = (float)segment / segments;
                    float azimuth = u * 360f;
                    float theta = azimuth * Mathf.Deg2Rad;
                    Vector3 point = new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r) * radius;
                    vertices.Add(point);
                    uvs.Add(new Vector2(u, v));
                    colours.Add(colourAt(azimuth, elevation));
                }
            }

            int stride = segments + 1;
            for (int ring = 0; ring < rings; ring++)
            {
                for (int segment = 0; segment < segments; segment++)
                {
                    int i0 = ring * stride + segment;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    triangles.Add(i0);
                    triangles.Add(i1);
                    triangles.Add(i2);
                    triangles.Add(i1);
                    triangles.Add(i3);
                    triangles.Add(i2);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            MeshCache[key] = mesh;
            return mesh;
        }

        /// <summary>Direction from an azimuth/elevation pair, matching the sky dome's layout.</summary>
        public static Vector3 Direction(float azimuthDegrees, float elevationDegrees)
        {
            float az = azimuthDegrees * Mathf.Deg2Rad;
            float el = elevationDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Sin(az));
        }

        /// <summary>A camera-facing glow quad parented to a root, returned so it can be animated.</summary>
        public static GameObject SpriteObject(string name, Transform parent, Vector3 position, Texture2D texture, Color tint, float size, string materialKey, bool additive)
        {
            if (texture == null)
                return null;
            MeshBuilder builder = new MeshBuilder();
            AddBillboard(builder, Vector3.zero, new Vector2(size, size), Color.white);
            Material material = additive
                ? Transparent(texture, tint, true, materialKey)
                : Sprite(texture, tint, materialKey);
            GameObject go = MeshKit.Create(name, builder.ToMesh(name), material, parent);
            go.transform.position = position;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.AddComponent<Billboarder>();
            return go;
        }

        // ---- Small maths helpers --------------------------------------------

        public static float Fbm(float x, float y, int octaves)
        {
            float value = 0f;
            float amplitude = 0.5f;
            float total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                value += Mathf.PerlinNoise(x, y) * amplitude;
                total += amplitude;
                x *= 2.03f;
                y *= 2.03f;
                amplitude *= 0.5f;
            }
            return value / Mathf.Max(total, 0.0001f);
        }

        public static float smooth(float value, float a, float b)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, value));
        }

        public static Color Hsv(float hue, float saturation, float value, float alpha = 1f)
        {
            Color colour = Color.HSVToRGB(Mathf.Repeat(hue, 1f), Mathf.Clamp01(saturation), Mathf.Clamp01(value));
            colour.a = alpha;
            return colour;
        }
    }

    /// <summary>Turns its object to face the active camera every frame. Used for every glow and cloud.</summary>
    public sealed class Billboarder : MonoBehaviour
    {
        public bool YawOnly;
        private Camera _camera;

        private void LateUpdate()
        {
            if (_camera == null)
                _camera = Camera.main;
            if (_camera == null)
                return;
            Vector3 direction = transform.position - _camera.transform.position;
            if (YawOnly)
                direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                return;
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }
    }
}
