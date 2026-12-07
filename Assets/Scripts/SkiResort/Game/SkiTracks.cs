using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>
    /// Two thin trail renderers under a skier's feet. The pair reads as real ski
    /// tracks instead of one generic motion ribbon, and the surface changes how
    /// long, wide and dark the marks are.
    /// </summary>
    public sealed class SkiTracks : MonoBehaviour
    {
        private TrailRenderer _left;
        private TrailRenderer _right;
        private SnowSurface _surface = SnowSurface.Powder;

        public static SkiTracks Attach(GameObject host, float groundOffset)
        {
            if (host == null)
                return null;
            SkiTracks tracks = host.GetComponent<SkiTracks>();
            if (tracks == null)
                tracks = host.AddComponent<SkiTracks>();
            tracks.Build(groundOffset);
            return tracks;
        }

        private void Build(float groundOffset)
        {
            if (_left != null && _right != null)
                return;

            _left = CreateTrail("Left ski track", -0.22f, groundOffset);
            _right = CreateTrail("Right ski track", 0.22f, groundOffset);
            Configure(_surface);
        }

        private TrailRenderer CreateTrail(string name, float x, float groundOffset)
        {
            GameObject trailObject = new GameObject(name);
            trailObject.transform.SetParent(transform, false);
            trailObject.transform.localPosition = new Vector3(x, groundOffset, 0f);
            TrailRenderer trail = trailObject.AddComponent<TrailRenderer>();
            trail.time = 14f;
            trail.minVertexDistance = 0.22f;
            trail.numCapVertices = 0;
            trail.numCornerVertices = 0;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.alignment = LineAlignment.View;
            trail.textureMode = LineTextureMode.Stretch;
            return trail;
        }

        public void Configure(SnowSurface surface)
        {
            _surface = surface;
            float width;
            float time;
            Color colour;
            switch (surface)
            {
                case SnowSurface.Powder:
                    width = 0.19f;
                    time = 24f;
                    colour = new Color(0.2f, 0.3f, 0.43f, 1f);
                    break;
                case SnowSurface.Groomed:
                    width = 0.115f;
                    time = 18f;
                    colour = new Color(0.29f, 0.39f, 0.52f, 1f);
                    break;
                case SnowSurface.Ice:
                    width = 0.06f;
                    time = 8f;
                    colour = new Color(0.66f, 0.73f, 0.82f, 1f);
                    break;
                default:
                    width = 0.14f;
                    time = 15f;
                    colour = new Color(0.36f, 0.45f, 0.57f, 1f);
                    break;
            }

            Material material = MeshKit.Unlit(colour);
            if (_left != null)
            {
                _left.time = time;
                _left.startWidth = width;
                _left.endWidth = width * 0.55f;
                _left.sharedMaterial = material;
                _left.startColor = colour;
                _left.endColor = new Color(colour.r, colour.g, colour.b, 0.35f);
            }
            if (_right != null)
            {
                _right.time = time;
                _right.startWidth = width;
                _right.endWidth = width * 0.55f;
                _right.sharedMaterial = material;
                _right.startColor = colour;
                _right.endColor = new Color(colour.r, colour.g, colour.b, 0.35f);
            }
        }

        public void Clear()
        {
            if (_left != null)
                _left.Clear();
            if (_right != null)
                _right.Clear();
        }

        public SnowSurface Surface
        {
            get { return _surface; }
        }
    }
}
