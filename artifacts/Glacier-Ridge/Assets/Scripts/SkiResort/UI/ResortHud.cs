using System.Collections.Generic;
using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AlpineResort.UI
{
    /// <summary>All management UI, drawn with IMGUI so the game needs no prefabs or UI assets.</summary>
    public sealed class ResortHud : MonoBehaviour, IResortHud
    {
        public ResortGame Game;
        public bool SkiMode { get; set; }

        public bool PointerOverUi { get; private set; }
        public bool IsTyping { get; private set; }

        private int _tab;
        private bool _panelOpen = false;
        private Vector2 _scroll;
        private Vector2 _pauseScroll;
        private Vector2 _summaryScroll;
        private Vector2 _settingsScroll;
        private string _loanAmount = "150000";
        private int _termIndex = 1;
        private string _repayAmount = "25000";

        private Rect _topBar;
        private Rect _panel;
        private Rect _rail;
        private Rect _toast;
        private string _hoverTip = "";
        private int _lastTabFrame = -1;
        private string _techSelected = "";

        public bool PhotoMode { get; set; }
        private bool _pauseMenu;
        private bool _helpOpen;
        private bool _settingsOpen;
        private bool _confirmNewSeason;
        private DifficultyPreset _newSeasonDifficulty = DifficultyPreset.Standard;
        private bool _summaryDismissed;
        private bool _checklistDismissed;
        private bool _switchHudRequested;
        private bool _cursorVisibleBeforePhoto = true;

        private GUIStyle _panelStyle;
        private GUIStyle _h1;
        private GUIStyle _h2;
        private GUIStyle _label;
        private GUIStyle _small;
        private GUIStyle _wrap;
        private GUIStyle _value;
        private GUIStyle _button;
        private GUIStyle _tabButton;
        private GUIStyle _tabActive;
        private GUIStyle _card;
        private GUIStyle _smallButton;
        private GUIStyle _cardButton;
        private GUIStyle _cardTitle;
        private GUIStyle _cardSub;
        private GUIStyle _techBranch;
        private GUIStyle _nodeIcon;
        private GUIStyle _textField;
        private GUIStyle _centerLabel;
        private GUIStyle _iconButton;
        private GUIStyle _iconActive;
        private GUIStyle _iconMuted;
        private GUIStyle _chip;
        private GUIStyle _chipIcon;
        private GUIStyle _chipValue;
        private GUIStyle _tip;
        private GUIStyle _tipLabel;
        private GUIStyle _buttonAmber;
        private GUIStyle _toastOk;
        private GUIStyle _toastWarn;
        private GUIStyle _toastBad;
        private GUIStyle _mapFrame;
        private bool _stylesReady;

        private static readonly string[] TabNames = { "Resort", "Build", "Finance", "Stocks", "Unlocks" };
        private static readonly string[] TermNames = { "6 mo", "1 yr", "2 yr", "3 yr" };
        private static readonly int[] TermDays = { 180, 365, 730, 1095 };

        private void Awake()
        {
            _topBar = new Rect(0f, 0f, Screen.width, 46f);
            _rail = new Rect(10f, 56f, 46f, Mathf.Min(Screen.height - 130f, 420f));
            _panel = new Rect(64f, 56f, 352f, Mathf.Max(300f, Screen.height - 150f));
            _toast = new Rect(12f, Screen.height - 74f, 620f, 60f);
        }

        private void OnDestroy()
        {
            if (PhotoMode)
            {
                Cursor.visible = _cursorVisibleBeforePhoto;
                if (Game != null && Game.Orbit != null)
                    Game.Orbit.CinematicOrbit = false;
            }
        }

        private void EnsureStyles()
        {
            if (_stylesReady)
                return;

            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = SkinTex("panel", new Color(0.07f, 0.09f, 0.13f, 0.94f), _panelStyle, 24);

            _h1 = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, richText = true };
            _h1.normal.textColor = new Color(0.96f, 0.97f, 0.99f);
            _h2 = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, richText = true };
            _h2.normal.textColor = new Color(0.95f, 0.72f, 0.32f);
            _label = new GUIStyle(GUI.skin.label) { fontSize = 11, richText = true, wordWrap = false };
            _label.normal.textColor = new Color(0.82f, 0.86f, 0.92f);
            _wrap = new GUIStyle(GUI.skin.label) { fontSize = 11, richText = true, wordWrap = true };
            _wrap.normal.textColor = new Color(0.78f, 0.83f, 0.9f);
            _small = new GUIStyle(GUI.skin.label) { fontSize = 9, richText = true };
            _small.normal.textColor = new Color(0.62f, 0.68f, 0.76f);
            _centerLabel = new GUIStyle(GUI.skin.label) { fontSize = 10, alignment = TextAnchor.MiddleCenter, richText = true };
            _centerLabel.normal.textColor = new Color(0.8f, 0.85f, 0.92f);
            _value = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, richText = true };
            _value.normal.textColor = Color.white;

            _button = new GUIStyle(GUI.skin.button) { fontSize = 12, richText = true };
            _button.normal.background = SkinTex("button", new Color(0.18f, 0.25f, 0.34f), _button, 16);
            _button.hover.background = SkinTex("button-hover", new Color(0.25f, 0.35f, 0.47f), _button, 16);
            _button.active.background = SkinTex("button-active", new Color(0.32f, 0.45f, 0.6f), _button, 16);
            _button.normal.textColor = new Color(0.92f, 0.95f, 0.99f);
            _button.hover.textColor = Color.white;
            _button.border = new RectOffset(2, 2, 2, 2);
            _buttonAmber = new GUIStyle(_button);
            _buttonAmber.normal.background = SkinTex("button-amber", new Color(0.95f, 0.62f, 0.2f), _buttonAmber, 16);
            _buttonAmber.hover.background = SkinTex("button-amber-hover", new Color(1f, 0.72f, 0.34f), _buttonAmber, 16);
            _buttonAmber.normal.textColor = new Color(0.09f, 0.1f, 0.12f);
            _buttonAmber.hover.textColor = new Color(0.05f, 0.06f, 0.07f);
            _buttonAmber.fontStyle = FontStyle.Bold;

            _smallButton = new GUIStyle(_button) { fontSize = 10, padding = new RectOffset(5, 5, 3, 3) };

            // Build palette tiles: the icon and two lines are drawn over these by BuildCard.
            _cardButton = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(2, 2, 2, 2) };
            _cardButton.normal.background = SkinTex("button", new Color(0.15f, 0.2f, 0.27f, 0.96f), _cardButton, 16);
            _cardButton.hover.background = SkinTex("button-hover", new Color(0.22f, 0.31f, 0.42f), _cardButton, 16);
            _cardButton.active.background = SkinTex("button-active", new Color(0.31f, 0.44f, 0.58f), _cardButton, 16);
            _cardButton.border = new RectOffset(0, 0, 0, 0);
            _cardTitle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, clipping = TextClipping.Clip };
            _cardTitle.normal.textColor = new Color(0.95f, 0.97f, 1f);
            _cardSub = new GUIStyle(GUI.skin.label) { fontSize = 9, clipping = TextClipping.Clip };
            _cardSub.normal.textColor = new Color(0.66f, 0.73f, 0.82f);
            _techBranch = new GUIStyle(GUI.skin.label) { fontSize = 9, fontStyle = FontStyle.Bold };
            _techBranch.normal.textColor = new Color(0.6f, 0.68f, 0.78f);
            _nodeIcon = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 0, 0, 0) };

            _tabButton = new GUIStyle(_button) { fontSize = 11, fontStyle = FontStyle.Bold };
            _tabButton.normal.background = SkinTex("tab", new Color(0.12f, 0.16f, 0.22f), _tabButton, 14);
            _tabButton.normal.textColor = new Color(0.65f, 0.72f, 0.8f);
            _tabActive = new GUIStyle(_tabButton);
            _tabActive.normal.background = SkinTex("tab-active", new Color(0.95f, 0.62f, 0.2f), _tabActive, 14);
            _tabActive.normal.textColor = new Color(0.08f, 0.09f, 0.11f);
            _tabActive.hover.background = SkinTex("button-amber-hover", new Color(1f, 0.72f, 0.34f), _tabActive, 14);

            _card = new GUIStyle(GUI.skin.box);
            _card.normal.background = SkinTex("card", new Color(0.12f, 0.15f, 0.2f, 0.92f), _card, 18);
            _card.padding = new RectOffset(8, 8, 6, 6);
            _card.margin = new RectOffset(0, 0, 4, 4);

            _iconButton = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 0, 0, 0) };
            _iconButton.normal.background = SkinTex("iconbutton", new Color(0.12f, 0.16f, 0.22f, 0.9f), _iconButton, 14);
            _iconButton.hover.background = SkinTex("button-hover", new Color(0.24f, 0.33f, 0.44f), _iconButton, 14);
            _iconButton.active.background = SkinTex("button-active", new Color(0.32f, 0.45f, 0.6f), _iconButton, 14);
            _iconButton.border = new RectOffset(0, 0, 0, 0);

            _iconActive = new GUIStyle(_iconButton);
            _iconActive.normal.background = SkinTex("iconbutton-active", new Color(0.95f, 0.62f, 0.2f), _iconActive, 14);
            _iconActive.hover.background = SkinTex("button-amber-hover", new Color(1f, 0.72f, 0.34f), _iconActive, 14);

            _iconMuted = new GUIStyle(_iconButton);
            _iconMuted.normal.background = SkinTex("iconbutton-muted", new Color(0.1f, 0.13f, 0.18f, 0.75f), _iconMuted, 14);

            _chip = new GUIStyle(GUI.skin.box) { padding = new RectOffset(6, 6, 3, 3), margin = new RectOffset(0, 4, 0, 0) };
            _chip.normal.background = SkinTex("chip", new Color(0.11f, 0.15f, 0.2f, 0.9f), _chip, 14);
            _chip.border = new RectOffset(0, 0, 0, 0);
            _chipIcon = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 3, 0, 0) };
            _chipValue = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };

            _tip = new GUIStyle(GUI.skin.box) { padding = new RectOffset(0, 0, 0, 0) };
            _tip.normal.background = SkinTex("tip", new Color(0.04f, 0.06f, 0.09f, 0.96f), _tip, 12);
            _tipLabel = new GUIStyle(GUI.skin.label) { fontSize = 10, wordWrap = false };
            _tipLabel.normal.textColor = new Color(0.92f, 0.95f, 1f);

            _textField = new GUIStyle(GUI.skin.textField) { fontSize = 11 };
            _textField.normal.background = SkinTex("textfield", new Color(0.06f, 0.08f, 0.11f), _textField, 14);
            _textField.normal.textColor = new Color(0.95f, 0.97f, 1f);
            _textField.focused.background = SkinTex("textfield-focus", new Color(0.1f, 0.14f, 0.2f), _textField, 14);
            _textField.focused.textColor = Color.white;

            _toastOk = new GUIStyle(GUI.skin.box);
            _toastOk.normal.background = SkinTex("toast-ok", new Color(0.06f, 0.08f, 0.11f, 0.93f), _toastOk, 16);
            _toastWarn = new GUIStyle(_toastOk);
            _toastWarn.normal.background = SkinTex("toast-warn", new Color(0.06f, 0.08f, 0.11f, 0.93f), _toastWarn, 16);
            _toastBad = new GUIStyle(_toastOk);
            _toastBad.normal.background = SkinTex("toast-bad", new Color(0.06f, 0.08f, 0.11f, 0.93f), _toastBad, 16);

            _mapFrame = new GUIStyle(GUI.skin.box);
            _mapFrame.normal.background = SkinTex("minimap", new Color(0.03f, 0.05f, 0.08f, 0.82f), _mapFrame, 16);

            GUI.skin.verticalScrollbar.normal.background = SkinTex("scrollbar", new Color(0.05f, 0.07f, 0.1f), GUI.skin.verticalScrollbar, 0);
            GUI.skin.verticalScrollbarThumb.normal.background = SkinTex("scrollbar-thumb", new Color(0.28f, 0.36f, 0.46f), GUI.skin.verticalScrollbarThumb, 0);
            GUI.skin.verticalScrollbarThumb.hover.background = SkinTex("scrollbar-thumb-hover", new Color(0.38f, 0.48f, 0.6f), GUI.skin.verticalScrollbarThumb, 0);
            GUI.skin.verticalScrollbarThumb.active.background = SkinTex("scrollbar-thumb-active", new Color(0.48f, 0.6f, 0.74f), GUI.skin.verticalScrollbarThumb, 0);

            ApplyDensityStyles();
            if (HudStyle.HighContrastNow)
                ApplyContrastStyles();

            _stylesReady = true;
        }

        /// <summary>Rebuilds the IMGUI styles on the next OnGUI after a density or contrast change.</summary>
        public void ApplyHudStyle()
        {
            _stylesReady = false;
        }

        private void ApplyDensityStyles()
        {
            if (!HudStyle.Compact)
                return;

            _h1.fontSize = 13;
            _h2.fontSize = 10;
            _label.fontSize = 10;
            _wrap.fontSize = 10;
            _small.fontSize = 8;
            _centerLabel.fontSize = 9;
            _value.fontSize = 11;
            _button.fontSize = 10;
            _smallButton.fontSize = 9;
            _tabButton.fontSize = 10;
            _cardTitle.fontSize = 10;
            _cardSub.fontSize = 8;
            _chipValue.fontSize = 10;
            _tipLabel.fontSize = 9;
            _textField.fontSize = 10;
            _techBranch.fontSize = 8;
        }

        /// <summary>
        /// Brightens the IMGUI text steps and thickens the dark backdrops so the fallback HUD keeps
        /// the same promise as the uGUI one: readable against bright snow.
        /// </summary>
        private void ApplyContrastStyles()
        {
            Color text = Color.white;
            Color dim = new Color(0.88f, 0.91f, 0.96f);
            _h1.normal.textColor = text;
            _h2.normal.textColor = new Color(1f, 0.75f, 0.28f);
            _label.normal.textColor = text;
            _wrap.normal.textColor = dim;
            _small.normal.textColor = dim;
            _centerLabel.normal.textColor = text;
            _value.normal.textColor = text;
            _cardTitle.normal.textColor = text;
            _cardSub.normal.textColor = dim;
            _button.normal.textColor = text;
            _button.hover.textColor = text;
            _tabButton.normal.textColor = text;
            _techBranch.normal.textColor = dim;
            _tipLabel.normal.textColor = text;
            _panelStyle.normal.background = SkinTex("panel", new Color(0.01f, 0.015f, 0.025f, 0.99f), _panelStyle, 24);
            _card.normal.background = SkinTex("card", new Color(0.015f, 0.02f, 0.03f, 0.98f), _card, 18);
            _chip.normal.background = SkinTex("chip", new Color(0.015f, 0.02f, 0.03f, 0.97f), _chip, 14);
            _tip.normal.background = SkinTex("tip", new Color(0.01f, 0.015f, 0.025f, 0.99f), _tip, 12);
            _iconButton.normal.background = SkinTex("iconbutton", new Color(0.015f, 0.02f, 0.03f, 0.97f), _iconButton, 14);
        }

        private static Texture2D SkinTex(string asset, Color fallback, GUIStyle style, int border)
        {
            Texture2D texture = UiSkin.Get(asset);
            if (texture == null)
                return SolidTexture(fallback);
            if (border > 0)
                style.border = new RectOffset(border, border, border, border);
            return texture;
        }

        private static Texture2D SolidTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply(false, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }

        private void OnGUI()
        {
            if (Game == null || Game.Sim == null || !Game.Ready)
                return;

            EnsureStyles();
            UpdateInteractionFlags();

            // OnGUI runs for several events per frame, so gate the toggle to one frame or it double-fires.
            if (!PhotoMode && TabKeyPressed() && _lastTabFrame != Time.frameCount)
            {
                _lastTabFrame = Time.frameCount;
                _panelOpen = !_panelOpen;
            }

            if (!PhotoMode)
                DrawTopBar();

            if (SkiMode)
            {
                DrawSkiOverlay();
            }
            else if (!PhotoMode)
            {
                DrawRail();
                if (_panelOpen)
                {
                    GUI.color = HudStyle.HighContrastNow ? new Color(0.6f, 0.6f, 0.6f, 1f) : Color.white;
                    GUI.Box(_panel, GUIContent.none, _panelStyle);
                    GUI.color = Color.white;
                    GUILayout.BeginArea(new Rect(_panel.x + 8f, _panel.y + 8f, _panel.width - 16f, _panel.height - 16f));
                    DrawPanelHeader();
                    _scroll = GUILayout.BeginScrollView(_scroll, false, true, GUILayout.ExpandHeight(true));
                    switch (_tab)
                    {
                        case 0: DrawResortTab(); break;
                        case 1: DrawBuildTab(); break;
                        case 2: DrawFinanceTab(); break;
                        case 3: DrawStocksTab(); break;
                        default: DrawTechTab(); break;
                    }
                    GUILayout.EndScrollView();
                    GUILayout.EndArea();
                }
                DrawBuildBanner();
                DrawMinimap();
            }

            if (!PhotoMode)
            {
                DrawToast();
                DrawTooltip();
            }
            if (!SkiMode && !PhotoMode)
                DrawCursorReadout();
            if (_pauseMenu)
                DrawPauseMenu();
            if (_helpOpen)
                DrawHelpOverlay();
            if (_settingsOpen)
                DrawSettingsOverlay();
            if (!SkiMode && !PhotoMode && !_summaryDismissed && (Game.Sim.SeasonComplete || Game.Sim.Bankruptcy))
                DrawSeasonSummary();
        }

        private bool TabKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Tab);
#else
            return false;
#endif
        }

        private void UpdateInteractionFlags()
        {
            Vector2 mouse = GuiMousePosition();
            float barHeight = HudStyle.Compact ? 42f : 46f;
            float railWidth = HudStyle.Compact ? 42f : 46f;
            _topBar = new Rect(0f, 0f, Screen.width, barHeight);
            _rail = new Rect(10f, barHeight + 10f, railWidth,
                Mathf.Min(Screen.height - (barHeight + 90f), HudStyle.Compact ? 300f : 340f));
            _panel = new Rect(railWidth + 18f, barHeight + 10f, HudStyle.Compact ? 320f : 352f,
                Mathf.Max(300f, Screen.height - (barHeight + 40f)));
            bool over = PhotoMode || _topBar.Contains(mouse);
            if (!SkiMode)
            {
                over |= _rail.Contains(mouse);
                if (_panelOpen)
                    over |= _panel.Contains(mouse);
            }
            if (Game.StatusVisible)
                over |= _toast.Contains(mouse);
            if (!SkiMode && Game.Tool != BuildTool.None)
                over |= new Rect(0f, Screen.height - 96f, Screen.width, 96f).Contains(mouse);
            if (_pauseMenu || _helpOpen || _settingsOpen)
                over = true;
            if (!_summaryDismissed && (Game.Sim.SeasonComplete || Game.Sim.Bankruptcy))
                over = true;
            PointerOverUi = over;
            string focus = GUI.GetNameOfFocusedControl();
            IsTyping = !string.IsNullOrEmpty(focus);
        }

        private static Vector2 GuiMousePosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current == null)
                return new Vector2(-1000f, -1000f);
            Vector2 screen = Mouse.current.position.ReadValue();
#else
            Vector2 screen = Input.mousePosition;
#endif
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        private void DrawTopBar()
        {
            Texture2D barTex = UiSkin.Get("topbar");
            if (barTex != null)
                GUI.color = HudStyle.HighContrastNow ? new Color(0.5f, 0.5f, 0.5f, 1f) : Color.white;
            else
                GUI.color = HudStyle.HighContrastNow ? new Color(0.01f, 0.02f, 0.03f, 0.99f) : new Color(0.05f, 0.07f, 0.1f, 0.95f);
            GUI.DrawTexture(_topBar, barTex != null ? barTex : Texture2D.whiteTexture, ScaleMode.StretchToFill);
            GUI.color = Color.white;
            GUI.color = new Color(0.95f, 0.62f, 0.2f, 1f);
            GUI.DrawTexture(new Rect(0f, _topBar.height - 3f, Screen.width, 3f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(12f, 2f, Screen.width - 24f, Mathf.Max(30f, _topBar.height - 4f)));
            GUILayout.BeginHorizontal();

            GUILayout.BeginVertical(GUILayout.Width(146f));
            GUILayout.Label("GLACIER RIDGE", _h1, GUILayout.Height(19f));
            GUILayout.Label("Day " + Game.Sim.Day + " · " + WeatherSystem.Describe(Game.Sim.CurrentWeather) + " " +
                Mathf.RoundToInt((float)Game.Sim.Temperature) + "°C", _small, GUILayout.Height(14f));
            GUILayout.EndVertical();

            Chip(HudIcon.Coin, LoanBook.FormatMoney(Game.Sim.Cash), Game.Sim.Cash >= 0 ? new Color(0.55f, 0.95f, 0.65f) : new Color(1f, 0.45f, 0.4f), 112f,
                "Cash on hand");
            Chip(HudIcon.Star, LoanBook.FormatMoney(Game.Sim.NetWorth), new Color(0.95f, 0.85f, 0.55f), 112f,
                "Net worth: cash + assets + shares − debt");
            Chip(HudIcon.Down, LoanBook.FormatMoney(Game.Sim.Loans.TotalDebt), new Color(0.9f, 0.65f, 0.5f), 96f,
                "Outstanding debt");
            Chip(HudIcon.Staff, Mathf.RoundToInt((float)Game.Sim.Last.Guests).ToString("N0"), new Color(0.7f, 0.85f, 1f), 70f,
                "Skiers on the hill yesterday");
            Chip(HudIcon.Snow, Mathf.RoundToInt((float)Game.Sim.AverageSnowQuality).ToString(), new Color(0.82f, 0.9f, 1f), 62f,
                "Average snow quality · reputation " + Mathf.RoundToInt((float)Game.Sim.Reputation) + "/100");
            Chip(HudIcon.Ticket, LoanBook.FormatMoney(Game.Sim.TicketPrice), new Color(0.85f, 0.9f, 1f), 74f,
                "Day ticket price");
            Chip(HudIcon.Moon, Game.ClockText, Game.IsNight ? new Color(0.72f, 0.82f, 1f) : new Color(1f, 0.86f, 0.55f), 72f,
                Game.Sim.NightSkiing ? "Lifts run into the night · pistes are lit" : "Daylight on the mountain · night skiing needs the unlock");
            Chip(HudIcon.Star, Game.Sim.Goals.CompletedCount + "/" + Game.Sim.Goals.Goals.Count, new Color(1f, 0.86f, 0.55f), 54f,
                "Season goals completed · see the Resort tab");

            GUILayout.FlexibleSpace();

            if (IconButton(Game.Paused ? HudIcon.Play : HudIcon.Pause, Game.Paused ? "Resume (Space)" : "Pause (Space)", Game.Paused, 28f))
                Game.TogglePause();
            GUILayout.Space(2f);
            for (int i = 0; i < 3; i++)
            {
                float value = i == 0 ? 1f : i == 1 ? 2f : 4f;
                bool active = !Game.Paused && Mathf.Approximately(Game.Speed, value);
                if (GUILayout.Button((i + 1) + "×", active ? _tabActive : _smallButton, GUILayout.Width(30f), GUILayout.Height(28f)))
                    Game.SetSpeed(i);
            }
            GUILayout.Space(2f);
            if (IconButton(HudIcon.Next, "Advance one day (N)", 28f, 28f))
                Game.AdvanceDay();

            GUILayout.Space(8f);
            GUILayout.BeginVertical(GUILayout.Width(96f));
            GUILayout.Label("Season " + Game.Sim.Day + "/" + ResortSim.SeasonDays, _small);
            Rect bar = GUILayoutUtility.GetRect(96f, 8f);
            DrawBar(bar, (float)Game.Sim.Day / ResortSim.SeasonDays, new Color(0.95f, 0.62f, 0.2f), new Color(0.18f, 0.22f, 0.28f));
            GUILayout.Label(Game.Paused ? "paused" : "day " + Mathf.RoundToInt(Game.DayProgress * 100f) + "%", _small);
            GUILayout.EndVertical();

            GUILayout.Space(4f);
            if (IconButton(_panelOpen ? HudIcon.Up : HudIcon.Down, _panelOpen ? "Hide the panel (Tab)" : "Show the panel (Tab)", 26f, 28f))
                _panelOpen = !_panelOpen;

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void Chip(HudIcon icon, string value, Color color, float width, string tooltip)
        {
            GUILayout.BeginHorizontal(_chip, GUILayout.Width(width), GUILayout.Height(28f));
            GUILayout.Label(HudIcons.Content(icon, tooltip, 16), _chipIcon, GUILayout.Width(16f), GUILayout.Height(16f));
            GUI.contentColor = color;
            GUILayout.Label(value, _chipValue);
            GUI.contentColor = Color.white;
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
        }

        /// <summary>Five pictograms down the left edge replace the old row of text tabs.</summary>
        private void DrawRail()
        {
            _rail.height = Mathf.Min(Screen.height - (_topBar.height + 90f), HudStyle.Compact ? 300f : 340f);
            GUI.color = HudStyle.HighContrastNow ? new Color(0.02f, 0.03f, 0.04f, 0.97f) : new Color(0.05f, 0.07f, 0.1f, 0.84f);
            GUI.DrawTexture(_rail, Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(_rail.x + 3f, _rail.y + 4f, _rail.width - 6f, _rail.height - 8f));
            HudIcon[] icons = { HudIcon.Resort, HudIcon.Build, HudIcon.Finance, HudIcon.Stocks, HudIcon.Research };
            string[] tips =
            {
                "Resort · weather, piste map, lifts, staff, pricing",
                "Build · cut runs and place lifts",
                "Finance · cash flow, banks and loans",
                "Stocks · market and portfolio",
                "Unlocks · buy tech with cash"
            };
            for (int i = 0; i < icons.Length; i++)
            {
                bool active = _tab == i && _panelOpen;
                if (IconButton(icons[i], tips[i], active, 40f))
                {
                    if (_tab == i)
                        _panelOpen = !_panelOpen;
                    else
                    {
                        _tab = i;
                        _panelOpen = true;
                    }
                    _scroll = Vector2.zero;
                }
                GUILayout.Space(4f);
            }

            GUILayout.FlexibleSpace();

            if (IconButton(HudIcon.Snow, Game.Sim.SnowmakingEnabled
                    ? "Snowmaking running · click to idle the cannons"
                    : "Snowmaking idle · click to start the cannons", Game.Sim.SnowmakingEnabled, 40f))
                Game.ToggleSnowmaking();
            GUILayout.Space(4f);
            if (IconButton(HudIcon.Ski, "Ski a run yourself (F)", false, 40f))
                Game.EnterSkiMode();
            GUILayout.EndArea();
        }

        private void DrawPanelHeader()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(TabNames[_tab], _h1);
            GUILayout.FlexibleSpace();
            if (IconButton(HudIcon.Close, "Hide the panel (Tab)", 22f, 22f))
                _panelOpen = false;
            GUILayout.EndHorizontal();
            GUILayout.Space(2f);
        }

        private bool IconButton(HudIcon icon, string tooltip, bool active, float size)
        {
            GUIStyle style = active ? _iconActive : _iconButton;
            return GUILayout.Button(HudIcons.Content(icon, tooltip, IconPixels(size)), style,
                GUILayout.Width(size), GUILayout.Height(size));
        }

        private bool IconButton(HudIcon icon, string tooltip, float width, float height)
        {
            return GUILayout.Button(HudIcons.Content(icon, tooltip, IconPixels(Mathf.Min(width, height))), _iconButton,
                GUILayout.Width(width), GUILayout.Height(height));
        }

        private static int IconPixels(float size)
        {
            return size >= 28f ? 32 : 16;
        }

        private void DrawTooltip()
        {
            _hoverTip = GUI.tooltip;
            if (string.IsNullOrEmpty(_hoverTip))
                return;
            Vector2 mouse = GuiMousePosition();
            GUIContent content = new GUIContent(_hoverTip);
            Vector2 size = _tipLabel.CalcSize(content);
            Rect rect = new Rect(mouse.x + 18f, mouse.y + 10f, size.x + 14f, size.y + 8f);
            if (rect.xMax > Screen.width - 4f)
                rect.x = Screen.width - rect.width - 4f;
            if (rect.yMax > Screen.height - 4f)
                rect.y = Screen.height - rect.height - 4f;
            GUI.Box(rect, GUIContent.none, _tip);
            GUI.Label(new Rect(rect.x + 7f, rect.y + 4f, size.x, size.y), _hoverTip, _tipLabel);
        }

        // ---- Resort tab ------------------------------------------------------

        private void DrawResortTab()
        {
            ResortSim sim = Game.Sim;
            WeatherKind weather = sim.CurrentWeather;

            GUILayout.BeginVertical(_card);
            Color weatherColor = weather == WeatherKind.PowderDump ? new Color(0.7f, 0.9f, 1f)
                : weather == WeatherKind.Clear ? new Color(1f, 0.9f, 0.6f)
                : weather == WeatherKind.Storm ? new Color(0.9f, 0.7f, 0.7f) : new Color(0.85f, 0.9f, 1f);
            GUI.contentColor = weatherColor;
            GUILayout.Label(WeatherSystem.Describe(weather) + " · " + Mathf.RoundToInt((float)sim.Temperature) + "°C", _h2);
            GUI.contentColor = Color.white;
            GUILayout.Label(sim.Weather.Forecast, _wrap);
            GUILayout.Space(2f);
            GUILayout.Label("Snow quality " + Mathf.RoundToInt((float)sim.AverageSnowQuality) + " · Skiable runs " + sim.SkiableRuns +
                " · Groom slots " + sim.MaxGroomSlots + "/night", _small);
            GUILayout.EndVertical();

            DrawSnowReportCard(sim);
            DrawGoalsCard(sim);
            DrawChecklist(sim);

            GUILayout.BeginVertical(_card);
            GUILayout.Label("PISTE MAP", _h2);
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                bool selected = Game.SelectedRunId == run.Id;
                GUILayout.BeginHorizontal();
                if (IconButton(HudIcon.Run, "Select " + run.Name, selected, 20f))
                    Game.SelectedRunId = run.Id;
                GUI.contentColor = DifficultyColor(run.DifficultyLabel);
                GUILayout.Label(run.Name + " <size=10>(" + run.DifficultyLabel + ")</size>", _label, GUILayout.Width(148f));
                GUI.contentColor = Color.white;
                GUILayout.Label(Mathf.RoundToInt((float)run.LengthM) + " m · " + Mathf.RoundToInt((float)run.VerticalM) + " v", _small, GUILayout.Width(104f));
                GUILayout.FlexibleSpace();
                GUILayout.Label(run.IsOpen ? (run.Served ? "OPEN" : "NO LIFT") : "CLOSED", _small, GUILayout.Width(62f));
                GUILayout.EndHorizontal();

                Rect qualityBar = GUILayoutUtility.GetRect(_panel.width - 64f, 8f);
                DrawBar(qualityBar, (float)run.SnowQuality / 100f, QualityColor(run.SnowQuality), new Color(0.16f, 0.2f, 0.26f));

                // Popularity today relative to the resort's best day makes a run-to-run comparison readable.
                Rect visitBar = GUILayoutUtility.GetRect(_panel.width - 64f, 4f);
                float visitShare = Mathf.Clamp01((float)run.VisitsYesterday / Mathf.Max(1f, (float)sim.PeakGuests));
                DrawBar(visitBar, visitShare, new Color(0.55f, 0.72f, 0.95f), new Color(0.12f, 0.16f, 0.21f));

                GUILayout.BeginHorizontal();
                GUILayout.Label(run.AutoGroom ? "auto" : "manual", _small, GUILayout.Width(44f));
                if (IconButton(HudIcon.Groomer, "Groom " + run.Name + " tonight", 24f, 22f))
                {
                    string error;
                    if (!sim.TryGroomNow(run.Id, out error))
                        Game.SetStatus(error, 5f);
                    else
                        Game.SetStatus(sim.Message, 4f);
                }
                if (IconButton(HudIcon.Check, "Toggle nightly auto-groom", run.AutoGroom, 24f))
                    run.AutoGroom = !run.AutoGroom;
                if (IconButton(run.IsOpen ? HudIcon.Pause : HudIcon.Play, run.IsOpen ? "Close this run" : "Open this run", 24f, 22f))
                    run.IsOpen = !run.IsOpen;
                if (IconButton(HudIcon.Close, "Scrap this run (no refund)", 24f, 22f))
                {
                    string error;
                    if (sim.TryRemoveRun(run.Id, out error))
                    {
                        Game.Visuals.RemoveRunVisual(run.Id);
                        Game.SelectedRunId = -1;
                        Game.SetStatus(sim.Message, 5f);
                    }
                    else
                    {
                        Game.SetStatus(error, 5f);
                    }
                }
                GUILayout.EndHorizontal();
            }
            if (sim.Runs.Count == 0)
                GUILayout.Label("No runs yet. Open the Build tab to cut one.", _small);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("LIFTS · " + sim.Lifts.Count, _h2);
            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(lift.Name, _label);
                GUILayout.FlexibleSpace();
                GUILayout.Label(Mathf.RoundToInt((float)lift.RidersPerHour) + "/hr", _small);
                GUILayout.Label("cond " + Mathf.RoundToInt((float)(lift.Condition * 100f)) + "%", _small);
                GUILayout.Label(LoanBook.FormatMoney(lift.DailyUpkeep) + "/day", _small);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (IconButton(HudIcon.Hammer, "Repair this lift", 24f, 22f))
                {
                    string error;
                    if (!sim.TryRepairLift(lift.Id, out error))
                        Game.SetStatus(error, 5f);
                    else
                        Game.SetStatus(sim.Message, 4f);
                }
                if (IconButton(lift.IsOpen ? HudIcon.Pause : HudIcon.Play, lift.IsOpen ? "Stop this lift" : "Run this lift", 24f, 22f))
                    lift.IsOpen = !lift.IsOpen;
                if (IconButton(HudIcon.Close, "Scrap this lift", 24f, 22f))
                {
                    string error;
                    if (sim.TryRemoveLift(lift.Id, out error))
                    {
                        Game.Visuals.RemoveLiftVisual(lift.Id);
                        Game.SetStatus(sim.Message, 5f);
                    }
                    else
                    {
                        Game.SetStatus(error, 5f);
                    }
                }
                GUILayout.EndHorizontal();
            }
            if (sim.Lifts.Count == 0)
                GUILayout.Label("No lifts. Nothing can reach the top of the mountain.", _small);
            GUILayout.EndVertical();

            DrawFacilitiesCard(sim);
            DrawFacilityUpgrades(sim);

            GUILayout.BeginVertical(_card);
            GUILayout.Label("OPERATIONS", _h2);
            GUILayout.Label("Staff " + sim.Staff + " / needed " + sim.RequiredStaff +
                (sim.StaffingRatio < 1.0 ? " <color=#ffb04a>(understaffed: lifts run slow)</color>" : ""), _wrap);
            GUILayout.BeginHorizontal();
            if (IconButton(HudIcon.Plus, "Hire one member of staff", 26f, 22f))
                TryAction(() => sim.TryHire(1, out _error) ? null : _error);
            if (IconButton(HudIcon.Fast, "Hire five staff at once", 26f, 22f))
                TryAction(() => sim.TryHire(5, out _error) ? null : _error);
            if (IconButton(HudIcon.Minus, "Let one member of staff go", 26f, 22f))
                TryAction(() => sim.TryFire(1, out _error) ? null : _error);
            GUILayout.Space(6f);
            if (IconButton(HudIcon.Groomer, "Buy a winch cat · +2 grooming slots a night", 26f, 22f))
                TryAction(() => sim.TryBuyGroomer(out _error) ? null : _error);
            if (IconButton(HudIcon.Snow, sim.SnowmakingEnabled ? "Snowmaking running · click to idle the cannons" : "Snowmaking idle · click to fire up the cannons", sim.SnowmakingEnabled, 26f))
                Game.ToggleSnowmaking();
            GUILayout.FlexibleSpace();
            GUILayout.Label("cats " + sim.EffectiveGroomers + " · " + sim.MaxGroomSlots + " runs/night", _small);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label("Ticket price  <b>" + LoanBook.FormatMoney(sim.TicketPrice) + "</b> · demand at this price <b>" +
                Mathf.RoundToInt((float)sim.DemandAt(sim.TicketPrice)) + "</b>", _label);
            sim.TicketPrice = Mathf.RoundToInt(GUILayout.HorizontalSlider((float)sim.TicketPrice, 35f, 180f, GUILayout.Height(14f)));
            GUILayout.Label("Marketing  <b>" + LoanBook.FormatMoney(sim.MarketingSpend) + "/day</b>", _label);
            sim.MarketingSpend = Mathf.Round(GUILayout.HorizontalSlider((float)sim.MarketingSpend, 0f, 8000f, GUILayout.Height(14f)) / 250f) * 250f;

            GUILayout.Label("Demand " + Mathf.RoundToInt((float)sim.LastDemand) + " skiers · uphill capacity " +
                Mathf.RoundToInt((float)sim.LastCapacity), _wrap);
            GUILayout.EndVertical();

            GUILayout.Label("<b>WASD</b> move · <b>Shift</b> fast · <b>Q/E</b> turn · <b>Space</b> pause · <b>F</b> ski · <b>1-4</b> speed · <b>N</b> next day · <b>Tab</b> panel", _small);
        }

        private string _error;

        private void TryAction(System.Func<string> action)
        {
            string error = action();
            if (!string.IsNullOrEmpty(error))
                Game.SetStatus(error, 5f);
            else
                Game.SetStatus(Game.Sim.Message, 4f);
        }

        // ---- Build tab -------------------------------------------------------


        // ---- Build tab -------------------------------------------------------

        private void DrawBuildTab()
        {
            ResortSim sim = Game.Sim;

            GUILayout.BeginVertical(_card);
            GUILayout.Label("TERRAIN", _h2);
            GUILayout.BeginHorizontal();
            if (BuildCard(HudIcon.Run, "Cut a run", "8k + 24/m of piste", true, Game.Tool == BuildTool.Run))
                Game.ArmRunTool();
            if (BuildCard(HudIcon.Mountain, "Piste map", "open the resort tab", true, false))
            {
                _tab = 0;
                _panelOpen = true;
                _scroll = Vector2.zero;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("LIFTS", _h2);
            GUILayout.BeginHorizontal();
            int liftColumn = 0;
            for (int i = 0; i < LiftSpec.All.Length; i++)
            {
                LiftKind kind = LiftSpec.All[i];
                LiftSpec spec = LiftSpec.Get(kind);
                bool unlocked = sim.Tech.CanBuildLift(kind);
                string subtitle = unlocked
                    ? LoanBook.FormatMoney(spec.BuildBase) + " · " + Mathf.RoundToInt((float)spec.RidersPerHour) + "/hr"
                    : "locked · " + LockedLiftName(kind);
                if (BuildCard(HudIcon.Lift, spec.Name, subtitle, unlocked, Game.Tool == BuildTool.Lift && Game.ToolLiftKind == kind))
                {
                    if (unlocked)
                    {
                        Game.ArmLiftTool(kind);
                    }
                    else
                    {
                        Game.SetStatus(spec.Name + " needs the " + LockedLiftName(kind) + " unlock in Research.", 6f);
                        _tab = 4;
                        _scroll = Vector2.zero;
                    }
                }
                liftColumn++;
                if (liftColumn % 2 == 0)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                }
            }
            if (liftColumn % 2 == 1)
                GUILayout.Space(152f);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("FACILITIES", _h2);
            GUILayout.Label("Buildings earn from every guest who turns up. One of each, six pads around the base area.", _small);
            GUILayout.BeginHorizontal();
            int facilityColumn = 0;
            for (int i = 0; i < FacilitySpec.All.Length; i++)
            {
                FacilityKind kind = FacilitySpec.All[i];
                FacilitySpec spec = FacilitySpec.Get(kind);
                bool built = false;
                for (int f = 0; f < sim.Facilities.Count; f++)
                    if (sim.Facilities[f].Kind == kind)
                        built = true;
                bool unlocked = sim.Tech.CanBuildFacility(kind);
                string subtitle = built ? "built · " + LoanBook.FormatMoney(spec.RevenuePerGuest) + "/guest"
                    : unlocked ? LoanBook.FormatMoney(spec.Cost) + " · +" + LoanBook.FormatMoney(spec.RevenuePerGuest) + "/guest"
                    : "needs " + sim.Tech.FacilityRequirementName(kind);
                if (BuildCard(FacilityIcon(kind), spec.Name, subtitle, unlocked && !built, built))
                {
                    if (!unlocked)
                    {
                        Game.SetStatus(spec.Name + " needs the " + sim.Tech.FacilityRequirementName(kind) + " unlock in Research.", 6f);
                        _tab = 4;
                        _scroll = Vector2.zero;
                    }
                    else if (built)
                    {
                        Game.SetStatus("You already run a " + spec.Name + ".", 5f);
                    }
                    else
                    {
                        string error;
                        if (!sim.TryBuildFacility(kind, out error))
                        {
                            Game.SetStatus(error, 6f);
                        }
                        else
                        {
                            Game.Visuals.SyncResort(sim, false);
                            Game.SetStatus(sim.Message + " Staff needed is now " + sim.RequiredStaff + ".", 6f);
                        }
                    }
                }
                facilityColumn++;
                if (facilityColumn % 2 == 0)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                }
            }
            if (facilityColumn % 2 == 1)
                GUILayout.Space(152f);
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            if (Game.Tool != BuildTool.None)
            {
                GUILayout.BeginVertical(_card);
                GUI.contentColor = new Color(1f, 0.8f, 0.4f);
                GUILayout.Label(Game.Tool == BuildTool.Run ? "Placing a run" : "Placing a " + LiftSpec.Get(Game.ToolLiftKind).Name, _h2);
                GUI.contentColor = Color.white;
                GUILayout.Label(Game.HasFirstPoint
                    ? "Point 1 set at " + Mathf.RoundToInt(Game.FirstPoint.y) + " m elevation. Click the second point."
                    : "Click the first point on the terrain.", _wrap);
                if (Game.HasFirstPoint)
                    GUILayout.Label("Estimated cost " + LoanBook.FormatMoney(Game.PendingCost) +
                        (Game.PendingWarning.Length > 0 ? " <color=#ff6b5e>(" + Game.PendingWarning + ")</color>" : ""), _label);
                if (GUILayout.Button("Cancel (Esc)", _button, GUILayout.Height(24f)))
                    Game.CancelTool();
                GUILayout.EndVertical();
            }

            GUILayout.Space(4f);
            GUILayout.Label("A run earns only when a lift tops out within 140 m of it. Steep lines pull experts, long gentle lines pull everyone.", _small);
        }

        private string LockedLiftName(LiftKind kind)
        {
            return kind == LiftKind.Gondola ? "Gondola Terminal" : "Express Detachables";
        }

        private static HudIcon FacilityIcon(FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Restaurant: return HudIcon.Food;
                case FacilityKind.Rental: return HudIcon.Ski;
                case FacilityKind.Lodge: return HudIcon.House;
                case FacilityKind.TerrainPark: return HudIcon.Star;
                case FacilityKind.Hotel: return HudIcon.Bed;
                default: return HudIcon.Bolt;
            }
        }

        /// <summary>A wide icon tile: picture, title and one line of numbers. Used by every build choice.</summary>
        private bool BuildCard(HudIcon icon, string title, string subtitle, bool enabled, bool active)
        {
            GUIStyle style = active ? _iconActive : _cardButton;
            bool wasEnabled = GUI.enabled;
            GUI.enabled = enabled;
            bool pressed = GUILayout.Button(GUIContent.none, style, GUILayout.Width(148f), GUILayout.Height(46f));
            Rect rect = GUILayoutUtility.GetLastRect();
            GUI.enabled = wasEnabled;

            GUI.color = enabled ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            GUI.DrawTexture(new Rect(rect.x + 7f, rect.y + 7f, 32f, 32f), HudIcons.Get(icon, 32));
            GUI.Label(new Rect(rect.x + 45f, rect.y + 4f, rect.width - 50f, 18f), title, _cardTitle);
            GUI.Label(new Rect(rect.x + 45f, rect.y + 22f, rect.width - 50f, 20f), subtitle, _cardSub);
            GUI.color = Color.white;
            return pressed;
        }

        // ---- Tech tab --------------------------------------------------------

        private static readonly string[] TechBranches = { "Mountain", "Guest", "Business" };

        private void DrawTechTab()
        {
            ResortSim sim = Game.Sim;
            TechTree tech = sim.Tech;
            int ownedCount = 0;
            for (int i = 0; i < tech.Nodes.Count; i++)
                if (tech.Has(tech.Nodes[i].Id))
                    ownedCount++;

            GUILayout.BeginHorizontal();
            GUILayout.Label("UNLOCKS", _h2);
            GUILayout.FlexibleSpace();
            GUILayout.Label(ownedCount + " / " + tech.Nodes.Count + " owned", _small);
            GUILayout.EndHorizontal();
            GUILayout.Label("Pay once, own it forever. Circles are connected by what they lead to.", _small);

            GUILayout.BeginVertical(_card);
            Rect canvas = GUILayoutUtility.GetRect(_panel.width - 56f, 312f);
            const float rowGap = 98f;
            const float nodeGap = 46f;
            const float radius = 18f;

            for (int branch = 0; branch < TechBranches.Length; branch++)
            {
                float rowY = canvas.y + 42f + branch * rowGap;
                GUI.Label(new Rect(canvas.x + 4f, rowY - 40f, 200f, 16f), TechBranches[branch].ToUpperInvariant(), _techBranch);

                TechNode previous = null;
                for (int i = 0; i < tech.Nodes.Count; i++)
                {
                    TechNode node = tech.Nodes[i];
                    if (node.Branch != TechBranches[branch])
                        continue;
                    float nodeY = rowY + (node.Row % 2 == 0 ? 0f : 13f);
                    Vector2 center = new Vector2(canvas.x + 26f + node.Row * nodeGap, nodeY);

                    if (previous != null)
                    {
                        Vector2 previousCenter = new Vector2(canvas.x + 26f + previous.Row * nodeGap,
                            rowY + (previous.Row % 2 == 0 ? 0f : 13f));
                        Color lineColor = tech.Has(node.Id) ? new Color(0.42f, 0.78f, 0.48f, 0.85f)
                            : tech.Has(previous.Id) ? new Color(0.95f, 0.72f, 0.3f, 0.85f)
                            : new Color(0.36f, 0.42f, 0.5f, 0.65f);
                        DrawTechLine(previousCenter, center, lineColor, 2.5f);
                    }

                    bool owns = tech.Has(node.Id);
                    bool ready = !owns && tech.PrereqsMet(node);
                    Rect circle = new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f);

                    if (_techSelected == node.Id)
                        GUI.DrawTexture(new Rect(center.x - radius - 4f, center.y - radius - 4f, radius * 2f + 8f, radius * 2f + 8f),
                            TechArt("tech-ring", new Color(0f, 0f, 0f, 0f), new Color(0.98f, 0.75f, 0.32f, 0.95f), 2.6f));

                    GUI.DrawTexture(circle, owns ? TechArt("tech-owned", new Color(0.16f, 0.45f, 0.25f, 0.98f), new Color(0.5f, 0.92f, 0.6f, 1f), 2f)
                        : ready ? TechArt("tech-ready", new Color(0.16f, 0.21f, 0.29f, 0.98f), new Color(0.95f, 0.72f, 0.3f, 1f), 2f)
                        : TechArt("tech-locked", new Color(0.1f, 0.12f, 0.16f, 0.95f), new Color(0.32f, 0.37f, 0.44f, 1f), 1.8f));

                    string tip = node.Name + " · " +
                        (owns ? "owned" : LoanBook.FormatMoney(node.Cost) + (ready ? "" : " · needs " + tech.RequirementNames(node)));
                    GUI.color = owns ? new Color(0.72f, 1f, 0.78f) : ready ? Color.white : new Color(0.62f, 0.68f, 0.75f);
                    GUI.Label(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f),
                        new GUIContent(HudIcons.Get(TechIcon(node), 16), tip), _nodeIcon);
                    GUI.color = Color.white;

                    if (GUI.Button(circle, new GUIContent(string.Empty, tip), GUIStyle.none))
                        _techSelected = node.Id;

                    previous = node;
                }
            }
            GUILayout.EndVertical();

            TechNode selected = string.IsNullOrEmpty(_techSelected) ? null : tech.Find(_techSelected);
            if (selected == null)
            {
                GUILayout.Label("Tap a circle to read it and buy the unlock.", _small);
            }
            else
            {
                bool owns = tech.Has(selected.Id);
                bool available = !owns && tech.PrereqsMet(selected);
                GUILayout.BeginVertical(_card);
                GUILayout.BeginHorizontal();
                GUILayout.Label(selected.Name, _h2);
                GUILayout.FlexibleSpace();
                GUILayout.Label(selected.Branch, _small);
                GUILayout.EndHorizontal();
                GUILayout.Label(selected.Blurb, _wrap);
                if (owns)
                {
                    GUI.contentColor = new Color(0.6f, 1f, 0.7f);
                    GUILayout.Label("OWNED", _label);
                    GUI.contentColor = Color.white;
                }
                else
                {
                    GUILayout.Label("Price " + LoanBook.FormatMoney(selected.Cost) +
                        (available ? " · one payment" : " · needs " + tech.RequirementNames(selected)), _small);
                    GUI.enabled = available;
                    if (GUILayout.Button(new GUIContent("Buy unlock · " + LoanBook.FormatMoney(selected.Cost), HudIcons.Get(HudIcon.Coin, 16)),
                            _button, GUILayout.Height(28f)))
                    {
                        string error;
                        if (!sim.TryUnlockTech(selected.Id, out error))
                        {
                            Game.SetStatus(error, 6f);
                        }
                        else
                        {
                            Game.Visuals.SyncResort(sim, false);
                            Game.SetStatus(sim.Message, 5f);
                        }
                    }
                    GUI.enabled = true;
                }
                GUILayout.EndVertical();
            }
        }

        private static HudIcon TechIcon(TechNode node)
        {
            switch (node.Id)
            {
                case "snowmaking": return HudIcon.Snow;
                case "groomfleet": return HudIcon.Groomer;
                case "avalanche": return HudIcon.Warning;
                case "night": return HudIcon.Moon;
                case "express":
                case "gondola": return HudIcon.Lift;
                case "skischool": return HudIcon.Ski;
                case "rental": return HudIcon.Ski;
                case "lodge": return HudIcon.Food;
                case "park": return HudIcon.Star;
                case "hotel": return HudIcon.Bed;
                case "spa": return HudIcon.Bolt;
                case "marketing": return HudIcon.Chart;
                case "pricing": return HudIcon.Ticket;
                case "treasury": return HudIcon.Coin;
                case "insight": return HudIcon.Chart;
                case "brand": return HudIcon.Star;
                case "concierge": return HudIcon.Staff;
                default: return node.Branch == "Guest" ? HudIcon.Star : node.Branch == "Business" ? HudIcon.Coin : HudIcon.Mountain;
            }
        }

        private static void DrawTechLine(Vector2 from, Vector2 to, Color color, float width)
        {
            Matrix4x4 matrix = GUI.matrix;
            float angle = Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;
            float length = Vector2.Distance(from, to);
            GUIUtility.RotateAroundPivot(angle, from);
            GUI.color = color;
            GUI.DrawTexture(new Rect(from.x, from.y - width * 0.5f, length, width), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.matrix = matrix;
        }

        private static Texture2D TechArt(string asset, Color fill, Color border, float borderWidth)
        {
            Texture2D texture = UiSkin.Get(asset);
            return texture != null ? texture : CircleTexture(40, fill, border, borderWidth);
        }

        private static readonly Dictionary<string, Texture2D> CircleCache = new Dictionary<string, Texture2D>();

        /// <summary>Anti-aliased circle sprites so tree nodes are round, not square buttons.</summary>
        private static Texture2D CircleTexture(int size, Color fill, Color border, float borderWidth)
        {
            string key = size + "|" + ColorUtility.ToHtmlStringRGBA(fill) + "|" + ColorUtility.ToHtmlStringRGBA(border) + "|" + borderWidth.ToString("0.0");
            Texture2D cached;
            if (CircleCache.TryGetValue(key, out cached) && cached != null)
                return cached;

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Hud circle";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.HideAndDontSave;
            float radius = size * 0.5f - 1f;
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size * 0.5f;
                    float dy = y + 0.5f - size * 0.5f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    Color color = distance > radius - borderWidth ? border : fill;
                    pixels[y * size + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(color.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(color.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(color.b * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(color.a * alpha * 255f), 0, 255));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            CircleCache[key] = texture;
            return texture;
        }

        private void DrawFacilitiesCard(ResortSim sim)
        {
            GUILayout.BeginVertical(_card);
            GUILayout.Label("FACILITIES · " + sim.Facilities.Count, _h2);
            if (sim.Facilities.Count == 0)
            {
                GUILayout.Label("No buildings yet. The Build tab has restaurants, rentals and more.", _small);
            }
            for (int i = 0; i < sim.Facilities.Count; i++)
            {
                Facility facility = sim.Facilities[i];
                FacilitySpec spec = facility.Spec;
                GUILayout.BeginHorizontal();
                GUILayout.Label(HudIcons.Content(FacilityIcon(facility.Kind), spec.Name, 16), _chipIcon, GUILayout.Width(18f), GUILayout.Height(18f));
                GUILayout.Label(spec.Name + " <size=9>" + facility.LevelLabel + "</size>", _label, GUILayout.Width(126f));
                GUILayout.FlexibleSpace();
                GUI.contentColor = new Color(0.6f, 0.95f, 0.7f);
                GUILayout.Label("+" + LoanBook.FormatMoney(facility.RevenuePerGuest) + "/guest", _small);
                GUI.contentColor = Color.white;
                GUILayout.Label("−" + LoanBook.FormatMoney(facility.DailyUpkeep) + "/day", _small, GUILayout.Width(70f));
                if (IconButton(HudIcon.Close, "Demolish " + spec.Name + " for a 40% refund", 22f, 20f))
                {
                    string error;
                    if (!sim.TryRemoveFacility(facility.Id, out error))
                        Game.SetStatus(error, 5f);
                    else
                    {
                        Game.Visuals.SyncResort(sim, false);
                        Game.SetStatus(sim.Message, 5f);
                    }
                    break;
                }
                GUILayout.EndHorizontal();
            }
            if (sim.Facilities.Count > 0)
            {
                GUILayout.Label("Facilities need staff: " + sim.FacilityStaff + " people across the base area.", _small);
            }
            GUILayout.EndVertical();
        }

        // ---- Finance tab -----------------------------------------------------

        private void DrawFinanceTab()
        {
            ResortSim sim = Game.Sim;
            GUILayout.Label("FINANCE", _h2);

            GUILayout.BeginVertical(_card);
            GUILayout.Label("Cash  <b>" + LoanBook.FormatMoney(sim.Cash) + "</b>", _label);
            GUILayout.Label("Debt  <b>" + LoanBook.FormatMoney(sim.Loans.TotalDebt) + "</b>   ·   Credit score <b>" +
                Mathf.RoundToInt((float)sim.Loans.CreditScore) + "</b> (" + sim.Loans.CreditBand + ")", _label);

            DayReport report = sim.Last;
            if (report.Day > 0)
            {
                GUILayout.Space(3f);
                GUILayout.Label("YESTERDAY (day " + report.Day + ")", _h2);
                LineItem("Lift tickets", report.TicketRevenue, new Color(0.6f, 0.95f, 0.7f));
                LineItem("Food, rentals, lessons", report.AncillaryRevenue, new Color(0.6f, 0.95f, 0.7f));
                LineItem("Payroll", -report.StaffCost, new Color(0.95f, 0.7f, 0.6f));
                LineItem("Lift upkeep", -report.LiftCost, new Color(0.95f, 0.7f, 0.6f));
                LineItem("Grooming", -report.GroomingCost, new Color(0.95f, 0.7f, 0.6f));
                LineItem("Snowmaking", -report.SnowCost, new Color(0.95f, 0.7f, 0.6f));
                LineItem("Marketing", -report.MarketingCost, new Color(0.95f, 0.7f, 0.6f));
                LineItem("Interest", -report.InterestCost, new Color(0.95f, 0.7f, 0.6f));
                LineItem("Principal repaid", -report.PrincipalPaid, new Color(0.8f, 0.75f, 0.7f));
                GUILayout.Space(2f);
                Color netColor = report.Net >= 0f ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.55f, 0.5f);
                GUI.contentColor = netColor;
                GUILayout.Label((report.Net >= 0 ? "Profit " : "Loss ") + LoanBook.FormatMoney(System.Math.Abs(report.Net)), _label);
                GUI.contentColor = Color.white;
            }
            GUILayout.Label("Daily fixed costs " + LoanBook.FormatMoney(sim.DailyFixedCosts) + " (staff, lifts, facilities, interest, ads)", _wrap);
            DrawHistoryChart(sim);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("CAPACITY", _h2);
            DrawDemandGauge(sim);
            GUILayout.Label("Estimated demand at a different ticket price: " +
                Mathf.RoundToInt((float)sim.DemandAt(sim.TicketPrice + 20.0)), _small);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("BANKS", _h2);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Amount", _small, GUILayout.Width(48f));
            GUI.SetNextControlName("loanAmount");
            _loanAmount = GUILayout.TextField(_loanAmount, _textField, GUILayout.Width(92f));
            if (GUILayout.Button("50k", _smallButton, GUILayout.Width(36f)))
                _loanAmount = "50000";
            if (GUILayout.Button("150k", _smallButton, GUILayout.Width(42f)))
                _loanAmount = "150000";
            if (GUILayout.Button("400k", _smallButton, GUILayout.Width(42f)))
                _loanAmount = "400000";
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Term", _small, GUILayout.Width(34f));
            for (int i = 0; i < TermNames.Length; i++)
            {
                if (GUILayout.Button(TermNames[i], _termIndex == i ? _tabActive : _smallButton, GUILayout.Width(44f)))
                    _termIndex = i;
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            double amount;
            double.TryParse(_loanAmount, out amount);
            for (int i = 0; i < sim.Loans.Banks.Count; i++)
            {
                Bank bank = sim.Loans.Banks[i];
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical(GUILayout.Width(198f));
                GUILayout.Label(bank.Name, _label);
                GUILayout.Label(bank.Blurb, _small);
                GUILayout.EndVertical();
                GUILayout.BeginVertical(GUILayout.Width(74f));
                GUILayout.Label(sim.Loans.RateFor(bank).ToString("0.00") + "% APR", _label);
                GUILayout.Label("max " + LoanBook.FormatMoney(sim.Loans.MaxBorrowFor(bank)), _small);
                GUILayout.EndVertical();
                if (GUILayout.Button(HudIcons.Content(HudIcon.Coin, "Borrow from " + bank.Name, 32), _smallButton, GUILayout.Width(38f), GUILayout.Height(34f)))
                {
                    string error;
                    if (!sim.TryBorrow(i, amount, TermDays[_termIndex], out error))
                        Game.SetStatus(error, 6f);
                    else
                        Game.SetStatus(sim.Message, 5f);
                }
                GUILayout.EndHorizontal();
                if (i < sim.Loans.Banks.Count - 1)
                    GUILayout.Space(4f);
            }
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("YOUR LOANS · " + sim.Loans.Loans.Count, _h2);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Repay amount", _small, GUILayout.Width(88f));
            GUI.SetNextControlName("repayAmount");
            _repayAmount = GUILayout.TextField(_repayAmount, _textField, GUILayout.Width(90f));
            if (GUILayout.Button("Pay minimum", _smallButton, GUILayout.Width(86f)))
                _repayAmount = Mathf.RoundToInt((float)sim.Loans.TotalDebt).ToString();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            double repay;
            double.TryParse(_repayAmount, out repay);
            if (sim.Loans.Loans.Count == 0)
                GUILayout.Label("Debt free. Nice.", _small);

            for (int i = 0; i < sim.Loans.Loans.Count; i++)
            {
                Loan loan = sim.Loans.Loans[i];
                GUILayout.BeginVertical(_card);
                GUILayout.BeginHorizontal();
                GUILayout.Label(loan.BankName + (loan.IsEmergency ? " ⚠" : ""), _label);
                GUILayout.FlexibleSpace();
                GUILayout.Label(loan.AnnualRate.ToString("0.00") + "%", _small);
                GUILayout.EndHorizontal();
                GUILayout.Label("Balance " + LoanBook.FormatMoney(loan.Balance) + " · interest " +
                    LoanBook.FormatMoney(loan.DailyInterest) + "/day · payment " +
                    LoanBook.FormatMoney(loan.MonthlyPayment) + "/month", _wrap);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(new GUIContent(LoanBook.FormatMoney(repay), HudIcons.Get(HudIcon.Coin, 16), "Repay " + LoanBook.FormatMoney(repay)), _smallButton, GUILayout.Height(22f)))
                {
                    string error;
                    if (!sim.TryRepay(loan.Id, repay, out error))
                        Game.SetStatus(error, 5f);
                    else
                        Game.SetStatus(sim.Message, 5f);
                }
                if (GUILayout.Button(HudIcons.Content(HudIcon.Check, "Pay this loan off in full", 16), _smallButton, GUILayout.Width(30f), GUILayout.Height(22f)))
                {
                    string error;
                    if (!sim.TryRepay(loan.Id, loan.Balance, out error))
                        Game.SetStatus(error, 5f);
                    else
                        Game.SetStatus(sim.Message, 5f);
                }
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }
            GUILayout.EndVertical();
        }

        private void LineItem(string label, double amount, Color color)
        {
            if (System.Math.Abs(amount) < 0.5)
                return;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _small, GUILayout.Width(170f));
            GUILayout.FlexibleSpace();
            GUI.contentColor = color;
            GUILayout.Label((amount >= 0 ? "+" : "") + LoanBook.FormatMoney(amount), _small);
            GUI.contentColor = Color.white;
            GUILayout.EndHorizontal();
        }

        // ---- Stocks tab ------------------------------------------------------

        private void DrawStocksTab()
        {
            ResortSim sim = Game.Sim;
            GUILayout.Label("MARKET", _h2);

            GUILayout.BeginVertical(_card);
            double profit = sim.Market.UnrealisedProfit;
            GUILayout.Label("Portfolio <b>" + LoanBook.FormatMoney(sim.Market.PositionValue) + "</b> · invested " +
                LoanBook.FormatMoney(sim.Market.PositionCost), _label);
            GUI.contentColor = profit >= 0 ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.55f, 0.5f);
            GUILayout.Label((profit >= 0 ? "Unrealised gain " : "Unrealised loss ") + LoanBook.FormatMoney(System.Math.Abs(profit)), _small);
            GUI.contentColor = Color.white;
            if (!string.IsNullOrEmpty(sim.Market.LastNews))
                GUILayout.Label("📰 " + sim.Market.LastNews, _wrap);
            GUILayout.EndVertical();

            for (int i = 0; i < sim.Market.Stocks.Count; i++)
            {
                Stock stock = sim.Market.Stocks[i];
                Holding holding = sim.Market.FindHolding(stock.Symbol);
                GUILayout.BeginVertical(_card);
                GUILayout.BeginHorizontal();
                GUILayout.Label("<b>" + stock.Symbol + "</b>", _label, GUILayout.Width(58f));
                GUILayout.Label(stock.Name, _small);
                GUILayout.FlexibleSpace();
                GUILayout.Label("$" + stock.Price.ToString("0.00"), _label, GUILayout.Width(64f));
                GUI.contentColor = stock.DayChangePercent >= 0 ? new Color(0.55f, 1f, 0.65f) : new Color(1f, 0.55f, 0.5f);
                GUILayout.Label((stock.DayChangePercent >= 0 ? "+" : "") + stock.DayChangePercent.ToString("0.0") + "%", _small, GUILayout.Width(52f));
                GUI.contentColor = Color.white;
                GUILayout.EndHorizontal();

                Rect spark = GUILayoutUtility.GetRect(_panel.width - 64f, 26f);
                DrawSparkline(spark, stock.History, stock.DayChangePercent >= 0 ? new Color(0.4f, 0.9f, 0.6f) : new Color(1f, 0.5f, 0.45f));

                GUILayout.BeginHorizontal();
                GUILayout.Label(holding != null ? holding.Shares + " sh @" + holding.AverageCost.ToString("0.00") : "no position", _small, GUILayout.Width(112f));
                if (holding != null)
                {
                    GUI.contentColor = (stock.Price - holding.AverageCost) >= 0 ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.6f, 0.55f);
                    GUILayout.Label((stock.Price - holding.AverageCost >= 0 ? "+" : "") + (stock.Price - holding.AverageCost).ToString("0.00") + "/sh", _small, GUILayout.Width(56f));
                    GUI.contentColor = Color.white;
                }
                GUILayout.FlexibleSpace();
                if (IconButton(HudIcon.Plus, "Buy 10 " + stock.Symbol, 26f, 22f))
                    Trade(() => sim.TryBuyStock(stock.Symbol, 10, out _error));
                if (IconButton(HudIcon.Minus, "Sell 10 " + stock.Symbol, 26f, 22f))
                    Trade(() => sim.TrySellStock(stock.Symbol, 10, out _error));
                int afford = stock.Price > 0.01 ? Mathf.Max(1, (int)(sim.Cash / stock.Price)) : 0;
                if (IconButton(HudIcon.Staff, "Buy as many " + stock.Symbol + " as cash allows", 26f, 26f))
                    Trade(() => sim.TryBuyStock(stock.Symbol, afford, out _error));
                if (IconButton(HudIcon.Close, "Sell the whole " + stock.Symbol + " position", 26f, 22f))
                    Trade(() => sim.TrySellStock(stock.Symbol, holding != null ? holding.Shares : 0, out _error));
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }
            GUILayout.Label("Share prices drift with weather and resort sentiment. Powder days lift equipment and grooming stocks.", _wrap);
        }

        private void Trade(System.Func<bool> action)
        {
            if (!action())
            {
                Game.SetStatus(string.IsNullOrEmpty(_error) ? "Trade failed." : _error, 5f);
                return;
            }
            Game.SetStatus(Game.Sim.Message, 4f);
        }

        private void DrawSparkline(Rect rect, List<double> history, Color color)
        {
            GUI.color = new Color(0.1f, 0.13f, 0.18f, 0.9f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (history == null || history.Count < 2)
                return;
            double min = double.MaxValue;
            double max = double.MinValue;
            for (int i = 0; i < history.Count; i++)
            {
                if (history[i] < min) min = history[i];
                if (history[i] > max) max = history[i];
            }
            // A flat series would otherwise collapse into a line along the floor of the chart.
            double span = max - min;
            if (span < System.Math.Abs(max) * 0.02 + 0.0001)
            {
                double mid = (max + min) * 0.5;
                double pad = System.Math.Abs(max) * 0.012 + 0.01;
                min = mid - pad;
                max = mid + pad;
            }
            int points = Mathf.Min(history.Count, 48);
            float step = rect.width / Mathf.Max(1, points - 1);
            GUI.color = color;
            for (int i = 0; i < points; i++)
            {
                double value = history[history.Count - points + i];
                float normalised = (float)((value - min) / (max - min));
                float height = Mathf.Max(1.5f, normalised * (rect.height - 4f));
                GUI.DrawTexture(new Rect(rect.x + i * step, rect.yMax - height, Mathf.Max(1f, step * 0.6f), height), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        // ---- Research tab ----------------------------------------------------


        // ---- Overlays --------------------------------------------------------

        private void DrawBuildBanner()
        {
            if (Game.Tool == BuildTool.None)
                return;
            Rect banner = new Rect(Screen.width * 0.5f - 260f, Screen.height - 92f, 520f, 62f);
            GUI.Box(banner, GUIContent.none, _panelStyle);
            GUILayout.BeginArea(new Rect(banner.x + 10f, banner.y + 6f, banner.width - 20f, banner.height - 12f));
            GUILayout.Label(Game.HasFirstPoint
                ? "Click the second point · esc to cancel"
                : "Click the first point on the mountain · esc to cancel", _label);
            GUILayout.Label(Game.HasFirstPoint
                ? "Cost " + LoanBook.FormatMoney(Game.PendingCost) + (Game.PendingWarning.Length > 0 ? "  <color=#ff6b5e>" + Game.PendingWarning + "</color>" : "")
                : "Right-drag to orbit, scroll to zoom", _small);
            GUILayout.EndArea();
        }

        private void DrawToast()
        {
            if (!Game.StatusVisible)
                return;

            List<ResortGame.StatusToast> toasts = Game.Toasts;
            float bottom = Screen.height - 14f;
            bool first = true;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                ResortGame.StatusToast toast = toasts[i];
                if (Time.unscaledTime >= toast.Until || string.IsNullOrEmpty(toast.Message))
                    continue;

                GUIStyle toastStyle = toast.Kind == 1 ? _toastOk
                    : toast.Kind == 2 ? _toastBad : _toastWarn;
                GUIContent content = new GUIContent(toast.Message);
                float textHeight = _wrap.CalcHeight(content, 596f);
                float height = Mathf.Clamp(textHeight + 16f, 38f, 90f);
                Rect rect = new Rect(12f, bottom - height, 620f, height);
                if (first)
                {
                    _toast = rect;
                    first = false;
                }
                GUI.Box(rect, GUIContent.none, toastStyle);
                GUI.Label(new Rect(rect.x + 12f, rect.y + 7f, rect.width - 22f, rect.height - 12f), toast.Message, _wrap);
                bottom -= height + 6f;
            }
        }

        private void DrawSkiOverlay()
        {
            Rect overlay = new Rect(Screen.width * 0.5f - 230f, Screen.height - 176f, 460f, 148f);
            GUI.Box(overlay, GUIContent.none, _panelStyle);
            GUILayout.BeginArea(new Rect(overlay.x + 12f, overlay.y + 8f, overlay.width - 24f, overlay.height - 16f));
            GUILayout.Label("SKIING · " + Mathf.RoundToInt(Game.Skier.SpeedKmh) + " km/h", _h2);
            DrawSkiStatus();
            GUILayout.Label("A/D turn · W or Shift tuck · S brake · Space jump · R restart", _small);
            GUILayout.Label(Game.Skier.TrickStatus + "  |  PARK " + Game.Skier.TrickScore + "  |  COMBO " + Game.Skier.ComboCount +
                (Game.Skier.Airtime > 0.05f ? "  |  AIR " + Game.Skier.Airtime.ToString("0.0") + "s" : ""), _small);
            GUILayout.Label("F or Esc to return to the resort", _small);
            GUILayout.EndArea();

            if (Game.Skier.Finished)
            {
                Rect done = new Rect(Screen.width * 0.5f - 240f, Screen.height * 0.35f, 480f, 74f);
                GUI.Box(done, GUIContent.none, _panelStyle);
                GUILayout.BeginArea(new Rect(done.x + 14f, done.y + 10f, done.width - 28f, done.height - 20f));
                GUILayout.Label(Game.Skier.Result, _label);
                GUILayout.Label("Returning to the resort...", _small);
                GUILayout.EndArea();
            }
        }

        // ---- Menus and overlays ----------------------------------------------

        public void ResetUi()
        {
            _tab = 0;
            _panelOpen = false;
            _scroll = Vector2.zero;
            _techSelected = "";
            _pauseMenu = false;
            _helpOpen = false;
            _settingsOpen = false;
            _confirmNewSeason = false;
            _summaryDismissed = false;
            _checklistDismissed = false;
            SkiMode = false;
            SetPhotoMode(false);
        }

        public void TogglePauseMenu()
        {
            if (SkiMode || PhotoMode)
                return;
            _pauseMenu = !_pauseMenu;
            if (!_pauseMenu)
                _confirmNewSeason = false;
        }

        public void ToggleHelp()
        {
            _helpOpen = !_helpOpen;
            if (_helpOpen)
                _pauseMenu = false;
        }

        /// <summary>Esc closes whatever is on top before it opens the pause menu.</summary>
        public void HandleEscape()
        {
            if (_helpOpen)
            {
                _helpOpen = false;
                return;
            }
            if (_settingsOpen)
            {
                _settingsOpen = false;
                return;
            }
            if (PhotoMode)
            {
                SetPhotoMode(false);
                return;
            }
            TogglePauseMenu();
        }

        public void TogglePhotoMode()
        {
            if (SkiMode)
                return;
            SetPhotoMode(!PhotoMode);
            if (PhotoMode)
            {
                _panelOpen = false;
                _pauseMenu = false;
                _helpOpen = false;
                _settingsOpen = false;
            }
        }

        private void SetPhotoMode(bool enabled)
        {
            if (PhotoMode != enabled)
            {
                if (enabled)
                {
                    _cursorVisibleBeforePhoto = Cursor.visible;
                    Cursor.visible = false;
                }
                else
                    Cursor.visible = _cursorVisibleBeforePhoto;
                PhotoMode = enabled;
            }
            if (Game != null && Game.Orbit != null)
                Game.Orbit.CinematicOrbit = enabled;
        }

        private void DrawDim(float alpha)
        {
            GUI.color = new Color(0.02f, 0.04f, 0.07f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawPauseMenu()
        {
            DrawDim(0.74f);
            float width = 372f;
            float height = 486f;
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUI.Box(panel, GUIContent.none, _panelStyle);
            GUILayout.BeginArea(new Rect(panel.x + 18f, panel.y + 16f, panel.width - 36f, panel.height - 32f));

            GUILayout.Label("PAUSED", _h1);
            GUILayout.Label("Day " + Game.Sim.Day + " of " + ResortSim.SeasonDays + " · " + Game.ClockText + " · " +
                WeatherSystem.Describe(Game.Sim.CurrentWeather) + " " + Mathf.RoundToInt((float)Game.Sim.Temperature) + "°C", _small);
            GUILayout.Space(8f);
            _pauseScroll = GUILayout.BeginScrollView(_pauseScroll, false, true, GUILayout.ExpandHeight(true));

            if (GUILayout.Button("Resume", _buttonAmber, GUILayout.Height(34f)))
            {
                Game.Paused = false;
                _pauseMenu = false;
            }
            if (GUILayout.Button("Save now · F5", _button, GUILayout.Height(30f)))
                Game.SaveNow();
            if (GUILayout.Button("Settings", _button, GUILayout.Height(30f)))
                _settingsOpen = !_settingsOpen;
            if (GUILayout.Button("Controls and tips · F1", _button, GUILayout.Height(30f)))
            {
                _helpOpen = true;
                _pauseMenu = false;
            }
            if (GUILayout.Button(PhotoMode ? "Leave photo mode · H" : "Photo mode · H", _button, GUILayout.Height(30f)))
                TogglePhotoMode();
            if (GUILayout.Button("HUD density: " + HudStyle.DensityLabel + "  (F2)", _button, GUILayout.Height(28f)))
                Game.ToggleHudDensity();
            if (GUILayout.Button("HUD contrast: " + HudStyle.ContrastLabel + "  (F4)", _button, GUILayout.Height(28f)))
                Game.ToggleHudContrast();

            GUILayout.Space(10f);
            if (!_confirmNewSeason)
            {
                GUI.backgroundColor = new Color(0.55f, 0.22f, 0.2f);
                if (GUILayout.Button("Start a new season", _button, GUILayout.Height(30f)))
                    _confirmNewSeason = true;
                GUI.backgroundColor = Color.white;
            }
            else
            {
                GUI.contentColor = new Color(1f, 0.72f, 0.6f);
                GUILayout.Label("This wipes the autosave and starts from day one. Difficulty sets opening cash, winter and demand.", _wrap);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Relaxed" + (_newSeasonDifficulty == DifficultyPreset.Relaxed ? " ✓" : ""), _smallButton, GUILayout.Height(26f)))
                    _newSeasonDifficulty = DifficultyPreset.Relaxed;
                if (GUILayout.Button("Standard" + (_newSeasonDifficulty == DifficultyPreset.Standard ? " ✓" : ""), _smallButton, GUILayout.Height(26f)))
                    _newSeasonDifficulty = DifficultyPreset.Standard;
                if (GUILayout.Button("Challenging" + (_newSeasonDifficulty == DifficultyPreset.Challenging ? " ✓" : ""), _smallButton, GUILayout.Height(26f)))
                    _newSeasonDifficulty = DifficultyPreset.Challenging;
                GUILayout.EndHorizontal();
                GUILayout.Label(DifficultyPresets.Description(_newSeasonDifficulty), _small);
                GUI.contentColor = Color.white;
                GUI.backgroundColor = new Color(0.7f, 0.24f, 0.2f);
                if (GUILayout.Button("Yes, start over", _button, GUILayout.Height(30f)))
                {
                    _confirmNewSeason = false;
                    _pauseMenu = false;
                    Game.StartNewSeason(_newSeasonDifficulty);
                }
                GUI.backgroundColor = Color.white;
                if (GUILayout.Button("Keep this season", _smallButton, GUILayout.Height(24f)))
                    _confirmNewSeason = false;
            }

            GUILayout.Label("Esc closes this menu   ·   HUD: IMGUI overlay - " + HudStyle.DensityLabel + " - " +
                HudStyle.ContrastLabel, _small);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawHelpOverlay()
        {
            DrawDim(0.8f);
            float width = Mathf.Min(620f, Screen.width - 40f);
            float height = Mathf.Min(560f, Screen.height - 60f);
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUI.Box(panel, GUIContent.none, _panelStyle);
            GUILayout.BeginArea(new Rect(panel.x + 18f, panel.y + 14f, panel.width - 36f, panel.height - 28f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("CONTROLS AND HOW IT WORKS", _h1);
            GUILayout.FlexibleSpace();
            if (IconButton(HudIcon.Close, "Close (F1 or Esc)", 22f, 22f))
                _helpOpen = false;
            GUILayout.EndHorizontal();

            _scroll = GUILayout.BeginScrollView(_scroll, false, true, GUILayout.ExpandHeight(true));

            GUILayout.Label("CAMERA", _h2);
            GUILayout.Label("WASD or arrows pan · Shift 3× faster · right-drag orbits · Q/E rotate · R resets · scroll or +/− zooms", _wrap);

            GUILayout.Label("TIME", _h2);
            GUILayout.Label("Space pauses · 1/2/3 sets 1×, 2×, 4× · N skips to tomorrow · the clock runs 07:00 to dawn", _wrap);

            GUILayout.Label("BUILDING", _h2);
            GUILayout.Label("Build tab: cut pistes, choose a lift type, and buy facilities. Click two points on the mountain for runs and lifts. A run earns only when a lift tops out within 140 m of it.", _wrap);

            GUILayout.Label("FACILITIES", _h2);
            GUILayout.Label("Restaurant, rental, lodge, terrain park, hotel and spa each need their unlock in the Unlocks tab. They earn per guest, need staff, and can be upgraded to level 2 for 60% more revenue.", _wrap);

            GUILayout.Label("UNLOCKS", _h2);
            GUILayout.Label("Every circle is bought once with cash and owned immediately. Lines show what leads to what. Night skiing lights the pistes and adds two hours of lift capacity.", _wrap);

            GUILayout.Label("SKIING", _h2);
            GUILayout.Label("F drops you onto any open, lift-served run. A/D turn · W or Shift tucks · S brakes · Space jumps · R restarts · F or Esc returns. Your best time is saved per run.", _wrap);

            GUILayout.Label("SEASON", _h2);
            GUILayout.Label("The season runs 150 days. Four goals track guests, net worth, reputation and the village. The game autosaves every day and resumes from that save.", _wrap);

            GUILayout.Label("KEYS", _h2);
            GUILayout.Label("Tab panel · F1 this help · H photo mode (hides all HUD) · F5 save · Esc pause menu", _wrap);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>A switch row that also says when the preset, rather than the player, is holding it off.</summary>
        private static string EffectRow(string name, bool enabled, bool heldOffByPreset)
        {
            return name + ": " + (enabled ? "on" : "off") +
                (enabled && heldOffByPreset ? " - this preset turns it off" : "");
        }

        private void DrawSettingsOverlay()
        {
            float width = 420f;
            float height = 430f;
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUI.Box(panel, GUIContent.none, _panelStyle);
            GUILayout.BeginArea(new Rect(panel.x + 18f, panel.y + 14f, panel.width - 36f, panel.height - 28f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("SETTINGS", _h1);
            GUILayout.FlexibleSpace();
            if (IconButton(HudIcon.Close, "Close settings", 22f, 22f))
                _settingsOpen = false;
            GUILayout.EndHorizontal();

            _settingsScroll = GUILayout.BeginScrollView(_settingsScroll, false, true, GUILayout.ExpandHeight(true));

            GUILayout.Label("GRAPHICS", _h2);
            if (GUILayout.Button("Quality: " + Game.Quality + " · F3 cycles", _button, GUILayout.Height(28f)))
                Game.CycleQuality();
            if (GUILayout.Button(Game.HighShadows ? "Shadows: high (draws further)" : "Shadows: low (faster)", _button, GUILayout.Height(28f)))
                Game.SetHighShadows(!Game.HighShadows);
            if (GUILayout.Button(Game.SnowfallEnabled ? "Falling snow: on" : "Falling snow: off", _button, GUILayout.Height(28f)))
                Game.SetSnowfallEnabled(!Game.SnowfallEnabled);
            if (GUILayout.Button(Game.SparklesEnabled ? "Snow sparkle: on" : "Snow sparkle: off", _button, GUILayout.Height(28f)))
                Game.SetSparkles(!Game.SparklesEnabled);

            GUILayout.Space(8f);
            GUILayout.Label("POST-PROCESSING", _h2);
            if (GUILayout.Button(EffectRow("Bloom", Game.BloomEnabled, Game.Post != null && !Game.Post.BloomActive), _button, GUILayout.Height(28f)))
                Game.SetBloom(!Game.BloomEnabled);
            if (GUILayout.Button(EffectRow("Film grain", Game.GrainEnabled, Game.Post != null && !Game.Post.GrainActive), _button, GUILayout.Height(28f)))
                Game.SetGrain(!Game.GrainEnabled);
            if (GUILayout.Button(EffectRow("Chromatic aberration", Game.AberrationEnabled, Game.Post != null && !Game.Post.AberrationActive), _button, GUILayout.Height(28f)))
                Game.SetAberration(!Game.AberrationEnabled);
            if (GUILayout.Button(EffectRow("Depth of field", Game.DepthOfFieldEnabled, false) + " - photo mode", _button, GUILayout.Height(28f)))
                Game.SetDepthOfField(!Game.DepthOfFieldEnabled);

            GUILayout.Space(8f);
            GUILayout.Label("SKY AND SCENERY", _h2);
            if (GUILayout.Button("Painted sky: " + (Game.PaintedSkyEnabled ? "on" : "off"), _button, GUILayout.Height(28f)))
                Game.SetPaintedSky(!Game.PaintedSkyEnabled);
            if (GUILayout.Button("Scenery effects: " + (Game.SceneryFxEnabled ? "on" : "off"), _button, GUILayout.Height(28f)))
                Game.SetSceneryFx(!Game.SceneryFxEnabled);

            GUILayout.Space(8f);
            GUILayout.Label("INTERFACE", _h2);
            if (GUILayout.Button(Game.UsesLegacyHud ? "HUD: IMGUI overlay (legacy)" : "HUD: uGUI panels", _button, GUILayout.Height(28f)))
                _switchHudRequested = true;
            GUILayout.Label("Density and contrast options live in the uGUI settings panel.", _small);

            GUILayout.Space(8f);
            GUILayout.Label("AUDIO", _h2);
            GUILayout.Label("Master volume <b>" + Mathf.RoundToInt(Game.MasterVolume * 100f) + "%</b>", _label);
            Game.SetMasterVolume(GUILayout.HorizontalSlider(Game.MasterVolume, 0f, 1f, GUILayout.Height(16f)));

            GUILayout.Space(8f);
            GUILayout.Label("Settings are remembered between sessions. Mouse wheel scrolls this list.", _wrap);
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // Swap renderers only after this overlay has finished drawing, so nothing touches the
            // component after it is destroyed.
            if (_switchHudRequested)
            {
                _switchHudRequested = false;
                Game.ToggleHudRenderer();
            }
        }

        private void DrawSeasonSummary()
        {
            if (_summaryDismissed)
                return;

            DrawDim(0.86f);
            float width = Mathf.Min(640f, Screen.width - 40f);
            float height = Mathf.Min(700f, Screen.height - 40f);
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GUI.Box(panel, GUIContent.none, _panelStyle);
            GUILayout.BeginArea(new Rect(panel.x + 20f, panel.y + 16f, panel.width - 40f, panel.height - 32f));
            _summaryScroll = GUILayout.BeginScrollView(_summaryScroll, false, true, GUILayout.ExpandHeight(true));

            bool bankrupt = Game.Sim.Bankruptcy;
            GUI.contentColor = bankrupt ? new Color(1f, 0.62f, 0.5f) : new Color(0.7f, 1f, 0.78f);
            GUILayout.Label(bankrupt ? "THE BANK HAS CALLED IN THE LOANS" : "SEASON COMPLETE", _h1);
            GUILayout.Label(bankrupt ? "Your mountain's season ends here." : "A full winter on Glacier Ridge. Here's how it went.", _small);
            GUI.contentColor = Color.white;
            GUILayout.Label(bankrupt
                ? "Day " + Game.Sim.Day + " · net worth " + LoanBook.FormatMoney(Game.Sim.NetWorth)
                : "150 days on Glacier Ridge · final net worth " + LoanBook.FormatMoney(Game.Sim.NetWorth), _wrap);

            GUILayout.Space(6f);
            GUILayout.Label("THE SEASON IN NUMBERS", _h2);
            GUILayout.Label("Skier visits " + Game.Sim.SeasonGuests.ToString("N0") + " · season revenue " +
                LoanBook.FormatMoney(Game.Sim.SeasonRevenue), _label);
            GUILayout.Label("Best day " + Game.Sim.BestDayGuests.ToString("N0") + " skiers on day " + Game.Sim.BestDay +
                " · best day profit " + LoanBook.FormatMoney(Game.Sim.BestDayNet), _label);
            GUILayout.Label("Reputation " + Mathf.RoundToInt((float)Game.Sim.Reputation) + " · snowmaking season total " +
                Mathf.RoundToInt((float)Game.Sim.SeasonSnowCm) + " cm of snow", _label);

            GUILayout.Space(6f);
            GUILayout.Label("GOALS · " + Game.Sim.Goals.CompletedCount + " / " + Game.Sim.Goals.Goals.Count, _h2);
            for (int i = 0; i < Game.Sim.Goals.Goals.Count; i++)
            {
                SeasonGoal goal = Game.Sim.Goals.Goals[i];
                GUILayout.BeginHorizontal();
                GUI.color = goal.Completed ? new Color(0.6f, 1f, 0.7f) : new Color(0.6f, 0.66f, 0.74f);
                GUILayout.Label(goal.Completed ? "✓" : "•", _label, GUILayout.Width(16f));
                GUI.color = Color.white;
                GUILayout.Label(goal.Label + " <size=10>" + goal.Blurb + "</size>", _label);
                GUILayout.FlexibleSpace();
                GUILayout.Label(goal.Completed ? "done" : Mathf.RoundToInt((float)goal.Progress * 100f) + "%", _small);
                GUILayout.EndHorizontal();
            }

            GUILayout.Label("CHOOSE DIFFICULTY FOR YOUR NEXT SEASON", _h2);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Relaxed" + (_newSeasonDifficulty == DifficultyPreset.Relaxed ? " ✓" : ""), _smallButton, GUILayout.Height(28f)))
                _newSeasonDifficulty = DifficultyPreset.Relaxed;
            if (GUILayout.Button("Standard" + (_newSeasonDifficulty == DifficultyPreset.Standard ? " ✓" : ""), _smallButton, GUILayout.Height(28f)))
                _newSeasonDifficulty = DifficultyPreset.Standard;
            if (GUILayout.Button("Challenging" + (_newSeasonDifficulty == DifficultyPreset.Challenging ? " ✓" : ""), _smallButton, GUILayout.Height(28f)))
                _newSeasonDifficulty = DifficultyPreset.Challenging;
            GUILayout.EndHorizontal();
            GUILayout.Label(DifficultyPresets.Description(_newSeasonDifficulty), _small);
            if (GUILayout.Button("START A NEW SEASON", _buttonAmber, GUILayout.Height(42f)))
            {
                _summaryDismissed = false;
                Game.StartNewSeason(_newSeasonDifficulty);
            }
            if (GUILayout.Button("Return to the resort", _smallButton, GUILayout.Height(28f)))
                _summaryDismissed = true;
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ---- Minimap ---------------------------------------------------------

        private void DrawMinimap()
        {
            float width = 208f;
            float height = 156f;
            Rect map = new Rect(Screen.width - width - 12f, 56f, width, height);
            GUI.Box(map, GUIContent.none, _mapFrame);

            ResortSim sim = Game.Sim;
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                Vector2 top = MinimapPoint(map, run.TopX, run.TopZ);
                Vector2 bottom = MinimapPoint(map, run.BottomX, run.BottomZ);
                Color colour = run.IsOpen && run.Served ? DifficultyColor(run.DifficultyLabel) : new Color(0.4f, 0.44f, 0.5f);
                DrawTechLine(top, bottom, new Color(colour.r, colour.g, colour.b, 0.95f), 2.4f);
            }
            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                Vector2 a = MinimapPoint(map, lift.BaseX, lift.BaseZ);
                Vector2 b = MinimapPoint(map, lift.TopX, lift.TopZ);
                DrawTechLine(a, b, new Color(0.85f, 0.9f, 1f, 0.8f), 1.2f);
            }
            for (int i = 0; i < sim.Facilities.Count; i++)
            {
                Facility facility = sim.Facilities[i];
                Vector3 pad = ResortVisuals.FacilityPad(facility.Slot);
                Vector2 point = MinimapPoint(map, pad.x, pad.z);
                GUI.color = new Color(1f, 0.72f, 0.32f, 0.95f);
                GUI.DrawTexture(new Rect(point.x - 2.5f, point.y - 2.5f, 5f, 5f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            if (Game.Orbit != null)
            {
                Vector2 view = MinimapPoint(map, Game.Orbit.Target.x, Game.Orbit.Target.z);
                GUI.DrawTexture(new Rect(view.x - 3f, view.y - 3f, 6f, 6f), CircleTexture(12, new Color(1f, 1f, 1f, 0.95f), new Color(1f, 0.7f, 0.25f), 1.5f));
            }
            GUI.Label(new Rect(map.x + 6f, map.y + 3f, 60f, 14f), "N ↑", _small);
            GUI.Label(new Rect(map.xMax - 66f, map.yMax - 16f, 60f, 14f), sim.Runs.Count + " runs", _small);
        }

        private static Vector2 MinimapPoint(Rect map, float worldX, float worldZ)
        {
            float half = AlpineTerrain.Size * 0.5f;
            float u = Mathf.Clamp01((worldX + half) / (2f * half));
            float v = Mathf.Clamp01((worldZ + half) / (2f * half));
            return new Vector2(map.x + u * map.width, map.yMax - v * map.height);
        }

        // ---- Cursor readout --------------------------------------------------

        private void DrawCursorReadout()
        {
            if (Game.Tool == BuildTool.None || !Game.CursorOnTerrain)
                return;
            string text;
            if (!Game.HasFirstPoint)
            {
                text = Game.Tool == BuildTool.Run ? "Click the top of the new run" : "Click the base station";
            }
            else
            {
                text = LoanBook.FormatMoney(Game.PendingCost);
                if (Game.PendingWarning.Length > 0)
                    text += " · " + Game.PendingWarning;
            }
            Vector2 mouse = GuiMousePosition();
            GUIContent content = new GUIContent(text);
            Vector2 size = _tipLabel.CalcSize(content);
            Rect rect = new Rect(mouse.x + 20f, mouse.y + 14f, size.x + 16f, size.y + 8f);
            if (rect.xMax > Screen.width - 6f)
                rect.x = Screen.width - rect.width - 6f;
            if (rect.yMax > Screen.height - 6f)
                rect.y = Screen.height - rect.height - 6f;
            GUI.color = new Color(0.04f, 0.06f, 0.09f, 0.95f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Game.PendingWarning.Length > 0 && Game.HasFirstPoint
                ? new Color(1f, 0.55f, 0.45f) : new Color(0.7f, 0.95f, 0.8f);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 4f, size.x, size.y), text, _tipLabel);
            GUI.color = Color.white;
        }

        // ---- Resort tab cards ------------------------------------------------

        private void DrawSnowReportCard(ResortSim sim)
        {
            GUILayout.BeginVertical(_card);
            GUILayout.BeginHorizontal();
            GUILayout.Label("SNOW REPORT", _h2);
            GUILayout.FlexibleSpace();
            GUILayout.Label("base <b>" + Mathf.RoundToInt((float)sim.BaseDepthCm) + " cm</b>", _small);
            GUILayout.EndHorizontal();
            GUILayout.Label("24 h  " + Mathf.RoundToInt((float)sim.Weather.FreshSnowCm) + " cm   ·   season  " +
                Mathf.RoundToInt((float)sim.SeasonSnowCm) + " cm   ·   " + sim.SkiableRuns + " skiable runs", _small);
            Rect bar = GUILayoutUtility.GetRect(_panel.width - 64f, 9f);
            DrawBar(bar, Mathf.Clamp01((float)sim.BaseDepthCm / 250f), new Color(0.72f, 0.88f, 1f), new Color(0.14f, 0.18f, 0.24f));
            GUILayout.Label("Season snowfall total and base depth, driven by the weather system.", _small);
            GUILayout.EndVertical();
        }

        private void DrawGoalsCard(ResortSim sim)
        {
            GUILayout.BeginVertical(_card);
            GUILayout.BeginHorizontal();
            GUILayout.Label("SEASON GOALS", _h2);
            GUILayout.FlexibleSpace();
            GUILayout.Label(sim.Goals.CompletedCount + " / " + sim.Goals.Goals.Count, _small);
            GUILayout.EndHorizontal();
            for (int i = 0; i < sim.Goals.Goals.Count; i++)
            {
                SeasonGoal goal = sim.Goals.Goals[i];
                GUILayout.BeginHorizontal();
                GUI.color = goal.Completed ? new Color(0.6f, 1f, 0.7f) : new Color(0.62f, 0.7f, 0.8f);
                GUILayout.Label(goal.Completed ? "✓ " + goal.Label : goal.Label, _label);
                GUI.color = Color.white;
                GUILayout.FlexibleSpace();
                GUILayout.Label(goal.Completed ? "done" : Mathf.RoundToInt((float)goal.Progress * 100f) + "%", _small);
                GUILayout.EndHorizontal();
                Rect bar = GUILayoutUtility.GetRect(_panel.width - 64f, 6f);
                DrawBar(bar, (float)goal.Progress, goal.Completed ? new Color(0.45f, 0.9f, 0.6f) : new Color(0.95f, 0.68f, 0.28f),
                    new Color(0.14f, 0.18f, 0.24f));
            }
            GUILayout.EndVertical();
        }

        private void DrawChecklist(ResortSim sim)
        {
            if (_checklistDismissed)
                return;

            string[] steps =
            {
                "Cut a third piste",
                "Build a second lift",
                "Draw 200 skiers in a season",
                "Buy your first unlock",
                "Open a facility"
            };
            bool[] done =
            {
                sim.Runs.Count >= 3,
                sim.Lifts.Count >= 2,
                sim.SeasonGuests >= 200.0,
                sim.Tech.OwnedIds.Count > 1,
                sim.Facilities.Count >= 1
            };
            int completed = 0;
            for (int i = 0; i < done.Length; i++)
                if (done[i])
                    completed++;

            GUILayout.BeginVertical(_card);
            GUILayout.BeginHorizontal();
            GUILayout.Label("GETTING STARTED · " + completed + " / " + steps.Length, _h2);
            GUILayout.FlexibleSpace();
            if (IconButton(HudIcon.Close, "Hide this checklist", 20f, 20f))
                _checklistDismissed = true;
            GUILayout.EndHorizontal();
            if (completed >= steps.Length)
            {
                GUILayout.Label("Checklist complete. The mountain is yours.", _small);
            }
            else
            {
                for (int i = 0; i < steps.Length; i++)
                {
                    GUILayout.BeginHorizontal();
                    GUI.color = done[i] ? new Color(0.55f, 0.95f, 0.65f) : new Color(0.5f, 0.56f, 0.64f);
                    GUILayout.Label(done[i] ? "✓" : "○", _label, GUILayout.Width(16f));
                    GUILayout.Label(steps[i], _small);
                    GUI.color = Color.white;
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndVertical();
        }

        // ---- Finance visuals -------------------------------------------------

        private void DrawHistoryChart(ResortSim sim)
        {
            GUILayout.Label("LAST 30 DAYS · DAILY PROFIT", _h2);
            Rect rect = GUILayoutUtility.GetRect(_panel.width - 64f, 64f);
            GUI.color = new Color(0.07f, 0.09f, 0.13f, 0.95f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;

            int count = Mathf.Min(30, sim.History.Count);
            if (count == 0)
                return;

            double maxAbs = 1.0;
            for (int i = sim.History.Count - count; i < sim.History.Count; i++)
                maxAbs = System.Math.Max(maxAbs, System.Math.Abs(sim.History[i].Net));

            float barWidth = rect.width / count;
            float centre = rect.y + rect.height * 0.5f;
            GUI.color = new Color(0.3f, 0.36f, 0.44f, 0.9f);
            GUI.DrawTexture(new Rect(rect.x, centre, rect.width, 1f), Texture2D.whiteTexture);
            for (int i = 0; i < count; i++)
            {
                DayReport report = sim.History[sim.History.Count - count + i];
                float magnitude = (float)(System.Math.Abs(report.Net) / maxAbs) * (rect.height * 0.46f);
                if (magnitude < 0.6f)
                    magnitude = 0.6f;
                Rect bar = new Rect(rect.x + i * barWidth + 0.5f, report.Net >= 0 ? centre - magnitude : centre,
                    Mathf.Max(1.5f, barWidth - 1.5f), magnitude);
                GUI.color = report.Net >= 0 ? new Color(0.45f, 0.88f, 0.6f, 0.95f) : new Color(0.92f, 0.45f, 0.4f, 0.95f);
                GUI.DrawTexture(bar, Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            GUILayout.Label("green = profit · red = loss · newest on the right", _small);
        }

        private void DrawDemandGauge(ResortSim sim)
        {
            double capacity = Mathf.Max(1f, (float)sim.LastCapacity);
            float ratio = Mathf.Clamp01((float)(sim.LastDemand / capacity));
            Color fill = ratio > 0.92f ? new Color(0.95f, 0.45f, 0.4f)
                : ratio > 0.72f ? new Color(0.95f, 0.72f, 0.3f) : new Color(0.45f, 0.88f, 0.6f);
            Rect bar = GUILayoutUtility.GetRect(_panel.width - 64f, 12f);
            DrawBar(bar, ratio, fill, new Color(0.14f, 0.18f, 0.24f));
            GUILayout.Label("Demand <b>" + Mathf.RoundToInt((float)sim.LastDemand) + "</b> skiers vs uplift capacity <b>" +
                Mathf.RoundToInt((float)sim.LastCapacity) + "</b> · " +
                (ratio > 0.92f ? "<color=#ff8d7a>queues everywhere</color>" : ratio > 0.72f ? "busy, add a lift" : "room to grow"), _wrap);
        }

        private void DrawFacilityUpgrades(ResortSim sim)
        {
            if (sim.Facilities.Count == 0)
                return;
            GUILayout.Label("UPGRADES", _h2);
            for (int i = 0; i < sim.Facilities.Count; i++)
            {
                Facility facility = sim.Facilities[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(facility.Spec.Name + " <size=10>" + facility.LevelLabel + "</size>", _label);
                GUILayout.FlexibleSpace();
                if (facility.Level < 2)
                {
                    if (GUILayout.Button(HudIcons.Content(HudIcon.Plus, "Upgrade for " + LoanBook.FormatMoney(facility.UpgradeCost), 16),
                            _smallButton, GUILayout.Width(58f), GUILayout.Height(22f)))
                    {
                        string error;
                        if (!sim.TryUpgradeFacility(facility.Id, out error))
                            Game.SetStatus(error, 5f, 2);
                        else
                        {
                            Game.Visuals.RebuildFacilityVisuals(sim);
                            Game.SetStatus(sim.Message, 5f, 1);
                        }
                    }
                }
                else
                {
                    GUILayout.Label("max", _small, GUILayout.Width(34f));
                }
                GUILayout.EndHorizontal();
            }
        }

        private void DrawSkiStatus()
        {
            SkiPlayer skier = Game.Skier;
            if (skier == null)
                return;
            Run run = Game.Sim.FindRun(skier.RunId);
            GUILayout.Label("Time " + ResortGame.FormatTime(skier.Elapsed) + " · vertical " + Mathf.RoundToInt(skier.Vertical) + " m" +
                (run != null && run.BestTimeSeconds > 0 ? " · best " + ResortGame.FormatTime(run.BestTimeSeconds) : ""), _small);
            Rect bar = GUILayoutUtility.GetRect(240f, 7f);
            DrawBar(bar, Mathf.Clamp01(skier.SpeedKmh / 70f),
                skier.SpeedKmh > 55f ? new Color(1f, 0.6f, 0.35f) : new Color(0.55f, 0.85f, 1f),
                new Color(0.14f, 0.18f, 0.24f));
        }

        // ---- Small drawing helpers -------------------------------------------

        private static void DrawBar(Rect rect, float amount, Color fill, Color background)
        {
            GUI.color = background;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(rect.x, rect.y, Mathf.Clamp01(amount) * rect.width, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static Color QualityColor(double quality)
        {
            if (quality > 75.0)
                return new Color(0.55f, 0.95f, 0.7f);
            if (quality > 45.0)
                return new Color(0.95f, 0.85f, 0.45f);
            return new Color(0.95f, 0.5f, 0.45f);
        }

        private static Color DifficultyColor(string label)
        {
            switch (label)
            {
                case "Green": return new Color(0.5f, 0.95f, 0.6f);
                case "Blue": return new Color(0.55f, 0.75f, 1f);
                case "Black": return new Color(0.9f, 0.9f, 0.95f);
                default: return new Color(1f, 0.55f, 0.5f);
            }
        }
    }
}
