using System.Collections.Generic;
using AlpineResort.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlpineResort.Graphics
{
    /// <summary>
    /// Piste furniture. A groomed ribbon alone does not read as a ski run; a start gate, difficulty
    /// signs, orange safety netting on the exposed edge, a bump field, wind fencing and hydrant boxes
    /// do. Everything is placed along the run's own path so it bends with the line.
    /// </summary>
    public static class PisteDetails
    {
        public static GameObject Build(RunVisual visual, Transform parent, out GameObject nightGlows)
        {
            nightGlows = null;
            if (visual == null || visual.Path == null || visual.Path.Count < 6)
                return null;

            GameObject root = new GameObject("Piste furniture");
            root.transform.SetParent(parent, false);

            MeshBuilder posts = new MeshBuilder();
            MeshBuilder banners = new MeshBuilder();
            MeshBuilder netting = new MeshBuilder();
            MeshBuilder fencing = new MeshBuilder();
            MeshBuilder bumps = new MeshBuilder();
            MeshBuilder hydrants = new MeshBuilder();

            List<Vector3> path = visual.Path;
            float half = visual.Width * 0.5f;
            Color signColour = SignColour(visual.Run.DifficultyLabel);

            BuildStartGate(path, posts, banners, signColour);
            BuildEdgeNetting(path, half, posts, netting);
            BuildDifficultySigns(path, half, posts, banners, signColour);
            BuildTrailSigns(path, half, posts, banners, signColour, visual.Run.DifficultyLabel);
            BuildWindFence(path, half, fencing);
            BuildMoguls(path, half, bumps);
            BuildHydrants(path, half, hydrants);

            if (posts.Triangles.Count > 0)
            {
                MeshKit.Create("Posts", posts.ToMesh("Piste posts"),
                    GraphicsKit.Pbr(GraphicsKit.Metal(128, 0.45f, 3), null, new Color(0.55f, 0.58f, 0.6f), 0.4f, 0.3f, Vector2.one, "piste post"),
                    root.transform);
                MeshKit.Create("Signs", banners.ToMesh("Piste signs"),
                    GraphicsKit.Pbr(null, null, signColour, 0.25f, 0f, Vector2.one, "piste sign " + visual.Run.DifficultyLabel), root.transform);
            }
            if (netting.Triangles.Count > 0)
            {
                Material netMaterial = GraphicsKit.Pbr(null, null, new Color(0.95f, 0.42f, 0.12f), 0.15f, 0f, Vector2.one, "piste net");
                GameObject net = MeshKit.Create("Safety netting", netting.ToMesh("Safety netting"), netMaterial, root.transform);
                net.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            if (fencing.Triangles.Count > 0)
            {
                MeshKit.Create("Wind fence", fencing.ToMesh("Snow fence"),
                    GraphicsKit.Pbr(GraphicsKit.Timber(128, 9), null, new Color(0.8f, 0.74f, 0.66f), 0.15f, 0f, Vector2.one, "snow fence"),
                    root.transform);
            }
            if (bumps.Triangles.Count > 0)
            {
                GameObject bumpObject = MeshKit.Create("Moguls", bumps.ToMesh("Moguls"),
                    GraphicsKit.Pbr(TerrainPaint.Macro(), null, new Color(0.97f, 0.98f, 1f), 0.28f, 0f, Vector2.one, "mogul snow"),
                    root.transform);
                bumpObject.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            if (hydrants.Triangles.Count > 0)
                MeshKit.Create("Hydrants", hydrants.ToMesh("Snowmaking hydrants"),
                    GraphicsKit.Pbr(null, null, new Color(0.8f, 0.16f, 0.12f), 0.35f, 0.2f, Vector2.one, "hydrant"), root.transform);

            nightGlows = BuildNightGlows(visual, root.transform);
            return root;
        }

        private static Color SignColour(string label)
        {
            switch (label)
            {
                case "Green": return new Color(0.16f, 0.62f, 0.28f);
                case "Blue": return new Color(0.14f, 0.36f, 0.8f);
                case "Black": return new Color(0.08f, 0.08f, 0.1f);
                default: return new Color(0.55f, 0.1f, 0.12f);
            }
        }

        private static void Sample(List<Vector3> path, float t, out Vector3 point, out Vector3 forward, out Vector3 right)
        {
            int index = Mathf.Clamp(Mathf.RoundToInt(t * (path.Count - 1)), 1, path.Count - 1);
            point = path[index];
            forward = path[index] - path[index - 1];
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            forward.Normalize();
            right = Vector3.Cross(Vector3.up, forward);
        }

        private static void BuildStartGate(List<Vector3> path, MeshBuilder posts, MeshBuilder banners, Color colour)
        {
            Sample(path, 0.04f, out Vector3 point, out Vector3 forward, out Vector3 right);
            float width = 15f;
            Vector3 left = point - right * width * 0.5f;
            Vector3 rightPoint = point + right * width * 0.5f;
            left.y = AlpineTerrain.SampleHeight(left.x, left.z);
            rightPoint.y = AlpineTerrain.SampleHeight(rightPoint.x, rightPoint.z);
            posts.AddCylinder(left, 0.2f, 4.4f, 6);
            posts.AddCylinder(rightPoint, 0.2f, 4.4f, 6);
            Quaternion rotation = Quaternion.LookRotation(forward, Vector3.up);
            banners.AddBox((left + rightPoint) * 0.5f + Vector3.up * 4.3f, new Vector3(width, 1.5f, 0.16f), rotation);
            // A dark band under the banner makes the colour read from a distance.
            banners.AddBox((left + rightPoint) * 0.5f + Vector3.up * 3.5f, new Vector3(width, 0.18f, 0.2f), rotation);
        }

        private static void BuildEdgeNetting(List<Vector3> path, float half, MeshBuilder posts, MeshBuilder netting)
        {
            // Netting only on the middle of the run, which is where a real piste would put it and
            // where the camera actually reads it.
            float[] fractions = { 0.34f, 0.44f, 0.54f, 0.64f, 0.74f };
            for (int f = 0; f < fractions.Length; f++)
            {
                Sample(path, fractions[f], out Vector3 point, out Vector3 forward, out Vector3 right);
                Vector3 edge = point + right * (half + 1.2f);
                edge.y = AlpineTerrain.SampleHeight(edge.x, edge.z);
                posts.AddCylinder(edge, 0.12f, 2.6f, 5);
                // Net panel between this post and the next one down the run.
                int nextIndex = Mathf.Clamp(Mathf.RoundToInt((fractions[f] + 0.1f) * (path.Count - 1)), 1, path.Count - 1);
                Vector3 nextEdge = path[nextIndex] + right * (half + 1.2f);
                nextEdge.y = AlpineTerrain.SampleHeight(nextEdge.x, nextEdge.z);
                Vector3 a = edge + Vector3.up * 0.2f;
                Vector3 b = nextEdge + Vector3.up * 0.2f;
                Vector3 c = nextEdge + Vector3.up * 2.3f;
                Vector3 d = edge + Vector3.up * 2.3f;
                netting.AddQuad(a, b, c, d, right, new Vector2(1f, 1f));
            }
        }

        private static void BuildDifficultySigns(List<Vector3> path, float half, MeshBuilder posts, MeshBuilder banners, Color colour)
        {
            float[] fractions = { 0.16f, 0.5f, 0.86f };
            for (int i = 0; i < fractions.Length; i++)
            {
                Sample(path, fractions[i], out Vector3 point, out Vector3 forward, out Vector3 right);
                Vector3 foot = point - right * (half + 1.6f);
                foot.y = AlpineTerrain.SampleHeight(foot.x, foot.z);
                posts.AddCylinder(foot, 0.1f, 2.4f, 5);
                Quaternion rotation = Quaternion.LookRotation(forward, Vector3.up);
                banners.AddBox(foot + Vector3.up * 2.3f, new Vector3(1.5f, 0.7f, 0.1f), rotation);
            }
        }

        private static void BuildTrailSigns(List<Vector3> path, float half, MeshBuilder posts, MeshBuilder signs,
            Color colour, string difficulty)
        {
            // Directional trailhead markers on the outside of the piste, with a colour-coded grade shield.
            float[] fractions = { 0.08f, 0.42f, 0.76f };
            for (int i = 0; i < fractions.Length; i++)
            {
                Sample(path, fractions[i], out Vector3 point, out Vector3 forward, out Vector3 right);
                Vector3 foot = point - right * (half + 4.6f);
                foot.y = AlpineTerrain.SampleHeight(foot.x, foot.z);
                Quaternion facing = Quaternion.LookRotation(forward, Vector3.up);
                posts.AddCylinder(foot, 0.16f, 3.2f, 6);

                Vector3 board = foot + Vector3.up * 2.8f;
                signs.AddBox(board, new Vector3(3.2f, 1.1f, 0.18f), facing);
                // A small coloured grade panel and downward chevron make the sign readable from above.
                Vector3 grade = board + right * 1.55f + Vector3.up * 0.05f;
                signs.AddBox(grade, new Vector3(0.68f, 0.78f, 0.24f), facing);
                Vector3 arrow = board - Vector3.up * 0.76f;
                signs.AddBox(arrow + right * 0.35f, new Vector3(0.72f, 0.12f, 0.2f),
                    facing * Quaternion.Euler(0f, 0f, 35f));
                signs.AddBox(arrow - right * 0.35f, new Vector3(0.72f, 0.12f, 0.2f),
                    facing * Quaternion.Euler(0f, 0f, -35f));
            }
        }

        private static void BuildWindFence(List<Vector3> path, float half, MeshBuilder fencing)
        {
            float[] fractions = { 0.2f, 0.3f, 0.62f, 0.7f };
            for (int i = 0; i < fractions.Length; i++)
            {
                Sample(path, fractions[i], out Vector3 point, out Vector3 forward, out Vector3 right);
                Vector3 foot = point + right * (half + 4.5f);
                foot.y = AlpineTerrain.SampleHeight(foot.x, foot.z);
                Quaternion rotation = Quaternion.LookRotation(forward, Vector3.up);
                fencing.AddBox(foot + Vector3.up * 0.9f, new Vector3(0.12f, 1.9f, 0.12f), rotation);
                fencing.AddBox(foot + Vector3.up * 1.5f, new Vector3(0.1f, 0.28f, 6.5f), rotation);
                fencing.AddBox(foot + Vector3.up * 0.7f, new Vector3(0.1f, 0.24f, 6.5f), rotation);
            }
        }

        private static void BuildMoguls(List<Vector3> path, float half, MeshBuilder bumps)
        {
            // Bump field on the lower third: small cones, staggered, following the fall line.
            int start = Mathf.RoundToInt(path.Count * 0.55f);
            for (int i = start; i < path.Count - 4; i += 3)
            {
                Vector3 point = path[i];
                Vector3 forward = path[Mathf.Min(i + 1, path.Count - 1)] - point;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                    continue;
                forward.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                for (int lane = -2; lane <= 2; lane++)
                {
                    Vector3 spot = point + right * (lane * half * 0.34f) + forward * ((lane % 2) * 2.2f);
                    spot.y = AlpineTerrain.SampleHeight(spot.x, spot.z);
                    bumps.AddCone(spot, 1.6f + (lane + 2) * 0.14f, 0.8f, 6);
                }
            }
        }

        private static void BuildHydrants(List<Vector3> path, float half, MeshBuilder hydrants)
        {
            float[] fractions = { 0.22f, 0.48f, 0.74f };
            for (int i = 0; i < fractions.Length; i++)
            {
                Sample(path, fractions[i], out Vector3 point, out Vector3 forward, out Vector3 right);
                Vector3 foot = point - right * (half + 2.4f);
                foot.y = AlpineTerrain.SampleHeight(foot.x, foot.z);
                hydrants.AddCylinder(foot, 0.22f, 1.1f, 6);
                hydrants.AddBox(foot + Vector3.up * 1.15f, new Vector3(0.7f, 0.16f, 0.7f));
            }
        }

        /// <summary>Warm glows on the marker posts, handed back so the resort can switch them on at night.</summary>
        private static GameObject BuildNightGlows(RunVisual visual, Transform parent)
        {
            GameObject root = new GameObject("Piste glows");
            root.transform.SetParent(parent, false);
            Texture2D glowTexture = GraphicsKit.Glow(64, 0.05f, 2.6f);
            List<Vector3> path = visual.Path;
            int built = 0;
            for (int i = 4; i < path.Count - 2; i += 14)
            {
                Vector3 point = path[i];
                Vector3 forward = path[i + 1] - point;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                    continue;
                forward.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, forward) * (visual.Width * 0.5f + 3.4f);
                Vector3 lamp = point + right;
                Vector3 other = point - right;
                GraphicsKit.SpriteObject("Piste lamp glow", root.transform, lamp + Vector3.up * 8.6f,
                    glowTexture, new Color(1f, 0.88f, 0.6f, 0.85f), 13f, "piste glow", true);
                GraphicsKit.SpriteObject("Piste lamp glow", root.transform, other + Vector3.up * 8.6f,
                    glowTexture, new Color(1f, 0.88f, 0.6f, 0.85f), 13f, "piste glow", true);
                built++;
                if (built > 8)
                    break;
            }
            root.SetActive(false);
            return root;
        }
    }
}
