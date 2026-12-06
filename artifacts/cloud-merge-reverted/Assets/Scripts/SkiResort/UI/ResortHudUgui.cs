using System.Collections.Generic;
using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace AlpineResort.UI
{
    /// <summary>
    /// The management interface rebuilt on uGUI. Unlike the IMGUI HUD this is a real widget tree:
    /// a scaled canvas, layout groups for every row, a masked scroll view for each panel and the
    /// baked sprites from Resources/Ui as its artwork.
    ///
    /// The hierarchy is constructed once and the values are refreshed in place, so scrolling and
    /// hover state survive the simulation ticking underneath.
    /// </summary>
    public sealed partial class ResortHudUgui : MonoBehaviour, IResortHud
    {
        public ResortGame Game;

        public bool SkiMode { get; set; }
        public bool PhotoMode { get; set; }
        public bool PointerOverUi { get; private set; }
        public bool IsTyping { get; private set; }
        public bool Built { get; private set; }

        private Canvas _canvas;
        private CanvasScaler _scaler;
        private GameObject _canvasObject;
        private GameObject _eventSystem;
        private RectTransform _safe;

        private RectTransform _topBar;
        private RectTransform _rail;
        private RectTransform _panel;
        private RectTransform _panelContent;
        private ScrollRect _panelScroll;
        private Text _panelTitle;
        private RectTransform _minimap;
        private HudMinimap _minimapGraphic;
        private RectTransform _banner;
        private Text _zoomValue;
        private Text _bannerTitle;
        private Text _bannerDetail;
        private RectTransform _toastRoot;
        private RectTransform _tip;
        private Text _tipText;

        private Text _brandTitle;
        private Text _brandSubtitle;
        private Text _seasonText;
        private Text _seasonDetail;
        private HudBar _seasonBar;
        private Text _clockChip;
        private Text _goalsChip;
        private readonly Text[] _chipValues = new Text[8];
        private readonly Button[] _railButtons = new Button[5];
        private readonly Image[] _railBacks = new Image[5];
        private readonly Image[] _railGlyphs = new Image[5];
        private Text _buySnowCannonsLabel;
        private readonly Image[] _speedBacks = new Image[3];
        private readonly Text[] _speedLabels = new Text[3];
        private Button _pauseButton;
        private Image _pauseGlyph;

        private readonly List<System.Action> _globalRefreshers = new List<System.Action>();
        private readonly List<System.Action> _tabRefreshers = new List<System.Action>();
        private readonly List<RectTransform> _blockers = new List<RectTransform>();

        private int _tab;
        private bool _panelOpen;
        private bool _pauseMenu;
        private bool _helpOpen;
        private bool _settingsOpen;
        private bool _summaryDismissed;
        private bool _confirmNewSeason;
        private bool _cursorVisibleBeforePhoto = true;

        private int _builtTab = -1;
        private int _builtRuns = -1;
        private int _builtLifts = -1;
        private int _builtFacilities = -1;
        private int _builtTech = -1;
        private int _builtGoals = -1;
        private int _builtHistory = -1;
        private int _builtLoans = -1;
        private int _builtSnowCannons = -1;
        private double _builtCash = double.NaN;
        private bool _builtSnowmakingUnlocked;
        private string _techSelected = "";
        private float _refreshTimer;
        private float _liveTimer;
        private bool _lastSki;
        private bool _lastPhoto;
        private bool _lastSummary;
        private bool _broken;

        // These read through HudStyle so a density change rebuilds the tree at the new rhythm.
        private static float BarHeight { get { return HudStyle.BarHeight; } }
        private static float RailWidth { get { return HudStyle.RailWidth; } }
        private static float PanelWidth { get { return HudStyle.PanelWidth; } }

        private static readonly string[] TabNames = { "Resort", "Build", "Finance", "Stocks", "Unlocks" };
        private static readonly HudIcon[] TabIcons = { HudIcon.Resort, HudIcon.Build, HudIcon.Finance, HudIcon.Stocks, HudIcon.Research };
        private static readonly string[] TabTips =
        {
            "Resort - weather, piste map, lifts, staff, pricing",
            "Build - cut runs and place lifts",
            "Finance - cash flow, banks and loans",
            "Stocks - market and portfolio",
            "Unlocks - buy tech with cash"
        };

        private void Awake()
        {
            Application.onBeforeRender += OnBeforeRenderHud;
        }

        private void OnDestroy()
        {
            Application.onBeforeRender -= OnBeforeRenderHud;
            HudTooltipTrigger.Active = null;
            if (PhotoMode)
            {
                Cursor.visible = _cursorVisibleBeforePhoto;
                if (Game != null && Game.Orbit != null)
                    Game.Orbit.CinematicOrbit = false;
            }

            // The editor smoke test destroys the HUD outside play mode, where Destroy is not allowed.
            DestroyOwned(ref _canvasObject);
            DestroyOwned(ref _eventSystem);
        }

        private static void DestroyOwned(ref GameObject owned)
        {
            if (owned == null)
                return;

            if (Application.isPlaying)
                Destroy(owned);
            else
                DestroyImmediate(owned);
            owned = null;
        }

        private void OnBeforeRenderHud()
        {
            // Late positioning keeps the tooltip glued to the pointer even when the camera moves.
            if (Built && !PhotoMode)
                UpdateTooltip();
        }

        private bool EnsureBuilt()
        {
            if (Built || _broken)
                return Built;
            if (Game == null || Game.Sim == null || !Game.Ready)
                return false;

            try
            {
                Build();
                Built = true;
            }
            catch (System.Exception exception)
            {
                _broken = true;
                Debug.LogError("uGUI HUD failed to build, falling back to the IMGUI HUD: " + exception);
                Game.UseFallbackHud(exception.GetType().Name + ": " + exception.Message);
            }
            return Built;
        }

        private void Build()
        {
            EnsureEventSystem();
            BuildCanvas();
            BuildTopBar();
            BuildRail();
            BuildPanel();
            BuildMinimap();
            BuildBanner();
            BuildToasts();
            BuildTooltip();
            BuildSkiPanel();
            BuildOverlays();
            RebuildTab();
            Refresh(0f);
            ApplyMode();

            Debug.Log("[HUD] uGUI HUD built - density " + HudStyle.DensityLabel + ", contrast " + HudStyle.ContrastLabel);
            RunSelfTest();
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null)
                return;

            _eventSystem = new GameObject("HUD Event System", typeof(EventSystem));
            _eventSystem.transform.SetParent(transform.parent, false);
#if ENABLE_INPUT_SYSTEM
            _eventSystem.AddComponent<InputSystemUIInputModule>();
#else
            _eventSystem.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildCanvas()
        {
            _canvasObject = new GameObject("HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvasObject.transform.SetParent(transform, false);

            _canvas = _canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            _scaler = _canvasObject.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(UGuiKit.ReferenceWidth, UGuiKit.ReferenceHeight);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.matchWidthOrHeight = 0.5f;
            _scaler.referencePixelsPerUnit = 100f;

            _safe = UGuiKit.Node("Safe Area", _canvasObject.transform);
            UGuiKit.Stretch(_safe);
            _safe.gameObject.AddComponent<HudSafeArea>();
        }

        // ---- Top bar --------------------------------------------------------

        private void BuildTopBar()
        {
            Image backdrop = UGuiKit.Image("Top Bar", _safe, "topbar", 0, Color.white);
            _topBar = backdrop.rectTransform;
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.offsetMin = new Vector2(0f, -BarHeight);
            _topBar.offsetMax = new Vector2(0f, 0f);
            HorizontalLayoutGroup group = backdrop.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = HudStyle.Compact ? 4f : 5f;
            group.padding = HudStyle.Compact ? new RectOffset(8, 8, 4, 4) : new RectOffset(12, 10, 6, 6);
            group.childAlignment = TextAnchor.MiddleLeft;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
            _blockers.Add(_topBar);

            Image rule = UGuiKit.Image("Rule", _topBar, null, 0, HudPalette.Amber);
            RectTransform ruleRect = rule.rectTransform;
            ruleRect.anchorMin = new Vector2(0f, 0f);
            ruleRect.anchorMax = new Vector2(1f, 0f);
            ruleRect.pivot = new Vector2(0.5f, 0f);
            ruleRect.offsetMin = new Vector2(0f, -3f);
            ruleRect.offsetMax = new Vector2(0f, 0f);
            LayoutElement ruleLayout = rule.gameObject.AddComponent<LayoutElement>();
            ruleLayout.ignoreLayout = true;

            VerticalLayoutGroup brand = UGuiKit.Column(_topBar, 0f, 0);
            UGuiKit.Size(brand, 176f, HudStyle.Row(36f));
            _brandTitle = UGuiKit.Line(brand.transform, "GLACIER RIDGE", 15, HudPalette.Text, 19f);
            _brandTitle.fontStyle = FontStyle.Bold;
            _brandSubtitle = UGuiKit.Line(brand.transform, "", 10, HudPalette.Dim, 14f);

            _chipValues[0] = BuildChip(HudIcon.Coin, 108f, "Cash on hand");
            _chipValues[1] = BuildChip(HudIcon.Star, 108f, "Net worth: cash + assets + shares minus debt");
            _chipValues[2] = BuildChip(HudIcon.Down, 96f, "Outstanding debt");
            _chipValues[3] = BuildChip(HudIcon.Staff, 66f, "Skiers on the hill yesterday");
            _chipValues[4] = BuildChip(HudIcon.Snow, 58f, "Average snow quality");
            _chipValues[5] = BuildChip(HudIcon.Ticket, 70f, "Day ticket price");
            _clockChip = BuildChip(HudIcon.Moon, 76f, "Resort clock. Night skiing needs the unlock.");
            _goalsChip = BuildChip(HudIcon.Check, 52f, "Season goals completed. See the Resort tab.");

            UGuiKit.Spacer(_topBar, 6f, 1f, 1f);

            _pauseButton = UGuiKit.IconButton(_topBar, HudIcon.Pause, "Pause or resume (Space)", 32, false, 28);
            _pauseButton.onClick.AddListener(() => Game.TogglePause());
            _pauseGlyph = GlyphOf(_pauseButton);

            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Button button = UGuiKit.Button(_topBar, (i + 1) + "x", () => Game.SetSpeed(index), false, 11);
                UGuiKit.Size(button, 32f, 26f);
                _speedBacks[i] = button.GetComponent<Image>();
                _speedLabels[i] = button.GetComponentInChildren<Text>();
                UGuiKit.Tip(button.gameObject, index == 0 ? "Normal speed (1)" : index == 1 ? "Double speed (2)" : "Quadruple speed (3)");
            }

            Button next = UGuiKit.IconButton(_topBar, HudIcon.Next, "Advance one day (N)", 32, false, 28);
            next.onClick.AddListener(() => Game.AdvanceDay());

            UGuiKit.Spacer(_topBar, 8f, 1f, 0f);

            // The one purchase a new resort always needs next, spelled out where there is room to read it.
            Button buySnow = UGuiKit.Button(_topBar, "", () =>
            {
                Game.BuildSnowCannons();
                _rebuildRequested = _panelOpen;
                Refresh(0f);
            }, true, 10);
            buySnow.name = "Buy Four Snow Cannons";
            _buySnowCannonsLabel = buySnow.GetComponentInChildren<Text>();
            _buySnowCannonsLabel.fontStyle = FontStyle.Bold;
            UGuiKit.Size(buySnow, 214f, HudStyle.TextHeight(28f));
            UGuiKit.Tip(buySnow.gameObject, "Buy four snow cannons - " + UGuiKit.Money(SnowCannonBuildRules.BatchCost));

            UGuiKit.Spacer(_topBar, 6f, 1f, 0f);

            VerticalLayoutGroup season = UGuiKit.Column(_topBar, 1f, 0);
            UGuiKit.Size(season, 100f, HudStyle.Row(36f));
            _seasonText = UGuiKit.Line(season.transform, "", 10, HudPalette.Dim, 12f);
            RectTransform barHolder = UGuiKit.Node("Season Bar", season.transform);
            UGuiKit.Size(barHolder, -1f, 8f);
            Image barBack = UGuiKit.Image("Back", barHolder, null, 0, HudPalette.Track);
            UGuiKit.Stretch(barBack.rectTransform);
            RectTransform fillRect = UGuiKit.Node("Fill", barHolder);
            UGuiKit.Stretch(fillRect);
            _seasonBar = fillRect.gameObject.AddComponent<HudBar>();
            _seasonBar.Amount = 0.2f;
            _seasonBar.Track = new Color(0f, 0f, 0f, 0f);
            _seasonBar.Fill = HudPalette.Amber;
            _seasonBar.raycastTarget = false;
            _seasonDetail = UGuiKit.Line(season.transform, "", 10, HudPalette.Faint, 12f);

            Button toggle = UGuiKit.IconButton(_topBar, HudIcon.Down, "Show or hide the management panel (Tab)", 32, false, 28);
            toggle.onClick.AddListener(TogglePanel);

            _globalRefreshers.Add(RefreshTopBar);
            _globalRefreshers.Add(RefreshSnowmakingRail);
        }

        private Text BuildChip(HudIcon icon, float width, string tooltip)
        {
            HorizontalLayoutGroup row = UGuiKit.Row(_topBar, 4f, new RectOffset(7, 8, 3, 3));
            Image background = row.GetComponent<Image>();
            if (background == null)
                background = row.gameObject.AddComponent<Image>();
            Sprite sprite = UGuiKit.Art("chip", 14);
            background.sprite = sprite;
            background.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            background.color = Color.white;
            background.raycastTarget = true;
            UGuiKit.Size(row, width, HudStyle.ChipHeight);

            Image glyph = UGuiKit.Image("Icon", row.transform, null, 0, HudPalette.Dim);
            glyph.sprite = UGuiKit.IconSprite(icon, true);
            glyph.preserveAspect = true;
            UGuiKit.Size(glyph, 16f, 16f);

            Text value = UGuiKit.Line(row.transform, "", 12, HudPalette.Text, 18f);
            value.fontStyle = FontStyle.Bold;
            UGuiKit.Flexible(value, 1f, 0f);
            UGuiKit.Tip(row.gameObject, tooltip);
            return value;
        }

        private void RefreshSnowmakingRail()
        {
            if (Game == null || Game.Sim == null)
                return;
            if (_buySnowCannonsLabel != null)
                _buySnowCannonsLabel.text = "BUY 4 SNOW CANNONS " + UGuiKit.Money(SnowCannonBuildRules.BatchCost) +
                    "  ·  " + Game.Sim.SnowCannonUnits + " OWNED";
        }

        private void RefreshTopBar()
        {
            ResortSim sim = Game.Sim;
            _brandTitle.text = "GLACIER RIDGE";
            _brandSubtitle.text = "Day " + sim.Day + " - " + WeatherSystem.Describe(sim.CurrentWeather) + " " +
                Mathf.RoundToInt((float)sim.Temperature) + "C";

            _chipValues[0].text = UGuiKit.Money(sim.Cash);
            _chipValues[0].color = sim.Cash >= 0.0 ? HudPalette.Good : HudPalette.Bad;
            _chipValues[1].text = UGuiKit.Money(sim.NetWorth);
            _chipValues[1].color = HudPalette.Warm;
            _chipValues[2].text = UGuiKit.Money(sim.Loans.TotalDebt);
            _chipValues[3].text = Mathf.RoundToInt((float)sim.Last.Guests).ToString("N0");
            _chipValues[4].text = Mathf.RoundToInt((float)sim.AverageSnowQuality).ToString();
            _chipValues[5].text = UGuiKit.Money(sim.TicketPrice);
            _clockChip.text = Game.ClockText;
            _clockChip.color = Game.IsNight ? HudPalette.Cold : HudPalette.Warm;
            _goalsChip.text = sim.Goals.CompletedCount + "/" + sim.Goals.Goals.Count;

            _seasonText.text = "Season " + sim.Day + "/" + ResortSim.SeasonDays;
            _seasonBar.Amount = (float)sim.Day / ResortSim.SeasonDays;
            _seasonBar.SetVerticesDirty();
            _seasonDetail.text = Game.Paused ? "paused" : "day " + Mathf.RoundToInt(Game.DayProgress * 100f) + "%";

            if (_pauseGlyph != null)
                _pauseGlyph.sprite = UGuiKit.IconSprite(Game.Paused ? HudIcon.Play : HudIcon.Pause, false);
            for (int i = 0; i < 3; i++)
            {
                bool active = !Game.Paused && Mathf.Approximately(Game.Speed, i + 1f);
                _speedBacks[i].sprite = UGuiKit.Art(active ? "button-amber" : "button", 16);
                _speedLabels[i].color = active ? new Color(0.09f, 0.10f, 0.12f) : HudPalette.Text;
            }
        }

        // ---- Rail -----------------------------------------------------------

        private void BuildRail()
        {
            Image backdrop = UGuiKit.Image("Rail", _safe, "panel", 24, Color.white);
            _rail = backdrop.rectTransform;
            _rail.anchorMin = new Vector2(0f, 1f);
            _rail.anchorMax = new Vector2(0f, 1f);
            _rail.pivot = new Vector2(0f, 1f);
            _rail.anchoredPosition = new Vector2(10f, -BarHeight - 10f);
            _rail.sizeDelta = new Vector2(RailWidth, 340f);
            HudSlideIn railSlide = backdrop.gameObject.AddComponent<HudSlideIn>();
            railSlide.Distance = 14f;
            VerticalLayoutGroup column = backdrop.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 4f;
            column.padding = new RectOffset(6, 6, 8, 8);
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            _blockers.Add(_rail);

            for (int i = 0; i < TabIcons.Length; i++)
            {
                int index = i;
                Button button = UGuiKit.IconButton(column.transform, TabIcons[i], TabTips[i], 32, false, Mathf.RoundToInt(HudStyle.RailButton));
                button.onClick.AddListener(() => SelectTab(index));
                _railButtons[i] = button;
                _railBacks[i] = button.GetComponent<Image>();
                _railGlyphs[i] = GlyphOf(button);
            }

            LayoutElement railSpacer = UGuiKit.Spacer(column.transform, 1f, 1f, 0f).GetComponent<LayoutElement>();
            railSpacer.flexibleHeight = 1f;

            // The rail is only as wide as one icon, so the labelled purchase control lives in the top bar
            // and in the Resort and Build cards; this button just switches the plant on and off.
            Button snow = UGuiKit.IconButton(column.transform, HudIcon.Snow, "Toggle the snowmaking plant", 32, false, Mathf.RoundToInt(HudStyle.RailButton));
            snow.onClick.AddListener(() =>
            {
                Game.ToggleSnowmaking();
                Refresh(0f);
            });

            Button ski = UGuiKit.IconButton(column.transform, HudIcon.Ski, "Ski a run yourself (F)", 32, false, Mathf.RoundToInt(HudStyle.RailButton));
            ski.onClick.AddListener(() => Game.EnterSkiMode());
        }

        private void SelectTab(int index)
        {
            if (_tab == index)
            {
                _panelOpen = !_panelOpen;
            }
            else
            {
                _tab = index;
                _panelOpen = true;
                _techSelected = "";
                RebuildTab();
            }
            ApplyMode();
        }

        private void TogglePanel()
        {
            _panelOpen = !_panelOpen;
            if (_panelOpen && _builtTab != _tab)
                RebuildTab();
            ApplyMode();
        }

        // ---- Panel ----------------------------------------------------------

        private void BuildPanel()
        {
            Image shell = UGuiKit.Image("Panel", _safe, "panel", 24, Color.white);
            _panel = shell.rectTransform;
            _panel.anchorMin = new Vector2(0f, 1f);
            _panel.anchorMax = new Vector2(0f, 1f);
            _panel.pivot = new Vector2(0f, 1f);
            _panel.anchoredPosition = new Vector2(10f + RailWidth + 8f, -BarHeight - 8f);
            _panel.sizeDelta = new Vector2(PanelWidth, 720f);
            HudSlideIn panelSlide = shell.gameObject.AddComponent<HudSlideIn>();
            panelSlide.Distance = 26f;

            VerticalLayoutGroup column = shell.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 6f;
            column.padding = new RectOffset(10, 10, 10, 10);
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            _blockers.Add(_panel);

            HorizontalLayoutGroup header = UGuiKit.Row(column.transform, 6f, 0);
            UGuiKit.Size(header, -1f, 24f);
            _panelTitle = UGuiKit.Label(header.transform, "Resort", 16, HudPalette.Text);
            _panelTitle.fontStyle = FontStyle.Bold;
            UGuiKit.Flexible(_panelTitle, 1f, 0f);
            UGuiKit.Size(_panelTitle, -1f, 22f);

            Button close = UGuiKit.IconButton(header.transform, HudIcon.Close, "Hide the panel (Tab)", 16, false, 22);
            close.onClick.AddListener(() =>
            {
                _panelOpen = false;
                ApplyMode();
            });

            _panelScroll = UGuiKit.Scroller(column.transform, out _panelContent);
            LayoutElement scrollSize = _panelScroll.GetComponent<LayoutElement>();
            if (scrollSize == null)
                scrollSize = _panelScroll.gameObject.AddComponent<LayoutElement>();
            scrollSize.flexibleHeight = 1f;

            // Panels are laid out against the safe area so tall windows still reach the bottom edge.
            _globalRefreshers.Add(RefreshPanelFrame);
        }

        private void RefreshPanelFrame()
        {
            float height = Mathf.Max(320f, UGuiKit.ReferenceHeight - BarHeight - 26f);
            if (Mathf.Abs(_panel.sizeDelta.y - height) > 0.5f)
                _panel.sizeDelta = new Vector2(PanelWidth, height);

            float railHeight = Mathf.Min(360f, Mathf.Max(220f, height - 40f));
            if (Mathf.Abs(_rail.sizeDelta.y - railHeight) > 0.5f)
                _rail.sizeDelta = new Vector2(RailWidth, railHeight);
        }

        private void RebuildTab()
        {
            if (_panelContent == null)
                return;

            UGuiKit.Clear(_panelContent);
            _tabRefreshers.Clear();

            _panelTitle.text = TabNames[Mathf.Clamp(_tab, 0, TabNames.Length - 1)];
            switch (_tab)
            {
                case 0: BuildResortTab(_panelContent); break;
                case 1: BuildBuildTab(_panelContent); break;
                case 2: BuildFinanceTab(_panelContent); break;
                case 3: BuildStocksTab(_panelContent); break;
                default: BuildUnlockTab(_panelContent); break;
            }

            _builtTab = _tab;
            _builtRuns = Game.Sim.Runs.Count;
            _builtLifts = Game.Sim.Lifts.Count;
            _builtFacilities = Game.Sim.Facilities.Count;
            _builtTech = Game.Sim.Tech.OwnedIds.Count;
            _builtGoals = Game.Sim.Goals.CompletedCount;
            _builtHistory = Game.Sim.History.Count;
            _builtLoans = Game.Sim.Loans.Loans.Count;
            _builtSnowCannons = Game.Sim.SnowCannonUnits;
            _builtCash = Game.Sim.Cash;
            _builtSnowmakingUnlocked = Game.Sim.Tech.SnowmakingUnlocked;
            _builtTool = (int)Game.Tool;
            _builtLiftKind = Game.ToolLiftKind;
            if (_panelScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                _panelScroll.verticalNormalizedPosition = 1f;
            }
        }

        // ---- Minimap --------------------------------------------------------

        private void BuildMinimap()
        {
            Image frame = UGuiKit.Image("Minimap", _safe, "minimap", 16, Color.white);
            _minimap = frame.rectTransform;
            _minimap.anchorMin = new Vector2(1f, 1f);
            _minimap.anchorMax = new Vector2(1f, 1f);
            _minimap.pivot = new Vector2(1f, 1f);
            _minimap.anchoredPosition = new Vector2(-12f, -BarHeight - 10f);
            _minimap.sizeDelta = HudStyle.Compact ? new Vector2(184f, 138f) : new Vector2(208f, 156f);

            RectTransform map = UGuiKit.Node("Graphic", _minimap);
            UGuiKit.Stretch(map, 6f, 6f, 6f, 6f);
            _minimapGraphic = map.gameObject.AddComponent<HudMinimap>();
            _minimapGraphic.raycastTarget = false;

            Button zoomIn = UGuiKit.Button(_minimap, "+", () => AdjustZoom(0.72f), false, 12);
            zoomIn.name = "Zoom In";
            RectTransform zoomInRect = zoomIn.GetComponent<RectTransform>();
            zoomInRect.anchorMin = new Vector2(1f, 1f);
            zoomInRect.anchorMax = new Vector2(1f, 1f);
            zoomInRect.pivot = new Vector2(1f, 1f);
            zoomInRect.anchoredPosition = new Vector2(-7f, -5f);
            UGuiKit.Size(zoomIn, 24f, 22f);
            UGuiKit.Tip(zoomIn.gameObject, "Zoom in one step");

            _zoomValue = UGuiKit.Label(_minimap, "", 8, HudPalette.Faint);
            _zoomValue.name = "Zoom Value";
            _zoomValue.rectTransform.anchorMin = new Vector2(1f, 0f);
            _zoomValue.rectTransform.anchorMax = new Vector2(1f, 0f);
            _zoomValue.rectTransform.pivot = new Vector2(1f, 0f);
            _zoomValue.rectTransform.anchoredPosition = new Vector2(-34f, 5f);
            _zoomValue.rectTransform.sizeDelta = new Vector2(52f, 14f);

            Button zoomOut = UGuiKit.Button(_minimap, "−", () => AdjustZoom(1.39f), false, 12);
            zoomOut.name = "Zoom Out";
            RectTransform zoomOutRect = zoomOut.GetComponent<RectTransform>();
            zoomOutRect.anchorMin = new Vector2(1f, 0f);
            zoomOutRect.anchorMax = new Vector2(1f, 0f);
            zoomOutRect.pivot = new Vector2(1f, 0f);
            zoomOutRect.anchoredPosition = new Vector2(-7f, 5f);
            UGuiKit.Size(zoomOut, 24f, 22f);
            UGuiKit.Tip(zoomOut.gameObject, "Zoom out one step");

            Text label = UGuiKit.Label(_minimap, "N", 9, HudPalette.Dim);
            label.rectTransform.anchorMin = new Vector2(0f, 1f);
            label.rectTransform.anchorMax = new Vector2(0f, 1f);
            label.rectTransform.pivot = new Vector2(0f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(7f, -5f);
            label.rectTransform.sizeDelta = new Vector2(18f, 12f);

            _globalRefreshers.Add(RefreshMinimap);
        }

        private void AdjustZoom(float multiplier)
        {
            if (Game == null || Game.Orbit == null)
                return;
            Game.Orbit.SetZoomDistance(Game.Orbit.Distance * multiplier);
            RefreshMinimap();
        }

        private void RefreshMinimap()
        {
            if (_zoomValue != null && Game != null && Game.Orbit != null)
                _zoomValue.text = Mathf.RoundToInt(Game.Orbit.Distance) + "m";
            if (_minimapGraphic == null)
                return;

            ResortSim sim = Game.Sim;
            _minimapGraphic.Lines.Clear();
            _minimapGraphic.LineColors.Clear();
            _minimapGraphic.Markers.Clear();
            _minimapGraphic.MarkerColors.Clear();
            _minimapGraphic.MarkerSizes.Clear();

            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                _minimapGraphic.Lines.Add(new[]
                {
                    MapPoint(run.TopX, run.TopZ),
                    MapPoint(run.BottomX, run.BottomZ)
                });
                Color colour = run.IsOpen && run.Served ? DifficultyColor(run.DifficultyLabel) : new Color(0.4f, 0.44f, 0.5f);
                colour.a = 0.95f;
                _minimapGraphic.LineColors.Add(colour);
            }

            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                _minimapGraphic.Lines.Add(new[] { MapPoint(lift.BaseX, lift.BaseZ), MapPoint(lift.TopX, lift.TopZ) });
                _minimapGraphic.LineColors.Add(new Color(0.85f, 0.9f, 1f, 0.7f));
            }

            for (int i = 0; i < sim.Facilities.Count; i++)
            {
                Facility facility = sim.Facilities[i];
                Vector3 pad = ResortVisuals.FacilityPad(facility.Slot);
                _minimapGraphic.Markers.Add(MapPoint(pad.x, pad.z));
                _minimapGraphic.MarkerColors.Add(new Color(1f, 0.72f, 0.32f, 0.95f));
                _minimapGraphic.MarkerSizes.Add(2.5f);
            }

            if (Game.Orbit != null)
            {
                _minimapGraphic.Markers.Add(MapPoint(Game.Orbit.Target.x, Game.Orbit.Target.z));
                _minimapGraphic.MarkerColors.Add(new Color(1f, 1f, 1f, 0.95f));
                _minimapGraphic.MarkerSizes.Add(3.5f);
            }

            _minimapGraphic.SetVerticesDirty();
        }

        private static Vector2 MapPoint(float worldX, float worldZ)
        {
            float half = AlpineTerrain.Size * 0.5f;
            float u = Mathf.Clamp01((worldX + half) / (2f * half));
            float v = Mathf.Clamp01((worldZ + half) / (2f * half));
            return new Vector2(u, 1f - v);
        }

        // ---- Build banner ---------------------------------------------------

        private void BuildBanner()
        {
            Image backdrop = UGuiKit.Image("Build Banner", _safe, "panel", 24, Color.white);
            _banner = backdrop.rectTransform;
            _banner.anchorMin = new Vector2(0.5f, 0f);
            _banner.anchorMax = new Vector2(0.5f, 0f);
            _banner.pivot = new Vector2(0.5f, 0f);
            _banner.anchoredPosition = new Vector2(0f, 16f);
            _banner.sizeDelta = new Vector2(HudStyle.Compact ? 500f : 540f, HudStyle.Row(66f));
            VerticalLayoutGroup column = backdrop.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 2f;
            column.padding = new RectOffset(14, 14, 8, 8);
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            _bannerTitle = UGuiKit.Line(column.transform, "", 12, HudPalette.Text, 18f);
            _bannerDetail = UGuiKit.Line(column.transform, "", 10, HudPalette.Dim, 16f);
            _blockers.Add(_banner);
            _globalRefreshers.Add(RefreshBanner);
        }

        private void RefreshBanner()
        {
            if (_banner == null)
                return;
            if (Game.Tool == BuildTool.None)
            {
                _bannerTitle.text = "";
                _bannerDetail.text = "";
                return;
            }

            bool run = Game.Tool == BuildTool.Run;
            _bannerTitle.text = Game.HasFirstPoint
                ? "Click the second point - Esc to cancel"
                : run ? "Click the top of the new run" : "Click the base station";
            _bannerDetail.text = Game.HasFirstPoint
                ? "Cost " + UGuiKit.Money(Game.PendingCost) + (string.IsNullOrEmpty(Game.PendingWarning) ? "" : " - " + Game.PendingWarning)
                : "Right-drag to orbit - scroll or minimap +/- to zoom";
        }

        // ---- Toasts ---------------------------------------------------------

        private sealed class ToastView
        {
            public RectTransform Root;
            public Image Back;
            public Text Label;
            public HudToastFader Fade;
        }

        private readonly List<ToastView> _toasts = new List<ToastView>();

        private void BuildToasts()
        {
            _toastRoot = UGuiKit.Node("Toasts", _safe);
            _toastRoot.anchorMin = new Vector2(0f, 0f);
            _toastRoot.anchorMax = new Vector2(0f, 0f);
            _toastRoot.pivot = new Vector2(0f, 0f);
            _toastRoot.anchoredPosition = new Vector2(12f, 14f);
            _toastRoot.sizeDelta = new Vector2(560f, 10f);
            VerticalLayoutGroup column = _toastRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 6f;
            column.padding = new RectOffset(0, 0, 0, 0);
            column.childAlignment = TextAnchor.LowerLeft;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            ContentSizeFitter fitter = _toastRoot.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _blockers.Add(_toastRoot);

            for (int i = 0; i < 4; i++)
            {
                Image back = UGuiKit.Image("Toast", _toastRoot, "toast-info", 16, Color.white);
                UGuiKit.Size(back, -1f, HudStyle.ToastHeight);
                Text label = UGuiKit.Label(back.transform, "", 11, HudPalette.Text);
                UGuiKit.Stretch(label.rectTransform, 12f, 6f, 12f, 6f);
                label.verticalOverflow = VerticalWrapMode.Truncate;
                ToastView view = new ToastView { Root = back.rectTransform, Back = back, Label = label };
                view.Fade = back.gameObject.AddComponent<HudToastFader>();
                back.gameObject.SetActive(false);
                _toasts.Add(view);
            }
        }

        private void UpdateToasts()
        {
            if (_toasts.Count == 0)
                return;

            List<ResortGame.StatusToast> toasts = Game.Toasts;
            int shown = 0;
            for (int i = toasts.Count - 1; i >= 0 && shown < _toasts.Count; i--)
            {
                ResortGame.StatusToast toast = toasts[i];
                if (Time.unscaledTime >= toast.Until || string.IsNullOrEmpty(toast.Message))
                    continue;

                ToastView view = _toasts[shown];
                view.Fade.Show();
                string art = toast.Kind == 1 ? "toast-ok" : toast.Kind == 2 ? "toast-bad" : "toast-warn";
                Sprite sprite = UGuiKit.Art(art, 16);
                if (sprite != null && view.Back.sprite != sprite)
                    view.Back.sprite = sprite;
                view.Label.text = toast.Message;
                shown++;
            }
            for (int i = shown; i < _toasts.Count; i++)
                _toasts[i].Fade.Hide();
        }

        // ---- Tooltip --------------------------------------------------------

        private void BuildTooltip()
        {
            Image backdrop = UGuiKit.Image("Tooltip", _safe, "tip", 12, Color.white);
            _tip = backdrop.rectTransform;
            _tip.anchorMin = new Vector2(0f, 1f);
            _tip.anchorMax = new Vector2(0f, 1f);
            _tip.pivot = new Vector2(0f, 1f);
            _tip.sizeDelta = new Vector2(320f, 34f);
            _tipText = UGuiKit.Label(backdrop.transform, "", 10, HudPalette.Text);
            UGuiKit.Stretch(_tipText.rectTransform, 8f, 4f, 8f, 4f);
            _tipText.verticalOverflow = VerticalWrapMode.Truncate;
            _tip.gameObject.SetActive(false);
        }

        private void UpdateTooltip()
        {
            if (_tip == null)
                return;

            HudTooltipTrigger trigger = HudTooltipTrigger.Active;
            bool show = trigger != null && !string.IsNullOrEmpty(trigger.Text) && trigger.isActiveAndEnabled;
            if (_tip.gameObject.activeSelf != show)
                _tip.gameObject.SetActive(show);
            if (!show)
                return;

            _tipText.text = trigger.Text;
            Vector2 pointer = PointerPosition();
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_safe, pointer, null, out local))
                return;

            float width = Mathf.Min(340f, Mathf.Max(120f, trigger.Text.Length * 5.6f + 20f));
            _tip.sizeDelta = new Vector2(width, trigger.Text.Length > 52 ? 48f : 34f);
            local += new Vector2(18f, -10f);

            Vector2 size = _safe.rect.size;
            float maxX = size.x * 0.5f - width - 4f;
            float minY = -size.y * 0.5f + 48f;
            local.x = Mathf.Clamp(local.x, -size.x * 0.5f + 4f, maxX);
            local.y = Mathf.Clamp(local.y, minY, size.y * 0.5f - 4f);
            _tip.anchoredPosition = local;
        }

        // ---- Mode -----------------------------------------------------------

        private void ApplyMode()
        {
            bool ski = SkiMode;
            bool photo = PhotoMode;

            SetActive(_topBar, !photo);
            SetActive(_rail, !photo && !ski);
            SetActive(_panel, !photo && !ski && _panelOpen);
            SetActive(_minimap, !photo && !ski);
            SetActive(_toastRoot, !photo);
            SetActive(_banner, !photo && !ski && Game.Tool != BuildTool.None);
            if (_tip != null && photo)
                _tip.gameObject.SetActive(false);

            bool overlaysVisible = !photo;
            SetActive(_dim, overlaysVisible && (_pauseMenu || _helpOpen || _settingsOpen || _stylePromptOpen ||
                (!_summaryDismissed && SummaryVisible())));
            SetActive(_pausePanel, overlaysVisible && _pauseMenu);
            SetActive(_helpPanel, overlaysVisible && _helpOpen);
            SetActive(_settingsPanel, overlaysVisible && _settingsOpen);
            SetActive(_summaryPanel, overlaysVisible && !_summaryDismissed && SummaryVisible() && !_pauseMenu && !_helpOpen);
            SetActive(_stylePanel, overlaysVisible && _stylePromptOpen);
            SetActive(_skiPanel, ski && !photo);

            for (int i = 0; i < _railBacks.Length; i++)
            {
                bool active = _tab == i && _panelOpen && !ski && !photo;
                if (_railBacks[i] != null)
                {
                    _railBacks[i].sprite = UGuiKit.Art(active ? "iconbutton-active" : "iconbutton", 14);
                    if (_railGlyphs[i] != null)
                        _railGlyphs[i].color = active ? new Color(0.08f, 0.09f, 0.11f) : Color.white;
                }
            }

            _lastSki = ski;
            _lastPhoto = photo;
        }

        private static void SetActive(RectTransform rect, bool active)
        {
            if (rect != null && rect.gameObject.activeSelf != active)
                rect.gameObject.SetActive(active);
        }

        private bool SummaryVisible()
        {
            return Game != null && Game.Sim != null && (Game.Sim.SeasonComplete || Game.Sim.Bankruptcy);
        }

        // ---- Frame ----------------------------------------------------------

        private void Update()
        {
            if (Game == null || Game.Sim == null)
                return;

            if (!EnsureBuilt())
                return;

            TryShowStylePrompt();

            if (!PhotoMode && !_stylePromptOpen && TabPressed())
                TogglePanel();

            if (SkiMode != _lastSki || PhotoMode != _lastPhoto)
            {
                ApplyMode();
                if (!SkiMode && !PhotoMode)
                    RebuildTab();
            }

            // The season summary has to appear the moment the last day ends, without a menu click.
            bool summary = !_summaryDismissed && SummaryVisible();
            if (summary != _lastSummary)
            {
                _lastSummary = summary;
                RefreshOverlays();
                ApplyMode();
            }

            if (Game.Tool == BuildTool.None && _banner != null && _banner.gameObject.activeSelf)
                SetActive(_banner, false);
            else if (Game.Tool != BuildTool.None && !SkiMode && !PhotoMode && _banner != null && !_banner.gameObject.activeSelf)
                SetActive(_banner, true);

            if (_panelOpen && !SkiMode && !PhotoMode && _rebuildRequested)
            {
                _rebuildRequested = false;
                RebuildTab();
            }

            if (_panelOpen && !SkiMode && !PhotoMode && TabStructureChanged())
                RebuildTab();

            UpdateToasts();
            UpdateLiveValues();

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.15f;
                Refresh(Time.unscaledDeltaTime);
            }
        }

        private bool TabStructureChanged()
        {
            ResortSim sim = Game.Sim;
            if (sim.Runs.Count != _builtRuns || sim.Lifts.Count != _builtLifts ||
                sim.Facilities.Count != _builtFacilities || sim.History.Count != _builtHistory ||
                sim.Loans.Loans.Count != _builtLoans)
                return true;

            if (_tab == 1 && ((int)Game.Tool != _builtTool || Game.ToolLiftKind != _builtLiftKind ||
                Game.Sim.SnowCannonUnits != _builtSnowCannons || Game.Sim.Cash != _builtCash ||
                Game.Sim.Tech.SnowmakingUnlocked != _builtSnowmakingUnlocked))
                return true;

            int owned = 0;
            for (int i = 0; i < sim.Tech.Nodes.Count; i++)
                if (sim.Tech.Has(sim.Tech.Nodes[i].Id))
                    owned++;
            return owned != _builtTech || sim.Goals.CompletedCount != _builtGoals;
        }

        private void Refresh(float delta)
        {
            for (int i = 0; i < _globalRefreshers.Count; i++)
                _globalRefreshers[i]();
            for (int i = 0; i < _tabRefreshers.Count; i++)
                _tabRefreshers[i]();

            if (_pauseMenu || _helpOpen || _settingsOpen || (!_summaryDismissed && SummaryVisible()))
                RefreshOverlays();

            UpdatePointerState();
        }

        private void UpdateLiveValues()
        {
            _liveTimer -= Time.unscaledDeltaTime;
            if (_liveTimer > 0f)
                return;
            _liveTimer = 0.1f;

            if (SkiMode && Game.Skier != null)
            {
                if (_skiStatus != null)
                    _skiStatus.text = Mathf.RoundToInt(Game.Skier.SpeedKmh) + " km/h";
                RefreshSkiPanel();
            }
        }

        private void UpdatePointerState()
        {
            Vector2 pointer = PointerPosition();
            bool over = false;
            for (int i = 0; i < _blockers.Count; i++)
            {
                RectTransform rect = _blockers[i];
                if (rect == null || !rect.gameObject.activeInHierarchy)
                    continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(rect, pointer, null))
                {
                    over = true;
                    break;
                }
            }

            if (!over)
            {
                RectTransform[] overlays = { _pausePanel, _helpPanel, _settingsPanel, _summaryPanel, _stylePanel, _skiPanel };
                for (int i = 0; i < overlays.Length; i++)
                {
                    if (overlays[i] != null && overlays[i].gameObject.activeInHierarchy &&
                        RectTransformUtility.RectangleContainsScreenPoint(overlays[i], pointer, null))
                    {
                        over = true;
                        break;
                    }
                }
            }

            PointerOverUi = over;
            IsTyping = IsTypingNow();
        }

        private static bool IsTypingNow()
        {
            if (EventSystem.current == null)
                return false;
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected == null)
                return false;
            InputField field = selected.GetComponent<InputField>();
            return field != null;
        }

        private static Vector2 PointerPosition()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current == null)
                return new Vector2(-10000f, -10000f);
            return Mouse.current.position.ReadValue();
#else
            return Input.mousePosition;
#endif
        }

        private static bool TabPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Tab);
#endif
        }

        // ---- Public API -----------------------------------------------------

        public void ResetUi()
        {
            _tab = 0;
            _panelOpen = false;
            _techSelected = "";
            _pauseMenu = false;
            _helpOpen = false;
            _settingsOpen = false;
            _summaryDismissed = false;
            _confirmNewSeason = false;
            _checklistDismissed = false;
            _rebuildRequested = false;
            SkiMode = false;
            SetPhotoMode(false);
            if (Built)
            {
                RebuildTab();
                ApplyMode();
            }
        }

        public void TogglePauseMenu()
        {
            if (SkiMode || PhotoMode || _stylePromptOpen)
                return;
            _pauseMenu = !_pauseMenu;
            if (!_pauseMenu)
                _confirmNewSeason = false;
            if (Built)
            {
                RefreshOverlays();
                ApplyMode();
            }
        }

        public void ToggleHelp()
        {
            _helpOpen = !_helpOpen;
            if (_helpOpen)
                _pauseMenu = false;
            if (Built)
            {
                RefreshOverlays();
                ApplyMode();
            }
        }

        public void HandleEscape()
        {
            if (_stylePromptOpen)
            {
                DismissStylePrompt();
                return;
            }

            if (_helpOpen)
            {
                _helpOpen = false;
            }
            else if (_settingsOpen)
            {
                _settingsOpen = false;
                _pauseMenu = true;
            }
            else if (PhotoMode)
            {
                SetPhotoMode(false);
            }
            else
            {
                _pauseMenu = !_pauseMenu;
                if (!_pauseMenu)
                    _confirmNewSeason = false;
            }
            ApplyMode();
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
            ApplyMode();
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

        /// <summary>
        /// Rebuilds the whole widget tree so a density or contrast change takes effect everywhere.
        /// Panel and tab state are preserved; scroll offsets are not.
        /// </summary>
        public void RebuildForStyle()
        {
            if (!Built)
                return;

            bool wasOpen = _panelOpen;
            int tab = _tab;

            if (_canvasObject != null)
            {
                // Deactivate first so the old canvas stops rendering this frame and the EventSystem
                // clears EventSystem.current before the new tree asks for one.
                _canvasObject.SetActive(false);
                Destroy(_canvasObject);
            }
            if (_eventSystem != null)
            {
                _eventSystem.SetActive(false);
                Destroy(_eventSystem);
                _eventSystem = null;
            }

            _canvasObject = null;
            _canvas = null;
            _scaler = null;
            _safe = null;
            _topBar = null;
            _rail = null;
            _panel = null;
            _panelContent = null;
            _panelScroll = null;
            _panelTitle = null;
            _minimap = null;
            _minimapGraphic = null;
            _banner = null;
            _bannerTitle = null;
            _bannerDetail = null;
            _toastRoot = null;
            _tip = null;
            _tipText = null;
            _brandTitle = null;
            _brandSubtitle = null;
            _seasonText = null;
            _seasonDetail = null;
            _seasonBar = null;
            _clockChip = null;
            _goalsChip = null;
            _pauseButton = null;
            _pauseGlyph = null;
            _buySnowCannonsLabel = null;

            _dim = null;
            _pausePanel = null;
            _helpPanel = null;
            _settingsPanel = null;
            _summaryPanel = null;
            _skiPanel = null;
            _stylePanel = null;
            _styleDensityNote = null;
            _styleContrastNote = null;
            _styleComfortable = null;
            _styleCompact = null;
            _styleStandard = null;
            _styleHighContrast = null;
            _pauseSubtitle = null;
            _pauseNote = null;
            _pauseAutoLabel = null;
            _settingsAutoContrast = null;
            _settingsQuality = null;
            _settingsVolume = null;
            _settingsHud = null;
            _summaryTitle = null;
            _summarySubtitle = null;
            _summaryNumbers = null;
            _summaryGoalsCount = null;
            _skiStatus = null;
            _skiInfo = null;
            _skiResult = null;

            _globalRefreshers.Clear();
            _tabRefreshers.Clear();
            _blockers.Clear();
            _toasts.Clear();
            _summaryGoalLabels.Clear();
            _settingsRefreshers.Clear();

            _builtTab = -1;
            _builtRuns = -1;
            _builtLifts = -1;
            _builtFacilities = -1;
            _builtTech = -1;
            _builtGoals = -1;
            _builtHistory = -1;
            _builtLoans = -1;
            _builtSnowCannons = -1;
            _builtCash = double.NaN;
            _builtSnowmakingUnlocked = false;
            _builtTool = -1;

            Built = false;
            _broken = false;
            _panelOpen = wasOpen;
            _tab = tab;

            EnsureBuilt();
            ApplyMode();
        }

        // ---- Shared widget helpers -----------------------------------------

        private static Image GlyphOf(Button button)
        {
            if (button == null)
                return null;
            Transform glyph = button.transform.Find("Glyph");
            return glyph != null ? glyph.GetComponent<Image>() : null;
        }

        private static Image BackgroundOf(Button button)
        {
            return button != null ? button.GetComponent<Image>() : null;
        }

        /// <summary>Runs a simulation action and reports its message, matching the IMGUI HUD's feedback.</summary>
        private void Act(System.Func<string> action)
        {
            string error = action();
            if (!string.IsNullOrEmpty(error))
                Game.SetStatus(error, 5f);
            else
                Game.SetStatus(Game.Sim.Message, 4f);
            Refresh(0f);
        }

        private void Apply()
        {
            Refresh(0f);
        }

        private static Color QualityColor(double quality)
        {
            if (quality >= 85.0) return new Color(0.55f, 0.95f, 0.65f);
            if (quality >= 65.0) return new Color(0.92f, 0.9f, 0.5f);
            if (quality >= 45.0) return new Color(0.98f, 0.7f, 0.4f);
            return new Color(1f, 0.48f, 0.42f);
        }

        private static Color DifficultyColor(string label)
        {
            if (string.IsNullOrEmpty(label))
                return HudPalette.Dim;
            if (label.StartsWith("Double"))
                return new Color(0.16f, 0.16f, 0.2f);
            if (label.StartsWith("Black"))
                return new Color(0.9f, 0.35f, 0.4f);
            if (label.StartsWith("Red"))
                return new Color(1f, 0.55f, 0.45f);
            if (label.StartsWith("Blue"))
                return new Color(0.5f, 0.72f, 1f);
            return new Color(0.55f, 0.95f, 0.65f);
        }

        private static HudIcon FacilityIcon(FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Restaurant: return HudIcon.Food;
                case FacilityKind.Rental: return HudIcon.Ski;
                case FacilityKind.Lodge: return HudIcon.Bed;
                case FacilityKind.Hotel: return HudIcon.House;
                case FacilityKind.Spa: return HudIcon.Lamp;
                case FacilityKind.TerrainPark: return HudIcon.Bolt;
                default: return HudIcon.House;
            }
        }
    }
}
