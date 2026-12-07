using System.Collections.Generic;
using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace AlpineResort.UI
{
    /// <summary>
    /// The centred overlay panels: pause menu, controls, settings and the season summary. Each is a
    /// scaled panel with its own scroll view, so they fit any window without clipping.
    /// </summary>
    public sealed partial class ResortHudUgui
    {
        private RectTransform _dim;
        private RectTransform _pausePanel;
        private RectTransform _helpPanel;
        private RectTransform _settingsPanel;
        private RectTransform _summaryPanel;
        private RectTransform _boardPanel;
        private RectTransform _skiPanel;

        /// <summary>The one-time "set up your HUD" card shown on a first visit.</summary>
        private RectTransform _stylePanel;
        private Text _styleDensityNote;
        private Text _styleContrastNote;
        private Button _styleComfortable;
        private Button _styleCompact;
        private Button _styleStandard;
        private Button _styleHighContrast;
        private bool _stylePromptOpen;
        private bool _stylePromptChecked;
        private DifficultyPreset _newSeasonDifficulty = DifficultyPreset.Standard;
        private float _stylePromptTimer;

        private Text _pauseSubtitle;
        private Text _pauseNote;
        private Text _newSeasonPreset;
        private Text _newSeasonButtonLabel;
        private Text _pauseDensityLabel;
        private Text _pauseContrastLabel;
        private Text _pauseAutoLabel;
        private Text _settingsAutoContrast;
        private Text _settingsQuality;
        private Text _settingsVolume;
        private Text _settingsHud;
        private Text _summaryTitle;
        private Text _summarySubtitle;
        private Text _summaryNumbers;
        private Text _summaryGoalsCount;
        private Text _summaryAchievementsCount;
        private Text _boardParticipation;
        private readonly Text[] _boardProposalLabels = new Text[4];
        private readonly List<Text> _summaryAchievementLabels = new List<Text>();
        private Text _skiStatus;
        private Text _skiInfo;
        private Text _skiResult;
        private Text _skiTrickStatus;
        private readonly List<Text> _summaryGoalLabels = new List<Text>();

        private void BuildOverlays()
        {
            Image dim = UGuiKit.Image("Dim", _safe, null, 0, new Color(0.015f, 0.03f, 0.05f, 0.76f));
            dim.raycastTarget = true;
            _dim = dim.rectTransform;
            UGuiKit.Stretch(_dim);
            _blockers.Add(_dim);

            BuildPausePanel();
            BuildHelpPanel();
            BuildSettingsPanel();
            BuildSummaryPanel();
            BuildBoardPanel();
            BuildStylePrompt();

            _dim.gameObject.SetActive(false);
            _pausePanel.gameObject.SetActive(false);
            _helpPanel.gameObject.SetActive(false);
            _settingsPanel.gameObject.SetActive(false);
            _summaryPanel.gameObject.SetActive(false);
            _boardPanel.gameObject.SetActive(false);
            _stylePanel.gameObject.SetActive(false);
        }

        private RectTransform CenteredPanel(string name, float width, float height, int padding = 14)
        {
            Image panel = UGuiKit.Image(name, _safe, "panel", 24, Color.white);
            RectTransform rect = panel.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);

            VerticalLayoutGroup column = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 5f;
            column.padding = new RectOffset(padding, padding, padding, padding);
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            // Every centred panel - pause, controls, settings, summary and the first-run card - fades
            // and scales in from here, so no call site has to remember to do it.
            rect.gameObject.AddComponent<HudPanelIn>();
            return rect;
        }

        private HorizontalLayoutGroup PanelHeader(Transform panel, string title, UnityEngine.Events.UnityAction close)
        {
            HorizontalLayoutGroup header = UGuiKit.Row(panel, 6f, 0);
            UGuiKit.Size(header, -1f, 24f);
            Text heading = UGuiKit.Line(header.transform, title, 15, HudPalette.Text, 22f);
            heading.fontStyle = FontStyle.Bold;
            UGuiKit.Flexible(heading, 1f, 0f);
            if (close != null)
            {
                Button button = UGuiKit.IconButton(header.transform, HudIcon.Close, "Close (Esc)", 16, false, 22);
                button.onClick.AddListener(close);
            }
            return header;
        }

        // ---- Pause ----------------------------------------------------------

        private void BuildPausePanel()
        {
            _pausePanel = CenteredPanel("Pause", 400f, 560f, 18);
            PanelHeader(_pausePanel, "PAUSED", () =>
            {
                _pauseMenu = false;
                ApplyMode();
            });
            _pauseSubtitle = UGuiKit.Line(_pausePanel, "", 9, HudPalette.Faint, 16f);

            UGuiKit.Card(_pausePanel, "", out RectTransform body);
            Button resume = UGuiKit.Button(body, "Resume", () =>
            {
                Game.Paused = false;
                _pauseMenu = false;
                ApplyMode();
            }, true, 12);
            UGuiKit.Size(resume, -1f, 32f);

            Button save = UGuiKit.Button(body, "Save now - F5", () =>
            {
                Game.SaveNow();
                Game.SetStatus("Season saved.", 3f, 1);
            }, false, 12);
            UGuiKit.Size(save, -1f, 28f);

            Button settings = UGuiKit.Button(body, "Settings", () => OpenSettings(true), false, 12);
            UGuiKit.Size(settings, -1f, 28f);

            Button help = UGuiKit.Button(body, "Controls and tips - F1", () =>
            {
                _helpOpen = true;
                _pauseMenu = false;
                RefreshOverlays();
                ApplyMode();
            }, false, 12);
            UGuiKit.Size(help, -1f, 28f);

            Button photo = UGuiKit.Button(body, "Photo mode - H", TogglePhotoMode, false, 12);
            UGuiKit.Size(photo, -1f, 28f);

            float styleRowHeight = HudStyle.Row(26f);
            Button densityToggle = UGuiKit.Button(body, "", () => Game.ToggleHudDensity(), false, 11);
            UGuiKit.Size(densityToggle, -1f, styleRowHeight);
            _pauseDensityLabel = densityToggle.GetComponentInChildren<Text>();
            UGuiKit.Tip(densityToggle.gameObject, "Compact tightens the HUD; F2 cycles it anywhere");

            Button contrastToggle = UGuiKit.Button(body, "", () => Game.ToggleHudContrast(), false, 11);
            UGuiKit.Size(contrastToggle, -1f, styleRowHeight);
            _pauseContrastLabel = contrastToggle.GetComponentInChildren<Text>();
            UGuiKit.Tip(contrastToggle.gameObject, "High contrast keeps the HUD readable over bright snow; F4 toggles it");

            Button autoToggle = UGuiKit.Button(body, "", () => Game.ToggleHudAutoContrast(), false, 11);
            UGuiKit.Size(autoToggle, -1f, styleRowHeight);
            _pauseAutoLabel = autoToggle.GetComponentInChildren<Text>();
            UGuiKit.Tip(autoToggle.gameObject, "Lets the HUD raise contrast by itself in bright sun");

            float seasonRowHeight = HudStyle.Row(32f);
            HorizontalLayoutGroup seasonRow = UGuiKit.Row(body, 6f, 0);
            UGuiKit.Size(seasonRow, -1f, seasonRowHeight);
            Button newSeason = UGuiKit.Button(seasonRow.transform, "Start a new season", () =>
            {
                if (!_confirmNewSeason)
                {
                    _confirmNewSeason = true;
                    RefreshOverlays();
                    return;
                }
                _confirmNewSeason = false;
                _pauseMenu = false;
                Game.StartNewSeason(_newSeasonDifficulty);
                ResetUi();
            }, false, 11);
            _newSeasonButtonLabel = newSeason.GetComponentInChildren<Text>();
            UGuiKit.Flexible(newSeason, 1f, 0f);
            UGuiKit.Size(newSeason, -1f, seasonRowHeight);

            Text preset = UGuiKit.Line(body, "", 10, HudPalette.Dim, 16f);
            UGuiKit.Flexible(preset, 0f, 1f);
            HorizontalLayoutGroup presetButtons = UGuiKit.Row(body, 5f, 0);
            UGuiKit.Size(presetButtons, -1f, 27f);
            foreach (DifficultyPreset difficulty in new[] { DifficultyPreset.Relaxed, DifficultyPreset.Standard, DifficultyPreset.Challenging })
            {
                DifficultyPreset choice = difficulty;
                Button presetButton = UGuiKit.Button(presetButtons.transform, DifficultyPresets.Name(choice), () =>
                {
                    _newSeasonDifficulty = choice;
                    RefreshOverlays();
                }, choice == _newSeasonDifficulty, 9);
                UGuiKit.Flexible(presetButton, 1f, 0f);
            }
            _newSeasonPreset = preset;
            _pauseNote = UGuiKit.Wrapped(_pausePanel, "", 9, HudPalette.Faint, 30f);
            RefreshPauseNewSeasonButton();
        }

        private void RefreshPauseNewSeasonButton()
        {
            if (_newSeasonButtonLabel != null)
                _newSeasonButtonLabel.text = _confirmNewSeason ? "Confirm new season" : "Start a new season";
        }

        // ---- Style preview --------------------------------------------------

        /// <summary>
        /// A sample card for all four density and contrast combinations, built at their own settings
        /// so the player can see what they are choosing before they choose it. Clicking one applies
        /// that combination.
        /// </summary>
        private void BuildStylePreview(Transform parent)
        {
            Text heading = UGuiKit.Line(parent, "PREVIEW", 11, HudPalette.Amber, 16f);
            heading.fontStyle = FontStyle.Bold;
            UGuiKit.Wrapped(parent,
                "The same card in each mode. Click a sample to apply it; the rows above do the same thing.",
                9, HudPalette.Faint, 26f);

            PreviewRow(parent, HudDensity.Comfortable, "Comfortable");
            PreviewRow(parent, HudDensity.Compact, "Compact");
        }

        private void PreviewRow(Transform parent, HudDensity density, string densityName)
        {
            HorizontalLayoutGroup row = UGuiKit.Row(parent, 6f, 0);
            BuildPreviewCell(row.transform, density, false, densityName + " - Standard");
            BuildPreviewCell(row.transform, density, true, densityName + " - High contrast");
        }

        /// <summary>
        /// Palette and metrics are static and read while a widget is created, so the only faithful way
        /// to draw a mode that is not active is to hold those statics at the sampled mode for the
        /// duration of the build and put them back afterwards. Nothing is saved and no rebuild is
        /// requested, so the sample cannot leak into the live HUD.
        /// </summary>
        private void BuildPreviewCell(Transform parent, HudDensity density, bool highContrast, string caption)
        {
            bool compact = density == HudDensity.Compact;
            float captionHeight = HudStyle.TextHeight(12f);

            RectTransform cell = UGuiKit.Node("Preview", parent);
            VerticalLayoutGroup column = cell.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 2f;
            column.padding = new RectOffset(0, 0, 0, 0);
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            UGuiKit.Flexible(cell, 1f, 0f);
            UGuiKit.Size(cell, -1f, (compact ? 54f : 62f) + captionHeight + 2f);

            Text label = UGuiKit.Line(cell, caption, 8, HudPalette.Faint, 12f);
            label.alignment = TextAnchor.MiddleCenter;

            HudDensity savedDensity = HudStyle.Density;
            bool savedContrast = HudStyle.HighContrast;
            bool savedAuto = HudStyle.AutoContrastActive;
            HudStyle.Density = density;
            HudStyle.HighContrast = highContrast;
            HudStyle.AutoContrastActive = false;
            try
            {
                Image card = UGuiKit.Card(cell, "", out RectTransform body);
                UGuiKit.Size(card, -1f, compact ? 54f : 62f);
                card.raycastTarget = true;

                Button button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                ColorBlock colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
                colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                colors.selectedColor = Color.white;
                colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
                colors.fadeDuration = 0.06f;
                button.colors = colors;
                button.onClick.AddListener(() => ApplyPreview(density, highContrast));
                UGuiKit.PressFeedback(button);
                UGuiKit.Tip(card.gameObject, "Apply " + caption);

                UGuiKit.Line(body, "Piste 3", 11, HudPalette.Text, 14f);
                UGuiKit.Line(body, "Fresh 12 cm - open", 9, HudPalette.Faint, 12f);
                Image bar = UGuiKit.Image("Rule", body.transform, null, 0, HudPalette.Amber);
                bar.raycastTarget = false;
                UGuiKit.Size(bar, 46f, 3f);
            }
            finally
            {
                HudStyle.Density = savedDensity;
                HudStyle.HighContrast = savedContrast;
                HudStyle.AutoContrastActive = savedAuto;
            }
        }

        /// <summary>A sample click applies its combination in a single rebuild.</summary>
        private void ApplyPreview(HudDensity density, bool highContrast)
        {
            bool changed = HudStyle.Compact != (density == HudDensity.Compact) ||
                HudStyle.HighContrast != highContrast;

            HudStyle.Density = density;
            HudStyle.HighContrast = highContrast;
            HudStyle.Save();

            if (changed)
                Game.RefreshHudStyle();
            else
                RefreshOverlays();
        }

        private void OpenSettings(bool fromPause)
        {
            _settingsOpen = true;
            if (fromPause)
                _pauseMenu = false;
            RefreshOverlays();
            ApplyMode();
        }

        // ---- Help -----------------------------------------------------------

        private void BuildHelpPanel()
        {
            _helpPanel = CenteredPanel("Help", 620f, 620f, 16);
            PanelHeader(_helpPanel, "CONTROLS AND HOW IT WORKS", () =>
            {
                _helpOpen = false;
                ApplyMode();
            });

            ScrollRect scroll = UGuiKit.Scroller(_helpPanel, out RectTransform content);
            HardFlexible(scroll, 1f);
            Section(content, "CAMERA", "WASD or arrows pan - Shift 3x faster - right-drag orbits - Q/E rotate - R resets - scroll or +/- zooms");
            Section(content, "TIME", "Space pauses - 1/2/3 sets 1x, 2x, 4x - N skips to tomorrow - the clock runs 07:00 to 03:00");
            Section(content, "BUILDING", "Build tab: cut pistes, choose a lift type, and buy facilities. Click two points on the mountain for runs and lifts. A run earns only when a lift tops out within 140 m of it.");
            Section(content, "FACILITIES", "Restaurant, rental, lodge, terrain park, hotel and spa each need their unlock in the Unlocks tab. They earn per guest, need staff, and can be upgraded to level 2 for 60% more revenue.");
            Section(content, "UNLOCKS", "Every node is bought once with cash and owned immediately. Night skiing lights the pistes and adds two hours of lift capacity.");
            Section(content, "SKIING", "F drops you onto any open, lift-served run. A/D turn - W or Shift tucks - S brakes - Space jumps - R restarts - F or Esc returns. Your best time is saved per run.");
            Section(content, "SEASON", "The season runs 150 days. Four goals track guests, net worth, reputation and the village. The game autosaves every day and resumes from that save.");
            Section(content, "KEYS", "Tab panel - F1 this help - H photo mode - F5 save - Esc pause menu");
        }

        private static void HardFlexible(ScrollRect scroll, float height)
        {
            LayoutElement element = scroll.GetComponent<LayoutElement>();
            if (element == null)
                element = scroll.gameObject.AddComponent<LayoutElement>();
            element.flexibleHeight = height;
            element.preferredHeight = -1f;
        }

        private static void Section(Transform parent, string title, string text)
        {
            Text heading = UGuiKit.Line(parent, title, 11, HudPalette.Amber, 16f);
            heading.fontStyle = FontStyle.Bold;
            UGuiKit.Wrapped(parent, text, 10, HudPalette.Dim, 46f);
        }

        // ---- Settings -------------------------------------------------------

        private void BuildSettingsPanel()
        {
            _settingsPanel = CenteredPanel("Settings", 460f, 520f, 16);
            PanelHeader(_settingsPanel, "SETTINGS", () =>
            {
                _settingsOpen = false;
                _pauseMenu = true;
                RefreshOverlays();
                ApplyMode();
            });

            ScrollRect scroll = UGuiKit.Scroller(_settingsPanel, out RectTransform content);
            HardFlexible(scroll, 1f);

            Text graphics = UGuiKit.Line(content, "GRAPHICS", 11, HudPalette.Amber, 16f);
            graphics.fontStyle = FontStyle.Bold;

            Button quality = UGuiKit.Button(content, "", () => Game.CycleQuality(), false, 11);
            UGuiKit.Size(quality, -1f, 28f);
            _settingsQuality = quality.GetComponentInChildren<Text>();

            Button shadows = UGuiKit.Button(content, "", () => Game.SetHighShadows(!Game.HighShadows), false, 11);
            UGuiKit.Size(shadows, -1f, 28f);
            Text shadowLabel = shadows.GetComponentInChildren<Text>();

            Button snowfall = UGuiKit.Button(content, "", () => Game.SetSnowfallEnabled(!Game.SnowfallEnabled), false, 11);
            UGuiKit.Size(snowfall, -1f, 28f);
            Text snowLabel = snowfall.GetComponentInChildren<Text>();

            Button sparkle = UGuiKit.Button(content, "", () => Game.SetSparkles(!Game.SparklesEnabled), false, 11);
            UGuiKit.Size(sparkle, -1f, 28f);
            Text sparkleLabel = sparkle.GetComponentInChildren<Text>();

            Text postLabel = UGuiKit.Line(content, "POST-PROCESSING", 11, HudPalette.Amber, 16f);
            postLabel.fontStyle = FontStyle.Bold;

            Button bloom = UGuiKit.Button(content, "", () => Game.SetBloom(!Game.BloomEnabled), false, 11);
            UGuiKit.Size(bloom, -1f, 28f);
            Text bloomLabel = bloom.GetComponentInChildren<Text>();
            UGuiKit.Tip(bloom.gameObject, "Smears lamps, windows and the sun into a glow. Off is cheaper and flatter");

            Button grain = UGuiKit.Button(content, "", () => Game.SetGrain(!Game.GrainEnabled), false, 11);
            UGuiKit.Size(grain, -1f, 28f);
            Text grainLabel = grain.GetComponentInChildren<Text>();
            UGuiKit.Tip(grain.gameObject, "Film grain over the whole frame. Only the High preset draws it");

            Button aberration = UGuiKit.Button(content, "", () => Game.SetAberration(!Game.AberrationEnabled), false, 11);
            UGuiKit.Size(aberration, -1f, 28f);
            Text aberrationLabel = aberration.GetComponentInChildren<Text>();
            UGuiKit.Tip(aberration.gameObject, "Colour fringing at the frame edge, stronger at ski speed. High preset only");

            Button dof = UGuiKit.Button(content, "", () => Game.SetDepthOfField(!Game.DepthOfFieldEnabled), false, 11);
            UGuiKit.Size(dof, -1f, 28f);
            Text dofLabel = dof.GetComponentInChildren<Text>();
            UGuiKit.Tip(dof.gameObject, "Defocuses the far ridges, which only happens in photo mode (H)");

            Text sceneryLabel = UGuiKit.Line(content, "SKY AND SCENERY", 11, HudPalette.Amber, 16f);
            sceneryLabel.fontStyle = FontStyle.Bold;

            Button sky = UGuiKit.Button(content, "", () => Game.SetPaintedSky(!Game.PaintedSkyEnabled), false, 11);
            UGuiKit.Size(sky, -1f, 28f);
            Text skyLabel = sky.GetComponentInChildren<Text>();
            UGuiKit.Tip(sky.gameObject,
                "The painted dome, clouds, aurora and the sun and moon discs. Off falls back to the plain procedural skybox");

            Button scenery = UGuiKit.Button(content, "", () => Game.SetSceneryFx(!Game.SceneryFxEnabled), false, 11);
            UGuiKit.Size(scenery, -1f, 28f);
            Text sceneryFxLabel = scenery.GetComponentInChildren<Text>();
            UGuiKit.Tip(scenery.gameObject, "Chimney smoke, steam, the ground blizzard, ridge spindrift and the birds");

            Text interfaceLabel = UGuiKit.Line(content, "INTERFACE", 11, HudPalette.Amber, 16f);
            interfaceLabel.fontStyle = FontStyle.Bold;

            Button hudRenderer = UGuiKit.Button(content, "", () => Game.ToggleHudRenderer(), false, 11);
            UGuiKit.Size(hudRenderer, -1f, 28f);
            _settingsHud = hudRenderer.GetComponentInChildren<Text>();

            Button density = UGuiKit.Button(content, "", () => Game.ToggleHudDensity(), false, 11);
            UGuiKit.Size(density, -1f, 28f);
            Text densityLabel = density.GetComponentInChildren<Text>();
            UGuiKit.Tip(density.gameObject, "Compact tightens rows, text and cards so more of the panel fits on screen");

            Button contrast = UGuiKit.Button(content, "", () => Game.ToggleHudContrast(), false, 11);
            UGuiKit.Size(contrast, -1f, 28f);
            Text contrastLabel = contrast.GetComponentInChildren<Text>();
            UGuiKit.Tip(contrast.gameObject, "High contrast brightens labels and darkens panels for reading over sunlit snow");

            Button autoContrast = UGuiKit.Button(content, "", () => Game.ToggleHudAutoContrast(), false, 11);
            UGuiKit.Size(autoContrast, -1f, 28f);
            _settingsAutoContrast = autoContrast.GetComponentInChildren<Text>();
            UGuiKit.Tip(autoContrast.gameObject,
                "Lets the HUD raise contrast by itself while the camera is looking at sunlit snow");

            BuildStylePreview(content);

            Text audio = UGuiKit.Line(content, "AUDIO", 11, HudPalette.Amber, 16f);
            audio.fontStyle = FontStyle.Bold;
            _settingsVolume = UGuiKit.Line(content, "", 10, HudPalette.Dim, 16f);
            UGuiKit.Slider(content, 0f, 1f, Game.MasterVolume, value => Game.SetMasterVolume(value));

            UGuiKit.Wrapped(content, "Settings are remembered between sessions. Mouse wheel scrolls this list.", 9, HudPalette.Faint, 28f);

            AddSettingsRefresh(() =>
            {
                if (_settingsQuality != null)
                    _settingsQuality.text = "Quality: " + Game.Quality + " - F3 cycles";
                if (shadowLabel != null)
                    shadowLabel.text = Game.HighShadows ? "Shadows: high (draws further)" : "Shadows: low (faster)";
                if (snowLabel != null)
                    snowLabel.text = Game.SnowfallEnabled ? "Falling snow: on" : "Falling snow: off";
                if (sparkleLabel != null)
                    sparkleLabel.text = Game.SparklesEnabled ? "Snow sparkle: on" : "Snow sparkle: off";
                if (bloomLabel != null)
                    bloomLabel.text = EffectRow("Bloom", Game.BloomEnabled, Game.Post != null && !Game.Post.BloomActive);
                if (grainLabel != null)
                    grainLabel.text = EffectRow("Film grain", Game.GrainEnabled, Game.Post != null && !Game.Post.GrainActive);
                if (aberrationLabel != null)
                    aberrationLabel.text = EffectRow("Chromatic aberration", Game.AberrationEnabled,
                        Game.Post != null && !Game.Post.AberrationActive);
                if (dofLabel != null)
                    dofLabel.text = EffectRow("Depth of field", Game.DepthOfFieldEnabled, false) + " (photo mode)";
                if (skyLabel != null)
                    skyLabel.text = "Painted sky: " + (Game.PaintedSkyEnabled ? "on" : "off");
                if (sceneryFxLabel != null)
                    sceneryFxLabel.text = "Scenery effects: " + (Game.SceneryFxEnabled ? "on" : "off");
                if (_settingsHud != null)
                    _settingsHud.text = Game.UsesLegacyHud ? "HUD: IMGUI overlay (legacy)" : "HUD: uGUI panels";
                if (densityLabel != null)
                    densityLabel.text = "Density: " + HudStyle.DensityLabel;
                if (contrastLabel != null)
                    contrastLabel.text = "Contrast: " + HudStyle.ContrastLabel;
                if (_settingsAutoContrast != null)
                    _settingsAutoContrast.text = "Auto contrast in sunlight: " + HudStyle.AutoContrastLabel;
                if (_settingsVolume != null)
                    _settingsVolume.text = "Master volume " + Mathf.RoundToInt(Game.MasterVolume * 100f) + "%";
            });
        }

        /// <summary>
        /// A switch row that also says when it is the preset, not the player, holding an effect off.
        /// Reading the pass's real state beats guessing which preset disables what.
        /// </summary>
        private static string EffectRow(string name, bool enabled, bool heldOffByPreset)
        {
            return name + ": " + (enabled ? "on" : "off") +
                (enabled && heldOffByPreset ? " - this preset turns it off" : "");
        }

        private readonly List<System.Action> _settingsRefreshers = new List<System.Action>();

        private void AddSettingsRefresh(System.Action action)
        {
            _settingsRefreshers.Add(action);
            action();
        }

        // ---- Season summary -------------------------------------------------

        private void BuildBoardPanel()
        {
            _boardPanel = CenteredPanel("Board room", 620f, 620f, 18);
            PanelHeader(_boardPanel, "MONTHLY BOARD ROOM", null);
            _boardParticipation = UGuiKit.Wrapped(_boardPanel,
                "", 10, HudPalette.Dim, 34f);

            ScrollRect boardScroll = UGuiKit.Scroller(_boardPanel, out RectTransform boardContent);
            HardFlexible(boardScroll, 1f);

            BuildBoardProposal(boardContent, 0, "new_lift", "NEW CHAIRLIFT",
                "C-class lift staff propose a new served lift line.", "Build a Chair 4 with 980 m length and 152 m vertical rise.");
            BuildBoardProposal(boardContent, 1, "new_run", "NEW PISTE",
                "C-class grooming staff propose a new marked ski run.", "Cut a 980 m piste with groomed snow and lift access.");
            BuildBoardProposal(boardContent, 2, "snow_cannons", "SNOWMAKING EXPANSION",
                "C-class snowmaking staff propose additional coverage.", "Install a new fan gun or snow lance at the resort.");
            BuildBoardProposal(boardContent, 3, "facility", "NEW GUEST FACILITY",
                "C-class operations staff propose a new resort building.", "Build a rental shop, or a restaurant if rental is already open.");
        }

        private void BuildBoardProposal(Transform parent, int index, string upgradeId, string title, string speaker, string effect)
        {
            UGuiKit.Card(parent, title, out RectTransform body, 92f);
            UGuiKit.Wrapped(body, speaker, 9, HudPalette.Dim, 28f);
            _boardProposalLabels[index] = UGuiKit.Wrapped(body, effect, 10, HudPalette.Text, 34f);
            UGuiKit.Button(body, "APPROVE THIS UPGRADE", () =>
            {
                if (Game.Sim.AcceptBoardUpgrade(upgradeId))
                    ApplyMode();
            }, true, 11);
        }

        private void BuildSummaryPanel()
        {
            _summaryPanel = CenteredPanel("Summary", 620f, 680f, 18);
            PanelHeader(_summaryPanel, "SEASON SUMMARY", null);
            _summaryTitle = UGuiKit.Line(_summaryPanel, "SEASON COMPLETE", 18, HudPalette.Good, 24f);
            _summaryTitle.fontStyle = FontStyle.Bold;
            _summarySubtitle = UGuiKit.Wrapped(_summaryPanel, "", 10, HudPalette.Dim, 32f);

            ScrollRect summaryScroll = UGuiKit.Scroller(_summaryPanel, out RectTransform summaryContent);
            HardFlexible(summaryScroll, 1f);
            UGuiKit.Card(summaryContent, "THE SEASON IN NUMBERS", out RectTransform numbers);
            _summaryNumbers = UGuiKit.Wrapped(numbers, "", 10, HudPalette.Text, 64f);

            UGuiKit.Card(summaryContent, "ACHIEVEMENTS", out RectTransform achievementBody);
            _summaryAchievementsCount = UGuiKit.Line(achievementBody, "", 10, HudPalette.Dim, 16f);
            for (int i = 0; i < AchievementTracker.All.Length; i++)
            {
                Text achievement = UGuiKit.Line(achievementBody, "", 9, HudPalette.Dim, 16f);
                _summaryAchievementLabels.Add(achievement);
            }

            UGuiKit.Card(summaryContent, "GOALS", out RectTransform goals);
            _summaryGoalsCount = UGuiKit.Line(goals, "", 10, HudPalette.Dim, 16f);
            List<SeasonGoal> list = Game.Sim.Goals.Goals;
            _summaryGoalLabels.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                HorizontalLayoutGroup row = TabRow(goals, 16f);
                Text label = UGuiKit.Line(row.transform, "", 9, HudPalette.Dim, 16f);
                UGuiKit.Flexible(label, 1f, 0f);
                _summaryGoalLabels.Add(label);
            }

            Text newSeasonPreset = UGuiKit.Wrapped(summaryContent, "", 9, HudPalette.Dim, 28f);
            HorizontalLayoutGroup difficultyButtons = UGuiKit.Row(summaryContent, 5f, 0);
            UGuiKit.Size(difficultyButtons, -1f, 27f);
            foreach (DifficultyPreset difficulty in new[] { DifficultyPreset.Relaxed, DifficultyPreset.Standard, DifficultyPreset.Challenging })
            {
                DifficultyPreset choice = difficulty;
                Button presetButton = UGuiKit.Button(difficultyButtons.transform, DifficultyPresets.Name(choice), () =>
                {
                    _newSeasonDifficulty = choice;
                    newSeasonPreset.text = "Selected: " + DifficultyPresets.Name(choice) + " - " + DifficultyPresets.Description(choice);
                }, choice == _newSeasonDifficulty, 9);
                UGuiKit.Flexible(presetButton, 1f, 0f);
            }
            newSeasonPreset.text = "Selected: " + DifficultyPresets.Name(_newSeasonDifficulty) + " - " + DifficultyPresets.Description(_newSeasonDifficulty);

            Button again = UGuiKit.Button(_summaryPanel, "START A NEW SEASON", () =>
            {
                _summaryDismissed = false;
                Game.StartNewSeason(_newSeasonDifficulty);
                ResetUi();
            }, true, 12);
            UGuiKit.Size(again, -1f, 42f);

            Button stay = UGuiKit.Button(_summaryPanel, "Return to the resort", () =>
            {
                _summaryDismissed = true;
                ApplyMode();
            }, false, 11);
            UGuiKit.Size(stay, -1f, 26f);
        }

        // ---- Ski HUD --------------------------------------------------------

        private void BuildSkiPanel()
        {
            _skiPanel = CenteredPanel("Ski", 460f, 140f, 12);
            _skiPanel.anchorMin = new Vector2(0.5f, 0f);
            _skiPanel.anchorMax = new Vector2(0.5f, 0f);
            _skiPanel.pivot = new Vector2(0.5f, 0f);
            _skiPanel.anchoredPosition = new Vector2(0f, 20f);

            HorizontalLayoutGroup head = UGuiKit.Row(_skiPanel, 8f, 0);
            UGuiKit.Size(head, -1f, 20f);
            Text title = UGuiKit.Line(head.transform, "SKIING", 12, HudPalette.Amber, 18f);
            title.fontStyle = FontStyle.Bold;
            UGuiKit.Size(title, 66f, 18f);
            _skiStatus = UGuiKit.Line(head.transform, "", 12, HudPalette.Text, 18f);
            _skiStatus.fontStyle = FontStyle.Bold;
            UGuiKit.Flexible(_skiStatus, 1f, 0f);

            _skiInfo = UGuiKit.Line(_skiPanel, "", 10, HudPalette.Dim, 16f);
            _skiTrickStatus = UGuiKit.Wrapped(_skiPanel, "", 10, HudPalette.AmberSoft, 20f);
            _skiResult = UGuiKit.Wrapped(_skiPanel, "", 10, HudPalette.Good, 20f);
            UGuiKit.Wrapped(_skiPanel, "A/D turn - W or Shift tuck - S brake - Space jump - R restart - F or Esc return", 9, HudPalette.Faint, 26f);

            _skiPanel.gameObject.SetActive(false);
            _globalRefreshers.Add(RefreshSkiPanel);
        }

        private void RefreshSkiPanel()
        {
            if (_skiPanel == null || !SkiMode)
                return;
            SkiPlayer skier = Game.Skier;
            if (skier == null)
                return;

            Run run = Game.Sim.FindRun(skier.RunId);
            _skiInfo.text = "Time " + ResortGame.FormatTime(skier.Elapsed) + " - vertical " + Mathf.RoundToInt(skier.Vertical) + " m" +
                (run != null && run.BestTimeSeconds > 0f ? " - best " + ResortGame.FormatTime(run.BestTimeSeconds) : "");
            _skiTrickStatus.text = skier.TrickStatus + "  |  PARK " + skier.TrickScore + "  |  COMBO " + skier.ComboCount +
                (skier.Airtime > 0.05f ? "  |  AIR " + skier.Airtime.ToString("0.0") + "s" : "");
            _skiTrickStatus.color = skier.TrickStatus.StartsWith("BAIL", System.StringComparison.Ordinal)
                ? HudPalette.Bad
                : skier.TrickStatus.StartsWith("CLEAN", System.StringComparison.Ordinal)
                    ? HudPalette.Good
                    : HudPalette.AmberSoft;
            _skiResult.text = skier.Finished ? skier.Result : "";
        }

        // ---- Refresh --------------------------------------------------------

        private void RefreshOverlays()
        {
            ResortSim sim = Game.Sim;

            RefreshStylePrompt();

            if (sim.BoardMeetingPending)
            {
                _boardParticipation.text = sim.Staff + " C-class staff members are participating in the " +
                    MathUtil.MonthName(sim.BoardMeetingMonth) + " board room meeting. Choose one upgrade only.";
                _boardProposalLabels[0].text = "Adds a real Chair 4 lift line and its visible towers and carriers.";
                _boardProposalLabels[1].text = "Adds a real marked and groomable 980 m piste.";
                _boardProposalLabels[2].text = "Adds one visible snowmaking machine with on-mountain coverage.";
                _boardProposalLabels[3].text = "Adds a real rental shop or restaurant to the resort and daily operations.";
            }

            if (_pauseMenu && _pauseSubtitle != null)
            {
                _pauseSubtitle.text = "Day " + sim.Day + " of " + ResortSim.SeasonDays + " - " + Game.ClockText + " - " +
                    WeatherSystem.Describe(sim.CurrentWeather) + " " + Mathf.RoundToInt((float)sim.Temperature) + "C";
                _pauseNote.text = _confirmNewSeason
                    ? "This wipes the season, resort and portfolio. Selected: " + DifficultyPresets.Name(_newSeasonDifficulty) + ". Click start again to confirm."
                    : "The game autosaves every day.   HUD uGUI - " + HudStyle.DensityLabel + " - " + HudStyle.ContrastLabel;
                _pauseNote.color = _confirmNewSeason ? HudPalette.Bad : HudPalette.Faint;
                RefreshPauseNewSeasonButton();
                if (_newSeasonPreset != null)
                {
                    _newSeasonPreset.text = "NEW SEASON DIFFICULTY: " + DifficultyPresets.Name(_newSeasonDifficulty) +
                        " - " + DifficultyPresets.Description(_newSeasonDifficulty);
                    _newSeasonPreset.color = _confirmNewSeason ? HudPalette.AmberSoft : HudPalette.Dim;
                }
                if (_pauseDensityLabel != null)
                    _pauseDensityLabel.text = "HUD density: " + HudStyle.DensityLabel + "  (F2)";
                if (_pauseContrastLabel != null)
                    _pauseContrastLabel.text = "HUD contrast: " + HudStyle.ContrastLabel + "  (F4)";
                if (_pauseAutoLabel != null)
                    _pauseAutoLabel.text = "Auto contrast in sun: " + HudStyle.AutoContrastLabel;
            }

            for (int i = 0; i < _settingsRefreshers.Count; i++)
                _settingsRefreshers[i]();

            bool bankrupt = sim.Bankruptcy;
            _summaryTitle.text = bankrupt ? "THE BANK HAS CALLED IN THE LOANS" : "SEASON COMPLETE";
            _summaryTitle.color = bankrupt ? HudPalette.Bad : HudPalette.Good;
            _summarySubtitle.text = bankrupt
                ? "Day " + sim.Day + " - net worth " + UGuiKit.Money(sim.NetWorth)
                : ResortSim.SeasonDays + " days on Glacier Ridge - final net worth " + UGuiKit.Money(sim.NetWorth);
            _summaryNumbers.text =
                "Skier visits " + sim.SeasonGuests.ToString("N0") + "\n" +
                "Season revenue " + UGuiKit.Money(sim.SeasonRevenue) + " (passes " + UGuiKit.Money(sim.SeasonPassRevenue) + ")\n" +
                "Passes sold " + sim.SeasonPassesSold + " - pass days redeemed " + sim.SeasonPassDaysRedeemed + "\n" +
                "Best day " + sim.BestDayGuests.ToString("N0") + " skiers on day " + sim.BestDay + "\n" +
                "Best day profit " + UGuiKit.Money(sim.BestDayNet) + "\n" +
                "Reputation " + Mathf.RoundToInt((float)sim.Reputation) + " - snowmaking total " + Mathf.RoundToInt((float)sim.SeasonSnowCm) + " cm";
            _summaryGoalsCount.text = sim.Goals.CompletedCount + " / " + sim.Goals.Goals.Count + " complete";
            int achievements = 0;
            for (int i = 0; i < AchievementTracker.All.Length; i++)
            {
                AchievementDefinition achievement = AchievementTracker.All[i];
                bool earned = sim.Achievements.Contains(achievement.Id);
                if (earned)
                    achievements++;
                _summaryAchievementLabels[i].text = (earned ? "\u2713 " : "\u25cb ") + achievement.Name;
                _summaryAchievementLabels[i].color = earned ? HudPalette.Good : HudPalette.Dim;
            }
            _summaryAchievementsCount.text = achievements + " / " + AchievementTracker.All.Length + " unlocked";
            for (int i = 0; i < _summaryGoalLabels.Count && i < sim.Goals.Goals.Count; i++)
            {
                SeasonGoal goal = sim.Goals.Goals[i];
                _summaryGoalLabels[i].text = (goal.Completed ? "\u2713 " : "\u25cb ") + goal.Label +
                    (goal.Completed ? "" : " - " + Mathf.RoundToInt((float)goal.Progress * 100f) + "%");
                _summaryGoalLabels[i].color = goal.Completed ? HudPalette.Good : HudPalette.Dim;
            }
        }

        // ---- First-run style prompt -----------------------------------------

        private const string StylePromptKey = "gr_hud_style_prompt";

        /// <summary>
        /// A first visit is the only moment these two settings make sense to explain: density and
        /// contrast are invisible features until someone knows they exist. The card is shown once,
        /// pauses the day, and previews itself - every press rebuilds the whole HUD at the new style,
        /// so the panel behind the card is the preview.
        /// </summary>
        private void BuildStylePrompt()
        {
            _stylePanel = CenteredPanel("HUD setup", 452f, 404f, 18);
            PanelHeader(_stylePanel, "SET UP YOUR HUD", DismissStylePrompt);

            UGuiKit.Wrapped(_stylePanel,
                "Two options decide how much of the mountain the interface covers and how well it reads in " +
                "sunlight. Both are remembered; F2 and F4 change them at any time.", 9, HudPalette.Dim, 42f);

            UGuiKit.Card(_stylePanel, "DENSITY", out RectTransform densityBody);
            HorizontalLayoutGroup densityRow = UGuiKit.Row(densityBody, 6f, 0);
            UGuiKit.Size(densityRow, -1f, 30f);
            _styleComfortable = StyleSegment(densityRow.transform, "Comfortable",
                () => SetHudDensity(HudDensity.Comfortable));
            _styleCompact = StyleSegment(densityRow.transform, "Compact",
                () => SetHudDensity(HudDensity.Compact));
            _styleDensityNote = UGuiKit.Wrapped(densityBody, "", 9, HudPalette.Faint, 34f);

            UGuiKit.Card(_stylePanel, "CONTRAST", out RectTransform contrastBody);
            HorizontalLayoutGroup contrastRow = UGuiKit.Row(contrastBody, 6f, 0);
            UGuiKit.Size(contrastRow, -1f, 30f);
            _styleStandard = StyleSegment(contrastRow.transform, "Standard", () => SetHudContrast(false));
            _styleHighContrast = StyleSegment(contrastRow.transform, "High contrast", () => SetHudContrast(true));
            _styleContrastNote = UGuiKit.Wrapped(contrastBody, "", 9, HudPalette.Faint, 34f);

            Button start = UGuiKit.Button(_stylePanel, "Looks good - open the resort", DismissStylePrompt, true, 12);
            UGuiKit.Size(start, -1f, 34f);
            UGuiKit.Wrapped(_stylePanel, "Change these later in Settings - Interface, or from the pause menu.",
                8, HudPalette.Faint, 16f);
        }

        private Button StyleSegment(Transform parent, string label, UnityEngine.Events.UnityAction action)
        {
            Button button = UGuiKit.Button(parent, label, action, false, 11);
            UGuiKit.Flexible(button, 1f, 0f);
            UGuiKit.Size(button, -1f, HudStyle.Row(28f));
            return button;
        }

        /// <summary>Shows the card the first time the HUD comes up for a player who has never seen it.</summary>
        private void TryShowStylePrompt()
        {
            if (_stylePromptChecked || Game == null || !Game.Ready)
                return;

            // Let the loading screen finish fading before a modal lands on top of it.
            _stylePromptTimer += Time.unscaledDeltaTime;
            if (_stylePromptTimer < 1.2f)
                return;

            _stylePromptChecked = true;
            if (PlayerPrefs.GetInt(StylePromptKey, 0) != 0)
                return;
            if (SkiMode || PhotoMode || _pauseMenu || _helpOpen || _settingsOpen ||
                (!_summaryDismissed && SummaryVisible()))
                return;

            _stylePromptOpen = true;
            MarkStylePromptSeen();
            Game.Paused = true;
            RefreshStylePrompt();
            RefreshOverlays();
            ApplyMode();
        }

        private void DismissStylePrompt()
        {
            if (!_stylePromptOpen)
                return;

            _stylePromptOpen = false;
            MarkStylePromptSeen();
            if (Game != null)
                Game.Paused = false;
            ApplyMode();
        }

        private static void MarkStylePromptSeen()
        {
            PlayerPrefs.SetInt(StylePromptKey, 1);
            PlayerPrefs.Save();
        }

        private void SetHudDensity(HudDensity density)
        {
            if (HudStyle.Compact != (density == HudDensity.Compact) && Game != null)
                Game.ToggleHudDensity();
            else
                RefreshStylePrompt();
        }

        private void SetHudContrast(bool high)
        {
            if (HudStyle.HighContrast != high && Game != null)
                Game.ToggleHudContrast();
            else
                RefreshStylePrompt();
        }

        private void RefreshStylePrompt()
        {
            if (_stylePanel == null)
                return;

            StyleSegmentState(_styleComfortable, !HudStyle.Compact);
            StyleSegmentState(_styleCompact, HudStyle.Compact);
            StyleSegmentState(_styleStandard, !HudStyle.HighContrast);
            StyleSegmentState(_styleHighContrast, HudStyle.HighContrast);

            if (_styleDensityNote != null)
            {
                _styleDensityNote.text = HudStyle.Compact
                    ? "Compact: type at 88%, a 338 px panel and tighter rows, so most of the screen stays on the mountain."
                    : "Comfortable: the roomier default, with full-size text and a 380 px panel.";
            }

            if (_styleContrastNote != null)
            {
                _styleContrastNote.text = HudStyle.HighContrast
                    ? "High contrast: every label brightened, a hard text shadow and darker panels for midday glare."
                    : "Standard: softer panels and grey secondary text, tuned for dawn and dusk.";
                if (HudStyle.AutoContrast && !HudStyle.HighContrast)
                    _styleContrastNote.text += " It raises itself while you look at sunlit snow.";
            }
        }

        private static void StyleSegmentState(Button button, bool selected)
        {
            if (button == null)
                return;

            Image background = button.targetGraphic as Image;
            if (background != null)
                background.sprite = UGuiKit.Art(selected ? "button-amber" : "button", 16);

            Text label = button.GetComponentInChildren<Text>();
            if (label == null)
                return;
            label.color = selected ? new Color(0.09f, 0.10f, 0.12f) : HudPalette.Text;
            label.fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
        }
    }
}
