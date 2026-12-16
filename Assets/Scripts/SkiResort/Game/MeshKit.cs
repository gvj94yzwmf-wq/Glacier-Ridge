using System.Collections.Generic;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>Accumulates procedural geometry so the whole world can be built in code.</summary>
    public sealed class MeshBuilder
    {
        public readonly List<Vector3> Vertices;
        public readonly List<Vector2> Uvs;
        public readonly List<int> Triangles;
        public readonly List<Color> Colors;

        public MeshBuilder(int vertexCapacity = 0)
        {
            Vertices = new List<Vector3>(vertexCapacity);
            Uvs = new List<Vector2>(vertexCapacity);
            Triangles = new List<int>(vertexCapacity * 3 / 2);
            Colors = new List<Color>();
        }

        public int VertexCount
        {
            get { return Vertices.Count; }
        }

        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, outward) < 0f)
            {
                Vector3 swap = b;
                b = c;
                c = swap;
                Vector2 uvSwap = ub;
                ub = uc;
                uc = uvSwap;
            }
            int index = Vertices.Count;
            Vertices.Add(a);
            Vertices.Add(b);
            Vertices.Add(c);
            Uvs.Add(ua);
            Uvs.Add(ub);
            Uvs.Add(uc);
            if (Colors.Count > 0)
            {
                Colors.Add(Color.white);
                Colors.Add(Color.white);
                Colors.Add(Color.white);
            }
            Triangles.Add(index);
            Triangles.Add(index + 1);
            Triangles.Add(index + 2);
        }

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Vector2 uvScale)
        {
            Vector2 ua = new Vector2(0f, 0f);
            Vector2 ub = new Vector2(uvScale.x, 0f);
            Vector2 uc = new Vector2(uvScale.x, uvScale.y);
            Vector2 ud = new Vector2(0f, uvScale.y);
            AddTriangle(a, b, c, outward, ua, ub, uc);
            AddTriangle(a, c, d, outward, ua, uc, ud);
        }

        public void AddBox(Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            Vector3 c0 = center + rotation * new Vector3(-h.x, -h.y, -h.z);
            Vector3 c1 = center + rotation * new Vector3( h.x, -h.y, -h.z);
            Vector3 c2 = center + rotation * new Vector3(-h.x,  h.y, -h.z);
            Vector3 c3 = center + rotation * new Vector3( h.x,  h.y, -h.z);
            Vector3 c4 = center + rotation * new Vector3(-h.x, -h.y,  h.z);
            Vector3 c5 = center + rotation * new Vector3( h.x, -h.y,  h.z);
            Vector3 c6 = center + rotation * new Vector3(-h.x,  h.y,  h.z);
            Vector3 c7 = center + rotation * new Vector3( h.x,  h.y,  h.z);

            // -X, +X
            AddQuad(c0, c2, c6, c4, rotation * Vector3.left, new Vector2(size.z / 2f, size.y / 2f));
            AddQuad(c1, c5, c7, c3, rotation * Vector3.right, new Vector2(size.z / 2f, size.y / 2f));
            // -Y, +Y
            AddQuad(c0, c4, c5, c1, rotation * Vector3.down, new Vector2(size.x / 2f, size.z / 2f));
            AddQuad(c2, c3, c7, c6, rotation * Vector3.up, new Vector2(size.x / 2f, size.z / 2f));
            // -Z, +Z
            AddQuad(c0, c1, c3, c2, rotation * Vector3.back, new Vector2(size.x / 2f, size.y / 2f));
            AddQuad(c4, c6, c7, c5, rotation * Vector3.forward, new Vector2(size.x / 2f, size.y / 2f));
        }

        public void AddBox(Vector3 center, Vector3 size)
        {
            AddBox(center, size, Quaternion.identity);
        }

        public void AddCylinder(Vector3 baseCenter, float radius, float height, int segments, Quaternion rotation)
        {
            Vector3 top = baseCenter + rotation * Vector3.up * height;
            for (int i = 0; i < segments; i++)
            {
                float a0 = (float)i / segments * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / segments * Mathf.PI * 2f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 d1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Vector3 p0 = baseCenter + rotation * d0;
                Vector3 p1 = baseCenter + rotation * d1;
                Vector3 p2 = top + rotation * d1;
                Vector3 p3 = top + rotation * d0;
                Vector3 outward = rotation * ((d0 + d1) * 0.5f);
                AddQuad(p0, p1, p2, p3, outward, new Vector2(0.5f, height / 3f));
            }
        }

        public void AddCylinder(Vector3 baseCenter, float radius, float height, int segments)
        {
            AddCylinder(baseCenter, radius, height, segments, Quaternion.identity);
        }

        public void AddCone(Vector3 baseCenter, float radius, float height, int segments, Quaternion rotation)
        {
            Vector3 apex = baseCenter + rotation * Vector3.up * height;
            for (int i = 0; i < segments; i++)
            {
                float a0 = (float)i / segments * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / segments * Mathf.PI * 2f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 d1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Vector3 p0 = baseCenter + rotation * d0;
                Vector3 p1 = baseCenter + rotation * d1;
                Vector3 outward = rotation * ((d0 + d1) * 0.5f + Vector3.up * radius * 0.35f);
                AddTriangle(p0, p1, apex, outward, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f));
                // Cap so the cone looks solid from below.
                AddTriangle(baseCenter, p0, p1, rotation * Vector3.down, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1f, 0f));
            }
        }

        public void AddCone(Vector3 baseCenter, float radius, float height, int segments)
        {
            AddCone(baseCenter, radius, height, segments, Quaternion.identity);
        }

        public Mesh ToMesh(string name, int minimumTriangleCount)
        {
            int detailLimit = MeshKit.DetailTriangleLimit;
            if (detailLimit > 0)
                EnsureMinimumTriangleCount(Mathf.Min(minimumTriangleCount, detailLimit));
            return ToMesh(name);
        }

        private void EnsureMinimumTriangleCount(int minimumTriangleCount)
        {
            // Subdividing an empty mesh can never reach the target, so stop here.
            if (minimumTriangleCount <= 0 || Triangles.Count < 3)
                return;

            var oldTriangles = new List<int>(Triangles.Count);
            var midpointCache = new Dictionary<long, int>(Triangles.Count);
            var denseTriangles = new List<int>(Triangles.Count * 4);
            bool hasColors = Colors.Count == Vertices.Count;

            while (Triangles.Count / 3 < minimumTriangleCount)
            {
                int oldTriangleCount = Triangles.Count;
                oldTriangles.Clear();
                oldTriangles.AddRange(Triangles);
                denseTriangles.Clear();
                denseTriangles.Capacity = oldTriangleCount * 4;

                for (int i = 0; i < oldTriangleCount; i += 3)
                {
                    int ia = oldTriangles[i];
                    int ib = oldTriangles[i + 1];
                    int ic = oldTriangles[i + 2];
                    int iab = GetMidpoint(ia, ib, midpointCache, hasColors);
                    int ibc = GetMidpoint(ib, ic, midpointCache, hasColors);
                    int ica = GetMidpoint(ic, ia, midpointCache, hasColors);

                    denseTriangles.Add(ia); denseTriangles.Add(iab); denseTriangles.Add(ica);
                    denseTriangles.Add(iab); denseTriangles.Add(ib); denseTriangles.Add(ibc);
                    denseTriangles.Add(ica); denseTriangles.Add(ibc); denseTriangles.Add(ic);
                    denseTriangles.Add(iab); denseTriangles.Add(ibc); denseTriangles.Add(ica);
                }

                Triangles.Clear();
                Triangles.AddRange(denseTriangles);
            }
        }

        private int GetMidpoint(int indexA, int indexB, Dictionary<long, int> cache, bool hasColors)
        {
            int low = Mathf.Min(indexA, indexB);
            int high = Mathf.Max(indexA, indexB);
            long key = ((long)low << 32) | (uint)high;
            if (cache.TryGetValue(key, out int midpointIndex))
                return midpointIndex;

            midpointIndex = Vertices.Count;
            Vertices.Add((Vertices[indexA] + Vertices[indexB]) * 0.5f);
            Uvs.Add((Uvs[indexA] + Uvs[indexB]) * 0.5f);
            if (hasColors)
                Colors.Add(Color.Lerp(Colors[indexA], Colors[indexB], 0.5f));
            cache.Add(key, midpointIndex);
            return midpointIndex;
        }

        public Mesh ToMesh(string name)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            if (Vertices.Count > 65000)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(Vertices);
            mesh.SetUVs(0, Uvs);
            if (Colors.Count == Vertices.Count)
                mesh.SetColors(Colors);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public static class MeshKit
    {
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static int _detailTriangleLimit;

        public static int DetailTriangleLimit
        {
            get { return _detailTriangleLimit; }
        }

        public static void SetDetailLevel(int graphicsPreset)
        {
            _detailTriangleLimit = graphicsPreset <= 0 ? 18000
                : graphicsPreset == 1 ? 36000
                : 54000;
        }

        public static Shader LitShader
        {
            get
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    shader = Shader.Find("Standard");
                if (shader == null)
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                return shader;
            }
        }

        public static Shader UnlitShader
        {
            get
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                    shader = Shader.Find("Unlit/Color");
                if (shader == null)
                    shader = LitShader;
                return shader;
            }
        }

        public static Material Lit(Color color, float smoothness = 0.12f, float metallic = 0f)
        {
            string key = "lit|" + ColorUtility.ToHtmlStringRGBA(color) + "|" + smoothness.ToString("0.00") + "|" + metallic.ToString("0.00");
            Material cached;
            if (MaterialCache.TryGetValue(key, out cached) && cached != null)
                return cached;
            Material material = new Material(LitShader);
            material.name = "Lit " + ColorUtility.ToHtmlStringRGB(color);
            ApplyColor(material, color);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", metallic);
            material.enableInstancing = true;
            MaterialCache[key] = material;
            return material;
        }

        public static Material Unlit(Color color)
        {
            string key = "unlit|" + ColorUtility.ToHtmlStringRGBA(color);
            Material cached;
            if (MaterialCache.TryGetValue(key, out cached) && cached != null)
                return cached;
            Material material = new Material(UnlitShader);
            material.name = "Unlit " + ColorUtility.ToHtmlStringRGB(color);
            ApplyColor(material, color);
            material.enableInstancing = true;
            MaterialCache[key] = material;
            return material;
        }

        public static Material Textured(Texture2D texture, Color tint, float smoothness = 0.2f, Vector2 tiling = default(Vector2))
        {
            string key = texture.name + "|" + ColorUtility.ToHtmlStringRGBA(tint) + "|" + smoothness.ToString("0.00") +
                "|" + tiling.x.ToString("0.000") + "x" + tiling.y.ToString("0.000");
            Material cached;
            if (MaterialCache.TryGetValue(key, out cached) && cached != null)
                return cached;

            Material material = new Material(LitShader);
            material.name = "Textured " + texture.name;
            ApplyColor(material, tint);
            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex"))
                material.SetTexture("_MainTex", texture);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_BaseMap"))
                material.SetTextureScale("_BaseMap", tiling.sqrMagnitude > 0.001f ? tiling : Vector2.one);
            material.enableInstancing = true;
            MaterialCache[key] = material;
            return material;
        }

        private static void ApplyColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);
        }

        public static Texture2D NoiseTexture(string name, Color a, Color b, int size, float scale, int seed, float contrast = 1f)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = name;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            float offset = seed * 12.989f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise((x + offset) / size * scale, (y + offset) / size * scale);
                    n = Mathf.Clamp01(0.5f + (n - 0.5f) * contrast);
                    pixels[y * size + x] = Color.Lerp(a, b, n);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        public static Texture2D StripeTexture(string name, Color a, Color b, int size, int stripes, int seed)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = name;
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int band = (x * stripes / size) % 2;
                    float jitter = (Mathf.PerlinNoise((x + seed) * 0.21f, y * 0.013f) - 0.5f) * 0.08f;
                    Color c = band == 0 ? a : b;
                    pixels[y * size + x] = new Color(
                        Mathf.Clamp01(c.r + jitter),
                        Mathf.Clamp01(c.g + jitter),
                        Mathf.Clamp01(c.b + jitter),
                        1f);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        public static GameObject Create(string name, Mesh mesh, Material material, Transform parent)
        {
            GameObject go = new GameObject(name);
            if (parent != null)
                go.transform.SetParent(parent, false);
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return go;
        }

        /// <summary>Horizontal signed angle between two flat directions, in degrees.</summary>
        public static float FlatAngle(Vector3 from, Vector3 to)
        {
            from.y = 0f;
            to.y = 0f;
            if (from.sqrMagnitude < 0.0001f || to.sqrMagnitude < 0.0001f)
                return 0f;
            return Vector3.SignedAngle(from, to, Vector3.up);
        }
    }
}
