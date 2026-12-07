using AlpineResort.Game;
using UnityEngine;

namespace AlpineResort.UI
{
    /// <summary>
    /// Full-screen loading cover drawn while the terrain mesh, forest and base area are built.
    /// ResortGame builds over several frames so this can actually render and animate.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public sealed class AlpineLoading : MonoBehaviour
    {
        private ResortGame _game;
        private bool _finishing;
        private float _finishedAt;
        private float _shownAt;
        private float _lastProgress;

        private GUIStyle _title;
        private GUIStyle _subtitle;
        private GUIStyle _stage;
        private GUIStyle _percent;
        private GUIStyle _tip;
        private GUIStyle _warning;
        private bool _stylesReady;
        private Texture2D _ridge;

        private static readonly string[] Tips =
        {
            "WASD moves the camera · Shift goes five times faster · right-drag orbits",
            "A run only earns money when a lift tops out within 140 m of its start",
            "Space pauses the day, 1-4 sets the speed, N jumps to tomorrow",
            "Press F to ski any open, lift-served run yourself",
            "Snow cannons run on cold nights and keep thin cover alive",
            "Facilities earn from every guest: restaurants, rentals, hotels, the spa",
            "Unlocks are bought with cash in the Research tab, then owned forever"
        };

        public void Begin(ResortGame game)
        {
            _game = game;
            _shownAt = Time.unscaledTime;
        }

        public void Finish()
        {
            if (_finishing)
                return;
            _finishing = true;
            _finishedAt = Time.unscaledTime;
        }

        private void Update()
        {
            if (_finishing && Time.unscaledTime - _finishedAt > 0.65f)
                Destroy(this);
        }

        private void EnsureStyles()
        {
            if (_stylesReady)
                return;

            _title = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold };
            _title.normal.textColor = new Color(0.96f, 0.98f, 1f);
            _subtitle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold };
            _subtitle.normal.textColor = new Color(0.95f, 0.68f, 0.28f);
            _stage = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            _stage.normal.textColor = new Color(0.78f, 0.85f, 0.94f);
            _percent = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold };
            _percent.normal.textColor = new Color(0.95f, 0.97f, 1f);
            _tip = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true };
            _tip.normal.textColor = new Color(0.6f, 0.68f, 0.78f);
            _warning = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = true };
            _warning.normal.textColor = new Color(1f, 0.72f, 0.28f);
            _stylesReady = true;
        }

        private void OnGUI()
        {
            EnsureStyles();
            float fade = _finishing ? Mathf.Clamp01(1f - (Time.unscaledTime - _finishedAt) / 0.65f) : 1f;
            float width = Screen.width;
            float height = Screen.height;

            GUI.color = new Color(0.02f, 0.035f, 0.07f, fade);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);

            // Vertical gradient bands give the flat cover some depth.
            int bands = 18;
            for (int i = 0; i < bands; i++)
            {
                float t = (float)i / (bands - 1);
                GUI.color = new Color(
                    Mathf.Lerp(0.03f, 0.16f, t),
                    Mathf.Lerp(0.06f, 0.24f, t),
                    Mathf.Lerp(0.12f, 0.38f, t),
                    fade * 0.55f);
                GUI.DrawTexture(new Rect(0f, height * i / bands, width, height / bands + 1f), Texture2D.whiteTexture);
            }

            if (_ridge == null)
                _ridge = BuildRidgeTexture();
            if (_ridge != null)
            {
                GUI.color = new Color(1f, 1f, 1f, fade * 0.9f);
                GUI.DrawTexture(new Rect(0f, height * 0.42f, width, height * 0.52f), _ridge);
            }

            float progress = _game != null ? Mathf.Clamp01(_game.LoadProgress) : 0f;
            _lastProgress = Mathf.Lerp(_lastProgress, progress, 0.25f);
            string stage = _game != null ? _game.LoadStage : "Loading";

            float margin = Mathf.Max(48f, width * 0.07f);
            GUI.color = new Color(1f, 1f, 1f, fade);
            GUI.Label(new Rect(margin, height * 0.2f, width - margin * 2f, 52f), "GLACIER RIDGE", _title);
            GUI.Label(new Rect(margin + 3f, height * 0.2f + 50f, width - margin * 2f, 20f), "ALPINE TYCOON · SEASON ONE", _subtitle);

            float barWidth = Mathf.Min(560f, width - margin * 2f);
            float barY = height * 0.76f;
            Rect track = new Rect(margin, barY, barWidth, 7f);
            GUI.color = new Color(0.16f, 0.22f, 0.32f, fade);
            GUI.DrawTexture(track, Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.66f, 0.24f, fade);
            GUI.DrawTexture(new Rect(track.x, track.y, barWidth * _lastProgress, track.height), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, fade);
            GUI.Label(new Rect(margin, barY + 12f, barWidth, 20f), stage, _stage);
            GUI.Label(new Rect(margin, barY + 30f, 120f, 30f), Mathf.RoundToInt(_lastProgress * 100f) + "%", _percent);

            int tipIndex = Mathf.FloorToInt((Time.unscaledTime - _shownAt) / 3.2f) % Tips.Length;
            GUI.Label(new Rect(margin, height - 64f, Mathf.Min(720f, width - margin * 2f), 44f), Tips[Mathf.Abs(tipIndex)], _tip);

            if (_game != null && _game.GraphicsPreset > 0)
            {
                string[] presetNames = { "Performance", "High", "Ultra" };
                int preset = Mathf.Clamp(_game.GraphicsPreset, 0, presetNames.Length - 1);
                string warning = presetNames[preset] + " DETAIL WARNING: Higher definitions may cause lag, stutter or high RAM use. Press F3 or use Settings to reduce graphics.";
                GUI.Label(new Rect(margin, height - 112f, Mathf.Min(760f, width - margin * 2f), 38f), warning, _warning);
            }
            GUI.color = Color.white;
        }

        /// <summary>A soft snowy ridge line so the cover looks like a mountain rather than a blue box.</summary>
        private static Texture2D BuildRidgeTexture()
        {
            const int width = 512;
            const int height = 200;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "Loading ridge";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            Color32[] pixels = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float u = (float)x / width;
                float ridge = 1f - Mathf.Abs(AlpineTerrain.Fbm(u * 5.5f + 3.1f, 0.7f, 4) * 2f - 1f);
                float swell = AlpineTerrain.Fbm(u * 2.2f + 9.4f, 4.3f, 3);
                float top = Mathf.Clamp01(0.22f + ridge * 0.42f + swell * 0.3f) * height;
                for (int y = 0; y < height; y++)
                {
                    float depth = (top - y) / Mathf.Max(1f, top);
                    float alpha = y < top ? Mathf.Lerp(0.55f, 0.04f, Mathf.Clamp01(depth)) : 0f;
                    float snow = Mathf.Lerp(0.58f, 0.94f, Mathf.Clamp01(depth * 2.2f));
                    pixels[y * width + x] = new Color32(
                        (byte)Mathf.RoundToInt(snow * 150f),
                        (byte)Mathf.RoundToInt(snow * 175f),
                        (byte)Mathf.RoundToInt(snow * 225f),
                        (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }
    }
}
