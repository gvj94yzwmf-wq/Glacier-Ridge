using System;
using System.Collections.Generic;
using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.UI
{
    /// <summary>
    /// The current HUD presentation. The game-facing feature methods remain in ResortHud.cs;
    /// this file replaces the old floating-panel chrome with a persistent command deck.
    /// </summary>
    public sealed partial class ResortHud
    {
        private const float DeckTopBarHeight = 84f;
        private const float DeckCompactTopBarHeight = 96f;
        private const float DeckCalendarHeight = 36f;

        private static readonly Color DeckBackground = new Color(0.022f, 0.035f, 0.055f, 1f);
        private static readonly Color DeckPanel = new Color(0.043f, 0.068f, 0.098f, 0.985f);
        private static readonly Color DeckRail = new Color(0.027f, 0.047f, 0.073f, 0.99f);
        private static readonly Color DeckCard = new Color(0.072f, 0.106f, 0.148f, 0.97f);
        private static readonly Color DeckCardHighContrast = new Color(0.085f, 0.125f, 0.17f, 1f);
        private static readonly Color DeckPill = new Color(0.06f, 0.105f, 0.15f, 0.97f);
        private static readonly Color DeckPillWarm = new Color(0.12f, 0.09f, 0.075f, 0.97f);
        private static readonly Color DeckSurface = new Color(0.072f, 0.115f, 0.16f, 1f);
        private static readonly Color DeckSurfaceActive = new Color(0.065f, 0.17f, 0.22f, 1f);
        private static readonly Color DeckText = new Color(0.93f, 0.965f, 1f);
        private static readonly Color DeckMuted = new Color(0.62f, 0.71f, 0.8f);
        private static readonly Color DeckFaint = new Color(0.43f, 0.53f, 0.63f);
        private static readonly Color DeckAccent = new Color(0.36f, 0.84f, 0.92f);
        private static readonly Color DeckAccentWarm = new Color(1f, 0.69f, 0.34f);
        private static readonly Color DeckGood = new Color(0.45f, 0.9f, 0.64f);
        private static readonly Color DeckBad = new Color(1f, 0.44f, 0.37f);
        private static readonly Color DeckTrack = new Color(0.12f, 0.18f, 0.24f, 0.9f);

        private static readonly string[] DeckTabTitles =
        {
            "Resort overview",
            "Mountain works",
            "Finance",
            "Market desk",
            "Research",
            "Presentation"
        };

        private static readonly string[] DeckTabDescriptions =
        {
            "Read the day, act on bottlenecks, and keep the mountain moving.",
            "Shape the network. Every lift and piste changes the guest flow.",
            "Balance cash, debt, and the price of a great day out.",
            "Manage the resort's market positions and long-term capital.",
            "Invest in the systems that keep the mountain reliable.",
            "Tune the view, the weather, and the interface."
        };

        private static readonly string[] DeckRailLabels = { "RESORT", "BUILD", "FINANCE", "MARKET", "LAB", "STYLE" };

        private bool _deckCompact;
        private bool _deckWorkspaceCollapsed;
        private float _deckTopHeight;
        private float _deckContentTop;
        private Rect _deckRailRect;
        private Rect _deckInsightRect;
        private Rect _deckCameraRect;
        private Rect _deckMenuCard;
        private Rect _deckToastRect;
        private bool _deckPerformanceWarningOpen;
        private int _deckPendingGraphicsPreset = 1;
        private bool _deckWarningResumePaused;
        private bool _deckResearchNoticeOpen;

        /// <summary>True while a modal owns input, so gameplay shortcuts stay off.</summary>
        public bool ModalOpen
        {
            get
            {
                return _tutorialOpen || _deckPerformanceWarningOpen || _deckResearchNoticeOpen
                    || (Game != null && Game.Sim != null
                        && (Game.Sim.BoardMeetingPending || Game.Sim.SeasonReviewPending || Game.Sim.Bankruptcy));
            }
        }
        private string _deckResearchNoticeName = "";
        private bool _deckResearchNoticeResumePaused;

        private GUIStyle _deckDisplay;
        private GUIStyle _deckBrand;
        private GUIStyle _deckEyebrow;
        private GUIStyle _deckTopMetric;
        private GUIStyle _deckTopValue;
        private GUIStyle _deckTopChip;
        private GUIStyle _deckTopButton;
        private GUIStyle _deckTopActive;
        private GUIStyle _deckNav;
        private GUIStyle _deckNavActive;
        private GUIStyle _deckRailSurface;
        private GUIStyle _deckChrome;
        private GUIStyle _deckPanelStyle;
        private GUIStyle _deckShadow;
        private GUIStyle _deckChoice;
        private GUIStyle _deckChoiceActive;
        private GUIStyle _deckPill;
        private GUIStyle _deckPillSmall;
        private GUIStyle _deckSelectedTag;
        private GUIStyle _deckPhase;
        private GUIStyle _deckPhaseActive;
        private GUIStyle _deckWrapClip;
        private GUIStyle _deckTooltipBox;
        private GUIStyle _deckTag;
        private GUIStyle _deckClip;
        private GUIStyle _deckInvisible;
        private GUIStyle _deckLogo;
        private GUIStyle _deckLogoText;

        private Texture2D _deckBackdrop;
        private Texture2D _deckTopGradient;
        private Texture2D _deckCalendarGradient;
        private Texture2D _deckMenuScrim;
        private readonly List<Texture2D> _deckTextures = new List<Texture2D>();

        private bool _deckStylesReady;
        private int _deckStyleWidth = -1;
        private int _deckStyleHeight = -1;
        private float _deckStyleScale = -1f;
        private bool _deckStyleContrast;

        private void OnDestroy()
        {
            ReleaseDeckAssets();
        }

        private void EnsureDeckStyles()
        {
            bool contrast = _highContrast;
            if (_deckStylesReady && _deckStyleWidth == Screen.width && _deckStyleHeight == Screen.height &&
                Mathf.Abs(_deckStyleScale - _hudScale) < 0.01f && _deckStyleContrast == contrast)
                return;

            ReleaseDeckAssets();

            float scale = Mathf.Clamp(Mathf.Min(Screen.height / 900f, Screen.width / 1280f) * _hudScale, 0.82f, 1.25f);
            _deckStyleScale = _hudScale;
            _deckStyleContrast = contrast;
            _deckStyleWidth = Screen.width;
            _deckStyleHeight = Screen.height;

            Color text = contrast ? Color.white : DeckText;
            Color muted = contrast ? new Color(0.86f, 0.92f, 0.97f) : new Color(0.69f, 0.77f, 0.85f);

            // ---- Shared label styles used by the management content ----------------
            _h1 = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(28f * scale), fontStyle = FontStyle.Bold, richText = true };
            _h1.normal.textColor = text;
            _h2 = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(19f * scale), fontStyle = FontStyle.Bold, richText = true };
            _h2.normal.textColor = text;
            _label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15f * scale), richText = true, wordWrap = false };
            _label.normal.textColor = text;
            _wrap = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15f * scale), richText = true, wordWrap = true };
            _wrap.normal.textColor = muted;
            _small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(13f * scale), richText = true };
            _small.normal.textColor = muted;
            _techNodeTitle = new GUIStyle(_label) { wordWrap = true, clipping = TextClipping.Clip };
            _techNodeBlurb = new GUIStyle(_small) { fontSize = Mathf.RoundToInt(11f * scale), wordWrap = true, clipping = TextClipping.Clip };
            _centerLabel = new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter };
            _value = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(21f * scale), fontStyle = FontStyle.Bold, richText = true };
            _value.normal.textColor = text;
            _metricLabel = new GUIStyle(_small) { fontSize = Mathf.RoundToInt(11f * scale), fontStyle = FontStyle.Bold };
            _metricLabel.normal.textColor = muted;
            _deckClip = new GUIStyle(_small) { clipping = TextClipping.Clip };
            _deckWrapClip = new GUIStyle(_small) { wordWrap = true, clipping = TextClipping.Clip };

            _deckDisplay = new GUIStyle(_h1) { fontSize = Mathf.RoundToInt(45f * scale), wordWrap = false };
            _deckDisplay.normal.textColor = text;
            _deckBrand = new GUIStyle(_h1) { fontSize = Mathf.RoundToInt(22f * scale), wordWrap = false };
            _deckBrand.normal.textColor = text;
            _deckEyebrow = new GUIStyle(_small) { fontSize = Mathf.RoundToInt(11f * scale), fontStyle = FontStyle.Bold };
            _deckEyebrow.normal.textColor = DeckAccent;

            _deckTopMetric = new GUIStyle(_deckEyebrow) { fontSize = Mathf.RoundToInt(10f * scale) };
            _deckTopMetric.normal.textColor = muted;
            _deckTopValue = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(16f * scale), fontStyle = FontStyle.Bold };
            _deckTopValue.normal.textColor = text;
            _deckTopChip = new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

            // ---- Shared controls ------------------------------------------------------
            _button = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(15f * scale),
                fontStyle = FontStyle.Bold,
                richText = true,
                padding = new RectOffset(12, 12, 6, 6)
            };
            ApplyDeckButtonStates(_button, DeckAccent, new Color(0.49f, 0.92f, 0.98f), new Color(0.24f, 0.73f, 0.82f));
            _button.normal.textColor = new Color(0.03f, 0.09f, 0.12f);
            _button.hover.textColor = new Color(0.03f, 0.09f, 0.12f);
            _button.active.textColor = new Color(0.03f, 0.09f, 0.12f);
            _button.focused.textColor = new Color(0.03f, 0.09f, 0.12f);
            _button.border = new RectOffset(9, 9, 9, 9);

            _smallButton = new GUIStyle(_button)
            {
                fontSize = Mathf.RoundToInt(11f * scale),
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(8, 8, 5, 5)
            };
            ApplyDeckButtonStates(_smallButton, new Color(0.10f, 0.18f, 0.25f), new Color(0.14f, 0.25f, 0.33f), new Color(0.18f, 0.31f, 0.4f));
            _smallButton.normal.textColor = text;
            _smallButton.hover.textColor = text;
            _smallButton.active.textColor = text;
            _smallButton.focused.textColor = text;
            _smallButton.onNormal.background = DeckRounded(new Color(0.16f, 0.38f, 0.46f), 9);
            _smallButton.onHover.background = DeckRounded(new Color(0.2f, 0.46f, 0.54f), 9);
            _smallButton.onNormal.textColor = Color.white;
            _smallButton.onHover.textColor = Color.white;

            _tabButton = new GUIStyle(_smallButton) { fontSize = Mathf.RoundToInt(11f * scale) };
            ApplyDeckButtonStates(_tabButton, new Color(0.055f, 0.09f, 0.13f), new Color(0.09f, 0.15f, 0.2f), new Color(0.12f, 0.2f, 0.26f));
            _tabButton.normal.textColor = muted;
            _tabButton.hover.textColor = text;
            _tabActive = new GUIStyle(_tabButton);
            ApplyDeckButtonStates(_tabActive, DeckAccent, new Color(0.49f, 0.92f, 0.98f), new Color(0.24f, 0.73f, 0.82f));
            _tabActive.normal.textColor = new Color(0.03f, 0.09f, 0.12f);
            _tabActive.hover.textColor = _tabActive.normal.textColor;
            _tabActive.active.textColor = _tabActive.normal.textColor;

            _deckTopButton = new GUIStyle(_smallButton) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(10f * scale) };
            ApplyDeckButtonStates(_deckTopButton, new Color(0.09f, 0.16f, 0.23f), new Color(0.13f, 0.24f, 0.32f), new Color(0.18f, 0.31f, 0.4f));
            _deckTopButton.normal.textColor = muted;
            _deckTopButton.hover.textColor = text;
            _deckTopButton.active.textColor = text;
            _deckTopActive = new GUIStyle(_deckTopButton);
            ApplyDeckButtonStates(_deckTopActive, DeckAccent, new Color(0.49f, 0.92f, 0.98f), new Color(0.24f, 0.73f, 0.82f));
            _deckTopActive.normal.textColor = new Color(0.03f, 0.09f, 0.12f);
            _deckTopActive.hover.textColor = _deckTopActive.normal.textColor;
            _deckTopActive.active.textColor = _deckTopActive.normal.textColor;

            _deckChrome = new GUIStyle(GUI.skin.box);
            _deckChrome.normal.background = DeckRounded(Color.white, 13);
            _deckChrome.border = new RectOffset(13, 13, 13, 13);

            _deckShadow = new GUIStyle(GUI.skin.box);
            _deckShadow.normal.background = DeckRounded(Color.black, 13);
            _deckShadow.border = new RectOffset(13, 13, 13, 13);

            _deckPanelStyle = _deckChrome;
            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = DeckRounded(DeckPanel, 13);
            _panelStyle.border = new RectOffset(13, 13, 13, 13);
            _panelStyle.padding = new RectOffset(14, 14, 12, 12);

            _card = new GUIStyle(GUI.skin.box);
            _card.normal.background = DeckRounded(contrast ? DeckCardHighContrast : DeckCard, 11);
            _card.border = new RectOffset(11, 11, 11, 11);
            _card.padding = new RectOffset(14, 14, 12, 12);
            _card.margin = new RectOffset(0, 0, 0, 10);

            _deckRailSurface = new GUIStyle(GUI.skin.box);
            _deckRailSurface.normal.background = DeckRounded(DeckRail, 13);
            _deckRailSurface.border = new RectOffset(13, 13, 13, 13);

            _deckNav = new GUIStyle(GUI.skin.button);
            _deckNav.normal.background = DeckRounded(new Color(0.045f, 0.08f, 0.115f, 0.4f), 10);
            _deckNav.hover.background = DeckRounded(new Color(0.09f, 0.15f, 0.2f, 0.85f), 10);
            _deckNav.active.background = DeckRounded(new Color(0.13f, 0.21f, 0.27f, 0.95f), 10);
            _deckNav.border = new RectOffset(10, 10, 10, 10);
            _deckNavActive = new GUIStyle(_deckNav);
            _deckNavActive.normal.background = DeckRounded(DeckSurfaceActive, 10);
            _deckNavActive.hover.background = DeckRounded(new Color(0.09f, 0.25f, 0.31f, 1f), 10);

            _deckChoice = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(14, 14, 8, 8) };
            _deckChoice.normal.background = DeckRounded(DeckSurface, 10);
            _deckChoice.hover.background = DeckRounded(new Color(0.11f, 0.19f, 0.25f, 1f), 10);
            _deckChoice.active.background = DeckRounded(new Color(0.14f, 0.24f, 0.3f, 1f), 10);
            _deckChoice.border = new RectOffset(10, 10, 10, 10);
            _deckChoice.normal.textColor = text;
            _deckChoice.hover.textColor = text;
            _deckChoice.active.textColor = text;
            _deckChoiceActive = new GUIStyle(_deckChoice);
            _deckChoiceActive.normal.background = DeckRounded(DeckSurfaceActive, 10);
            _deckChoiceActive.hover.background = DeckRounded(new Color(0.09f, 0.25f, 0.31f, 1f), 10);
            _deckChoiceActive.normal.textColor = DeckText;
            _deckChoiceActive.hover.textColor = DeckText;
            _deckChoiceActive.fontStyle = FontStyle.Bold;

            _deckPill = new GUIStyle(GUI.skin.box);
            _deckPill.normal.background = DeckRounded(DeckPill, 10);
            _deckPill.border = new RectOffset(10, 10, 10, 10);
            _deckPillSmall = new GUIStyle(_deckPill);

            _deckTag = new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(10f * scale) };
            _deckTag.normal.textColor = new Color(0.025f, 0.09f, 0.11f);

            _deckSelectedTag = new GUIStyle(_deckTag) { fontSize = Mathf.RoundToInt(9f * scale) };
            _deckSelectedTag.normal.background = DeckRounded(DeckAccent, 6);
            _deckSelectedTag.normal.textColor = new Color(0.02f, 0.08f, 0.1f);
            _deckSelectedTag.padding = new RectOffset(6, 6, 2, 2);

            _deckPhase = new GUIStyle(_deckTopMetric) { alignment = TextAnchor.MiddleCenter };
            _deckPhase.normal.textColor = new Color(0.78f, 0.86f, 0.91f);
            _deckPhaseActive = new GUIStyle(_deckPhase) { fontStyle = FontStyle.Bold };
            _deckPhaseActive.normal.textColor = new Color(0.02f, 0.08f, 0.1f);

            _deckLogo = new GUIStyle(GUI.skin.box);
            _deckLogo.normal.background = DeckRounded(DeckAccent, 11);
            _deckLogo.border = new RectOffset(11, 11, 11, 11);
            _deckLogoText = new GUIStyle(_deckBrand) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(17f * scale) };
            _deckLogoText.normal.textColor = new Color(0.025f, 0.09f, 0.11f);

            _deckTooltipBox = new GUIStyle(_deckChrome);
            _deckTooltipBox.normal.background = DeckRounded(new Color(0.025f, 0.045f, 0.07f, 0.99f), 10);
            _deckTooltipBox.border = new RectOffset(10, 10, 10, 10);
            _deckTooltipBox.padding = new RectOffset(10, 10, 7, 7);

            _tooltipStyle = new GUIStyle(_wrap);
            _tooltipStyle.padding = new RectOffset(10, 10, 7, 7);
            _tooltipStyle.normal.textColor = text;

            _textField = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(15f * scale) };
            _textField.normal.background = DeckRounded(new Color(0.035f, 0.065f, 0.09f, 1f), 8);
            _textField.focused.background = DeckRounded(new Color(0.055f, 0.12f, 0.15f, 1f), 8);
            _textField.normal.textColor = text;
            _textField.focused.textColor = Color.white;
            _textField.border = new RectOffset(8, 8, 8, 8);

            _deckInvisible = new GUIStyle();

            GUI.skin.verticalScrollbar.normal.background = DeckRounded(DeckTrack, 4);
            GUI.skin.verticalScrollbarThumb.normal.background = DeckRounded(new Color(0.3f, 0.42f, 0.5f), 4);
            GUI.skin.verticalScrollbarThumb.hover.background = DeckRounded(new Color(0.42f, 0.58f, 0.66f), 4);
            GUI.skin.verticalScrollbarThumb.active.background = DeckRounded(DeckAccent, 4);
            GUI.skin.verticalScrollbar.fixedWidth = 7f;
            GUI.skin.verticalScrollbarThumb.fixedWidth = 7f;

            GUI.skin.horizontalSlider.normal.background = DeckRounded(DeckTrack, 6);
            GUI.skin.horizontalSlider.fixedHeight = 7f;
            GUI.skin.horizontalSliderThumb.normal.background = DeckRounded(DeckAccent, 7);
            GUI.skin.horizontalSliderThumb.hover.background = DeckRounded(new Color(0.6f, 0.94f, 0.99f), 7);
            GUI.skin.horizontalSliderThumb.fixedWidth = 13f;
            GUI.skin.horizontalSliderThumb.fixedHeight = 13f;

            _deckTopGradient = DeckGradient(new Color(0.018f, 0.038f, 0.062f), new Color(0.055f, 0.095f, 0.135f), 64);
            _deckCalendarGradient = DeckGradient(new Color(0.012f, 0.028f, 0.048f), new Color(0.028f, 0.06f, 0.085f), 32);
            _deckMenuScrim = DeckHorizontalGradient(new Color(0.004f, 0.013f, 0.024f, 0.86f),
                new Color(0.004f, 0.013f, 0.024f, 0f), 256);
            _deckBackdrop = CreateDeckBackdrop();

            _deckStylesReady = true;
        }

        private void ReleaseDeckAssets()
        {
            for (int i = 0; i < _deckTextures.Count; i++)
            {
                if (_deckTextures[i] == null)
                    continue;
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(_deckTextures[i]);
                else
                    UnityEngine.Object.DestroyImmediate(_deckTextures[i]);
            }
            _deckTextures.Clear();
            _deckBackdrop = null;
            _deckTopGradient = null;
            _deckCalendarGradient = null;
            _deckMenuScrim = null;
            _deckStylesReady = false;
        }

        private void ApplyDeckButtonStates(GUIStyle style, Color normal, Color hover, Color active)
        {
            style.normal.background = DeckRounded(normal, 9);
            style.hover.background = DeckRounded(hover, 9);
            style.active.background = DeckRounded(active, 9);
            style.focused.background = DeckRounded(hover, 9);
        }

        private Texture2D DeckRounded(Color color, int radius)
        {
            const int size = 36;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            Color32[] pixels = new Color32[size * size];
            float right = size - 1 - radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x, radius, right);
                    float cy = Mathf.Clamp(y, radius, right);
                    float dx = x - cx;
                    float dy = y - cy;
                    float coverage = Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    Color pixel = color;
                    pixel.a *= coverage;
                    pixels[y * size + x] = pixel;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            _deckTextures.Add(texture);
            return texture;
        }

        private Texture2D DeckHorizontalGradient(Color left, Color right, int width)
        {
            Texture2D texture = new Texture2D(width, 1, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            for (int x = 0; x < width; x++)
                texture.SetPixel(x, 0, Color.Lerp(left, right, x / (float)(width - 1)));
            texture.Apply(false, false);
            _deckTextures.Add(texture);
            return texture;
        }

        private Texture2D DeckGradient(Color bottom, Color top, int height)
        {
            Texture2D texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            for (int y = 0; y < height; y++)
                texture.SetPixel(0, y, Color.Lerp(bottom, top, y / (float)(height - 1)));
            texture.Apply(false, false);
            _deckTextures.Add(texture);
            return texture;
        }

        private Texture2D CreateDeckBackdrop()
        {
            const int width = 640;
            const int height = 360;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            Color32[] pixels = new Color32[width * height];
            Color horizon = new Color(0.09f, 0.17f, 0.23f);
            Color zenith = new Color(0.012f, 0.03f, 0.055f);
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                Color sky = Color.Lerp(horizon, zenith, Mathf.Pow(v, 0.72f));
                for (int x = 0; x < width; x++)
                {
                    float nx = x / (float)(width - 1);
                    Color color = sky;

                    float glow = Vector2.Distance(new Vector2(nx, v), new Vector2(0.78f, 0.7f));
                    if (glow < 0.26f)
                        color = Color.Lerp(color, new Color(0.5f, 0.68f, 0.74f), Mathf.Pow(1f - glow / 0.26f, 3f) * 0.45f);

                    float backRidge = 0.59f + Mathf.Sin(nx * 9.2f + 0.7f) * 0.055f + Mathf.Sin(nx * 23f) * 0.022f;
                    float midRidge = 0.44f + Mathf.Sin(nx * 6.4f + 2.1f) * 0.075f + Mathf.Sin(nx * 17f) * 0.028f;
                    float frontRidge = 0.28f + Mathf.Sin(nx * 4.1f + 4f) * 0.07f + Mathf.Sin(nx * 12f) * 0.03f;

                    if (v < backRidge)
                    {
                        color = Color.Lerp(color, new Color(0.085f, 0.17f, 0.235f), 0.94f);
                        if (v > backRidge - 0.05f && Mathf.Sin(nx * 41f + 2f) > -0.25f)
                            color = Color.Lerp(color, new Color(0.57f, 0.73f, 0.8f), 0.7f);
                    }
                    if (v < midRidge)
                    {
                        color = Color.Lerp(color, new Color(0.055f, 0.12f, 0.17f), 0.96f);
                        if (v > midRidge - 0.045f && Mathf.Sin(nx * 33f) > -0.1f)
                            color = Color.Lerp(color, new Color(0.43f, 0.61f, 0.7f), 0.55f);
                    }
                    if (v < frontRidge)
                        color = Color.Lerp(color, new Color(0.025f, 0.06f, 0.09f), 0.98f);

                    if (v < 0.34f)
                        color = Color.Lerp(color, new Color(0.09f, 0.18f, 0.23f), (0.34f - v) * 0.28f);

                    float star = Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f, 1f);
                    if (v > 0.68f && star > 0.9983f)
                        color = Color.Lerp(color, new Color(0.8f, 0.9f, 0.96f), 0.8f);

                    pixels[y * width + x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            _deckTextures.Add(texture);
            return texture;
        }

        private void UpdateDeckLayout()
        {
            _deckCompact = Screen.width < 1080f;
            _deckTopHeight = _deckCompact ? DeckCompactTopBarHeight : DeckTopBarHeight;
            _topBar = new Rect(0f, 0f, Screen.width, _deckTopHeight);
            _calendarHud = new Rect(0f, _deckTopHeight, Screen.width, DeckCalendarHeight);
            _deckContentTop = _deckTopHeight + DeckCalendarHeight + 10f;

            if (_deckCompact)
            {
                _deckRailRect = new Rect(0f, 0f, 0f, 0f);
                _deckInsightRect = new Rect(0f, 0f, 0f, 0f);
                float available = Mathf.Max(160f, Screen.height - _deckContentTop - 10f);
                // A compact workspace covers the centre of a 1024x768 view, which would
                // swallow every placement click. Hide it while a build tool is armed and
                // keep the visible bounds and hit testing on the same zero rect.
                _deckWorkspaceCollapsed = Game != null && Game.Tool != BuildTool.None;
                _panel = _deckWorkspaceCollapsed
                    ? new Rect(0f, 0f, 0f, 0f)
                    : new Rect(10f, _deckContentTop, Screen.width - 20f, available);
            }
            else
            {
                _deckWorkspaceCollapsed = false;
                const float railWidth = 100f;
                float railX = 14f;
                _deckRailRect = new Rect(railX, _deckContentTop, railWidth, Mathf.Max(180f, Screen.height - _deckContentTop - 12f));

                bool showInsight = _showMountainReadout && Screen.width >= 1280f;
                float insightWidth = Mathf.Clamp(Screen.width * 0.205f, 294f, 334f);
                float panelX = railX + railWidth + 14f;
                float insightX = Screen.width - 14f - insightWidth;
                float panelRight = showInsight ? insightX - 14f : Screen.width - 14f;
                float panelWidth = Mathf.Min(920f, Mathf.Max(420f, panelRight - panelX));
                _panel = new Rect(panelX, _deckContentTop, panelWidth, Mathf.Max(180f, Screen.height - _deckContentTop - 12f));
                _deckInsightRect = showInsight
                    ? new Rect(insightX, _deckContentTop, insightWidth, Mathf.Min(420f, Screen.height - _deckContentTop - 112f))
                    : new Rect(0f, 0f, 0f, 0f);
            }

            _deckCameraRect = new Rect(Screen.width - 184f, Screen.height - 102f, 170f, 84f);
            float seasonWidth = Mathf.Min(540f, Screen.width - 24f);
            float seasonHeight = Mathf.Min(196f, Screen.height - 24f);
            _seasonCard = new Rect((Screen.width - seasonWidth) * 0.5f,
                Mathf.Clamp(Screen.height * 0.42f, 12f, Screen.height - seasonHeight - 12f), seasonWidth, seasonHeight);
        }

        private Rect DeckToastRect()
        {
            float width = Mathf.Min(520f, Screen.width - 24f);
            if (SkiMode)
                return new Rect((Screen.width - width) * 0.5f, 52f, width, 54f);
            float y = Screen.height - 68f;
            if (Game != null && Game.Tool != BuildTool.None)
                y -= 92f;
            return new Rect(Mathf.Max(12f, _panel.x), y, width, 54f);
        }

        private Rect DeckBuildBannerRect()
        {
            if (Game == null || Game.Tool == BuildTool.None)
                return new Rect(0f, 0f, 0f, 0f);
            bool snowGunTool = Game.Tool == BuildTool.SnowCannon;
            float width = Mathf.Min(620f, Screen.width - 24f);
            float height = Game.AwaitingBuildConfirmation ? (width < 420f ? 126f : 108f) : snowGunTool ? 88f : 74f;
            return new Rect((Screen.width - width) * 0.5f, Screen.height - height - 16f, width, height);
        }

        private Rect DeckSkiSpeedRect()
        {
            float width = Mathf.Min(300f, Screen.width - 24f);
            float y = Screen.width < 700f ? Screen.height - 276f : Screen.height - 164f;
            return new Rect(16f, y, width, 146f);
        }

        private Rect DeckSkiControlsRect()
        {
            float width = Mathf.Min(330f, Screen.width - 24f);
            return new Rect(Screen.width - width - 16f, Screen.height - 108f, width, 90f);
        }

        private Rect DeckSeasonReviewRect()
        {
            float width = Mathf.Min(640f, Screen.width - 24f);
            float height = Mathf.Min(540f, Screen.height - 24f);
            return new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        }

        private void OnGUI()
        {
            if (Game == null || Game.Sim == null)
                return;

            if (Game.MenuOpen && !_deckMenuWasOpen)
                _deckMenuChooserScroll = Vector2.zero;
            _deckMenuWasOpen = Game.MenuOpen;

            EnsureDeckStyles();
            UpdateDeckLayout();
            UpdateDeckInteractionFlags();

            if (Game.MenuOpen)
            {
                DrawDeckMenu();
                return;
            }

            if (_tutorialOpen)
            {
                DrawDeckTutorial();
                return;
            }

            if (_deckPerformanceWarningOpen)
            {
                DrawDeckPerformanceWarning();
                return;
            }

            if (_deckResearchNoticeOpen)
            {
                DrawDeckResearchImplementedNotice();
                return;
            }

            // Modal overlays own the frame: draw them before the workspace so their
            // buttons win the IMGUI event instead of the controls underneath.
            // An open board meeting cannot coincide with the season review, but an
            // older save may hold both. The review draws first; Continue closes only
            // the review, so the pending board meeting opens next and is not lost.
            if (Game.Sim.Bankruptcy || Game.Sim.SeasonReviewPending)
            {
                DrawDeckSeasonEnd();
                DrawDeckTooltip();
                return;
            }

            if (Game.Sim.BoardMeetingPending)
            {
                DrawBoardMeeting();
                DrawDeckTooltip();
                return;
            }

            if (SkiMode)
            {
                DrawDeckSkiOverlay();
                DrawDeckToast();
                DrawDeckTooltip();
                return;
            }

            DrawDeckTopBar();
            if (!_deckCompact)
                DrawDeckRail();
            if (!_deckWorkspaceCollapsed)
                DrawDeckWorkspace();
            if (_showMountainReadout && !_deckCompact && Screen.width >= 1280f)
                DrawDeckInsight();
            if (_showCameraControls && !_deckCompact && Screen.width >= 520f)
                DrawDeckCamera();
            DrawBuildBanner();
            DrawDeckToast();
            DrawDeckTooltip();
        }

        public bool IsPointerOverUiAt(Vector2 screenPosition)
        {
            Vector2 mouse = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            if (Game == null || Game.MenuOpen || ModalOpen)
                return true;
            UpdateDeckLayout();
            return DeckPointOverUi(mouse);
        }

        private void UpdateDeckInteractionFlags()
        {
            if (Game.MenuOpen || ModalOpen)
            {
                PointerOverUi = true;
                IsTyping = false;
                return;
            }

            Vector2 mouse = GuiMousePosition();
            PointerOverUi = DeckPointOverUi(mouse);
            string focus = GUI.GetNameOfFocusedControl();
            IsTyping = !string.IsNullOrEmpty(focus);
        }

        private bool DeckPointOverUi(Vector2 mouse)
        {
            if (Game.Sim != null && Game.Sim.BoardMeetingPending)
                return true;

            bool over = false;
            if (SkiMode)
            {
                over = DeckSkiSpeedRect().Contains(mouse) || DeckSkiControlsRect().Contains(mouse);
            }
            else
            {
                over = _topBar.Contains(mouse) || _calendarHud.Contains(mouse) || _panel.Contains(mouse);
                if (!_deckCompact)
                    over |= _deckRailRect.Contains(mouse);
                if (_deckInsightRect.width > 0f)
                    over |= _deckInsightRect.Contains(mouse);
                if (_showCameraControls && !_deckCompact && Screen.width >= 520f)
                    over |= _deckCameraRect.Contains(mouse);
                if (Game.Tool != BuildTool.None)
                    over |= DeckBuildBannerRect().Contains(mouse);
            }

            if (Game.StatusVisible)
                over |= DeckToastRect().Contains(mouse);
            if (Game.Sim.Bankruptcy)
                over |= _seasonCard.Contains(mouse);
            else if (Game.Sim.SeasonReviewPending)
                over |= DeckSeasonReviewRect().Contains(mouse);
            return over;
        }

        private void DrawDeckPanel(Rect rect, Color fill, bool shadow)
        {
            if (rect.width <= 1f || rect.height <= 1f)
                return;
            if (shadow)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.3f);
                GUI.Box(new Rect(rect.x + 2f, rect.y + 5f, rect.width, rect.height), GUIContent.none, _deckShadow);
            }
            GUI.color = fill;
            GUI.Box(rect, GUIContent.none, _deckChrome);
            GUI.color = new Color(1f, 1f, 1f, 0.055f);
            GUI.DrawTexture(new Rect(rect.x + 14f, rect.y + 1f, Mathf.Max(0f, rect.width - 28f), 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawDeckTopBar()
        {
            GUI.color = Color.white;
            GUI.DrawTexture(_topBar, _deckTopGradient, ScaleMode.StretchToFill, false);
            GUI.color = new Color(1f, 1f, 1f, 0.1f);
            GUI.DrawTexture(new Rect(0f, _topBar.yMax - 1f, Screen.width, 1f), Texture2D.whiteTexture);
            GUI.color = new Color(DeckAccent.r, DeckAccent.g, DeckAccent.b, 0.55f);
            GUI.DrawTexture(new Rect(0f, _topBar.yMax - 2f, Screen.width, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (_deckCompact)
            {
                DrawDeckCompactTopBar();
                DrawDeckCalendar();
                return;
            }

            const float brandX = 18f;
            GUI.Box(new Rect(brandX, 20f, 42f, 42f), GUIContent.none, _deckLogo);
            GUI.Label(new Rect(brandX, 20f, 42f, 42f), "GR", _deckLogoText);

            float brandTextX = brandX + 54f;
            GUI.Label(new Rect(brandTextX, 13f, 220f, 28f), "GLACIER RIDGE", _deckBrand);
            GUI.Label(new Rect(brandTextX, 40f, 250f, 18f),
                "ALPINE OPERATIONS  /  " + DeckMountainShort(AlpineTerrain.ActiveProfile), _deckEyebrow);
            GUI.Label(new Rect(brandTextX, 57f, 250f, 16f),
                "SEASON " + (Game.Sim.SeasonsCompleted + 1) + "  ·  " + Game.Sim.SeasonName, _deckTopMetric);

            float controlsWidth = 238f;
            float controlsX = Screen.width - 18f - controlsWidth;
            float weatherWidth = 174f;
            float weatherX = controlsX - 12f - weatherWidth;
            float metricX = 342f;
            float metricSpace = Mathf.Max(0f, weatherX - 12f - metricX);

            float[] widths = { 124f, 100f, 94f, 98f };
            float needed = widths[0] + widths[1] + widths[2] + 16f;
            bool showReputation = metricSpace >= needed + widths[3] + 8f;
            float scale = needed > 0f ? Mathf.Min(1f, metricSpace / (needed + (showReputation ? widths[3] + 8f : 0f))) : 1f;

            DrawDeckHeaderMetric(new Rect(metricX, 18f, widths[0] * scale, 49f),
                "CASH", LoanBook.FormatMoney(Game.Sim.Cash), Game.Sim.Cash >= 0.0 ? DeckGood : DeckBad);
            DrawDeckHeaderMetric(new Rect(metricX + (widths[0] + 8f) * scale, 18f, widths[1] * scale, 49f),
                "GUESTS", Mathf.RoundToInt((float)Game.Sim.Last.Guests).ToString("N0"), DeckAccent);
            DrawDeckHeaderMetric(new Rect(metricX + (widths[0] + widths[1] + 16f) * scale, 18f, widths[2] * scale, 49f),
                "SNOW", Mathf.RoundToInt((float)Game.Sim.SnowpackCm) + " cm", new Color(0.62f, 0.83f, 1f));
            if (showReputation)
                DrawDeckHeaderMetric(new Rect(metricX + (widths[0] + widths[1] + widths[2] + 24f) * scale, 18f, widths[3] * scale, 49f),
                    "REPUTATION", Mathf.RoundToInt((float)Game.Sim.Reputation) + "/100", new Color(0.77f, 0.78f, 1f));

            Rect weather = new Rect(weatherX, 18f, weatherWidth, 49f);
            GUI.Box(weather, GUIContent.none, _deckPill);
            GUI.Label(new Rect(weather.x + 10f, weather.y + 6f, 28f, 34f), WeatherGlyph(Game.Sim.CurrentWeather), _deckBrand);
            GUI.Label(new Rect(weather.x + 44f, weather.y + 6f, weather.width - 52f, 17f),
                WeatherSystem.Describe(Game.Sim.CurrentWeather).ToUpperInvariant(), _deckTopMetric);
            GUI.Label(new Rect(weather.x + 44f, weather.y + 21f, weather.width - 52f, 22f),
                Mathf.RoundToInt((float)Game.Sim.Temperature) + "°C  ·  " + Mathf.RoundToInt((float)Game.Sim.Weather.WindSpeedKph) + " kph",
                _deckTopValue);

            DrawDeckTimeControls(controlsX, 18f, controlsWidth);
            DrawDeckCalendar();
        }

        private void DrawDeckCompactTopBar()
        {
            ResortSim sim = Game.Sim;
            GUI.Label(new Rect(16f, 6f, Screen.width - 32f, 25f), "GLACIER RIDGE", _deckBrand);
            GUI.Label(new Rect(16f, 28f, Screen.width - 32f, 16f),
                "SEASON " + (sim.SeasonsCompleted + 1) + "  ·  " + WeatherSystem.Describe(sim.CurrentWeather).ToUpperInvariant(), _deckTopMetric);

            if (Screen.width >= 560f)
            {
                Rect weather = new Rect(Screen.width - 178f, 10f, 162f, 32f);
                GUI.Box(weather, GUIContent.none, _deckPill);
                GUI.Label(new Rect(weather.x + 8f, weather.y + 6f, 22f, 22f), WeatherGlyph(sim.CurrentWeather), _deckTopValue);
                GUI.Label(new Rect(weather.x + 32f, weather.y + 7f, weather.width - 38f, 20f),
                    Mathf.RoundToInt((float)sim.Temperature) + "°C  ·  " + Mathf.RoundToInt((float)sim.SnowpackCm) + " cm", _deckTopChip);
            }

            float controlWidth = 32f + 3f * 34f + 54f + 4f * 4f;
            float controlX = Mathf.Max(16f, (Screen.width - controlWidth) * 0.5f);
            DrawDeckTimeControls(controlX, 48f, controlWidth, 27f);

            float metricWidth = (Screen.width - 32f - 12f) / 3f;
            DrawDeckCompactMetric(new Rect(16f, 76f, metricWidth, 16f), "CASH", LoanBook.FormatMoney(sim.Cash), sim.Cash >= 0.0 ? DeckGood : DeckBad);
            DrawDeckCompactMetric(new Rect(20f + metricWidth, 76f, metricWidth, 16f), "GUESTS", Mathf.RoundToInt((float)sim.Last.Guests).ToString("N0"), DeckAccent);
            DrawDeckCompactMetric(new Rect(24f + metricWidth * 2f, 76f, metricWidth, 16f), "SNOW", Mathf.RoundToInt((float)sim.SnowpackCm) + " cm", new Color(0.62f, 0.83f, 1f));
        }

        private void DrawDeckTimeControls(float x, float y, float width, float height = 29f)
        {
            float gap = 4f;
            float pauseWidth = 32f;
            float speedWidth = (width - pauseWidth - 54f - gap * 4f) / 3f;
            Rect pause = new Rect(x, y, pauseWidth, height);
            if (GUI.Button(pause, new GUIContent(Game.Paused ? "▶" : "II", Game.Paused ? "Resume simulation" : "Pause simulation"),
                Game.Paused ? _deckTopActive : _deckTopButton))
                Game.TogglePause();

            float cursor = pause.xMax + gap;
            for (int i = 0; i < 3; i++)
            {
                bool active = !Game.Paused && Mathf.Approximately(Game.Speed, i == 0 ? 1f : i == 1 ? 2f : 4f);
                if (GUI.Button(new Rect(cursor, y, speedWidth, height), new GUIContent(i == 0 ? "1×" : i == 1 ? "2×" : "4×",
                    "Simulation speed " + (i == 0 ? "1" : i == 1 ? "2" : "4") + "×"), active ? _deckTopActive : _deckTopButton))
                    Game.SetSpeed(i);
                cursor += speedWidth + gap;
            }

            Rect day = new Rect(cursor, y, 54f, height);
            if (GUI.Button(day, new GUIContent("DAY +", "Advance one day"), _deckTopButton))
                Game.AdvanceDay();
        }

        private void DrawDeckHeaderMetric(Rect rect, string label, string value, Color accent)
        {
            GUI.Box(rect, GUIContent.none, _deckPill);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, 13f), label, _deckTopMetric);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 20f, rect.width - 20f, 24f), value, _deckTopValue);
            GUI.color = accent;
            GUI.DrawTexture(new Rect(rect.x + 10f, rect.yMax - 7f, Mathf.Min(26f, rect.width - 20f), 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawDeckCompactMetric(Rect rect, string label, string value, Color color)
        {
            GUI.Box(rect, GUIContent.none, _deckPill);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 1f, rect.width - 16f, 14f), label + "  " + value, new GUIStyle(_deckTopMetric) { alignment = TextAnchor.MiddleCenter });
            GUI.color = color;
            GUI.DrawTexture(new Rect(rect.x + 8f, rect.yMax - 2f, Mathf.Max(0f, rect.width - 16f), 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawDeckCalendar()
        {
            GUI.color = Color.white;
            GUI.DrawTexture(_calendarHud, _deckCalendarGradient, ScaleMode.StretchToFill, false);
            GUI.color = new Color(1f, 1f, 1f, 0.08f);
            GUI.DrawTexture(new Rect(0f, _calendarHud.yMax - 1f, Screen.width, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            ResortSim sim = Game.Sim;
            bool narrow = Screen.width < 700f;
            float closeWidth = narrow ? 86f : 108f;
            float closeX = Screen.width - closeWidth - 14f;
            float x = 20f;
            GUI.Label(new Rect(x, _calendarHud.y + 10f, narrow ? 150f : 260f, 18f),
                narrow ? "SEASON " + (sim.SeasonsCompleted + 1) : "SEASON " + (sim.SeasonsCompleted + 1) + "  /  " + sim.SeasonName, _deckEyebrow);
            float dateX = narrow ? 160f : 294f;
            string date = narrow
                ? "D" + sim.DayOfYear.ToString("000") + "/365"
                : sim.DateText + "   ·   DAY " + sim.DayOfYear.ToString("000") + "/365   ·   WEEK " + sim.WeekOfYear.ToString("00");
            float dateRight = closeX - 8f;
            bool showPhase = Screen.width >= 1160f;
            float phaseWidth = 230f;
            float phaseX = closeX - phaseWidth - 12f;
            if (Screen.width >= 900f)
            {
                string boardText = sim.Staff <= 0 ? "NO STAFF"
                    : sim.DaysUntilBoardMeeting <= 1 ? "TOMORROW" : "IN " + sim.DaysUntilBoardMeeting + " DAYS";
                // Leave a gap to the phase strip (wide bar) or the END SEASON button.
                float boardRight = (showPhase ? phaseX : closeX) - 10f;
                Rect boardChip = new Rect(boardRight - 168f, _calendarHud.y + 7f, 168f, 22f);
                GUI.Box(boardChip, GUIContent.none, _deckPill);
                GUI.Label(boardChip, "BOARD ROOM  ·  " + boardText, _deckPhase);
                dateRight = boardChip.x - 10f;
            }
            GUI.Label(new Rect(dateX, _calendarHud.y + 10f, Mathf.Max(70f, dateRight - dateX), 18f), date, _deckTopMetric);

            if (showPhase)
            {
                int phase = (sim.Month == 12 || sim.Month <= 2) ? 0 : sim.Month <= 5 ? 1 : sim.Month <= 8 ? 2 : 3;
                string[] phaseNames = { "WINTER", "SPRING", "SUMMER", "AUTUMN" };
                for (int i = 0; i < 4; i++)
                {
                    Rect segment = new Rect(phaseX + i * (phaseWidth / 4f), _calendarHud.y + 9f, phaseWidth / 4f - 4f, 18f);
                    GUI.color = i == phase ? DeckAccent : new Color(0.16f, 0.25f, 0.31f, 0.96f);
                    GUI.DrawTexture(segment, Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.Label(segment, phaseNames[i], i == phase ? _deckPhaseActive : _deckPhase);
                }
                GUI.color = Color.white;
            }

            GUI.enabled = !sim.SeasonComplete && !sim.SeasonReviewPending && !sim.Bankruptcy;
            if (GUI.Button(new Rect(closeX, _calendarHud.y + 7f, closeWidth, 22f),
                new GUIContent(narrow ? "END" : "END SEASON", "End operations now and review the season"), _deckTopButton))
                Game.CloseSeasonImmediately();
            GUI.enabled = true;
        }

        private void DrawDeckRail()
        {
            DrawDeckPanel(_deckRailRect, DeckRail, true);
            float cx = _deckRailRect.center.x;
            GUI.Box(new Rect(cx - 20f, _deckRailRect.y + 16f, 40f, 40f), GUIContent.none, _deckLogo);
            GUI.Label(new Rect(cx - 20f, _deckRailRect.y + 16f, 40f, 40f), "GR", _deckLogoText);
            GUI.Label(new Rect(_deckRailRect.x + 8f, _deckRailRect.y + 61f, _deckRailRect.width - 16f, 14f), "OPS DECK", new GUIStyle(_deckEyebrow) { alignment = TextAnchor.MiddleCenter });
            GUI.color = new Color(1f, 1f, 1f, 0.08f);
            GUI.DrawTexture(new Rect(_deckRailRect.x + 18f, _deckRailRect.y + 81f, _deckRailRect.width - 36f, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float y = _deckRailRect.y + 92f;
            for (int i = 0; i < DeckRailLabels.Length; i++)
            {
                Rect item = new Rect(_deckRailRect.x + 8f, y, _deckRailRect.width - 16f, 50f);
                bool active = _tab == i;
                if (active)
                {
                    GUI.color = DeckAccent;
                    GUI.DrawTexture(new Rect(item.x + 1f, item.y + 10f, 3f, item.height - 20f), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                if (GUI.Button(item, new GUIContent("", DeckTabDescriptions[i]), active ? _deckNavActive : _deckNav))
                {
                    _tab = i;
                    _scroll = Vector2.zero;
                }
                GUI.Label(new Rect(item.x + 12f, item.y + 7f, item.width - 18f, 13f),
                    (i + 1).ToString("00"), active ? new GUIStyle(_deckEyebrow) { normal = { textColor = DeckAccent } } : _deckTopMetric);
                GUI.Label(new Rect(item.x + 12f, item.y + 20f, item.width - 18f, 24f),
                    DeckRailLabels[i], active ? new GUIStyle(_label) { fontSize = Mathf.RoundToInt(12f * Mathf.Max(0.9f, _hudScale)), fontStyle = FontStyle.Bold } : new GUIStyle(_small) { fontSize = Mathf.RoundToInt(11f * Mathf.Max(0.9f, _hudScale)) });
                y += 56f;
            }

            GUI.Label(new Rect(_deckRailRect.x + 10f, _deckRailRect.yMax - 46f, _deckRailRect.width - 20f, 30f),
                "WASD PAN\nSCROLL ZOOM", new GUIStyle(_deckTopMetric) { alignment = TextAnchor.MiddleCenter });
        }

        private void DrawDeckWorkspace()
        {
            DrawDeckPanel(_panel, DeckPanel, true);
            bool compact = _deckCompact;
            float headerHeight = compact ? 74f : 67f;
            GUI.Label(new Rect(_panel.x + 18f, _panel.y + 13f, _panel.width - 36f, 14f),
                "WORKSPACE  /  " + (_tab + 1).ToString("00"), _deckEyebrow);
            GUI.Label(new Rect(_panel.x + 18f, _panel.y + 27f, _panel.width - 36f, 26f),
                DeckTabTitles[Mathf.Clamp(_tab, 0, DeckTabTitles.Length - 1)], _h2);
            GUI.Label(new Rect(_panel.x + 18f, _panel.y + 47f, _panel.width - 128f, 17f),
                DeckTabDescriptions[Mathf.Clamp(_tab, 0, DeckTabDescriptions.Length - 1)], _deckTopMetric);

            Rect live = new Rect(_panel.xMax - 82f, _panel.y + 18f, 64f, 20f);
            GUI.Box(live, GUIContent.none, _deckPill);
            GUI.color = Game.Paused ? DeckAccentWarm : DeckGood;
            GUI.DrawTexture(new Rect(live.x + 8f, live.y + 8f, 4f, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(live.x + 16f, live.y + 3f, live.width - 20f, 14f), Game.Paused ? "PAUSED" : "LIVE", _deckTopMetric);

            GUI.color = new Color(1f, 1f, 1f, 0.07f);
            GUI.DrawTexture(new Rect(_panel.x + 14f, _panel.y + headerHeight - 1f, _panel.width - 28f, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            Rect inner = new Rect(_panel.x + 12f, _panel.y + headerHeight, _panel.width - 24f, _panel.height - headerHeight - 8f);
            GUILayout.BeginArea(inner);
            if (compact)
                DrawDeckTabs();
            _scroll = GUILayout.BeginScrollView(_scroll, false, true, GUILayout.ExpandHeight(true));
            switch (_tab)
            {
                case 0: DrawResortTab(); break;
                case 1: DrawBuildTab(); break;
                case 2: DrawFinanceTab(); break;
                case 3: DrawStocksTab(); break;
                case 4: DrawTechTab(); break;
                default: DrawPresentationTab(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawDeckTabs()
        {
            bool twoRows = _panel.width < 620f;
            if (twoRows)
            {
                string[] compactNames = { "RESORT", "BUILD", "FINANCE", "MARKET", "RESEARCH", "STYLE" };
                float tabWidth = (_panel.width - 40f) / 3f;
                for (int row = 0; row < 2; row++)
                {
                    GUILayout.BeginHorizontal();
                    for (int column = 0; column < 3; column++)
                    {
                        int index = row * 3 + column;
                        if (GUILayout.Button(compactNames[index], _tab == index ? _tabActive : _tabButton, GUILayout.Width(tabWidth), GUILayout.Height(27f)))
                        {
                            _tab = index;
                            _scroll = Vector2.zero;
                        }
                    }
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.BeginHorizontal();
                for (int i = 0; i < DeckRailLabels.Length; i++)
                {
                    if (GUILayout.Button(DeckRailLabels[i], _tab == i ? _tabActive : _tabButton, GUILayout.Height(28f)))
                    {
                        _tab = i;
                        _scroll = Vector2.zero;
                    }
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(7f);
        }

        private void DrawDeckInsight()
        {
            ResortSim sim = Game.Sim;
            DrawDeckPanel(_deckInsightRect, DeckRail, true);
            float x = _deckInsightRect.x + 16f;
            float width = _deckInsightRect.width - 32f;
            float y = _deckInsightRect.y + 16f;

            GUI.Label(new Rect(x, y, width - 48f, 16f), "MOUNTAIN PULSE", _deckEyebrow);
            GUI.color = DeckGood;
            GUI.DrawTexture(new Rect(x + width - 34f, y + 6f, 4f, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + width - 26f, y - 1f, 26f, 14f), "LIVE", _deckTopMetric);

            Rect weather = new Rect(x, y + 25f, width, 118f);
            GUI.Box(weather, GUIContent.none, _deckPill);
            GUI.Label(new Rect(weather.x + 12f, weather.y + 9f, 36f, 30f), WeatherGlyph(sim.CurrentWeather), _deckBrand);
            GUI.Label(new Rect(weather.x + 54f, weather.y + 8f, weather.width - 66f, 20f),
                WeatherSystem.Describe(sim.CurrentWeather).ToUpperInvariant(), _label);
            GUI.Label(new Rect(weather.x + 54f, weather.y + 28f, weather.width - 120f, 42f),
                Mathf.RoundToInt((float)sim.Temperature) + "°", _deckDisplay);
            GUI.Label(new Rect(weather.x + weather.width - 72f, weather.y + 43f, 58f, 16f), "AIR TEMP",
                new GUIStyle(_deckTopMetric) { alignment = TextAnchor.MiddleRight });
            GUI.Label(new Rect(weather.x + 12f, weather.y + 67f, weather.width - 24f, 16f),
                "WB " + Mathf.RoundToInt((float)sim.Weather.WetBulbTemperature) + "°  ·  RH " +
                Mathf.RoundToInt((float)sim.Weather.RelativeHumidity) + "%  ·  WIND " +
                Mathf.RoundToInt((float)sim.Weather.WindSpeedKph), _deckClip);
            GUI.Label(new Rect(weather.x + 12f, weather.y + 84f, weather.width - 24f, 28f), sim.Weather.Forecast, _deckWrapClip);

            int openRuns = 0;
            int servedRuns = 0;
            int runningLifts = 0;
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                if (sim.Runs[i].IsOpen && sim.Runs[i].SnowDepthCm >= 24.0)
                {
                    openRuns++;
                    if (sim.Runs[i].Served)
                        servedRuns++;
                }
            }
            for (int i = 0; i < sim.Lifts.Count; i++)
                if (sim.Lifts[i].IsOpen)
                    runningLifts++;

            y = weather.yMax + 14f;
            GUI.Label(new Rect(x, y, width, 14f), "NETWORK", _deckEyebrow);
            y += 18f;
            DrawDeckReadoutRow(x, y, width, "PISTES OPEN & SERVED", servedRuns + " / " + openRuns);
            y += 19f;
            DrawDeckReadoutRow(x, y, width, "LIFTS RUNNING", runningLifts + " / " + sim.Lifts.Count);
            y += 23f;
            DrawDeckBar(new Rect(x, y, width, 7f), (float)sim.AverageSnowQuality / 100f, QualityColor(sim.AverageSnowQuality));
            y += 11f;
            DrawDeckReadoutRow(x, y, width, "SURFACE QUALITY", Mathf.RoundToInt((float)sim.AverageSnowQuality) + "%");
            y += 23f;
            DrawDeckBar(new Rect(x, y, width, 7f), Mathf.Clamp01((float)(sim.SnowpackCm / 320.0)),
                sim.SnowpackCm < ResortSim.SeasonCloseSnowpackCm * 2.0 ? DeckBad : DeckAccent);
            y += 11f;
            DrawDeckReadoutRow(x, y, width, "BASE DEPTH", Mathf.RoundToInt((float)sim.SnowpackCm) + " cm");

            y = Mathf.Min(_deckInsightRect.yMax - 70f, y + 27f);
            if (y > _deckInsightRect.y + 320f)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.07f);
                GUI.DrawTexture(new Rect(x, y - 8f, width, 1f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(x, y, width, 14f), "GUEST SIGNAL", _deckEyebrow);
                y += 18f;
                DrawDeckReadoutRow(x, y, width, "REPUTATION", Mathf.RoundToInt((float)sim.Reputation) + " / 100");
                y += 19f;
                DrawDeckReadoutRow(x, y, width, "SERVICE", Mathf.RoundToInt((float)(sim.StaffingRatio * 100.0)) + "% STAFFED");
            }

            if (_deckInsightRect.height > 390f && !string.IsNullOrEmpty(sim.UpcomingEventName))
            {
                Rect eventCard = new Rect(x, _deckInsightRect.yMax - 58f, width, 44f);
                GUI.Box(eventCard, GUIContent.none, _deckPill);
                GUI.Label(new Rect(eventCard.x + 10f, eventCard.y + 5f, eventCard.width - 20f, 13f), "NEXT ON THE MOUNTAIN", _deckTopMetric);
                GUI.Label(new Rect(eventCard.x + 10f, eventCard.y + 19f, eventCard.width - 20f, 18f),
                    sim.UpcomingEventName + "  ·  " + sim.DaysUntilUpcomingEvent + " days", _deckClip);
            }
        }

        private void DrawDeckReadoutRow(float x, float y, float width, string label, string value)
        {
            GUI.Label(new Rect(x, y, width - 76f, 17f), label, _deckTopMetric);
            GUI.Label(new Rect(x + width - 76f, y - 2f, 76f, 18f), value, new GUIStyle(_deckTopValue) { alignment = TextAnchor.MiddleRight });
        }

        private void DrawDeckBar(Rect rect, float value, Color fill)
        {
            GUI.color = DeckTrack;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(rect.x, rect.y, Mathf.Clamp01(value) * rect.width, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawDeckCamera()
        {
            DrawDeckPanel(_deckCameraRect, new Color(0.04f, 0.075f, 0.105f, 0.96f), true);
            GUI.Label(new Rect(_deckCameraRect.x + 10f, _deckCameraRect.y + 8f, _deckCameraRect.width - 20f, 14f), "VIEW", _deckEyebrow);
            if (GUI.Button(new Rect(_deckCameraRect.x + 10f, _deckCameraRect.y + 32f, 42f, 42f), new GUIContent("−", "Zoom out"), _deckTopButton))
                Game.Orbit.Zoom(1f);
            if (GUI.Button(new Rect(_deckCameraRect.x + 58f, _deckCameraRect.y + 32f, 42f, 42f), new GUIContent("+", "Zoom in"), _deckTopButton))
                Game.Orbit.Zoom(-1f);
            if (GUI.Button(new Rect(_deckCameraRect.x + 106f, _deckCameraRect.y + 32f, 52f, 42f), new GUIContent("RESET", "Reset camera"), _smallButton))
                Game.Orbit.FocusOn(AlpineTerrain.ActiveProfile == MountainProfile.Stratton
                    ? new Vector3(-150f, 105f, -80f)
                    : AlpineTerrain.ActiveProfile == MountainProfile.WhistlerBlackcomb
                        ? new Vector3(170f, 105f, -100f) : new Vector3(-210f, 440f, -335f),
                    AlpineTerrain.ActiveProfile == MountainProfile.Stratton ? 320f
                        : AlpineTerrain.ActiveProfile == MountainProfile.WhistlerBlackcomb ? 650f : 390f);
        }

        private static string DeckMountainShort(MountainProfile profile)
        {
            switch (profile)
            {
                case MountainProfile.WhistlerBlackcomb: return "WHISTLER BLACKCOMB";
                case MountainProfile.DenverFrontRange: return "FRONT RANGE";
                default: return "STRATTON";
            }
        }
    }
}
