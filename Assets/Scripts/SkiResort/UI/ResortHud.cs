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
    public sealed partial class ResortHud : MonoBehaviour
    {
        public ResortGame Game;
        public bool SkiMode;

        public bool PointerOverUi { get; private set; }
        public bool IsTyping { get; private set; }
        public bool TutorialOpen { get { return _tutorialOpen; } }

        private int _tab;
        private int _techBranch;
        private Vector2 _scroll;
        private string _loanAmount = "150000";
        private int _termIndex = 1;
        private int _mountainChoice;
        private int _layoutChoice;
        private string _repayAmount = "25000";

        private Rect _topBar;
        private Rect _panel;
        private Rect _toast;
        private Rect _cameraControls;
        private Rect _seasonCard;
        private Rect _calendarHud;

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
        private GUIStyle _textField;
        private GUIStyle _tooltipStyle;
        private GUIStyle _centerLabel;
        private GUIStyle _metricLabel;
        private GUIStyle _techNodeTitle;
        private GUIStyle _techNodeBlurb;
        private bool _stylesReady;
        private bool _styleContrast;
        private int _styleWidth;
        private int _styleHeight;
        private bool _briefingCollapsed;
        private bool _goalsCollapsed;
        private float _hudScale = 1f;
        private float _styleHudScale = -1f;
        private bool _highContrast;
        private bool _showMountainReadout = true;
        private bool _showCameraControls = true;
        private bool _snowGunDropdownOpen;
        private Vector2 _seasonReviewScroll;
        private bool _tutorialOpen;
        private bool _tutorialResumePaused;
        private int _tutorialStep;
        private const string TutorialSeenKey = "GlacierRidge.TutorialSeen";

        private static readonly string[] TabNames = { "Resort", "Build", "Finance", "Stocks", "Research", "Look & Feel" };
        private static readonly string[] TutorialTitles =
        {
            "WELCOME TO THE MOUNTAIN",
            "LOOK AROUND",
            "BUILD A LIFT AND A TRAIL",
            "RUN THE DAY",
            "SKI IT YOURSELF"
        };
        private static readonly string[] TutorialBodies =
        {
            "You run a ski resort. Keep the lifts turning, the pistes covered and the guests happy.\n\nThis short tour covers the five controls you will use every day.",
            "Right-drag to orbit the mountain, WASD to pan, and the mouse wheel or +/- to zoom.\n\nTab opens and closes the management panel. Home focuses the base area.",
            "Open the Build tab, choose a lift or a trail, then click its two endpoints on the mountain.\n\nA trail only earns money when a lift top is within 140 m of the trail top. The preview tells you whether the route is connected.",
            "Space pauses, 1/2/3 set speed and N advances one day. Grooming and snowmaking run overnight.\n\nWatch the mountain card: powder, corduroy, packed snow and ice all ski differently, and skiers leave matching tracks.",
            "Press F to ski the selected run. A/D turn, W tucks, S brakes, Space jumps and R restarts. Esc returns to management.\n\nThat is everything you need to start. Have a good season."
        };
        private static readonly string[] TermNames = { "6 mo", "1 yr", "2 yr", "3 yr" };
        private static readonly int[] TermDays = { 180, 365, 730, 1095 };

        private void Awake()
        {
            LoadPresentationPreferences();
            _panel = new Rect(14f, 140f, 500f, Mathf.Max(300f, Screen.height - 224f));
            _topBar = new Rect(0f, 0f, Screen.width, 132f);
            _toast = new Rect(12f, Screen.height - 74f, 620f, 60f);
        }

        public void ResetForSlot(MountainProfile mountain)
        {
            _mountainChoice = mountain == MountainProfile.Stratton ? 0
                : mountain == MountainProfile.WhistlerBlackcomb ? 2 : 1;
            _layoutChoice = Game != null && Game.Layout == ResortLayoutMode.FullMountain ? 1 : 0;
            _tutorialOpen = false;
            _tutorialStep = 0;
            _tutorialResumePaused = false;
            _tab = 0;
            _scroll = Vector2.zero;
            SkiMode = false;
            _briefingCollapsed = false;
            _goalsCollapsed = false;
            LoadPresentationPreferences();
        }

        private void LoadPresentationPreferences()
        {
            _hudScale = Mathf.Clamp(PlayerPrefs.GetFloat("GlacierRidge.HudScale", 1f), 0.82f, 1.28f);
            _highContrast = PlayerPrefs.GetInt("GlacierRidge.HudContrast", 0) != 0;
            _showMountainReadout = PlayerPrefs.GetInt("GlacierRidge.MountainReadout", 1) != 0;
            _showCameraControls = PlayerPrefs.GetInt("GlacierRidge.CameraControls", 1) != 0;
        }

        private void SaveHudPreference(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }

        private void SaveHudPreference(string key, bool value)
        {
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void EnsureStyles()
        {
            if (_stylesReady && _styleWidth == Screen.width && _styleHeight == Screen.height &&
                Mathf.Abs(_styleHudScale - _hudScale) < 0.01f && _styleContrast == _highContrast)
                return;
            _stylesReady = false;

            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = SolidTexture(new Color(0.025f, 0.055f, 0.085f, 0.985f));
            _panelStyle.border = new RectOffset(4, 4, 4, 4);

            // Preserve readable text at compact window sizes; the user's scale preference remains in control.
            float uiScale = Mathf.Clamp(Mathf.Min(Screen.height / 900f, Screen.width / 1120f) * _hudScale, 0.86f, 1.28f);
            _h1 = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30f * uiScale), fontStyle = FontStyle.Bold, richText = true };
            _h1.normal.textColor = new Color(1f, 0.96f, 0.84f);
            _h2 = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(21f * uiScale), fontStyle = FontStyle.Bold, richText = true };
            _h2.normal.textColor = new Color(1f, 0.72f, 0.28f);
            _label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(17f * uiScale), richText = true, wordWrap = false };
            _label.normal.textColor = _highContrast ? new Color(0.96f, 0.98f, 1f) : new Color(0.82f, 0.86f, 0.92f);
            _wrap = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(16f * uiScale), richText = true, wordWrap = true };
            _wrap.normal.textColor = _highContrast ? Color.white : new Color(0.87f, 0.9f, 0.95f);
            _small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(14f * uiScale), richText = true };
            _small.normal.textColor = _highContrast ? new Color(0.9f, 0.94f, 1f) : new Color(0.76f, 0.82f, 0.9f);
            _techNodeTitle = new GUIStyle(_label) { wordWrap = true, clipping = TextClipping.Clip };
            _techNodeBlurb = new GUIStyle(_small) { fontSize = Mathf.RoundToInt(11f * uiScale), wordWrap = true, clipping = TextClipping.Clip };
            _centerLabel = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(14f * uiScale), alignment = TextAnchor.MiddleCenter, richText = true };
            _centerLabel.normal.textColor = new Color(0.8f, 0.85f, 0.92f);
            _value = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(21f * uiScale), fontStyle = FontStyle.Bold, richText = true };
            _value.normal.textColor = Color.white;

            _metricLabel = new GUIStyle(_small) { fontSize = Mathf.RoundToInt(13f * uiScale), fontStyle = FontStyle.Bold };

            _button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(16f * uiScale), richText = true, fontStyle = FontStyle.Bold };
            _button.normal.background = SolidTexture(new Color(0.18f, 0.25f, 0.34f));
            _button.hover.background = SolidTexture(new Color(0.25f, 0.35f, 0.47f));
            _button.active.background = SolidTexture(new Color(0.32f, 0.45f, 0.6f));
            _button.focused.background = SolidTexture(new Color(0.28f, 0.4f, 0.52f));
            _button.onNormal.background = SolidTexture(new Color(0.49f, 0.32f, 0.15f));
            _button.onHover.background = SolidTexture(new Color(0.65f, 0.44f, 0.19f));
            _button.normal.textColor = new Color(0.92f, 0.95f, 0.99f);
            _button.hover.textColor = Color.white;
            _button.active.textColor = Color.white;
            _button.focused.textColor = Color.white;
            _button.border = new RectOffset(2, 2, 2, 2);

            _smallButton = new GUIStyle(_button) { fontSize = Mathf.RoundToInt(13f * uiScale), padding = new RectOffset(8, 8, 5, 5) };

            _tabButton = new GUIStyle(_button) { fontSize = Mathf.RoundToInt(13f * uiScale), fontStyle = FontStyle.Bold };
            _tabButton.normal.background = SolidTexture(new Color(0.12f, 0.16f, 0.22f));
            _tabButton.normal.textColor = new Color(0.65f, 0.72f, 0.8f);
            _tabActive = new GUIStyle(_tabButton);
            _tabActive.normal.background = SolidTexture(new Color(0.95f, 0.62f, 0.2f));
            _tabActive.normal.textColor = new Color(0.08f, 0.09f, 0.11f);
            _tabActive.hover.background = SolidTexture(new Color(1f, 0.72f, 0.34f));
            _tabActive.focused.background = SolidTexture(new Color(1f, 0.78f, 0.43f));

            _card = new GUIStyle(GUI.skin.box);
            _card.normal.background = SolidTexture(_highContrast ? new Color(0.07f, 0.095f, 0.13f, 0.99f) : new Color(0.12f, 0.15f, 0.2f, 0.92f));
            _card.padding = new RectOffset(8, 8, 6, 6);
            _card.margin = new RectOffset(0, 0, 4, 4);

            _textField = new GUIStyle(GUI.skin.textField) { fontSize = 16 };
            _textField.normal.background = SolidTexture(new Color(0.06f, 0.08f, 0.11f));
            _textField.normal.textColor = new Color(0.95f, 0.97f, 1f);
            _textField.focused.background = SolidTexture(new Color(0.1f, 0.14f, 0.2f));
            _textField.focused.textColor = Color.white;

            _tooltipStyle = new GUIStyle(_wrap);
            _tooltipStyle.padding = new RectOffset(9, 9, 6, 6);
            _tooltipStyle.normal.textColor = Color.white;

            GUI.skin.verticalScrollbar.normal.background = SolidTexture(new Color(0.05f, 0.07f, 0.1f));
            GUI.skin.verticalScrollbarThumb.normal.background = SolidTexture(new Color(0.28f, 0.36f, 0.46f));
            GUI.skin.verticalScrollbarThumb.hover.background = SolidTexture(new Color(0.38f, 0.48f, 0.6f));
            GUI.skin.verticalScrollbarThumb.active.background = SolidTexture(new Color(0.48f, 0.6f, 0.74f));

            _stylesReady = true;
            _styleWidth = Screen.width;
            _styleHeight = Screen.height;
            _styleHudScale = _hudScale;
            _styleContrast = _highContrast;
        }

        private static Texture2D SolidTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply(false, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            return texture;
        }

        private void DrawLegacyOnGUI()
        {
            if (Game == null || Game.Sim == null)
                return;

            EnsureStyles();
            LegacyUpdateInteractionFlags();

            if (Game.MenuOpen)
            {
                DrawLoadingScreen();
                return;
            }

            if (_tutorialOpen)
            {
                DrawTutorial();
                return;
            }

            DrawTopBar();

            if (SkiMode)
            {
                DrawSkiOverlay();
            }
            else
            {
                GUI.Box(_panel, GUIContent.none, _panelStyle);
                GUILayout.BeginArea(new Rect(_panel.x + 8f, _panel.y + 8f, _panel.width - 16f, _panel.height - 16f));
                DrawTabs();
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
                // On narrow windows, the resort panel owns the side of the screen; don't stack another card over it.
                if (_showMountainReadout && Screen.width >= 760f) DrawMountainReadout();
                if (_showCameraControls && Screen.width >= 520f) DrawCameraControls();
                DrawBuildBanner();
            }

            DrawToast();
            DrawSeasonEnd();
            DrawTooltip();
        }

        private void DrawTooltip()
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(GUI.tooltip))
                return;
            float width = Mathf.Min(320f, Screen.width - 24f);
            float height = Mathf.Clamp(_tooltipStyle.CalcHeight(new GUIContent(GUI.tooltip), width - 18f) + 4f, 30f, 112f);
            Vector2 mouse = GuiMousePosition();
            float x = Mathf.Clamp(mouse.x + 14f, 12f, Screen.width - width - 12f);
            float y = mouse.y + height + 18f > Screen.height ? mouse.y - height - 12f : mouse.y + 14f;
            y = Mathf.Clamp(y, 12f, Screen.height - height - 12f);
            Rect rect = new Rect(x, y, width, height);
            DrawRetroPanel(rect, new Color(0.035f, 0.055f, 0.08f, 0.98f));
            GUI.Label(new Rect(rect.x + 3f, rect.y + 2f, rect.width - 6f, rect.height - 4f), GUI.tooltip, _tooltipStyle);
        }

        public bool LegacyIsPointerOverUiAt(Vector2 screenPosition)
        {
            Vector2 mouse = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            float panelWidth = Mathf.Min(Screen.width - 24f, Mathf.Clamp(Screen.width * 0.36f, 320f, 470f));
            Rect panel = new Rect(14f, 140f, panelWidth, Mathf.Max(90f, Screen.height - 154f));
            Rect topBar = new Rect(0f, 0f, Screen.width, 96f);
            Rect calendar = new Rect(0f, 96f, Screen.width, 42f);
            Rect camera = new Rect(Screen.width - 184f, Screen.height - 104f, 170f, 86f);
            Rect toast = new Rect(12f, Screen.height - 74f, Mathf.Min(620f, Screen.width - 24f), 60f);
            bool over = topBar.Contains(mouse) || calendar.Contains(mouse);
            if (Game.MenuOpen)
                return true;
            if (!SkiMode)
                over |= panel.Contains(mouse);
            if (!SkiMode && _showCameraControls && Screen.width >= 520f)
                over |= camera.Contains(mouse);
            if (Game.StatusVisible)
                over |= toast.Contains(mouse);
            if (Game.Sim.Bankruptcy || Game.Sim.SeasonReviewPending)
                over |= _seasonCard.Contains(mouse);
            if (Game.Sim.SeasonReviewPending)
                over |= SeasonReviewRect().Contains(mouse);
            if (!SkiMode && Game.Tool != BuildTool.None)
                over |= new Rect(0f, Screen.height - 124f, Screen.width, 124f).Contains(mouse);
            return over;
        }

        private void LegacyUpdateInteractionFlags()
        {
            if (_tutorialOpen)
            {
                PointerOverUi = true;
                IsTyping = false;
                return;
            }
            Vector2 mouse = GuiMousePosition();
            _panel.x = 14f;
            _panel.y = 140f;
            _panel.width = Mathf.Min(Screen.width - 24f, Mathf.Clamp(Screen.width * 0.36f, 320f, 470f));
            _panel.height = Mathf.Max(90f, Screen.height - 154f);
            _topBar.width = Screen.width;
            _topBar.height = 96f;
            _calendarHud = new Rect(0f, 96f, Screen.width, 42f);
            _cameraControls = new Rect(Screen.width - 184f, Screen.height - 104f, 170f, 86f);
            _toast = new Rect(12f, Screen.height - 74f, Mathf.Min(620f, Screen.width - 24f), 60f);
            float seasonCardWidth = Mathf.Min(460f, Screen.width - 24f);
            float seasonCardHeight = Mathf.Min(168f, Screen.height - 24f);
            _seasonCard = new Rect((Screen.width - seasonCardWidth) * 0.5f,
                Mathf.Clamp(Screen.height * 0.42f, 12f, Screen.height - seasonCardHeight - 12f), seasonCardWidth, seasonCardHeight);
            bool over = _topBar.Contains(mouse) || _calendarHud.Contains(mouse);
            if (Game.MenuOpen)
                over = true;
            if (!SkiMode)
                over |= _panel.Contains(mouse);
            if (!SkiMode && _showCameraControls && Screen.width >= 520f)
                over |= _cameraControls.Contains(mouse);
            if (Game.StatusVisible)
                over |= _toast.Contains(mouse);
            if (Game.Sim.Bankruptcy || Game.Sim.SeasonReviewPending)
                over |= _seasonCard.Contains(mouse);
            if (Game.Sim.SeasonReviewPending)
                over |= SeasonReviewRect().Contains(mouse);
            if (!SkiMode && Game.Tool != BuildTool.None)
                over |= new Rect(0f, Screen.height - 124f, Screen.width, 124f).Contains(mouse);
            PointerOverUi = over;
            string focus = GUI.GetNameOfFocusedControl();
            IsTyping = !string.IsNullOrEmpty(focus);
        }

        private void DrawLoadingScreen()
        {
            GUI.color = new Color(0.015f, 0.035f, 0.065f, 0.82f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.12f, 0.3f, 0.43f, 0.22f);
            GUI.DrawTexture(new Rect(0f, Screen.height * 0.55f, Screen.width, Screen.height * 0.45f), Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.62f, 0.22f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float contentWidth = Mathf.Min(1080f, Screen.width - 48f);
            float left = (Screen.width - contentWidth) * 0.5f;
            GUI.Label(new Rect(left, Screen.height * 0.095f, contentWidth, 52f), "GLACIER RIDGE", _h1);
            GUI.Label(new Rect(left, Screen.height * 0.095f + 48f, contentWidth, 24f),
                "ALPINE RESORT  /  SKI SEASON MANAGEMENT", _small);
            GUI.Label(new Rect(left, Screen.height * 0.095f + 88f, contentWidth, 28f), "CHOOSE YOUR MOUNTAIN", _h2);

            float choiceY = Screen.height * 0.095f + 120f;
            float choiceWidth = Mathf.Min(280f, (contentWidth - 24f) / 3f);
            MountainProfile selected = _mountainChoice == 0 ? MountainProfile.Stratton
                : _mountainChoice == 2 ? MountainProfile.WhistlerBlackcomb : MountainProfile.DenverFrontRange;
            DrawMountainChoice(new Rect(left, choiceY, choiceWidth, 54f), "STRATTON  /  VERMONT",
                "Stratton DEM · 2,000 ft vertical", selected == MountainProfile.Stratton, 0);
            DrawMountainChoice(new Rect(left + choiceWidth + 12f, choiceY, choiceWidth, 54f), "WHISTLER  /  BC",
                "Whistler + Blackcomb · two peaks", selected == MountainProfile.WhistlerBlackcomb, 2);
            DrawMountainChoice(new Rect(left + (choiceWidth + 12f) * 2f, choiceY, choiceWidth, 54f), "DENVER  /  FRONT RANGE",
                "High plains · Rocky Mountain foothills", selected == MountainProfile.DenverFrontRange, 1);

            float layoutY = choiceY + 66f;
            DrawLayoutChoice(new Rect(left, layoutY, contentWidth, 42f),
                "STARTER  /  ONE LIFT + TWO TRAILS", "FULL MOUNTAIN  /  REAL LIFT + TRAIL NETWORK");

            float cardsY = choiceY + 124f;
            float gap = 14f;
            float cardWidth = (contentWidth - gap * 2f) / 3f;
            float cardHeight = Mathf.Min(236f, Screen.height - cardsY - 74f);
            for (int i = 0; i < SaveSlotStore.SlotCount; i++)
            {
                Rect card = new Rect(left + i * (cardWidth + gap), cardsY, cardWidth, cardHeight);
                DrawRetroPanel(card, new Color(0.045f, 0.075f, 0.11f, 0.97f));
                ResortSlotData data = SaveSlotStore.Load(i);
                string slotLoadError = SaveSlotStore.LastLoadError;
                GUI.Label(new Rect(card.x + 18f, card.y + 14f, card.width - 36f, 28f), "SAVE SLOT  0" + (i + 1), _h2);
                GUI.color = new Color(0.95f, 0.62f, 0.22f);
                GUI.DrawTexture(new Rect(card.x + 18f, card.y + 48f, card.width - 36f, 2f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                if (data == null || data.Simulation == null)
                {
                    if (string.IsNullOrEmpty(slotLoadError))
                    {
                        GUI.Label(new Rect(card.x + 18f, card.y + 66f, card.width - 36f, 26f), "EMPTY SLOT", _label);
                        GUI.Label(new Rect(card.x + 18f, card.y + 96f, card.width - 36f, 44f), "Start a new resort here.", _wrap);
                    }
                    else
                    {
                        GUI.Label(new Rect(card.x + 18f, card.y + 66f, card.width - 36f, 24f), "SAVE NEEDS ATTENTION", _label);
                        GUI.Label(new Rect(card.x + 18f, card.y + 94f, card.width - 36f, 58f), slotLoadError, _wrap);
                    }
                }
                else
                {
                    GUI.Label(new Rect(card.x + 18f, card.y + 64f, card.width - 36f, 22f),
                        string.IsNullOrEmpty(data.ResortName) ? "GLACIER RIDGE" : data.ResortName.ToUpper(), _label);
                    GUI.Label(new Rect(card.x + 18f, card.y + 91f, card.width - 36f, 54f),
                        data.HoursPlayed.ToString("0.0") + " HOURS PLAYED\n" + data.SeasonsCompleted + " SEASONS  ·  DAY " + data.Day, _wrap);
                    GUI.Label(new Rect(card.x + 18f, card.y + 149f, card.width - 36f, 18f),
                        MountainLabel(data.Mountain) + "  ·  " + MountainNetwork.LayoutName(data.Layout), _small);
                }

                float buttonY = card.yMax - 54f;
                if (data != null && data.Simulation != null)
                {
                    if (GUI.Button(new Rect(card.x + 14f, buttonY, card.width * 0.46f, 38f), "CONTINUE", _button))
                        Game.ContinueSlot(i);
                    if (GUI.Button(new Rect(card.x + card.width * 0.51f, buttonY, card.width * 0.45f - 14f, 38f), "NEW / REPLACE", _smallButton))
                        Game.BeginNewSlot(i, selected, SelectedLayout);
                }
                else if (GUI.Button(new Rect(card.x + 14f, buttonY, card.width - 28f, 38f),
                    string.IsNullOrEmpty(slotLoadError) ? "CREATE NEW RESORT" : "REPLACE DAMAGED SAVE", _button))
                {
                    Game.BeginNewSlot(i, selected, SelectedLayout);
                }
            }

            GUI.Label(new Rect(left, Screen.height - 34f, contentWidth, 20f),
                "WASD PAN  ·  SHIFT FAST PAN  ·  MOUSE WHEEL OR +/- ZOOM  ·  RIGHT MOUSE ORBIT", _small);

            if (Game.SlotTransitionInProgress || !string.IsNullOrEmpty(Game.SlotTransitionMessage))
            {
                Rect loading = new Rect((Screen.width - 350f) * 0.5f, Screen.height - 92f, 350f, 42f);
                DrawRetroPanel(loading, new Color(0.035f, 0.065f, 0.095f, 0.98f));
                GUI.Label(new Rect(loading.x + 12f, loading.y + 11f, loading.width - 24f, 20f),
                    Game.SlotTransitionMessage, _centerLabel);
            }
        }

        private void DrawMountainChoice(Rect rect, string title, string subtitle, bool selected, int index)
        {
            GUI.color = selected ? new Color(0.21f, 0.34f, 0.42f, 0.98f) : new Color(0.07f, 0.11f, 0.16f, 0.94f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = selected ? new Color(0.95f, 0.62f, 0.22f) : new Color(0.28f, 0.39f, 0.48f);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 3f, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 12f, rect.y + 6f, rect.width - 20f, 19f), title, _label);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 27f, rect.width - 20f, 17f), subtitle, _small);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                _mountainChoice = index;
        }

        private ResortLayoutMode SelectedLayout
        {
            get { return _layoutChoice == 1 ? ResortLayoutMode.FullMountain : ResortLayoutMode.Starter; }
        }

        private void DrawLayoutChoice(Rect rect, string starter, string full)
        {
            GUI.Label(new Rect(rect.x, rect.y - 2f, rect.width, 18f), "DAY-ONE LAYOUT", _metricLabel);
            float buttonY = rect.y + 17f;
            float width = (rect.width - 12f) * 0.5f;
            DrawLayoutButton(new Rect(rect.x, buttonY, width, 30f), starter, 0);
            DrawLayoutButton(new Rect(rect.x + width + 12f, buttonY, width, 30f), full, 1);
        }

        private void DrawLayoutButton(Rect rect, string label, int index)
        {
            bool selected = _layoutChoice == index;
            GUI.color = selected ? new Color(0.21f, 0.34f, 0.42f, 0.98f) : new Color(0.07f, 0.11f, 0.16f, 0.94f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 10f, rect.y + 7f, rect.width - 20f, 18f), label, _small);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                _layoutChoice = index;
        }

        private static string MountainLabel(MountainProfile profile)
        {
            switch (profile)
            {
                case MountainProfile.WhistlerBlackcomb: return "WHISTLER BLACKCOMB, BC";
                case MountainProfile.DenverFrontRange: return "DENVER FRONT RANGE";
                default: return "STRATTON, VT";
            }
        }

        /// <summary>Shows the short first-run basics once per machine.</summary>
        public void ShowTutorial()
        {
            if (Game == null || Game.MenuOpen || PlayerPrefs.GetInt(TutorialSeenKey, 0) != 0)
                return;
            _tutorialResumePaused = Game.Paused;
            _tutorialOpen = true;
            _tutorialStep = 0;
            Game.Paused = true;
        }

        private void DrawTutorial()
        {
            GUI.color = new Color(0.008f, 0.02f, 0.035f, 0.76f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = Mathf.Min(660f, Screen.width - 28f);
            float height = Mathf.Min(392f, Screen.height - 28f);
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            DrawRetroPanel(panel, new Color(0.025f, 0.055f, 0.085f, 0.99f));

            float pad = 24f;
            GUI.Label(new Rect(panel.x + pad, panel.y + 18f, panel.width - pad * 2f, 24f),
                "MOUNTAIN BASICS   /   " + (_tutorialStep + 1) + " OF " + TutorialTitles.Length, _metricLabel);
            GUI.Label(new Rect(panel.x + pad, panel.y + 46f, panel.width - pad * 2f, 34f),
                TutorialTitles[_tutorialStep], _h2);
            GUI.color = new Color(0.95f, 0.62f, 0.22f);
            GUI.DrawTexture(new Rect(panel.x + pad, panel.y + 86f, panel.width - pad * 2f, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + pad, panel.y + 102f, panel.width - pad * 2f, 190f),
                TutorialBodies[_tutorialStep], _wrap);

            float buttonY = panel.yMax - 58f;
            if (GUI.Button(new Rect(panel.x + pad, buttonY, 92f, 38f), "SKIP", _smallButton))
                CloseTutorial();
            if (_tutorialStep > 0 && GUI.Button(new Rect(panel.xMax - pad - 220f, buttonY, 100f, 38f), "BACK", _smallButton))
                _tutorialStep--;
            string next = _tutorialStep >= TutorialTitles.Length - 1 ? "FINISH" : "NEXT";
            if (GUI.Button(new Rect(panel.xMax - pad - 108f, buttonY, 108f, 38f), next, _button))
            {
                if (_tutorialStep >= TutorialTitles.Length - 1)
                    CloseTutorial();
                else
                    _tutorialStep++;
            }
        }

        private void CloseTutorial()
        {
            _tutorialOpen = false;
            PlayerPrefs.SetInt(TutorialSeenKey, 1);
            PlayerPrefs.Save();
            if (Game != null && !Game.MenuOpen)
                Game.Paused = _tutorialResumePaused;
        }

        private void DrawCameraControls()
        {
            DrawRetroPanel(_cameraControls, new Color(0.045f, 0.075f, 0.11f, 0.94f));
            GUI.Label(new Rect(_cameraControls.x + 10f, _cameraControls.y + 7f, _cameraControls.width - 20f, 17f),
                "CAMERA  /  WASD PAN", _metricLabel);
            if (GUI.Button(new Rect(_cameraControls.x + 10f, _cameraControls.y + 30f, 43f, 32f), "−", _button))
                Game.Orbit.Zoom(1f);
            if (GUI.Button(new Rect(_cameraControls.x + 58f, _cameraControls.y + 30f, 43f, 32f), "+", _button))
                Game.Orbit.Zoom(-1f);
            if (GUI.Button(new Rect(_cameraControls.x + 106f, _cameraControls.y + 30f, 52f, 32f), "RESET", _smallButton))
                Game.Orbit.FocusOn(AlpineTerrain.ActiveProfile == MountainProfile.Stratton
                    ? new Vector3(-150f, 105f, -80f)
                    : AlpineTerrain.ActiveProfile == MountainProfile.WhistlerBlackcomb
                        ? new Vector3(170f, 105f, -100f) : new Vector3(-210f, 440f, -335f),
                    AlpineTerrain.ActiveProfile == MountainProfile.Stratton ? 320f
                        : AlpineTerrain.ActiveProfile == MountainProfile.WhistlerBlackcomb ? 650f : 390f);
        }

        private void DrawSeasonEnd()
        {
            if (Game.Sim.Bankruptcy)
            {
                DrawRetroPanel(_seasonCard, new Color(0.035f, 0.065f, 0.095f, 0.98f));
                GUI.Label(new Rect(_seasonCard.x + 20f, _seasonCard.y + 14f, _seasonCard.width - 40f, 26f), "RESORT CLOSED", _h2);
                GUI.Label(new Rect(_seasonCard.x + 20f, _seasonCard.y + 47f, _seasonCard.width - 40f, 36f),
                    "Net worth  " + LoanBook.FormatMoney(Game.Sim.NetWorth) + "    ·    " + LoanBook.FormatMoney(Game.Sim.Cash) + " cash", _label);
                return;
            }
            if (!Game.Sim.SeasonReviewPending)
                return;
            Rect review = SeasonReviewRect();
            DrawRetroPanel(review, new Color(0.025f, 0.055f, 0.085f, 0.985f));
            float pad = Mathf.Clamp(review.width * 0.045f, 12f, 24f);
            GUI.Label(new Rect(review.x + pad, review.y + 18f, review.width - pad * 2f, 32f), "THE SEASON RECAP", _h1);
            Rect reviewBody = new Rect(review.x + pad, review.y + 59f, review.width - pad * 2f, Mathf.Max(80f, review.height - 156f));
            float reviewContentHeight = Mathf.Max(reviewBody.height, _wrap.CalcHeight(new GUIContent(Game.Sim.LastSeasonReview), reviewBody.width - 18f));
            _seasonReviewScroll = GUI.BeginScrollView(reviewBody, _seasonReviewScroll,
                new Rect(0f, 0f, reviewBody.width - 4f, reviewContentHeight), false, reviewContentHeight > reviewBody.height);
            GUI.Label(new Rect(0f, 0f, reviewBody.width - 20f, reviewContentHeight), Game.Sim.LastSeasonReview, _wrap);
            GUI.EndScrollView();
            GUI.Label(new Rect(review.x + pad, review.y + review.height - 89f, review.width - pad * 2f, 28f),
                "Your next season brings a new resort challenge.", _small);
            if (GUI.Button(new Rect(review.x + pad, review.yMax - 56f, review.width - pad * 2f, 42f), "CONTINUE TO SEASON " + (Game.Sim.SeasonsCompleted + 1), _button))
                Game.BeginNextSeason();
        }

        private Rect SeasonReviewRect()
        {
            float width = Mathf.Min(540f, Screen.width - 24f);
            float height = Mathf.Min(500f, Screen.height - 24f);
            return new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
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
            GUI.color = new Color(0.035f, 0.055f, 0.085f, 0.98f);
            GUI.DrawTexture(_topBar, Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.62f, 0.22f, 1f);
            GUI.DrawTexture(new Rect(0f, _topBar.height - 4f, Screen.width, 4f), Texture2D.whiteTexture);
            GUI.color = new Color(0.35f, 0.72f, 0.86f, 0.8f);
            GUI.DrawTexture(new Rect(0f, _topBar.height - 1f, Screen.width, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (Screen.width < 920f)
            {
                DrawCompactTopBar();
                DrawCalendarStrip();
                return;
            }

            GUILayout.BeginArea(new Rect(18f, 8f, Screen.width - 36f, 80f));
            GUILayout.BeginHorizontal();
            float compactScale = Mathf.Clamp(Screen.width / 1420f, 0.68f, 1.08f);
            float brandWidth = Mathf.Clamp(Screen.width * 0.17f, 120f, 220f);
            GUILayout.BeginVertical(GUILayout.Width(brandWidth), GUILayout.Height(68f));
            GUILayout.Label("GLACIER RIDGE", _h1);
            GUILayout.Label("SEASON " + (Game.Sim.SeasonsCompleted + 1) + "  ·  " + Game.Sim.DateText, _small);
            GUILayout.EndVertical();

            float metricScale = compactScale;
            Stat("CASH", LoanBook.FormatMoney(Game.Sim.Cash), Game.Sim.Cash >= 0 ? new Color(0.56f, 0.96f, 0.7f) : new Color(1f, 0.4f, 0.34f), 108f * metricScale);
            if (Screen.width >= 880f)
                Stat("NET WORTH", LoanBook.FormatMoney(Game.Sim.NetWorth), new Color(1f, 0.83f, 0.43f), 116f * metricScale);
            if (Screen.width >= 1220f)
                Stat("DEBT", LoanBook.FormatMoney(Game.Sim.Loans.TotalDebt), new Color(0.97f, 0.63f, 0.48f), 98f * metricScale);
            Stat("GUESTS", Mathf.RoundToInt((float)Game.Sim.Last.Guests).ToString("N0"), new Color(0.62f, 0.86f, 1f), 88f * metricScale);
            if (Screen.width >= 960f)
                Stat("REPUTATION", Mathf.RoundToInt((float)Game.Sim.Reputation) + "/100", new Color(0.85f, 0.84f, 1f), 108f * metricScale);

            GUILayout.FlexibleSpace();

            GUILayout.BeginVertical(GUILayout.Width(Mathf.Clamp(Screen.width * 0.16f, 138f, 225f)));
            GUILayout.Label(Game.Paused ? "TIME // PAUSED" : "TIME // " + WeatherSystem.Describe(Game.Sim.CurrentWeather).ToUpper(), _small);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Game.Paused ? "▶" : "II", _smallButton, GUILayout.Width(34f), GUILayout.Height(22f)))
                Game.TogglePause();
            for (int i = 0; i < 4; i++)
            {
                float value = i == 0 ? 1f : i == 1 ? 2f : 4f;
                bool active = i == 3 ? Game.Paused : (!Game.Paused && Mathf.Approximately(Game.Speed, value));
                if (GUILayout.Button(i == 3 ? "0" : (i == 0 ? "1x" : i == 1 ? "2x" : "4x"), active ? _tabActive : _smallButton, GUILayout.Width(34f), GUILayout.Height(22f)))
                    Game.SetSpeed(i);
            }
            if (GUILayout.Button("DAY ▶", _smallButton, GUILayout.Width(58f), GUILayout.Height(22f)))
                Game.AdvanceDay();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            float snowPanelWidth = Mathf.Clamp(Screen.width * 0.12f, 102f, 154f);
            GUILayout.BeginVertical(GUILayout.Width(snowPanelWidth));
            GUILayout.Label("SNOW  " + Mathf.RoundToInt((float)Game.Sim.SnowpackCm) + " cm", _small);
            Rect bar = GUILayoutUtility.GetRect(Mathf.Max(84f, snowPanelWidth - 12f), 10f);
            float packRatio = Mathf.Clamp01((float)(Game.Sim.SnowpackCm / 320.0));
            Color packColor = Game.Sim.SnowpackCm < ResortSim.SeasonCloseSnowpackCm * 2.0
                ? new Color(1f, 0.52f, 0.32f) : new Color(0.55f, 0.84f, 1f);
            DrawBar(bar, packRatio, packColor, new Color(0.18f, 0.22f, 0.28f));
            GUILayout.Label(Game.Sim.SeasonReviewPending ? "YEAR-END REVIEW READY" : Game.Sim.SeasonComplete ? "WINTER CLOSED · LOW SNOW"
                : Game.Paused ? "SIMULATION PAUSED" : "SEASON ENDS <25 cm", _small);
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            DrawCalendarStrip();
        }

        private void DrawCompactTopBar()
        {
            ResortSim sim = Game.Sim;
            if (Screen.width < 520f)
            {
                GUI.Label(new Rect(14f, 4f, Screen.width - 28f, 24f), "GLACIER RIDGE", _h2);
                GUI.Label(new Rect(14f, 26f, Screen.width - 28f, 18f),
                    "SEASON " + (sim.SeasonsCompleted + 1) + "  ·  " + WeatherSystem.Describe(sim.CurrentWeather).ToUpper(), _small);
                float buttonY = 45f;
                float gap = 4f;
                float buttonWidth = Mathf.Max(42f, (Screen.width - 28f - gap * 4f) / 5f);
                string[] controls = { Game.Paused ? "▶" : "Ⅱ", "1×", "2×", "4×", "DAY ▶" };
                for (int i = 0; i < controls.Length; i++)
                {
                    Rect button = new Rect(14f + i * (buttonWidth + gap), buttonY, buttonWidth, 24f);
                    bool active = i == 0 ? Game.Paused : i == 1 ? !Game.Paused && Mathf.Approximately(Game.Speed, 1f)
                        : i == 2 ? !Game.Paused && Mathf.Approximately(Game.Speed, 2f)
                        : i == 3 ? !Game.Paused && Mathf.Approximately(Game.Speed, 4f) : false;
                    if (GUI.Button(button, controls[i], active ? _tabActive : _smallButton))
                    {
                        if (i == 0) Game.TogglePause();
                        else if (i < 4) Game.SetSpeed(i - 1);
                        else Game.AdvanceDay();
                    }
                }
                DrawCompactMetric(new Rect(14f, 73f, (Screen.width - 40f) / 3f, 19f), "CASH", LoanBook.FormatMoney(sim.Cash), sim.Cash >= 0 ? new Color(0.56f, 0.96f, 0.7f) : new Color(1f, 0.4f, 0.34f));
                DrawCompactMetric(new Rect(20f + (Screen.width - 40f) / 3f, 73f, (Screen.width - 40f) / 3f, 19f), "GUESTS", Mathf.RoundToInt((float)sim.Last.Guests).ToString("N0"), new Color(0.62f, 0.86f, 1f));
                DrawCompactMetric(new Rect(26f + 2f * (Screen.width - 40f) / 3f, 73f, (Screen.width - 40f) / 3f, 19f), "SNOW", Mathf.RoundToInt((float)sim.SnowpackCm) + " cm", new Color(0.72f, 0.88f, 1f));
                return;
            }

            GUI.Label(new Rect(16f, 4f, Mathf.Max(150f, Screen.width - 254f), 31f), "GLACIER RIDGE", _h1);
            GUI.Label(new Rect(18f, 34f, Mathf.Max(150f, Screen.width - 254f), 18f),
                "SEASON " + (sim.SeasonsCompleted + 1) + "  ·  " + sim.SeasonName, _small);
            string[] compactControls = { Game.Paused ? "▶" : "Ⅱ", "1×", "2×", "4×", "DAY ▶" };
            float compactWidth = 34f;
            float compactGap = 4f;
            float controlsWidth = compactWidth * 4f + 58f + compactGap * 4f;
            float controlsX = Screen.width - controlsWidth - 14f;
            for (int i = 0; i < compactControls.Length; i++)
            {
                float width = i == 4 ? 58f : compactWidth;
                Rect button = new Rect(controlsX, 12f, width, 26f);
                bool active = i == 0 ? Game.Paused : i == 1 ? !Game.Paused && Mathf.Approximately(Game.Speed, 1f)
                    : i == 2 ? !Game.Paused && Mathf.Approximately(Game.Speed, 2f)
                    : i == 3 ? !Game.Paused && Mathf.Approximately(Game.Speed, 4f) : false;
                if (GUI.Button(button, compactControls[i], active ? _tabActive : _smallButton))
                {
                    if (i == 0) Game.TogglePause();
                    else if (i < 4) Game.SetSpeed(i - 1);
                    else Game.AdvanceDay();
                }
                controlsX += width + compactGap;
            }
            float metricsY = 59f;
            float metricWidth = (Screen.width - 40f) / 3f;
            DrawCompactMetric(new Rect(16f, metricsY, metricWidth, 28f), "CASH", LoanBook.FormatMoney(sim.Cash), sim.Cash >= 0 ? new Color(0.56f, 0.96f, 0.7f) : new Color(1f, 0.4f, 0.34f));
            DrawCompactMetric(new Rect(20f + metricWidth, metricsY, metricWidth, 28f), "GUESTS", Mathf.RoundToInt((float)sim.Last.Guests).ToString("N0"), new Color(0.62f, 0.86f, 1f));
            DrawCompactMetric(new Rect(24f + metricWidth * 2f, metricsY, metricWidth, 28f), "SNOW", Mathf.RoundToInt((float)sim.SnowpackCm) + " cm", new Color(0.72f, 0.88f, 1f));
        }

        private void DrawCompactMetric(Rect rect, string title, string value, Color color)
        {
            GUI.color = new Color(0.09f, 0.15f, 0.21f, 0.96f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
            GUI.Label(new Rect(rect.x + 5f, rect.y, rect.width - 10f, rect.height), title + "  " + value, _metricLabel);
            GUI.color = Color.white;
        }

        private void DrawCalendarStrip()
        {
            Rect strip = new Rect(0f, 96f, Screen.width, 42f);
            GUI.color = new Color(0.035f, 0.075f, 0.11f, 0.995f);
            GUI.DrawTexture(strip, Texture2D.whiteTexture);
            GUI.color = new Color(0.35f, 0.78f, 0.92f, 0.85f);
            GUI.DrawTexture(new Rect(0f, strip.y, Screen.width, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            ResortSim calendar = Game.Sim;
            bool narrowHud = Screen.width < 640f;
            float yearWidth = narrowHud ? 112f : 150f;
            GUI.Label(new Rect(14f, 101f, yearWidth, 29f), (narrowHud ? "Y" : "YEAR ") + calendar.CalendarYear + " · " + calendar.SeasonName, narrowHud ? _small : _h2);
            float dateX = narrowHud ? 120f : 174f;
            float buttonWidth = Screen.width < 500f ? 104f : Screen.width < 700f ? 112f : 132f;
            float buttonX = Screen.width - buttonWidth - 12f;
            bool showSeasonTimeline = Screen.width >= 860f;
            float phaseWidth = showSeasonTimeline ? Mathf.Clamp(Screen.width * 0.22f, 190f, 300f) : 0f;
            float phaseX = showSeasonTimeline ? buttonX - phaseWidth - 14f : buttonX;
            float dateWidth = Mathf.Max(44f, phaseX - dateX - 14f);
            string calendarText = Screen.width < 500f
                ? "D" + calendar.DayOfYear.ToString("000") + "/365"
                : Screen.width < 860f
                    ? calendar.DateText + "  ·  DAY " + calendar.DayOfYear.ToString("000")
                    : calendar.DateText + "  ·  DAY " + calendar.DayOfYear.ToString("000") + "/365  ·  WEEK " + calendar.WeekOfYear.ToString("00");
            GUI.Label(new Rect(dateX, 102f, dateWidth, 26f), calendarText, Screen.width < 500f ? _small : _label);
            if (showSeasonTimeline)
            {
                float phase = ((calendar.Month == 12 || calendar.Month <= 2) ? 0 : calendar.Month <= 5 ? 1 : calendar.Month <= 8 ? 2 : 3);
                float segmentWidth = phaseWidth / 4f;
                string[] seasonNames = segmentWidth >= 62f
                    ? new[] { "WINTER", "SPRING", "SUMMER", "AUTUMN" }
                    : new[] { "WIN", "SPR", "SUM", "AUT" };
                for (int i = 0; i < 4; i++)
                {
                    Rect segment = new Rect(phaseX + i * segmentWidth, 106f, segmentWidth - 3f, 23f);
                    GUI.color = i == phase ? new Color(0.94f, 0.65f, 0.24f) : new Color(0.16f, 0.23f, 0.29f);
                    GUI.DrawTexture(segment, Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.Label(segment, seasonNames[i], _metricLabel);
                }
            }
            GUI.enabled = !calendar.SeasonComplete && !calendar.SeasonReviewPending && !calendar.Bankruptcy;
            string closeLabel = Screen.width < 620f ? "CLOSE SEASON" : "CLOSE WINTER";
            if (GUI.Button(new Rect(buttonX, 101f, buttonWidth, 30f),
                new GUIContent(closeLabel, "End operations now and review the season results. Start the next season from the recap."), _smallButton))
                Game.CloseSeasonImmediately();
            GUI.enabled = true;
        }

        private void Stat(string label, string value, Color color, float width)
        {
            GUILayout.BeginVertical(GUILayout.Width(width), GUILayout.Height(58f));
            Rect tile = GUILayoutUtility.GetRect(width - 6f, 56f);
            GUI.color = new Color(0.09f, 0.15f, 0.21f, 0.96f);
            GUI.DrawTexture(tile, Texture2D.whiteTexture);
            GUI.color = new Color(0.3f, 0.75f, 0.85f, 0.7f);
            GUI.DrawTexture(new Rect(tile.x, tile.y, 2f, tile.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(tile.x + 9f, tile.y + 4f, tile.width - 15f, 20f), label, _metricLabel);
            GUI.contentColor = color;
            GUI.Label(new Rect(tile.x + 9f, tile.y + 23f, tile.width - 15f, 30f), value, _value);
            GUI.contentColor = Color.white;
            GUILayout.EndVertical();
        }

        private void DrawFirstSeasonBriefing(ResortSim sim)
        {
            bool fullMountain = Game != null && Game.Layout == ResortLayoutMode.FullMountain;
            double liveCapacity = ResortAnalysis.CurrentDailyCapacity(sim);
            GUILayout.BeginVertical(_card);
            GUILayout.BeginHorizontal();
            GUILayout.Label(fullMountain ? "FULL-MOUNTAIN BRIEFING" : "FIRST-SEASON FIELD GUIDE", _h2);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(_briefingCollapsed ? "+" : "−", _smallButton, GUILayout.Width(34f), GUILayout.Height(24f)))
                _briefingCollapsed = !_briefingCollapsed;
            GUILayout.EndHorizontal();
            if (!_briefingCollapsed)
            {
                if (fullMountain)
                {
                    GUILayout.Label("The whole named network is open and staffed. Learn the mountain, watch the surface mix, then ski it yourself.", _wrap);
                    GUILayout.Label("✓ Service: " + sim.Lifts.Count + " lifts and " + sim.Runs.Count + " named pistes", _small);
                    GUILayout.Label((liveCapacity > 0.0 && sim.LastDemand <= liveCapacity ? "✓" : "○") + " Flow: keep lift seats close to guest demand", _small);
                    GUILayout.Label("○ Growth: add terrain or upgrade a lift where demand outruns capacity", _small);
                    GUILayout.Label((sim.Reputation >= 65.0 ? "✓" : "○") + " Experience: build reputation to 65", _small);
                    GUILayout.Label("Piste Map shows snow depth and grooming. Surface labels show powder, groomed, packed and ice.", _small);
                    GUILayout.Space(3f);
                    GUILayout.Label("FULL MOUNTAIN  ·  WORKING CAPITAL " + LoanBook.FormatMoney(sim.Cash), _label);
                    GUILayout.Label("Explore the named network and make the opening winter profitable.", _small);
                }
                else
                {
                    GUILayout.Label("Your opening chair and two pistes are ready. Check the daily report, then invest where it identifies a bottleneck.", _wrap);
                    GUILayout.Label((sim.SkiableRuns >= 2 ? "✓" : "○") + " Service: open lift-served terrain", _small);
                    GUILayout.Label((liveCapacity > 0.0 && sim.LastDemand <= liveCapacity ? "✓" : "○") + " Flow: keep lift seats close to guest demand", _small);
                    GUILayout.Label((sim.Runs.Count >= 3 && sim.SkiableRuns >= 3 ? "✓" : "○") + " Growth: add a trail that your lift can serve", _small);
                    GUILayout.Label((sim.Reputation >= 65.0 ? "✓" : "○") + " Experience: build reputation to 65", _small);
                    GUILayout.Label("Piste Map shows snow depth and auto-grooming. An unserved trail earns no guest visits.", _small);
                    GUILayout.Space(3f);
                    GUILayout.Label("OPENING WINTER  ·  $50K AT YEAR END", _label);
                    GUILayout.Label(sim.CurrentChallengeGoal, _small);
                    GUILayout.Label(sim.CurrentChallengeAdvice, _small);
                    GUILayout.Label("Progress " + Mathf.RoundToInt((float)(sim.ChallengeProgress * 100.0)) + "%" +
                        (sim.Last.Day > 0 ? " · today " + (sim.Last.ChallengeProgressChange >= 0.0 ? "+" : "") + Mathf.RoundToInt((float)(sim.Last.ChallengeProgressChange * 100.0)) + " pts" : ""), _small);
                    Rect firstGoal = GUILayoutUtility.GetRect(_panel.width - 64f, 8f);
                    DrawBar(firstGoal, (float)sim.ChallengeProgress, sim.CurrentChallengeComplete ? new Color(0.42f, 0.88f, 0.6f) : new Color(0.96f, 0.66f, 0.25f), new Color(0.16f, 0.2f, 0.26f));
                }
            }
            GUILayout.EndVertical();
        }

        private void DrawSeasonChallenge(ResortSim sim)
        {
            GUILayout.BeginVertical(_card);
            GUILayout.BeginHorizontal();
            GUILayout.Label("SEASON " + (sim.SeasonsCompleted + 1) + " CHALLENGE  ·  " + sim.CurrentChallengeName, _h2);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(_goalsCollapsed ? "+" : "−", _smallButton, GUILayout.Width(32f), GUILayout.Height(24f)))
                _goalsCollapsed = !_goalsCollapsed;
            GUILayout.EndHorizontal();
            if (!_goalsCollapsed)
            {
            GUILayout.BeginHorizontal();
            GUI.contentColor = sim.CurrentChallengeComplete ? new Color(0.55f, 1f, 0.68f) : new Color(0.8f, 0.84f, 0.9f);
            GUILayout.Label(sim.CurrentChallengeComplete ? "QUALIFIES · $50K AT YEAR END" : "$50K AT YEAR END", _small);
            GUI.contentColor = Color.white;
            GUILayout.EndHorizontal();
            GUILayout.Label(sim.CurrentChallengeGoal, _wrap);
            GUILayout.Label(sim.CurrentChallengeAdvice, _small);
            GUILayout.Label("Progress " + Mathf.RoundToInt((float)(sim.ChallengeProgress * 100.0)) + "%" +
                (sim.Last.Day > 0 ? " · today " + (sim.Last.ChallengeProgressChange >= 0.0 ? "+" : "") + Mathf.RoundToInt((float)(sim.Last.ChallengeProgressChange * 100.0)) + " pts" : ""), _small);
            Rect progress = GUILayoutUtility.GetRect(_panel.width - 64f, 9f);
            DrawBar(progress, (float)sim.ChallengeProgress, sim.CurrentChallengeComplete ? new Color(0.42f, 0.88f, 0.6f) : new Color(0.96f, 0.66f, 0.25f), new Color(0.16f, 0.2f, 0.26f));
            GUILayout.Label("Milestone: " + (sim.CurrentChallengeComplete ? "goal secured; protect the result through year end" : sim.ChallengeProgress >= 0.5 ? "halfway there; review the suggested next action" : "challenge underway"), _small);
            }
            GUILayout.EndVertical();
        }

        private void DrawTabs()
        {
            GUI.color = new Color(0.96f, 0.69f, 0.29f, 0.25f);
            Rect marker = GUILayoutUtility.GetRect(1f, 2f, GUILayout.ExpandWidth(true));
            GUI.DrawTexture(marker, Texture2D.whiteTexture);
            GUI.color = Color.white;
            bool twoRows = _panel.width < 490f;
            if (twoRows)
            {
                string[] compactNames = { "RESORT", "BUILD", "FINANCE", "MARKET", "RESEARCH", "STYLE" };
                float tabWidth = (_panel.width - 16f) / 3f;
                for (int row = 0; row < 2; row++)
                {
                    GUILayout.BeginHorizontal();
                    for (int column = 0; column < 3; column++)
                    {
                        int i = row * 3 + column;
                        GUIStyle style = _tab == i ? _tabActive : _tabButton;
                        if (GUILayout.Button(compactNames[i], style, GUILayout.Width(tabWidth), GUILayout.Height(28f)))
                        {
                            _tab = i;
                            _scroll = Vector2.zero;
                        }
                    }
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.BeginHorizontal();
                for (int i = 0; i < TabNames.Length; i++)
                {
                    GUIStyle style = _tab == i ? _tabActive : _tabButton;
                    if (GUILayout.Button(TabNames[i].ToUpper(), style, GUILayout.Height(30f)))
                    {
                        _tab = i;
                        _scroll = Vector2.zero;
                    }
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(4f);
        }

        // ---- Resort tab ------------------------------------------------------

        private void DrawResortTab()
        {
            ResortSim sim = Game.Sim;
            WeatherKind weather = sim.CurrentWeather;

            DrawMountainAnalysis(sim);

            if (sim.SeasonsCompleted == 0)
                DrawFirstSeasonBriefing(sim);
            else
                DrawSeasonChallenge(sim);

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
            GUILayout.Label("GUEST NEEDS  ·  Variety " + Mathf.Min(10, sim.SkiableRuns * 2) + "/10  ·  Staffing " + Mathf.RoundToInt((float)(sim.StaffingRatio * 100.0)) + "%  ·  Lift reliability " + Mathf.RoundToInt((float)(sim.AverageLiftCondition * 100.0)) + "%", _small);
            DayReport guestDay = sim.Last;
            GUILayout.Label("VISITOR SERVICE  ·  Beginner " + Mathf.RoundToInt((float)(guestDay.BeginnerService * 100.0)) + "%  ·  Family " + Mathf.RoundToInt((float)(guestDay.FamilyService * 100.0)) + "%  ·  Expert " + Mathf.RoundToInt((float)(guestDay.ExpertService * 100.0)) + "%", _small);
            GUILayout.Label("TODAY'S VISITORS  ·  " + guestDay.VisitorMix, _small);
            if (!string.IsNullOrEmpty(sim.UpcomingEventName))
                GUILayout.Label("UP NEXT · " + sim.UpcomingEventName + " in " + sim.DaysUntilUpcomingEvent + " days · prepare staffing, maintenance, or snow coverage", _small);
            DrawGuestMoodFeedback(sim);
            if (!string.IsNullOrEmpty(sim.Last.EventName))
            {
                GUILayout.Label("TODAY'S EVENT  ·  " + sim.Last.EventName, _label);
                GUILayout.Label(sim.Last.EventEffect, _small);
                GUILayout.Label(sim.Last.EventAdvice, _small);
            }
            if (!string.IsNullOrEmpty(sim.Last.Headline))
            {
                GUI.contentColor = sim.Last.Net >= 0.0 ? new Color(0.68f, 0.94f, 0.75f) : new Color(1f, 0.68f, 0.58f);
                GUILayout.Label("DAY RESULT  ·  " + sim.Last.Headline + "  ·  NET " + LoanBook.FormatMoney(sim.Last.Net), _wrap);
                GUI.contentColor = Color.white;
                GUILayout.Label(sim.Last.OperationsChange, _small);
            }
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("PISTE MAP", _h2);
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                bool selected = Game.SelectedRunId == run.Id;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(selected ? "◉" : "○", _smallButton, GUILayout.Width(24f), GUILayout.Height(20f)))
                    Game.SelectedRunId = run.Id;
                GUI.contentColor = DifficultyColor(run.DifficultyLabel);
                GUILayout.Label(run.Name + " · " + SnowSurfaceModel.Label(run.Surface) + " (" + run.DifficultyLabel + ")", _label, GUILayout.MinWidth(82f), GUILayout.ExpandWidth(true));
                GUI.contentColor = Color.white;
                GUILayout.Label(Mathf.RoundToInt((float)run.LengthM) + " m", _small, GUILayout.Width(54f));
                GUILayout.FlexibleSpace();
                GUILayout.Label(run.IsOpen ? (run.Served ? "OPEN" : "NO LIFT") : (run.AutoClosedForSnow ? "LOW SNOW" : "CLOSED"), _small, GUILayout.Width(72f));
                GUILayout.EndHorizontal();

                Rect qualityBar = GUILayoutUtility.GetRect(_panel.width - 64f, 8f);
                DrawBar(qualityBar, (float)run.SnowQuality / 100f, QualityColor(run.SnowQuality), new Color(0.16f, 0.2f, 0.26f));

                GUILayout.BeginHorizontal();
                GUILayout.Label("DEPTH " + Mathf.RoundToInt((float)run.SnowDepthCm) + " cm  ·  " + (run.AutoGroom ? "AUTO" : "MANUAL"), _small, GUILayout.MinWidth(90f), GUILayout.ExpandWidth(true));
                float actionW = Mathf.Clamp(_panel.width * 0.11f, 38f, 54f);
                if (GUILayout.Button(new GUIContent("G", "Groom this trail now"), _smallButton, GUILayout.Width(actionW)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.GroomRun(run.Id));
                    Game.SetStatus(result.Success ? result.Message : result.Error, result.Success ? 4f : 5f);
                }
                if (GUILayout.Button(new GUIContent("Auto", "Toggle nightly automatic grooming"), _smallButton, GUILayout.Width(actionW)))
                    Game.ExecuteCommand(ResortCommand.ToggleAutoGroom(run.Id));
                if (GUILayout.Button(run.IsOpen ? "Close" : "Open", _smallButton, GUILayout.Width(actionW + 4f)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.ToggleRunOpen(run.Id));
                    if (!result.Success)
                        Game.SetStatus(result.Error, 5f);
                }
                if (GUILayout.Button(new GUIContent("×", "Scrap this trail"), _smallButton, GUILayout.Width(actionW)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.RemoveRun(run.Id));
                    Game.SetStatus(result.Success ? result.Message : result.Error, 5f);
                }
                GUILayout.EndHorizontal();
            }
            if (sim.Runs.Count == 0)
                GUILayout.Label("No runs yet. Open the Build tab to cut one.", _small);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            LiftFleetReport fleet = sim.LiftFleetOverview;
            GUILayout.BeginHorizontal();
            GUILayout.Label("LIFT FLEET · " + fleet.OpenCount + "/" + fleet.Count + " RUNNING", _h2);
            GUILayout.FlexibleSpace();
            GUILayout.Label(Mathf.RoundToInt((float)fleet.HourlyCapacity).ToString("N0") + " riders/hr", _small);
            GUILayout.EndHorizontal();
            GUILayout.Label(fleet.Recommendation, _wrap);
            GUILayout.Label("Fleet condition " + Mathf.RoundToInt((float)(fleet.AverageCondition * 100f)) + "% · " +
                Mathf.RoundToInt((float)fleet.DailySeats).ToString("N0") + " seats/day · power " +
                LoanBook.FormatMoney(fleet.EnergyCostPerDay) + "/day · " + fleet.TowerCount + " towers · " +
                fleet.CarrierCount + " carriers" +
                (fleet.WindHolds > 0 ? " · <color=#ffb04a>" + fleet.WindHolds + " wind hold</color>" : "") +
                (fleet.ServiceDueCount > 0 ? " · <color=#ff8a5e>" + fleet.ServiceDueCount + " service due</color>" : ""), _small);

            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                bool selected = Game.SelectedLiftId == lift.Id;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button((selected ? "▸ " : "") + lift.Name, selected ? _tabActive : _smallButton, GUILayout.Width(158f)))
                    Game.FocusLift(lift.Id);
                GUILayout.Label(LiftStatusText(lift), _small, GUILayout.Width(96f));
                GUILayout.FlexibleSpace();
                GUILayout.Label(Mathf.RoundToInt((float)LiftEngineering.EffectiveHourlyCapacity(
                    lift, sim.StaffingRatio, sim.Tech.LiftThroughputBonus)).ToString("N0") + "/hr", _small);
                GUILayout.Label(Mathf.RoundToInt((float)(lift.MechanicalCondition * 100f)) + "%", _small);
                GUILayout.EndHorizontal();
                GUILayout.Label(lift.Spec.DriveLabel + " · " + Mathf.RoundToInt((float)lift.LengthM) + " m · " +
                    lift.TowerCount + " towers · " + lift.CarriersOnLine + " carriers · " +
                    lift.RideTimeMinutes.ToString("0.0") + " min ride · " + LoanBook.FormatMoney(lift.DailyUpkeep) + "/day", _small);
                GUILayout.Label("Yesterday " + Mathf.RoundToInt((float)lift.RidersYesterday).ToString("N0") + " riders · " +
                    (lift.WaitMinutes > 0.4f ? "wait " + Mathf.RoundToInt((float)lift.WaitMinutes) + " min · queue " + Mathf.RoundToInt((float)lift.QueueLength) : "no queue") +
                    " · " + Mathf.RoundToInt((float)LiftEngineering.UptimePercent(lift)) + "% uptime · " +
                    LiftEngineering.ConditionBand(lift.MechanicalCondition) + " drive line", _small);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Inspect", _smallButton, GUILayout.Width(58f)))
                    Game.FocusLift(lift.Id);
                if (GUILayout.Button("Overhaul", _smallButton, GUILayout.Width(68f)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.RepairLift(lift.Id));
                    Game.SetStatus(result.Success ? result.Message : result.Error, 5f);
                }
                if (GUILayout.Button(lift.IsOpen ? "Stop" : "Run", _smallButton, GUILayout.Width(54f)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.ToggleLiftOpen(lift.Id));
                    if (result.Success)
                        Game.SetStatus(lift.Name + (lift.IsOpen ? " started." : " stopped. Guests will queue elsewhere."), 4f);
                    else
                        Game.SetStatus(result.Error, 5f);
                }
                if (GUILayout.Button("Scrap", _smallButton, GUILayout.Width(54f)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.RemoveLift(lift.Id));
                    Game.SetStatus(result.Success ? result.Message : result.Error, 5f);
                }
                GUILayout.EndHorizontal();
            }
            if (sim.Lifts.Count == 0)
                GUILayout.Label("No lifts. Nothing can reach the top of the mountain.", _small);
            GUILayout.EndVertical();

            if (Game.SelectedLiftId >= 0)
                DrawLiftInspection(sim, Game.SelectedLiftId);

            GUILayout.BeginVertical(_card);
            GUILayout.Label("OPERATIONS", _h2);
            GUILayout.Label("Staff " + sim.Staff + " / needed " + sim.RequiredStaff +
                (sim.StaffingRatio < 1.0 ? " <color=#ffb04a>(understaffed: lifts run slow)</color>" : ""), _wrap);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Hire 1", _smallButton, GUILayout.Width(58f), GUILayout.Height(22f)))
                TryAction(() => CommandError(ResortCommand.HireStaff(1)));
            if (GUILayout.Button("Hire 5", _smallButton, GUILayout.Width(58f), GUILayout.Height(22f)))
                TryAction(() => CommandError(ResortCommand.HireStaff(5)));
            if (GUILayout.Button("Let go 1", _smallButton, GUILayout.Width(66f), GUILayout.Height(22f)))
                TryAction(() => CommandError(ResortCommand.FireStaff(1)));
            if (GUILayout.Button("Buy groomer", _smallButton, GUILayout.Width(96f), GUILayout.Height(22f)))
                TryAction(() => CommandError(ResortCommand.BuyGroomer()));
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label("Ticket price  <b>" + LoanBook.FormatMoney(sim.TicketPrice) + "</b>", _label);
            double newTicket = Mathf.RoundToInt(GUILayout.HorizontalSlider((float)sim.TicketPrice, 35f, 180f, GUILayout.Height(14f)));
            if (System.Math.Abs(newTicket - sim.TicketPrice) > 0.01)
                Game.ExecuteCommand(ResortCommand.SetTicketPrice(newTicket));
            GUILayout.Label("Marketing  <b>" + LoanBook.FormatMoney(sim.MarketingSpend) + "/day</b>", _label);
            double newMarketing = Mathf.Round(GUILayout.HorizontalSlider((float)sim.MarketingSpend, 0f, 8000f, GUILayout.Height(14f)) / 250f) * 250f;
            if (System.Math.Abs(newMarketing - sim.MarketingSpend) > 0.01)
                Game.ExecuteCommand(ResortCommand.SetMarketingSpend(newMarketing));

            GUILayout.Label("Demand " + Mathf.RoundToInt((float)sim.LastDemand) + " skiers · uphill capacity " +
                Mathf.RoundToInt((float)ResortAnalysis.CurrentDailyCapacity(sim)), _wrap);
            GUILayout.EndVertical();

            DrawFacilitySummary(sim);

            GUILayout.Label("Press <b>F</b> to ski a run yourself · <b>Space</b> pause · <b>1-4</b> speed · <b>N</b> next day", _wrap);
        }

        private void DrawMountainAnalysis(ResortSim sim)
        {
            GUILayout.BeginVertical(_card);
            GUILayout.Label("MOUNTAIN ANALYSIS", _h2);
            GUILayout.Label("Shade the mountain with one map layer, then read the ranked bottlenecks below.", _wrap);

            GUILayout.BeginHorizontal();
            DrawOverlayButton("COVERAGE", MapOverlay.Snowmaking);
            DrawOverlayButton("NETWORK", MapOverlay.Network);
            DrawOverlayButton("GUEST FLOW", MapOverlay.GuestFlow);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawOverlayButton("SNOW SURFACE", MapOverlay.SnowSurface);
            DrawOverlayButton("BUILD RISK", MapOverlay.BuildRisk);
            if (Game.ActiveOverlay != MapOverlay.None && GUILayout.Button("CLEAR", _smallButton, GUILayout.Height(28f)))
                Game.SetMapOverlay(MapOverlay.None);
            GUILayout.EndHorizontal();
            GUILayout.Label(OverlayLegend(Game.ActiveOverlay), _wrap);
            if (Game.ActiveOverlay == MapOverlay.GuestFlow)
            {
                List<FlowHotspot> hotspots = ResortAnalysis.FindFlowHotspots(sim, 2);
                for (int i = 0; i < hotspots.Count; i++)
                    GUILayout.Label(hotspots[i].Kind.ToUpperInvariant() + " · " + hotspots[i].Name + " · " +
                        hotspots[i].Detail + "  →  " + hotspots[i].Action, _small);
            }
            double dailyCapacity = ResortAnalysis.CurrentDailyCapacity(sim);
            if (dailyCapacity > 1.0)
            {
                double utilization = sim.LastDemand / dailyCapacity;
                GUILayout.Label("CAPACITY  ·  " + Mathf.RoundToInt((float)sim.LastDemand) + " forecast guests  /  " +
                    Mathf.RoundToInt((float)dailyCapacity) + " daily seats  ·  " +
                    Mathf.RoundToInt((float)(utilization * 100.0)) + "% used", _small);
            }

            List<MountainBottleneck> bottlenecks = ResortAnalysis.FindBottlenecks(sim, 4);
            GUILayout.Space(4f);
            GUILayout.Label("BOTTLENECKS", _label);
            if (bottlenecks.Count == 0)
            {
                GUILayout.Label(sim.SeasonComplete
                    ? "Off-season: bills and loan payments are paused. Reopen when the snow returns."
                    : "No urgent bottleneck. Network, snow and crew look balanced.", _small);
            }
            for (int i = 0; i < bottlenecks.Count; i++)
            {
                MountainBottleneck item = bottlenecks[i];
                GUI.contentColor = BottleneckColor(item.Severity);
                GUILayout.Label((i + 1).ToString("00") + "  " + item.Title.ToUpperInvariant() + "  ·  " + SeverityWord(item.Severity), _label);
                GUI.contentColor = Color.white;
                GUILayout.Label(item.Detail, _wrap);
                GUILayout.Label(item.Action, _wrap);
            }
            GUILayout.EndVertical();
        }

        private void DrawFacilitySummary(ResortSim sim)
        {
            GUILayout.BeginVertical(_card);
            GUILayout.Label("GUEST SERVICES  ·  " + sim.Facilities.Count + "/" + FacilitySpec.All.Length, _h2);
            if (sim.Facilities.Count == 0)
                GUILayout.Label("No guest-service buildings yet. Unlock them in Research, then open them in the Build tab.", _small);
            for (int i = 0; i < FacilitySpec.All.Length; i++)
            {
                FacilityKind kind = FacilitySpec.All[i];
                FacilitySpec spec = FacilitySpec.Get(kind);
                Facility facility = sim.FindFacility(kind);
                if (facility != null)
                {
                    GUILayout.Label(spec.Name + "  ·  yesterday " + LoanBook.FormatMoney(facility.RevenueYesterday) +
                        " revenue · " + LoanBook.FormatMoney(facility.UpkeepYesterday) + " upkeep · lifetime " +
                        LoanBook.FormatMoney(facility.LifetimeRevenue), _small);
                }
                else if (sim.Tech.Has(spec.TechId))
                    GUILayout.Label(spec.Name + "  ·  ready to open in the Build tab for " + LoanBook.FormatMoney(spec.BuildCost), _small);
                else
                    GUILayout.Label(spec.Name + "  ·  locked: research " + spec.TechId, _small);
            }
            GUILayout.EndVertical();
        }

        private void DrawOverlayButton(string label, MapOverlay overlay)
        {
            bool active = Game.ActiveOverlay == overlay;
            if (GUILayout.Button(active ? "\u25c9 " + label : label, active ? _tabActive : _smallButton, GUILayout.Height(28f)))
                Game.ToggleMapOverlay(overlay);
        }

        private static string OverlayLegend(MapOverlay overlay)
        {
            switch (overlay)
            {
                case MapOverlay.Snowmaking: return "cyan ring = covered  ·  amber ring = no open piste in range";
                case MapOverlay.Network: return "blue = open lift  ·  green = served trail  ·  amber = no lift  ·  grey = closed";
                case MapOverlay.GuestFlow: return "trail bright = traffic + density pressure  ·  lift blue→red = queue wait";
                case MapOverlay.SnowSurface: return "white = powder  ·  green = groomed  ·  amber = packed  ·  red = ice  ·  grey = closed";
                case MapOverlay.BuildRisk: return "green = low risk  ·  amber = watch  ·  red = steep pitch, thin cover, weak gear or corridor slope  ·  grey = closed";
                default: return "No overlay. Pick a layer to shade trails and lifts on the mountain.";
            }
        }

        private static string SeverityWord(double severity)
        {
            if (severity >= 0.8) return "CRITICAL";
            if (severity >= 0.58) return "HIGH";
            if (severity >= 0.38) return "WATCH";
            return "LOW";
        }

        private static Color BottleneckColor(double severity)
        {
            if (severity >= 0.8) return new Color(1f, 0.48f, 0.40f);
            if (severity >= 0.58) return new Color(1f, 0.72f, 0.36f);
            if (severity >= 0.38) return new Color(0.95f, 0.85f, 0.5f);
            return new Color(0.8f, 0.86f, 0.9f);
        }

        private void DrawGuestMoodFeedback(ResortSim sim)
        {
            DayReport report = sim.Last;
            bool hasDayResult = report.Day > 0;
            double satisfaction = hasDayResult ? report.Satisfaction : sim.Reputation;
            double change = hasDayResult ? report.ReputationChange : 0.0;
            string movement = change > 0.04 ? "↑ " + change.ToString("0.0") + " reputation"
                : change < -0.04 ? "↓ " + System.Math.Abs(change).ToString("0.0") + " reputation" : "reputation steady";
            GUI.contentColor = satisfaction < 55.0 ? new Color(1f, 0.63f, 0.52f)
                : satisfaction > 75.0 ? new Color(0.55f, 0.9f, 0.72f) : Color.white;
            GUILayout.Label("GUEST SATISFACTION  ·  " + Mathf.RoundToInt((float)satisfaction) + "/100   |   RESORT REPUTATION " +
                Mathf.RoundToInt((float)sim.Reputation) + "/100  ·  " + movement, _small);
            GUI.contentColor = Color.white;
            if (hasDayResult)
            {
                GUILayout.Label(report.GuestFeedback, _small);
                GUILayout.Label("NEXT MOVE  ·  " + report.NextAction, _small);
                GUILayout.Label("Satisfaction feeds resort reputation; reputation shapes future skier demand.", _small);
            }
            else
                GUILayout.Label("Satisfaction responds to snow quality, trail variety, lift queues, staffing, and ticket price.", _small);
        }

        private readonly List<Run> _nearRunsScratch = new List<Run>(8);

        private void TryAction(System.Func<string> action)
        {
            string error = action();
            if (!string.IsNullOrEmpty(error))
                Game.SetStatus(error, 5f);
            else
                Game.SetStatus(Game.Sim.Message, 4f);
        }

        private string CommandError(ResortCommand command)
        {
            ResortCommandResult result = Game.ExecuteCommand(command);
            return result.Success ? null : result.Error;
        }

        // ---- Build tab -------------------------------------------------------

        private void DrawBuildTab()
        {
            ResortSim sim = Game.Sim;
            GUILayout.Label("BUILD", _h2);
            GUILayout.Label("Cut a run, or put in a lift that reaches its top. A run only earns money when a lift tops out within 140 m of it.", _wrap);
            GUILayout.Space(4f);

            GUILayout.BeginVertical(_card);
            GUILayout.Label("New run", _h2);
            GUILayout.Label("Estimated cost: $8,000 + $24/m of piste + $42 per vertical metre. Adds trail variety only when an open lift reaches its top within 140 m. Risk: an unserved trail brings no skier visits.", _wrap);
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.4f, 0.95f, 0.55f);
            if (GUILayout.Button("CUT A NEW RUN", _button, GUILayout.Height(30f)))
                Game.ArmRunTool();
            GUI.backgroundColor = previous;
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("SNOWMAKING PLANT  /  COVERAGE", _h2);
            GUILayout.Label("Fan guns throw snow across broad pistes; air-water lances fill narrower sections. Production depends on wet-bulb temperature, wind, reservoir water, and operating funds. Groomers move the fresh piles onto the trail.", _wrap);
            int operatingCannons = 0;
            int fanCount = 0;
            int lanceCount = 0;
            for (int i = 0; i < sim.SnowCannons.Count; i++)
            {
                if (sim.SnowCannons[i].IsOperating) operatingCannons++;
                if (sim.SnowCannons[i].Type == SnowGunType.FanGun) fanCount++;
                else lanceCount++;
            }
            GUILayout.Label("INSTALLED  " + fanCount + " FAN  ·  " + lanceCount + " LANCE     ACTIVE  " + operatingCannons, _small);
            GUILayout.Label("WATER RESERVOIR  ·  " + Mathf.RoundToInt((float)sim.SnowmakingWaterM3).ToString("N0") + " / " +
                Mathf.RoundToInt((float)sim.SnowmakingWaterCapacityM3).ToString("N0") + " m³     REFILL  " + Mathf.RoundToInt((float)ResortSim.SnowmakingWaterRefillPerDayM3) + " m³/day", _small);
            Rect waterBar = GUILayoutUtility.GetRect(_panel.width - 64f, 9f);
            DrawBar(waterBar, (float)(sim.SnowmakingWaterM3 / System.Math.Max(1.0, sim.SnowmakingWaterCapacityM3)),
                sim.SnowmakingWaterM3 > 350.0 ? new Color(0.4f, 0.79f, 0.93f) : new Color(1f, 0.57f, 0.38f), new Color(0.14f, 0.2f, 0.27f));
            GUILayout.Label("TODAY  ·  " + Mathf.RoundToInt((float)sim.Last.SnowmakingProducedCm) + " cm production  ·  " +
                Mathf.RoundToInt((float)sim.Last.SnowmakingWaterUsedM3) + " m³ water  ·  " + sim.Last.SnowmakingMachinesOperating + " machines", _small);
            string snowmakingStatus = !sim.Tech.SnowmakingUnlocked ? "LOCKED  ·  research snowmaking technology"
                : !sim.SnowmakingEnabled ? "NETWORK OFFLINE  ·  automatic snowmaking is disabled"
                : sim.SnowCannons.Count == 0 ? "NO MACHINES  ·  install a fan gun or lance within range of an open trail"
                : sim.SnowmakingWaterM3 <= 1.0 ? "STANDBY  ·  reservoir is empty; the daily refill is limited"
                : sim.Weather.WetBulbTemperature > -2.0 ? "STANDBY  ·  wet-bulb is too warm; wait for the forecast cold window"
                : operatingCannons > 0 ? "PRODUCING  ·  " + sim.Weather.Forecast
                : "COLD WINDOW  ·  check machine coverage, water stock, and available cash";
            GUILayout.Label(snowmakingStatus, _small);
            bool snowmakingUnlocked = sim.Tech.SnowmakingUnlocked;
            GUI.enabled = snowmakingUnlocked && sim.SnowCannons.Count > 0;
            if (GUILayout.Button("AUTOMATIC SNOWMAKING  ·  " + (sim.SnowmakingEnabled ? "ON" : "OFF"), _smallButton, GUILayout.Height(28f)))
            {
                ResortCommandResult result = Game.ExecuteCommand(ResortCommand.ToggleSnowmaking());
                if (!result.Success)
                    Game.SetStatus(result.Error, 5f);
            }
            GUI.enabled = snowmakingUnlocked;
            GUILayout.BeginHorizontal();
            GUI.enabled = true;
            SnowGunSpec selectedGun = SnowGunSpec.Get(Game.ToolSnowGunType);
            if (GUILayout.Button("MACHINE  ▾  " + selectedGun.Name, _smallButton, GUILayout.Height(36f)))
                _snowGunDropdownOpen = !_snowGunDropdownOpen;
            GUI.enabled = sim.Tech.CanBuildSnowGun(Game.ToolSnowGunType);
            if (GUILayout.Button("PLACE  ·  " + LoanBook.FormatMoney(selectedGun.BuildCost), _button, GUILayout.Height(36f)))
                Game.ArmSnowCannonTool(Game.ToolSnowGunType);
            GUILayout.EndHorizontal();
            GUI.enabled = true;
            if (_snowGunDropdownOpen)
            {
                GUILayout.BeginVertical(_card);
                bool fanUnlocked = sim.Tech.CanBuildSnowGun(SnowGunType.FanGun);
                GUI.enabled = fanUnlocked;
                if (GUILayout.Button((Game.ToolSnowGunType == SnowGunType.FanGun ? "●  " : "○  ") + "Fan gun  ·  broad coverage · " +
                    LoanBook.FormatMoney(SnowGunSpec.Get(SnowGunType.FanGun).BuildCost) + (fanUnlocked ? "" : " · research Snowmaking"), _smallButton, GUILayout.Height(32f)))
                    Game.SelectSnowGunType(SnowGunType.FanGun);
                GUI.enabled = sim.Tech.SnowLancesUnlocked;
                if (GUILayout.Button((Game.ToolSnowGunType == SnowGunType.Lance ? "●  " : "○  ") + "Air-water lance  ·  low wind sensitivity · " +
                    LoanBook.FormatMoney(SnowGunSpec.Get(SnowGunType.Lance).BuildCost) + (sim.Tech.SnowLancesUnlocked ? "" : " · LOCKED: Snow Lances"), _smallButton, GUILayout.Height(32f)))
                    Game.SelectSnowGunType(SnowGunType.Lance);
                GUI.enabled = true;
                GUILayout.Label(Game.ToolSnowGunType == SnowGunType.FanGun
                    ? "Fan gun · 68 m coverage · 52 cm/day base output · wind limit 42 km/h. High-Pressure Fans research increases output."
                    : "Air-water lance · 48 m coverage · 28 cm/day base output · wind limit 50 km/h. Snow Lances research unlocks this type.", _small);
                GUILayout.EndVertical();
            }
            if (!snowmakingUnlocked)
                GUILayout.Label("Research Snowmaking to unlock fan guns. Snow Lances research unlocks the air-water lance. Then place it near an open piste.", _small);
            if (GUILayout.Button(Game.ActiveOverlay == MapOverlay.Snowmaking ? "HIDE COVERAGE MAP" : "SHOW COVERAGE MAP", _smallButton, GUILayout.Height(28f)))
                Game.ToggleMapOverlay(MapOverlay.Snowmaking);
            GUILayout.Label("cyan = covered  ·  amber = no open piste in range", _small);
            GUILayout.Label("Guest flow, snow surface and build risk layers are in the Resort tab.", _small);
            if (sim.SnowCannons.Count > 0)
            {
                GUILayout.Label("MACHINE SERVICE", _label);
                for (int i = 0; i < sim.SnowCannons.Count; i++)
                {
                    SnowCannon machine = sim.SnowCannons[i];
                    SnowGunSpec spec = SnowGunSpec.Get(machine.Type);
                    Run covered = sim.GetSnowGunCoveredRun(machine);
                    string coverage = covered == null ? "NO OPEN TRAIL IN " + Mathf.RoundToInt((float)machine.CoverageRangeM) + " m"
                        : "SERVES " + covered.Name + "  ·  " + Mathf.RoundToInt((float)machine.CoverageRangeM) + " m reach";
                    string status = machine.IsOperating ? "MAKING SNOW"
                        : machine.SnowStockCm >= spec.MaxSnowStockCm * 0.95 ? "PILE READY FOR GROOMING"
                        : "STANDBY";
                    GUILayout.Label("#" + machine.Id + "  " + spec.Name.ToUpper() + "  ·  " + status, _label);
                    GUILayout.Label(coverage + "  ·  pile " + Mathf.RoundToInt((float)machine.SnowStockCm) + " cm  ·  today " +
                        Mathf.RoundToInt((float)machine.ProductionLastDayCm) + " cm", _small);
                }
            }
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("New lift", _h2);
            GUILayout.Label("Compare daily seats, upkeep, and staffing below. Actual construction cost depends on the line length.", _small);
            for (int i = 0; i < LiftSpec.All.Length; i++)
            {
                LiftKind kind = LiftSpec.All[i];
                LiftSpec spec = LiftSpec.Get(kind);
                bool unlocked = sim.Tech.CanBuildLift(kind);
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();
                double projectedSeats = LiftEngineering.ProjectedDailySeats(kind, sim.StaffingRatio, sim.Tech.LiftThroughputBonus, sim.OperatingHours);
                GUILayout.Label(spec.Name + " · " + Mathf.RoundToInt((float)spec.RidersPerHour) + "/hr · " +
                    spec.SeatsPerCarrier + "-seat " + spec.DriveLabel.ToLowerInvariant(), _label);
                GUILayout.Label("Build " + LoanBook.FormatMoney(spec.BuildBase) + " + " + LoanBook.FormatMoney(spec.BuildPerMeter) + "/m · about " +
                    Mathf.RoundToInt((float)projectedSeats).ToString("N0") + " seats/day · " + spec.LineSpeedMps.ToString("0.0") + " m/s · wind limit " +
                    Mathf.RoundToInt((float)spec.WindLimitKph) + " kph · towers every " + Mathf.RoundToInt((float)spec.TowerSpacingM) + " m · needs " +
                    spec.StaffRequired + " staff", _small);
                GUILayout.Label(spec.Blurb, _small);
                GUILayout.EndVertical();
                GUILayout.FlexibleSpace();
                GUI.enabled = unlocked;
                if (GUILayout.Button(unlocked ? "Place" : "Locked", _smallButton, GUILayout.Width(56f)))
                    Game.ArmLiftTool(kind);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            if (!sim.Tech.CanBuildLift(LiftKind.HighSpeedQuad) || !sim.Tech.CanBuildLift(LiftKind.Gondola))
                GUILayout.Label("Higher lift types unlock in the Research tab.", _small);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("GUEST FACILITIES", _h2);
            GUILayout.Label("Guest-service buildings add revenue per visitor, need staff, and pay daily upkeep. Each building needs its research first.", _wrap);
            for (int i = 0; i < FacilitySpec.All.Length; i++)
            {
                FacilityKind kind = FacilitySpec.All[i];
                FacilitySpec spec = FacilitySpec.Get(kind);
                bool built = sim.HasFacility(kind);
                bool unlocked = sim.Tech.Has(spec.TechId);
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();
                GUILayout.Label(spec.Name + " · " + LoanBook.FormatMoney(spec.BuildCost) + " · +" +
                    LoanBook.FormatMoney(spec.RevenuePerGuest) + " per guest · " + spec.StaffRequired + " staff · upkeep " +
                    LoanBook.FormatMoney(spec.DailyUpkeep) + "/day", _label);
                GUILayout.Label(spec.Blurb, _small);
                GUILayout.EndVertical();
                GUILayout.FlexibleSpace();
                GUI.enabled = !built && unlocked;
                if (GUILayout.Button(built ? "Open" : unlocked ? "Build" : "Locked", _smallButton, GUILayout.Width(64f)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.BuildFacility(kind));
                    Game.SetStatus(result.Success ? result.Message : result.Error, result.Success ? 6f : 5f);
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            if (Game.Tool != BuildTool.None)
            {
                GUILayout.BeginVertical(_card);
                GUI.contentColor = new Color(1f, 0.8f, 0.4f);
                string toolName = Game.Tool == BuildTool.Run ? "run"
                    : Game.Tool == BuildTool.SnowCannon ? SnowGunSpec.Get(Game.ToolSnowGunType).Name
                    : LiftSpec.Get(Game.ToolLiftKind).Name;
                GUILayout.Label("Placing " + toolName, _h2);
                GUI.contentColor = Color.white;
                GUILayout.Label(Game.AwaitingBuildConfirmation
                    ? "Preview is fixed on the mountain. Review the estimate below, then confirm or cancel."
                    : Game.Tool == BuildTool.SnowCannon
                        ? "Place beside a piste. Rotate with Q / E or the on-screen controls; aim the nozzle along the piste."
                        : Game.HasFirstPoint
                            ? Game.Tool == BuildTool.Lift
                                ? "BASE selected · " + Mathf.RoundToInt(AlpineTerrain.SampleHeight(Game.FirstPoint.x, Game.FirstPoint.z)) + " m elevation. Choose a higher TOP terminal."
                                : "Point 1 set at " + Mathf.RoundToInt(Game.FirstPoint.y) + " m elevation. Click the second point."
                            : Game.Tool == BuildTool.Lift
                                ? "Click the lower/base terminal on the terrain."
                                : "Click the first point on the terrain.", _wrap);
                if (Game.Tool == BuildTool.SnowCannon || Game.HasFirstPoint)
                    GUILayout.Label("Estimated cost " + LoanBook.FormatMoney(Game.PendingCost) +
                        (Game.PendingWarning.Length > 0 ? " <color=#ff6b5e>(" + Game.PendingWarning + ")</color>" : ""), _label);
                if (Game.HasFirstPoint && Game.CursorOnTerrain)
                {
                    if (Game.Tool == BuildTool.Lift)
                    {
                        float lineLength, rise, steepness;
                        ResortVisuals.MeasureLiftLine(Game.FirstPoint, Game.CursorPoint, out lineLength, out rise, out steepness);
                        GUILayout.Label("BASE " + Mathf.RoundToInt(AlpineTerrain.SampleHeight(Game.FirstPoint.x, Game.FirstPoint.z)) + " m  →  TOP " +
                            Mathf.RoundToInt(AlpineTerrain.SampleHeight(Game.CursorPoint.x, Game.CursorPoint.z)) + " m  ·  rise " + Mathf.RoundToInt(rise) + " m  ·  line " +
                            Mathf.RoundToInt(lineLength) + " m", _small);
                        LiftSpec liftPreview = LiftSpec.Get(Game.ToolLiftKind);
                        double previewSeats = LiftEngineering.ProjectedDailySeats(Game.ToolLiftKind, sim.StaffingRatio,
                            sim.Tech.LiftThroughputBonus, sim.OperatingHours);
                        GUILayout.Label("Capacity " + Mathf.RoundToInt((float)liftPreview.RidersPerHour) + " riders/hr design · ride " +
                            liftPreview.RideTimeMinutes(lineLength).ToString("0.0") + " min at " + liftPreview.LineSpeedMps.ToString("0.0") +
                            " m/s · " + Mathf.RoundToInt((float)previewSeats).ToString("N0") + " seats/day · upkeep " +
                            LoanBook.FormatMoney(liftPreview.UpkeepBase + liftPreview.UpkeepPerMeter * lineLength) + "/day · " +
                            liftPreview.StaffRequired + " staff", _small);
                        if (!string.IsNullOrEmpty(Game.PendingLiftSurvey))
                            GUILayout.Label("SURVEY · " + Game.PendingLiftSurvey, _small);
                        if (!string.IsNullOrEmpty(Game.PendingAdvisory))
                            GUILayout.Label("ACCESS PREVIEW · " + Game.PendingAdvisory, _small);
                    }
                    else if (Game.Tool == BuildTool.Run)
                    {
                        bool liftServed = sim.HasOpenLiftTopNear(Game.FirstPoint.x, Game.FirstPoint.z, ResortSim.LiftServiceRadiusM);
                        GUILayout.Label(liftServed ? "Access preview · lift-served by an existing open lift; adds trail choice." : "Access preview · UNSERVED; guests earn nothing here until an open lift reaches within 140 m of the trail top.", _small);
                        GUILayout.Label("GRADE PREVIEW · " + Game.PendingRunRating + "  ·  average pitch " +
                            Game.PendingRunAveragePitchPercent.ToString("0.0") + "%  ·  steepest 30 m " +
                            Game.PendingRunSteepest30mPitchPercent.ToString("0.0") + "%", _small);
                    }
                    else if (Game.Tool != BuildTool.SnowCannon)
                    {
                        LiftSpec preview = LiftSpec.Get(Game.ToolLiftKind);
                        GUILayout.Label("Estimate · about " + Mathf.RoundToInt((float)LiftEngineering.ProjectedDailySeats(
                            Game.ToolLiftKind, sim.StaffingRatio, sim.Tech.LiftThroughputBonus, sim.OperatingHours)).ToString("N0") +
                            " daily seats at current staffing · upkeep " + LoanBook.FormatMoney(preview.UpkeepBase) +
                            "/day plus length · " + preview.StaffRequired + " more staff needed.", _small);
                    }
                }
                if (Game.AwaitingBuildConfirmation)
                {
                    string confirmSummary = Game.Tool == BuildTool.Lift
                        ? "BASE " + Mathf.RoundToInt(AlpineTerrain.SampleHeight(Game.FirstPoint.x, Game.FirstPoint.z)) + " m  →  TOP " +
                            Mathf.RoundToInt(AlpineTerrain.SampleHeight(Game.PendingSecondPoint.x, Game.PendingSecondPoint.z)) + " m"
                        : "PREVIEW LOCKED  ·  " + Mathf.RoundToInt(Game.PendingSecondPoint.y) + " m elevation";
                    GUILayout.Label(confirmSummary, _label);
                    if (Game.Tool == BuildTool.Lift && !string.IsNullOrEmpty(Game.PendingLiftSurvey))
                        GUILayout.Label("TOWER SURVEY · " + Game.PendingLiftSurvey, _small);
                    GUILayout.Label(Game.PendingWarning.Length > 0 ? Game.PendingWarning
                        : !string.IsNullOrEmpty(Game.PendingAdvisory) ? Game.PendingAdvisory
                        : "The highlighted route and estimate are ready to build.", _small);
                    if (Game.Tool == BuildTool.Lift && GUILayout.Button("ADJUST TOP TERMINAL", _smallButton, GUILayout.Height(26f)))
                        Game.AdjustPendingRoute();
                }
                if (GUILayout.Button("Cancel (Esc)", _button, GUILayout.Height(24f)))
                    Game.CancelTool();
                GUILayout.EndVertical();
            }

            GUILayout.Space(6f);
            GUILayout.Label("TIPS", _h2);
            GUILayout.Label("Steep lines are expert terrain and draw more skiers per metre, but beginners avoid them.\n" +
                "Long traversing lines are gentler. A mix of difficulties lifts your appeal bonus.\n" +
                "Lift top stations must be within 140 m of a run's top for the run to be served.\n" +
                "Tower spacing, span limits and footing grades are checked against the terrain before you build.", _wrap);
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
                LineItem("Guest facilities", report.FacilityRevenue, new Color(0.6f, 0.95f, 0.7f));
                LineItem("Facility upkeep", -report.FacilityCost, new Color(0.95f, 0.7f, 0.6f));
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
            if (sim.SeasonComplete)
                GUILayout.Label("OFF-SEASON: operating bills and loan payments are paused. Cash will not decrease until winter operations reopen.", _wrap);
            else
                GUILayout.Label("Daily fixed costs " + LoanBook.FormatMoney(sim.DailyFixedCosts) + " (staff, lifts, interest, ads)", _wrap);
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
                GUILayout.Label(sim.Loans.RateFor(bank, sim.Tech.InterestDiscount).ToString("0.00") + "% APR" +
                    (sim.Tech.InterestDiscount > 0.0 ? " · treasury discount applied" : ""), _label);
                GUILayout.Label("max " + LoanBook.FormatMoney(sim.Loans.MaxBorrowFor(bank, sim.Tech.CreditLimitBonus)) +
                    (sim.Tech.CreditLimitBonus > 0.0 ? " · includes treasury credit" : ""), _small);
                GUILayout.EndVertical();
                if (GUILayout.Button("Borrow", _smallButton, GUILayout.Width(58f), GUILayout.Height(34f)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.Borrow(i, amount, TermDays[_termIndex]));
                    Game.SetStatus(result.Success ? result.Message : result.Error, result.Success ? 5f : 6f);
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
                if (GUILayout.Button("Repay " + LoanBook.FormatMoney(repay), _smallButton, GUILayout.Height(22f)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.Repay(loan.Id, repay));
                    Game.SetStatus(result.Success ? result.Message : result.Error, 5f);
                }
                if (GUILayout.Button("Pay off", _smallButton, GUILayout.Height(22f)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.Repay(loan.Id, loan.Balance));
                    Game.SetStatus(result.Success ? result.Message : result.Error, 5f);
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
                if (sim.Tech.StockInsight && stock.History != null && stock.History.Count >= 8)
                {
                    int back = Mathf.Max(0, stock.History.Count - 8);
                    double trend = stock.History[stock.History.Count - 1] / System.Math.Max(0.01, stock.History[back]) - 1.0;
                    string direction = trend > 0.005 ? "upward" : trend < -0.005 ? "downward" : "flat";
                    GUILayout.Label("ANALYST NOTE · recent 7-day trend is " + direction + " (" + (trend >= 0.0 ? "+" : "") +
                        (trend * 100.0).ToString("0.0") + "%). Trend estimate only; prices can change.", _small);
                }

                GUILayout.BeginHorizontal();
                GUILayout.Label(holding != null ? holding.Shares + " sh @" + holding.AverageCost.ToString("0.00") : "no position", _small, GUILayout.Width(112f));
                if (holding != null)
                {
                    GUI.contentColor = (stock.Price - holding.AverageCost) >= 0 ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.6f, 0.55f);
                    GUILayout.Label((stock.Price - holding.AverageCost >= 0 ? "+" : "") + (stock.Price - holding.AverageCost).ToString("0.00") + "/sh", _small, GUILayout.Width(56f));
                    GUI.contentColor = Color.white;
                }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Buy 10", _smallButton, GUILayout.Width(50f)))
                    Trade(ResortCommand.BuyStock(stock.Symbol, 10));
                if (GUILayout.Button("Sell 10", _smallButton, GUILayout.Width(52f)))
                    Trade(ResortCommand.SellStock(stock.Symbol, 10));
                int afford = stock.Price > 0.01 ? Mathf.Max(1, (int)(sim.Cash / stock.Price)) : 0;
                if (GUILayout.Button("Max", _smallButton, GUILayout.Width(38f)))
                    Trade(ResortCommand.BuyStock(stock.Symbol, afford));
                if (GUILayout.Button("All", _smallButton, GUILayout.Width(36f)))
                    Trade(ResortCommand.SellStock(stock.Symbol, holding != null ? holding.Shares : 0));
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }
            GUILayout.Label("Share prices drift with weather and resort sentiment. Powder days lift equipment and grooming stocks.", _wrap);
        }

        private void Trade(ResortCommand command)
        {
            ResortCommandResult result = Game.ExecuteCommand(command);
            if (!result.Success)
            {
                Game.SetStatus(string.IsNullOrEmpty(result.Error) ? "Trade failed." : result.Error, 5f);
                return;
            }
            Game.SetStatus(result.Message, 4f);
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

        private void DrawTechTab()
        {
            ResortSim sim = Game.Sim;
            TechTree tech = sim.Tech;
            GUILayout.Label("RESEARCH", _h2);

            if (tech.IsResearching)
            {
                TechNode current = tech.Find(tech.ResearchingId);
                if (current != null)
                {
                    GUILayout.BeginVertical(_card);
                    GUILayout.Label("In progress: <b>" + current.Name + "</b> · " + tech.DaysRemaining + " day(s) left", _label);
                    float progress = 1f - (float)tech.DaysRemaining / Mathf.Max(1, current.Days);
                    Rect bar = GUILayoutUtility.GetRect(_panel.width - 64f, 10f);
                    DrawBar(bar, progress, new Color(0.98f, 0.72f, 0.3f), new Color(0.16f, 0.2f, 0.26f));
                    GUILayout.EndVertical();
                }
            }

            if (tech.StaffResearchOfferAvailable)
            {
                GUILayout.BeginVertical(_card);
                GUILayout.Label("C-CLASS STAFF OFFER", _h2);
                GUILayout.Label("Your C-class analyst can implement one available research immediately, with no cash or research days spent. Choose <b>FREE</b> on any available node in a tree below.", _wrap);
                GUILayout.EndVertical();
            }

            string[] branches = { "Mountain", "Guest", "Business", "Staff" };
            _techBranch = Mathf.Clamp(_techBranch, 0, branches.Length - 1);
            GUILayout.Label("RESEARCH TREES", _label);
            GUILayout.BeginHorizontal();
            for (int b = 0; b < branches.Length; b++)
            {
                if (GUILayout.Button(branches[b].ToUpperInvariant(), _techBranch == b ? _tabActive : _tabButton, GUILayout.Height(30f)))
                {
                    _techBranch = b;
                    _scroll = Vector2.zero;
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(branches[_techBranch].ToUpperInvariant() + " TREE", _h2);
            DrawTechBranchTree(sim, tech, branches[_techBranch]);
        }

        private void DrawTechBranchTree(ResortSim sim, TechTree tech, string branch)
        {
            List<TechNode> nodes = new List<TechNode>();
            int minColumn = 0, maxColumn = 0, maxRow = 0;
            for (int i = 0; i < tech.Nodes.Count; i++)
            {
                TechNode node = tech.Nodes[i];
                if (node.Branch != branch)
                    continue;
                nodes.Add(node);
                minColumn = Mathf.Min(minColumn, node.Column);
                maxColumn = Mathf.Max(maxColumn, node.Column);
                maxRow = Mathf.Max(maxRow, node.Row);
            }

            if (nodes.Count == 0)
            {
                GUILayout.Label("No upgrades in this tree yet.", _small);
                return;
            }

            int columns = maxColumn - minColumn + 1;
            int rows = maxRow + 1;
            const float nodeHeight = 138f;
            const float rowGap = 38f;
            float treeHeight = rows * nodeHeight + Mathf.Max(0, rows - 1) * rowGap + 12f;
            Rect board = GUILayoutUtility.GetRect(_panel.width - 64f, treeHeight, GUILayout.ExpandWidth(true));
            float gap = columns > 1 ? 18f : 0f;
            float nodeWidth = columns == 1
                ? Mathf.Min(430f, board.width - 8f)
                : Mathf.Min(238f, (board.width - gap * (columns - 1) - 8f) / columns);
            float totalWidth = columns * nodeWidth + gap * (columns - 1);
            float startX = board.x + Mathf.Max(4f, (board.width - totalWidth) * 0.5f);
            float startY = board.y + 6f;

            Dictionary<string, Rect> rects = new Dictionary<string, Rect>();
            for (int i = 0; i < nodes.Count; i++)
            {
                TechNode node = nodes[i];
                float x = startX + (node.Column - minColumn) * (nodeWidth + gap);
                float y = startY + node.Row * (nodeHeight + rowGap);
                rects[node.Id] = new Rect(x, y, nodeWidth, nodeHeight);
            }

            // Draw the connectors first so the cards sit cleanly on top of the tree.
            for (int i = 0; i < nodes.Count; i++)
            {
                TechNode node = nodes[i];
                Rect child;
                if (!rects.TryGetValue(node.Id, out child))
                    continue;
                for (int r = 0; r < node.Requires.Length; r++)
                {
                    TechNode parent = tech.Find(node.Requires[r]);
                    Rect parentRect;
                    if (parent == null || parent.Branch != branch || !rects.TryGetValue(parent.Id, out parentRect))
                        continue;
                    DrawTechConnector(parentRect, child, tech.Has(parent.Id));
                }
            }

            for (int i = 0; i < nodes.Count; i++)
            {
                Rect rect;
                if (rects.TryGetValue(nodes[i].Id, out rect))
                    DrawTechNode(sim, tech, nodes[i], rect);
            }
        }

        private void DrawTechConnector(Rect parent, Rect child, bool parentOwned)
        {
            float middleY = (parent.yMax + child.y) * 0.5f;
            float parentX = parent.center.x;
            float childX = child.center.x;
            Color line = parentOwned
                ? new Color(0.38f, 0.86f, 0.72f, 0.8f)
                : new Color(0.3f, 0.37f, 0.46f, 0.7f);
            GUI.color = line;
            GUI.DrawTexture(new Rect(parentX - 1f, parent.yMax, 2f, Mathf.Max(0f, middleY - parent.yMax)), Texture2D.whiteTexture);
            if (Mathf.Abs(childX - parentX) > 0.5f)
            {
                GUI.DrawTexture(new Rect(Mathf.Min(parentX, childX), middleY - 1f, Mathf.Abs(childX - parentX), 2f), Texture2D.whiteTexture);
            }
            GUI.DrawTexture(new Rect(childX - 1f, middleY, 2f, Mathf.Max(0f, child.y - middleY)), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawTechNode(ResortSim sim, TechTree tech, TechNode node, Rect rect)
        {
            bool owned = tech.Has(node.Id);
            bool available = tech.PrereqsMet(node) && !owned;
            bool researching = tech.ResearchingId == node.Id;
            bool offerAvailable = tech.StaffResearchOfferAvailable;
            Color stateColor = owned ? new Color(0.55f, 1f, 0.65f)
                : researching ? new Color(1f, 0.73f, 0.32f)
                : available ? new Color(0.38f, 0.86f, 0.72f)
                : new Color(0.46f, 0.53f, 0.62f);

            GUI.Box(rect, GUIContent.none, _card);
            GUI.Label(rect, new GUIContent("", node.Blurb), GUIStyle.none);
            GUI.color = stateColor;
            GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + 12f, 3f, rect.height - 24f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(rect.x + 12f, rect.y + 6f, rect.width - 24f, 30f), node.Name, _techNodeTitle);
            GUI.contentColor = stateColor;
            string status = owned ? "OWNED" : researching ? "STUDYING · " + tech.DaysRemaining + "D" : available ? "AVAILABLE" : "LOCKED";
            GUI.Label(new Rect(rect.x + 12f, rect.y + 37f, rect.width - 24f, 14f), status, _metricLabel);
            GUI.contentColor = Color.white;
            GUI.Label(new Rect(rect.x + 12f, rect.y + 52f, rect.width - 24f, 34f), TechBlurbPreview(node.Blurb), _techNodeBlurb);

            string cost = owned ? "OWNED"
                : researching ? "RESEARCH IN PROGRESS"
                : available ? LoanBook.FormatMoney(node.Cost) + " · " + node.Days + "d"
                : "NEEDS " + tech.RequirementNames(node);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 90f, rect.width - 24f, 16f), cost, _small);

            float buttonY = rect.yMax - 28f;
            if (!owned && !researching && available)
            {
                if (offerAvailable)
                {
                    Rect free = new Rect(rect.xMax - 142f, buttonY, 62f, 22f);
                    if (GUI.Button(free, new GUIContent("FREE", "C-class staff: implement this research instantly, free"), _smallButton))
                    {
                        ResortCommandResult result = Game.ExecuteCommand(ResortCommand.UseStaffResearchOffer(node.Id));
                        if (result.Success)
                        {
                            Game.SetStatus(result.Message, 5f);
                            ShowDeckResearchImplemented(node.Name);
                        }
                        else
                        {
                            Game.SetStatus(result.Error, 5f);
                        }
                    }
                }

                Rect start = new Rect(rect.xMax - 72f, buttonY, 68f, 22f);
                GUI.enabled = !tech.IsResearching;
                if (GUI.Button(start, "START", _smallButton))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.StartResearch(node.Id));
                    Game.SetStatus(result.Success ? result.Message : result.Error, 5f);
                }
                GUI.enabled = true;
            }
            else if (researching)
            {
                GUI.Label(new Rect(rect.x + 12f, buttonY, rect.width - 24f, 22f), "Research in progress.", _small);
            }
        }

        private static string TechBlurbPreview(string text)
        {
            const int maxLength = 54;
            if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
                return text;
            int cut = text.LastIndexOf(' ', maxLength);
            if (cut < 20)
                cut = maxLength;
            return text.Substring(0, cut).TrimEnd() + "…";
        }

        private void DrawPresentationTab()
        {
            GUILayout.Label("LOOK & FEEL", _h2);
            GUILayout.Label("Tune the mountain image and management interface for this display. Preferences are saved on this device.", _wrap);

            GUILayout.BeginVertical(_card);
            GUILayout.Label("RENDER QUALITY", _h2);
            GUILayout.Label("High and Ultra raise shadows and anti-aliasing. They can lag on older or integrated GPUs; the warning page explains the trade-off.", _wrap);
            GUILayout.BeginHorizontal();
            string[] presetNames = { "PERFORMANCE", "HIGH", "ULTRA" };
            for (int i = 0; i < presetNames.Length; i++)
            {
                GUIStyle presetStyle = Game.GraphicsPreset == i ? _tabActive : _smallButton;
                if (GUILayout.Button(presetNames[i], presetStyle, GUILayout.Height(34f)))
                    RequestDeckGraphicsPreset(i);
            }
            GUILayout.EndHorizontal();
            string[] presetDetail =
            {
                "Shorter shadow range · 1,024 shadow map · 2 cascades · 2× MSAA",
                "Balanced mountain shadows · 2,048 shadow map · 4 cascades · 4× MSAA",
                "Long-range shadows · 4,096 shadow map · 4 cascades · 4× MSAA"
            };
            GUILayout.Label(presetDetail[Mathf.Clamp(Game.GraphicsPreset, 0, 2)], _wrap);
            GUILayout.Label("<color=#ffb45e>High detail can cause lag on some machines.</color> The warning page lists what changes and the quickest safe fallback.", _wrap);
            if (GUILayout.Button("OPEN PERFORMANCE WARNING", _smallButton, GUILayout.Height(28f)))
                OpenDeckPerformanceWarning(Mathf.Max(1, Game.GraphicsPreset));
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("WEATHER & COLOR", _h2);
            GUILayout.Label("Snowfall density", _label);
            GUILayout.BeginHorizontal();
            GUILayout.Label("LIGHT", _small, GUILayout.Width(55f));
            float particleScale = GUILayout.HorizontalSlider(Game.SnowParticleScale, 0.35f, 1.5f, GUILayout.Height(18f));
            GUILayout.Label(Mathf.RoundToInt(particleScale * 100f) + "%", _label, GUILayout.Width(54f));
            GUILayout.EndHorizontal();
            if (Mathf.Abs(particleScale - Game.SnowParticleScale) > 0.025f)
                Game.SetSnowParticleScale(particleScale);
            bool cinematic = GUILayout.Toggle(Game.CinematicLookEnabled, "Cinematic alpine grading · cool highlights, soft bloom, restrained grain", _smallButton, GUILayout.Height(30f));
            if (cinematic != Game.CinematicLookEnabled)
                Game.SetCinematicLook(cinematic);
            GUILayout.Label("The snow material stays neutral white. This control adjusts atmospheric presentation and particles only.", _small);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("READABILITY", _h2);
            GUILayout.Label("HUD text scale  ·  " + Mathf.RoundToInt(_hudScale * 100f) + "%", _label);
            GUILayout.BeginHorizontal();
            GUILayout.Label("SMALLER", _small, GUILayout.Width(64f));
            float hudScale = GUILayout.HorizontalSlider(_hudScale, 0.82f, 1.28f, GUILayout.Height(18f));
            GUILayout.Label("LARGER", _small, GUILayout.Width(58f));
            GUILayout.EndHorizontal();
            if (Mathf.Abs(hudScale - _hudScale) > 0.012f)
            {
                _hudScale = hudScale;
                SaveHudPreference("GlacierRidge.HudScale", _hudScale);
            }
            bool contrast = GUILayout.Toggle(_highContrast, "High contrast text and cards", _smallButton, GUILayout.Height(30f));
            if (contrast != _highContrast)
            {
                _highContrast = contrast;
                SaveHudPreference("GlacierRidge.HudContrast", _highContrast);
                _stylesReady = false;
            }
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("SOUND", _h2);
            bool audio = GUILayout.Toggle(Game.AudioEnabled, "Procedural mountain soundscape · wind, lift hum, ski carve, UI ticks", _smallButton, GUILayout.Height(30f));
            if (audio != Game.AudioEnabled)
                Game.AudioEnabled = audio;
            GUILayout.Label("Sound is synthesised on this device; no audio files are loaded. Saved with your display preferences.", _small);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("MOUNTAIN VIEW", _h2);
            GUILayout.Label("Hide status cards for a clearer view. WASD and mouse controls remain available at every window size.", _wrap);
            bool status = GUILayout.Toggle(_showMountainReadout, "Show mountain status card", _smallButton, GUILayout.Height(30f));
            if (status != _showMountainReadout)
            {
                _showMountainReadout = status;
                SaveHudPreference("GlacierRidge.MountainReadout", status);
            }
            bool cameraControls = GUILayout.Toggle(_showCameraControls, "Show on-screen camera controls", _smallButton, GUILayout.Height(30f));
            if (cameraControls != _showCameraControls)
            {
                _showCameraControls = cameraControls;
                SaveHudPreference("GlacierRidge.CameraControls", cameraControls);
            }
            GUILayout.Label("The calendar, close-season action, and management tabs stay visible at every HUD setting.", _wrap);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_card);
            GUILayout.Label("STYLE PREVIEW", _h2);
            GUILayout.Label("ALPINE OPERATIONS  /  LEGIBLE AT A GLANCE", _label);
            Rect preview = GUILayoutUtility.GetRect(_panel.width - 72f, 16f, GUILayout.ExpandWidth(true));
            DrawBar(preview, 0.73f, new Color(0.54f, 0.86f, 1f), new Color(0.14f, 0.2f, 0.27f));
            GUILayout.Label("Snow cover 73%   ·   visitor service 81%   ·   lift flow healthy", _small);
            GUILayout.EndVertical();
        }

        // ---- Overlays --------------------------------------------------------

        private void DrawBuildBanner()
        {
            if (Game.Tool == BuildTool.None)
                return;
            bool snowGunTool = Game.Tool == BuildTool.SnowCannon;
            string snowGunName = SnowGunSpec.Get(Game.ToolSnowGunType).Name.ToUpperInvariant();
            float bannerWidth = Mathf.Min(620f, Screen.width - 24f);
            float bannerHeight = Game.AwaitingBuildConfirmation ? (bannerWidth < 420f ? 126f : 108f) : snowGunTool ? 88f : 74f;
            Rect banner = new Rect((Screen.width - bannerWidth) * 0.5f, Screen.height - bannerHeight - 16f, bannerWidth, bannerHeight);
            GUI.Box(banner, GUIContent.none, _panelStyle);
            GUI.color = new Color(0.96f, 0.67f, 0.26f);
            GUI.DrawTexture(new Rect(banner.x, banner.y, 5f, banner.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(banner.x + 10f, banner.y + 6f, banner.width - 20f, banner.height - 12f));
            bool singlePoint = Game.Tool == BuildTool.SnowCannon;
            GUILayout.Label(Game.AwaitingBuildConfirmation ? "REVIEW BUILD  ·  mountain preview is locked until you confirm or cancel"
                : singlePoint ? snowGunName + "  ·  click beside a piste to preview  ·  Esc cancels"
                : Game.HasFirstPoint ? "Click the second point · esc to cancel"
                : "Click the first point on the mountain · esc to cancel", _label);
            if (Game.AwaitingBuildConfirmation)
            {
                string previewDetail = "ESTIMATE  " + LoanBook.FormatMoney(Game.PendingCost) +
                    (Game.PendingWarning.Length > 0 ? "  ·  " + Game.PendingWarning
                    : !string.IsNullOrEmpty(Game.PendingAdvisory) ? "  ·  " + Game.PendingAdvisory
                    : "  ·  click CONFIRM to build");
                GUILayout.Label(previewDetail, _small);
                if (bannerWidth < 420f)
                {
                    if (singlePoint)
                    {
                        GUILayout.BeginHorizontal();
                        GUILayout.Label("YAW " + Mathf.RoundToInt(Game.SnowCannonYaw) + "°", _small, GUILayout.ExpandWidth(true));
                        if (GUILayout.Button("−15°", _smallButton, GUILayout.Width(54f), GUILayout.Height(26f))) Game.RotateSnowCannon(-15f);
                        if (GUILayout.Button("+15°", _smallButton, GUILayout.Width(54f), GUILayout.Height(26f))) Game.RotateSnowCannon(15f);
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.BeginHorizontal();
                    GUI.enabled = string.IsNullOrEmpty(Game.PendingWarning);
                    if (GUILayout.Button("CONFIRM  ·  " + LoanBook.FormatMoney(Game.PendingCost), _button, GUILayout.ExpandWidth(true), GUILayout.Height(28f)))
                        Game.ConfirmPendingBuild();
                    GUI.enabled = true;
                    if (GUILayout.Button("CANCEL", _smallButton, GUILayout.Width(72f), GUILayout.Height(28f)))
                        Game.CancelTool();
                    GUILayout.EndHorizontal();
                }
                else
                {
                GUILayout.BeginHorizontal();
                if (singlePoint)
                {
                    if (GUILayout.Button("−15°", _smallButton, GUILayout.Width(54f), GUILayout.Height(26f))) Game.RotateSnowCannon(-15f);
                    if (GUILayout.Button("+15°", _smallButton, GUILayout.Width(54f), GUILayout.Height(26f))) Game.RotateSnowCannon(15f);
                }
                GUILayout.FlexibleSpace();
                GUI.enabled = string.IsNullOrEmpty(Game.PendingWarning);
                if (GUILayout.Button("CONFIRM  ·  " + LoanBook.FormatMoney(Game.PendingCost), _button, GUILayout.Width(Mathf.Min(210f, banner.width * 0.42f)), GUILayout.Height(28f)))
                    Game.ConfirmPendingBuild();
                GUI.enabled = true;
                if (GUILayout.Button("CANCEL", _smallButton, GUILayout.Width(72f), GUILayout.Height(28f)))
                    Game.CancelTool();
                GUILayout.EndHorizontal();
                }
                GUILayout.EndArea();
                return;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(singlePoint ? "Yaw " + Mathf.RoundToInt(Game.SnowCannonYaw) + "°  ·  Q / E rotate 15°"
                : singlePoint || Game.HasFirstPoint
                ? "Cost " + LoanBook.FormatMoney(Game.PendingCost) + (Game.PendingWarning.Length > 0 ? "  <color=#ff6b5e>" + Game.PendingWarning + "</color>" : "")
                : "Right-drag to orbit, scroll to zoom", _small);
            if (singlePoint)
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("↶  −15°", _smallButton, GUILayout.Width(78f), GUILayout.Height(28f)))
                    Game.RotateSnowCannon(-15f);
                if (GUILayout.Button("+15°  ↷", _smallButton, GUILayout.Width(78f), GUILayout.Height(28f)))
                    Game.RotateSnowCannon(15f);
            }
            GUILayout.EndHorizontal();
            if (singlePoint && Game.PendingWarning.Length > 0)
                GUILayout.Label("Cost " + LoanBook.FormatMoney(Game.PendingCost) + "  ·  " + Game.PendingWarning, _small);
            GUILayout.EndArea();
        }

        private void DrawToast()
        {
            if (!Game.StatusVisible)
                return;
            float toastWidth = Mathf.Min(620f, Screen.width - 24f);
            _toast = new Rect(12f, Screen.height - 74f, toastWidth, 60f);
            GUI.color = new Color(0.06f, 0.08f, 0.11f, 0.92f);
            GUI.DrawTexture(_toast, Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.62f, 0.2f, 1f);
            GUI.DrawTexture(new Rect(_toast.x, _toast.y, 3f, _toast.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(_toast.x + 12f, _toast.y + 8f, _toast.width - 24f, _toast.height - 16f), Game.Status, _wrap);
        }

        private void DrawMountainReadout()
        {
            ResortSim sim = Game.Sim;
            float width = Mathf.Clamp(Screen.width * 0.19f, 220f, 292f);
            Rect panel = new Rect(Screen.width - width - 16f, 146f, width, 220f);
            DrawRetroPanel(panel, new Color(0.055f, 0.085f, 0.125f, 0.93f));
            GUI.Label(new Rect(panel.x + 12f, panel.y + 9f, panel.width - 24f, 20f), "MOUNTAIN STATUS", _h2);

            GUI.color = new Color(0.95f, 0.68f, 0.29f);
            GUI.DrawTexture(new Rect(panel.x + 12f, panel.y + 34f, panel.width - 24f, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            string weather = WeatherSystem.Describe(sim.CurrentWeather).ToUpper();
            string glyph = WeatherGlyph(sim.CurrentWeather);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 41f, panel.width - 24f, 24f),
                glyph + "  " + weather + "  /  " + Mathf.RoundToInt((float)sim.Temperature) + "°C", _label);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 66f, panel.width - 24f, 19f),
                "WB " + Mathf.RoundToInt((float)sim.Weather.WetBulbTemperature) + "°C  ·  RH " +
                Mathf.RoundToInt((float)sim.Weather.RelativeHumidity) + "%  ·  WIND " +
                Mathf.RoundToInt((float)sim.Weather.WindSpeedKph), _small);

            int openRuns = 0;
            int servedRuns = 0;
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                if (sim.Runs[i].IsOpen && sim.Runs[i].SnowDepthCm >= 24.0) openRuns++;
                if (sim.Runs[i].IsOpen && sim.Runs[i].Served && sim.Runs[i].SnowDepthCm >= 24.0) servedRuns++;
            }

            int runningLifts = 0;
            for (int i = 0; i < sim.Lifts.Count; i++)
                if (sim.Lifts[i].IsOpen) runningLifts++;

            GUI.Label(new Rect(panel.x + 12f, panel.y + 88f, panel.width - 24f, 19f),
                "PISTES  " + servedRuns + " / " + openRuns + " OPEN & SERVED", _small);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 108f, panel.width - 24f, 19f),
                "LIFTS  " + runningLifts + " / " + sim.Lifts.Count + " RUNNING", _small);

            int powder = 0, groomed = 0, packed = 0, ice = 0;
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                if (!sim.Runs[i].IsOpen) continue;
                switch (sim.Runs[i].Surface)
                {
                    case SnowSurface.Powder: powder++; break;
                    case SnowSurface.Groomed: groomed++; break;
                    case SnowSurface.Ice: ice++; break;
                    default: packed++; break;
                }
            }
            GUI.Label(new Rect(panel.x + 12f, panel.y + 124f, panel.width - 24f, 19f),
                "PWD " + powder + "  ·  GRM " + groomed + "  ·  PCK " + packed + "  ·  ICE " + ice, _small);

            Rect snow = new Rect(panel.x + 12f, panel.y + 148f, panel.width - 24f, 9f);
            DrawBar(snow, (float)sim.AverageSnowQuality / 100f, QualityColor(sim.AverageSnowQuality), new Color(0.12f, 0.18f, 0.23f));
            GUI.Label(new Rect(panel.x + 12f, panel.y + 160f, panel.width - 24f, 18f),
                "SURFACE QUALITY  " + Mathf.RoundToInt((float)sim.AverageSnowQuality) + "%", _metricLabel);
            Rect depth = new Rect(panel.x + 12f, panel.y + 186f, panel.width - 24f, 9f);
            DrawBar(depth, Mathf.Clamp01((float)(sim.SnowpackCm / 320.0)),
                sim.SnowpackCm < ResortSim.SeasonCloseSnowpackCm * 2.0 ? new Color(1f, 0.52f, 0.32f) : new Color(0.58f, 0.84f, 1f),
                new Color(0.12f, 0.18f, 0.23f));
            GUI.Label(new Rect(panel.x + 12f, panel.y + 198f, panel.width - 24f, 20f),
                "BASE DEPTH  " + Mathf.RoundToInt((float)sim.SnowpackCm) + " cm  ·  CLOSE <25", _metricLabel);
        }

        private static string WeatherGlyph(WeatherKind weather)
        {
            switch (weather)
            {
                case WeatherKind.Clear: return "☀";
                case WeatherKind.Flurries: return "❄";
                case WeatherKind.PowderDump: return "✳";
                case WeatherKind.Overcast: return "☁";
                case WeatherKind.Rain: return "☂";
                case WeatherKind.WarmSpell: return "◉";
                case WeatherKind.Storm: return "⚡";
                default: return "◇";
            }
        }

        private void DrawSkiOverlay()
        {
            float speed = Mathf.Max(0f, Game.Skier.SpeedKmh);
            float overlayWidth = Mathf.Min(280f, Screen.width - 36f);
            Rect overlay = new Rect(18f, Screen.height - 182f, overlayWidth, 156f);
            DrawRetroPanel(overlay, new Color(0.05f, 0.09f, 0.14f, 0.92f));
            GUI.Label(new Rect(overlay.x + 14f, overlay.y + 8f, 190f, 18f), "MOUNTAIN RADIO  /  LIVE", _metricLabel);
            GUI.color = new Color(0.96f, 0.68f, 0.25f);
            GUI.DrawTexture(new Rect(overlay.x + 14f, overlay.y + 30f, overlay.width - 28f, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(overlay.x + 12f, overlay.y + 34f, Mathf.Min(150f, overlay.width - 96f), 52f), Mathf.RoundToInt(speed).ToString(), _h1);
            GUI.Label(new Rect(overlay.x + overlay.width - 86f, overlay.y + 53f, 80f, 24f), "KM/H", _h2);
            Rect speedTrack = new Rect(overlay.x + 14f, overlay.y + 88f, overlay.width - 28f, 10f);
            DrawBar(speedTrack, speed / 100f, speed > 70f ? new Color(0.95f, 0.38f, 0.28f) : new Color(0.38f, 0.78f, 0.88f), new Color(0.11f, 0.16f, 0.21f));
            GUI.Label(new Rect(overlay.x + 14f, overlay.y + 102f, overlay.width - 28f, 20f),
                "VERT " + Mathf.RoundToInt(Game.Skier.Vertical) + " M    /    TOP " + Mathf.RoundToInt(Game.Skier.TopSpeedKmh) + " KM/H", _small);
            Run skiRun = Game.Sim != null && Game.SelectedRunId >= 0 ? Game.Sim.FindRun(Game.SelectedRunId) : null;
            string bestText = skiRun != null && skiRun.BestSkiSeconds > 0.0
                ? "  ·  BEST " + ResortSim.FormatSkiTime(skiRun.BestSkiSeconds) : "";
            GUI.Label(new Rect(overlay.x + 14f, overlay.y + 122f, overlay.width - 28f, 20f),
                "TIME " + ResortSim.FormatSkiTime(Game.Skier.ElapsedSeconds) + "  ·  GATES " +
                Game.Skier.GatesPassed + "/" + Game.Skier.GatesTotal + bestText, _small);

            float controlsWidth = Mathf.Min(282f, Screen.width - 36f);
            Rect controls = new Rect(Screen.width - controlsWidth - 18f, Screen.height - 104f, controlsWidth, 78f);
            DrawRetroPanel(controls, new Color(0.05f, 0.09f, 0.14f, 0.88f));
            GUI.Label(new Rect(controls.x + 12f, controls.y + 8f, controls.width - 24f, 18f),
                Screen.width < 540f ? "A/D CARVE  ·  W TUCK  ·  S BRAKE" : "A / D  CARVE     W  TUCK / ACCELERATE     S  BRAKE", _metricLabel);
            GUI.Label(new Rect(controls.x + 12f, controls.y + 34f, controls.width - 24f, 22f),
                Screen.width < 540f ? "SPACE JUMP  ·  R RESTART  ·  F EXIT" : "SPACE  JUMP     R  RESTART RUN     F  RETURN TO RESORT", _small);

            if (Game.Skier.Finished)
            {
                float doneWidth = Mathf.Min(480f, Screen.width - 24f);
                Rect done = new Rect((Screen.width - doneWidth) * 0.5f, Screen.height * 0.35f, doneWidth, 74f);
                GUI.Box(done, GUIContent.none, _panelStyle);
                GUILayout.BeginArea(new Rect(done.x + 14f, done.y + 10f, done.width - 28f, done.height - 20f));
                GUILayout.Label(Game.Skier.Result, _label);
                GUILayout.Label("Returning to the resort...", _small);
                GUILayout.EndArea();
            }
        }

        private static void DrawRetroPanel(Rect rect, Color fill)
        {
            GUI.color = new Color(0.035f, 0.055f, 0.08f, 0.72f);
            GUI.DrawTexture(new Rect(rect.x + 4f, rect.y + 4f, rect.width, rect.height), Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(0.35f, 0.72f, 0.83f, 0.95f);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 2f, rect.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.96f, 0.68f, 0.25f, 0.95f);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - 3f, rect.width, 3f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        // ---- Small drawing helpers -------------------------------------------

        /// <summary>Full inspection card for the lift selected on the mountain or in the fleet list.</summary>
        private void DrawLiftInspection(ResortSim sim, int liftId)
        {
            Lift lift = sim.FindLift(liftId);
            if (lift == null)
            {
                Game.ClearLiftSelection();
                return;
            }
            LiftInspectionReport report = sim.InspectLift(liftId);

            GUILayout.BeginVertical(_card);
            GUILayout.BeginHorizontal();
            GUILayout.Label("INSPECTION · " + report.Headline, _h2);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Focus", _smallButton, GUILayout.Width(54f)))
                Game.FocusLift(liftId);
            if (GUILayout.Button("Close", _smallButton, GUILayout.Width(54f)))
            {
                Game.ClearLiftSelection();
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
                return;
            }
            GUILayout.EndHorizontal();

            GUILayout.Label(LiftStatusText(lift) + " · " + report.ConditionText + " drive line · reliability " + report.RiskText +
                " · service " + (report.ServiceDue ? "<color=#ff8a5e>OVERDUE</color>" : "in " + report.DaysUntilService + " days"), _label);
            string servedTrails = "";
            sim.QueryRunsNearTop(lift.TopX, lift.TopZ, ResortSim.LiftServiceRadiusM, _nearRunsScratch, true);
            for (int i = 0; i < _nearRunsScratch.Count; i++)
            {
                Run run = _nearRunsScratch[i];
                servedTrails += (servedTrails.Length > 0 ? " · " : "") + run.Name + " (" + run.DifficultyLabel + ")";
            }
            GUILayout.Label("SERVED TRAILS · " + (servedTrails.Length == 0 ? "none within 140 m" : servedTrails), _small);
            GUILayout.Label("TOWER PLAN · " + TowerSummary(lift), _small);
            GUILayout.Label("BUILD RISK · " + ResortAnalysis.LiftRiskBreakdown(lift), _small);
            GUILayout.Label("Wind " + Mathf.RoundToInt((float)report.CurrentWindKph) + " kph · operating limit " +
                Mathf.RoundToInt((float)report.WindLimitKph) + " kph · " + report.StaffRequired + " operators · " +
                Mathf.RoundToInt((float)report.LineSpeedMps * 10f) / 10f + " m/s", _small);

            for (int i = 0; i < report.Metrics.Count; i++)
            {
                LiftMetric metric = report.Metrics[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(metric.Label, _small, GUILayout.Width(88f));
                GUILayout.Label("<b>" + metric.Value + "</b>", _label, GUILayout.Width(104f));
                GUILayout.Label(metric.Note, _small);
                GUILayout.EndHorizontal();
                Rect bar = GUILayoutUtility.GetRect(Screen.width < 760f ? 180f : 320f, 7f);
                DrawBar(bar, (float)metric.Fraction, ConditionColor(metric.Fraction), new Color(0.14f, 0.19f, 0.25f));
            }

            GUILayout.Label("DRIVE-LINE ASSEMBLIES", _h2);
            for (int i = 0; i < report.Components.Count; i++)
            {
                LiftMetric component = report.Components[i];
                LiftComponent kind = (LiftComponent)i;
                GUILayout.BeginHorizontal();
                GUILayout.Label(component.Label, _small, GUILayout.Width(88f));
                Rect bar = GUILayoutUtility.GetRect(Screen.width < 760f ? 74f : 120f, 10f);
                DrawBar(bar, (float)component.Fraction, ConditionColor(component.Fraction), new Color(0.14f, 0.19f, 0.25f));
                GUILayout.Label(component.Value, _small, GUILayout.Width(42f));
                GUILayout.Label(component.Note, _small);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Replace " + component.Label + " · " +
                    LoanBook.FormatMoney(LiftEngineering.ComponentReplacementCost(lift, kind)), _smallButton, GUILayout.Width(238f)))
                {
                    ResortCommandResult result = Game.ExecuteCommand(ResortCommand.ReplaceLiftComponent(liftId, kind));
                    Game.SetStatus(result.Success ? result.Message : result.Error, 5f);
                }
                GUILayout.EndHorizontal();
            }

            for (int i = 0; i < report.Warnings.Count; i++)
                GUILayout.Label("<color=#ffb04a>! " + report.Warnings[i] + "</color>", _wrap);
            GUILayout.Label("RECOMMENDATION · " + report.Recommendation, _wrap);

            if (!string.IsNullOrEmpty(report.MaintenanceLog))
            {
                GUILayout.Label("MAINTENANCE LOG", _h2);
                string[] lines = report.MaintenanceLog.Split('\n');
                int start = Mathf.Max(0, lines.Length - 4);
                for (int i = start; i < lines.Length; i++)
                    if (!string.IsNullOrEmpty(lines[i]))
                        GUILayout.Label("· " + lines[i], _small);
            }
            GUILayout.EndVertical();
        }

        private static string TowerSummary(Lift lift)
        {
            if (lift.Towers == null || lift.Towers.Length == 0)
                return "no tower survey";
            string spans = "";
            double worstFooting = 0.0;
            double minClearance = double.MaxValue;
            int shown = Mathf.Min(lift.Towers.Length, 10);
            for (int i = 0; i < lift.Towers.Length; i++)
            {
                LiftTower tower = lift.Towers[i];
                worstFooting = System.Math.Max(worstFooting, tower.FootingGrade);
                minClearance = System.Math.Min(minClearance, tower.ClearanceM);
                if (i < shown)
                    spans += Mathf.RoundToInt((float)tower.SpanFromPreviousM) + (i + 1 < shown ? "/" : "");
            }
            if (lift.Towers.Length > shown)
                spans += "/…";
            return lift.Towers.Length + " towers · spans " + spans + " m · worst footing " +
                Mathf.RoundToInt((float)worstFooting) + "% · tower clearance " + Mathf.RoundToInt((float)minClearance) + " m";
        }

        private static string LiftStatusText(Lift lift)
        {
            if (!lift.IsOpen)
                return "<color=#9aa4b2>STOPPED</color>";
            if (lift.WindHold)
                return "<color=#ffb04a>WIND HOLD</color>";
            if (lift.ServiceDue)
                return "<color=#ff8a5e>SERVICE DUE</color>";
            if (lift.MechanicalCondition < 0.55)
                return "<color=#ff8a5e>WORN</color>";
            return "<color=#6fdc9a>RUNNING</color>";
        }

        private static Color ConditionColor(double value)
        {
            if (value >= 0.8) return new Color(0.42f, 0.88f, 0.62f);
            if (value >= 0.6) return new Color(0.82f, 0.85f, 0.45f);
            if (value >= 0.4) return new Color(0.98f, 0.65f, 0.3f);
            return new Color(0.95f, 0.35f, 0.3f);
        }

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
            if (label.StartsWith("Green")) return new Color(0.5f, 0.95f, 0.6f);
            if (label.StartsWith("Blue")) return new Color(0.55f, 0.75f, 1f);
            if (label == "Black" || label == "Black Diamond") return new Color(0.9f, 0.9f, 0.95f);
            return new Color(1f, 0.55f, 0.5f);
        }
    }
}
