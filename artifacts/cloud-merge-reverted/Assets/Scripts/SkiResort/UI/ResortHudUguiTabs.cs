using System.Collections.Generic;
using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AlpineResort.UI
{
    /// <summary>
    /// The five management tabs as uGUI layout trees. Each tab is constructed once and registers
    /// refreshers that only rewrite text, colours and bar amounts, so scrolling and hover state
    /// survive the daily tick instead of being rebuilt underneath the pointer.
    /// </summary>
    public sealed partial class ResortHudUgui
    {
        private string _loanAmount = "150000";
        private string _repayAmount = "25000";
        private int _termIndex = 1;
        private bool _rebuildRequested;
        private bool _checklistDismissed;
        private int _builtTool = -1;
        private LiftKind _builtLiftKind = LiftKind.Chair4;

        private static readonly string[] TermNames = { "6 mo", "1 yr", "2 yr", "3 yr" };
        private static readonly int[] TermDays = { 180, 365, 730, 1095 };
        private static readonly string[] TechBranches = { "Mountain", "Guest", "Business" };

        // ---- Shared tab helpers ---------------------------------------------

        private static HorizontalLayoutGroup TabRow(Transform parent, float height, float spacing = 5f)
        {
            HorizontalLayoutGroup row = UGuiKit.Row(parent, spacing, 0);
            // Small action rows shrink less than big list blocks, so 19 px icon buttons still fit.
            UGuiKit.Size(row, -1f, height <= 24f ? HudStyle.TextHeight(height) : HudStyle.Row(height));
            return row;
        }

        private static VerticalLayoutGroup TabColumn(Transform parent, float spacing = 2f)
        {
            VerticalLayoutGroup column = UGuiKit.Column(parent, spacing, 0);
            UGuiKit.Size(column, -1f, -1f);
            return column;
        }

        private static void Divider(Transform parent)
        {
            Image line = UGuiKit.Image("Divider", parent, null, 0, new Color(1f, 1f, 1f, 0.07f));
            UGuiKit.Size(line, -1f, 1f);
        }

        private static HudBar Meter(Transform parent, float height, Color fill, float amount = 1f)
        {
            RectTransform rect = UGuiKit.Node("Meter", parent);
            UGuiKit.Size(rect, -1f, height);
            HudBar bar = rect.gameObject.AddComponent<HudBar>();
            bar.Fill = fill;
            bar.Amount = amount;
            bar.Track = HudPalette.Track;
            bar.raycastTarget = false;
            return bar;
        }

        private Button Mini(Transform parent, HudIcon icon, string tip, UnityAction action, int box = 22)
        {
            Button button = UGuiKit.IconButton(parent, icon, tip, 16, false, box);
            button.onClick.AddListener(action);
            return button;
        }

        private Button Small(Transform parent, string label, UnityAction action, float width = 62f, bool amber = false)
        {
            Button button = UGuiKit.Button(parent, label, action, amber, 10);
            UGuiKit.Size(button, width, HudStyle.TextHeight(22f));
            return button;
        }

        /// <summary>
        /// Recolours a button without double-tinting it: the sprite keeps its colour and the
        /// colour block only supplies the hover and press multipliers on top.
        /// </summary>
        private static void TintButton(Button button, Color tint)
        {
            if (button == null)
                return;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                bool accent = image.sprite != null && HudStyle.AccentArt(image.sprite.name);
                image.color = accent ? tint : HudStyle.Chrome(tint);
            }
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.62f, 0.62f, 0.62f, 0.9f);
            button.colors = colors;
        }

        /// <summary>A wide tile with an icon, a title and one line of numbers.</summary>
        private Button BuildTile(Transform parent, HudIcon icon, string title, string subtitle, bool enabled, bool active, Color tint, UnityAction action)
        {
            Color applied = enabled ? tint : new Color(tint.r * 0.55f, tint.g * 0.55f, tint.b * 0.55f, 0.8f);
            Image background = UGuiKit.Image("Tile", parent, active ? "button-amber" : "button", 16, applied);
            background.raycastTarget = true;
            UGuiKit.Size(background, -1f, HudStyle.TileHeight);
            UGuiKit.Flexible(background, 1f, 0f);

            Button button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.interactable = enabled;
            if (enabled && action != null)
                button.onClick.AddListener(action);
            TintButton(button, applied);
            UGuiKit.PressFeedback(button);

            VerticalLayoutGroup column = background.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 1f;
            column.padding = new RectOffset(7, 6, 4, 4);
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            column.childAlignment = TextAnchor.UpperLeft;

            HorizontalLayoutGroup head = UGuiKit.Row(column.transform, 5f, 0);
            UGuiKit.Size(head, -1f, HudStyle.Row(17f));
            Image glyph = UGuiKit.Image("Icon", head.transform, null, 0, enabled ? Color.white : HudPalette.Faint);
            glyph.sprite = UGuiKit.IconSprite(icon, true);
            glyph.preserveAspect = true;
            UGuiKit.Size(glyph, 16f, 16f);

            Color titleColor = active ? new Color(0.09f, 0.10f, 0.12f) : enabled ? HudPalette.Text : HudPalette.Faint;
            Color detailColor = active ? new Color(0.14f, 0.16f, 0.18f) : enabled ? HudPalette.Dim : HudPalette.Faint;
            Text label = UGuiKit.Line(head.transform, title, 11, titleColor, 16f);
            label.fontStyle = FontStyle.Bold;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            UGuiKit.Flexible(label, 1f, 0f);

            Text detail = UGuiKit.Line(column.transform, subtitle, 9, detailColor, 24f);
            detail.verticalOverflow = VerticalWrapMode.Truncate;
            return button;
        }

        private void CardTitleWithCount(Transform parent, string title, string count)
        {
            HorizontalLayoutGroup row = TabRow(parent, 16f);
            Text heading = UGuiKit.Line(row.transform, title, 11, HudPalette.Amber, 16f);
            heading.fontStyle = FontStyle.Bold;
            UGuiKit.Flexible(heading, 1f, 0f);
            UGuiKit.Line(row.transform, count, 9, HudPalette.Faint, 14f);
        }

        // ---- Resort tab -----------------------------------------------------

        private void BuildResortTab(RectTransform parent)
        {
            UGuiKit.Card(parent, "SNOWMAKING", out RectTransform snowmaking);
            HorizontalLayoutGroup snowRow = TabRow(snowmaking, 64f);
            BuildTile(snowRow.transform, HudIcon.Snow, "BUY FOUR SNOW CANNONS",
                "Owned " + Game.Sim.SnowCannonUnits + "  ·  batch cost " + UGuiKit.Money(SnowCannonBuildRules.BatchCost),
                true, false, Color.white, () =>
                {
                    Game.BuildSnowCannons();
                    _rebuildRequested = true;
                });
            BuildTile(snowRow.transform, HudIcon.Snow,
                Game.Sim.SnowmakingEnabled ? "PLANT ON" : "PLANT OFF",
                "Toggle output from the cannons you own", true, Game.Sim.SnowmakingEnabled, Color.white,
                () =>
                {
                    Game.ToggleSnowmaking();
                    _rebuildRequested = true;
                });
            BuildConditionsCard(parent);
            BuildSnowReportCard(parent);
            BuildAchievementsCard(parent);
            BuildGoalsCard(parent);
            if (!_checklistDismissed)
                BuildChecklistCard(parent);
            BuildRunsCard(parent);
            BuildLiftsCard(parent);
            BuildFacilitiesCard(parent);
            BuildOperationsCard(parent);

            Text hint = UGuiKit.Wrapped(parent, "WASD move - Shift fast - right-drag orbit - Space pause - F ski - 1-4 speed - N next day - Tab panel", 9, HudPalette.Faint, 26f);
            hint.raycastTarget = false;
        }

        private void BuildConditionsCard(RectTransform parent)
        {
            UGuiKit.Card(parent, "CONDITIONS", out RectTransform body);
            Text weather = UGuiKit.Line(body, "", 12, HudPalette.Text, 18f);
            weather.fontStyle = FontStyle.Bold;
            Text forecast = UGuiKit.Line(body, "", 10, HudPalette.Dim, 26f);
            forecast.verticalOverflow = VerticalWrapMode.Truncate;
            Text snow = UGuiKit.Line(body, "", 10, HudPalette.Dim, 26f);

            _tabRefreshers.Add(() =>
            {
                ResortSim sim = Game.Sim;
                WeatherKind kind = sim.CurrentWeather;
                weather.text = WeatherSystem.Describe(kind) + " - " + Mathf.RoundToInt((float)sim.Temperature) + "C";
                weather.color = kind == WeatherKind.PowderDump ? HudPalette.Cold
                    : kind == WeatherKind.Clear ? HudPalette.Warm
                    : kind == WeatherKind.Storm ? HudPalette.Bad : HudPalette.Text;
                forecast.text = sim.Weather.Forecast;
                snow.text = "Snow quality " + Mathf.RoundToInt((float)sim.AverageSnowQuality) + " - skiable runs " +
                    sim.SkiableRuns + " - groom slots " + sim.MaxGroomSlots + "/night";
            });
        }

        private void BuildSnowReportCard(RectTransform parent)
        {
            UGuiKit.Card(parent, "SNOW REPORT", out RectTransform body);
            Text baseDepth = UGuiKit.Line(body, "", 11, HudPalette.Cold, 16f);
            baseDepth.fontStyle = FontStyle.Bold;
            Text detail = UGuiKit.Line(body, "", 9, HudPalette.Dim, 14f);
            HudBar meter = Meter(body, 8f, HudPalette.Cold);
            UGuiKit.Line(body, "Base depth builds with snowfall and melts on warm days.", 9, HudPalette.Faint, 14f);

            _tabRefreshers.Add(() =>
            {
                ResortSim sim = Game.Sim;
                baseDepth.text = "Base " + Mathf.RoundToInt((float)sim.BaseDepthCm) + " cm";
                detail.text = "24 h " + Mathf.RoundToInt((float)sim.Weather.FreshSnowCm) + " cm - season " +
                    Mathf.RoundToInt((float)sim.SeasonSnowCm) + " cm - " + sim.SkiableRuns + " skiable runs";
                meter.Amount = Mathf.Clamp01((float)sim.BaseDepthCm / 250f);
                meter.SetVerticesDirty();
            });
        }

        private void BuildAchievementsCard(RectTransform parent)
        {
            UGuiKit.Card(parent, "ACHIEVEMENTS", out RectTransform body);
            Text count = UGuiKit.Line(body, "", 9, HudPalette.Faint, 14f);
            List<Text> labels = new List<Text>();
            for (int i = 0; i < AchievementTracker.All.Length; i++)
            {
                AchievementDefinition achievement = AchievementTracker.All[i];
                Text label = UGuiKit.Wrapped(body, "", 9, HudPalette.Dim, 24f);
                labels.Add(label);
            }
            _tabRefreshers.Add(() =>
            {
                int unlocked = 0;
                for (int i = 0; i < AchievementTracker.All.Length; i++)
                {
                    AchievementDefinition achievement = AchievementTracker.All[i];
                    bool earned = Game.Sim.Achievements.Contains(achievement.Id);
                    if (earned)
                        unlocked++;
                    labels[i].text = (earned ? "\u2713 " : "\u25cb ") + achievement.Name + " - " + achievement.Description;
                    labels[i].color = earned ? HudPalette.Good : HudPalette.Dim;
                }
                count.text = unlocked + " / " + AchievementTracker.All.Length + " unlocked";
            });
        }

        private void BuildGoalsCard(RectTransform parent)
        {
            UGuiKit.Card(parent, "SEASON GOALS", out RectTransform body);
            Text count = UGuiKit.Line(body, "", 9, HudPalette.Faint, 14f);
            List<SeasonGoal> goals = Game.Sim.Goals.Goals;
            List<Text> labels = new List<Text>();
            List<Text> values = new List<Text>();
            List<HudBar> meters = new List<HudBar>();

            for (int i = 0; i < goals.Count; i++)
            {
                SeasonGoal goal = goals[i];
                HorizontalLayoutGroup row = TabRow(body, 14f);
                Text label = UGuiKit.Line(row.transform, goal.Label, 10, HudPalette.Dim, 14f);
                UGuiKit.Flexible(label, 1f, 0f);
                Text value = UGuiKit.Line(row.transform, "", 9, HudPalette.Faint, 14f);
                UGuiKit.Size(value, 44f, 14f);
                labels.Add(label);
                values.Add(value);
                meters.Add(Meter(body, 5f, HudPalette.Amber));
            }

            _tabRefreshers.Add(() =>
            {
                int done = 0;
                for (int i = 0; i < goals.Count; i++)
                {
                    SeasonGoal goal = goals[i];
                    bool complete = goal.Completed;
                    if (complete)
                        done++;
                    labels[i].text = (complete ? "\u2713 " : "") + goal.Label;
                    labels[i].color = complete ? HudPalette.Good : HudPalette.Dim;
                    values[i].text = complete ? "done" : Mathf.RoundToInt((float)goal.Progress * 100f) + "%";
                    meters[i].Amount = Mathf.Clamp01((float)goal.Progress);
                    meters[i].Fill = complete ? HudPalette.Good : HudPalette.Amber;
                    meters[i].SetVerticesDirty();
                }
                count.text = done + " / " + goals.Count + " complete";
            });
        }

        private void BuildChecklistCard(RectTransform parent)
        {
            Image card = UGuiKit.Card(parent, "GETTING STARTED", out RectTransform body);
            List<Text> steps = new List<Text>();
            string[] labels =
            {
                "Cut a third piste",
                "Build a second lift",
                "Draw 200 skiers in a season",
                "Buy your first unlock",
                "Open a facility"
            };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                HorizontalLayoutGroup row = TabRow(body, 14f);
                Text marker = UGuiKit.Line(row.transform, "\u25cb", 10, HudPalette.Faint, 14f);
                UGuiKit.Size(marker, 14f, 14f);
                Text text = UGuiKit.Line(row.transform, labels[i], 10, HudPalette.Dim, 14f);
                UGuiKit.Flexible(text, 1f, 0f);
                steps.Add(text);
                if (index == 0)
                {
                    Button dismiss = Mini(row.transform, HudIcon.Close, "Hide this checklist", () =>
                    {
                        _checklistDismissed = true;
                        _rebuildRequested = true;
                    }, 18);
                    UGuiKit.Size(dismiss, 18f, 18f);
                }
            }

            _tabRefreshers.Add(() =>
            {
                ResortSim sim = Game.Sim;
                bool[] done =
                {
                    sim.Runs.Count >= 3,
                    sim.Lifts.Count >= 2,
                    sim.SeasonGuests >= 200.0,
                    sim.Tech.OwnedIds.Count > 1,
                    sim.Facilities.Count >= 1
                };
                for (int i = 0; i < steps.Count && i < done.Length; i++)
                {
                    steps[i].text = (done[i] ? "\u2713 " : "\u25cb ") + labels[i];
                    steps[i].color = done[i] ? HudPalette.Good : HudPalette.Dim;
                }
            });
        }

        private void BuildRunsCard(RectTransform parent)
        {
            UGuiKit.Card(parent, "PISTE MAP", out RectTransform body);
            if (Game.Sim.Runs.Count == 0)
                UGuiKit.Line(body, "No runs yet. Open the Build tab to cut one.", 10, HudPalette.Faint, 18f);

            for (int i = 0; i < Game.Sim.Runs.Count; i++)
            {
                Run run = Game.Sim.Runs[i];
                if (i > 0)
                    Divider(body);

                HorizontalLayoutGroup head = TabRow(body, 20f);
                Button select = Mini(head.transform, HudIcon.Run, "Select " + run.Name, () => Game.SelectedRunId = run.Id, 20);
                Text name = UGuiKit.Line(head.transform, run.Name, 11, HudPalette.Text, 18f);
                name.fontStyle = FontStyle.Bold;
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                UGuiKit.Flexible(name, 1f, 0f);
                Text difficulty = UGuiKit.Line(head.transform, run.DifficultyLabel, 9, HudPalette.Dim, 16f);
                UGuiKit.Size(difficulty, 56f, 16f);
                Text status = UGuiKit.Line(head.transform, "", 9, HudPalette.Faint, 16f);
                UGuiKit.Size(status, 62f, 16f);

                Text stats = UGuiKit.Line(body, "", 9, HudPalette.Faint, 14f);
                HudBar quality = Meter(body, 6f, HudPalette.Good);
                HudBar visits = Meter(body, 4f, new Color(0.55f, 0.72f, 0.95f));

                HorizontalLayoutGroup actions = TabRow(body, 22f);
                Text autoLabel = UGuiKit.Line(actions.transform, "", 9, HudPalette.Faint, 16f);
                UGuiKit.Size(autoLabel, 42f, 16f);
                Mini(actions.transform, HudIcon.Groomer, "Groom " + run.Name + " tonight", () =>
                {
                    string error;
                    if (!Game.Sim.TryGroomNow(run.Id, out error))
                        Game.SetStatus(error, 5f, 2);
                    else
                        Game.SetStatus(Game.Sim.Message, 4f, 1);
                    Refresh(0f);
                });
                Mini(actions.transform, HudIcon.Check, "Toggle nightly auto-groom", () =>
                {
                    run.AutoGroom = !run.AutoGroom;
                    Refresh(0f);
                });
                Mini(actions.transform, run.IsOpen ? HudIcon.Pause : HudIcon.Play, run.IsOpen ? "Close this run" : "Open this run", () =>
                {
                    run.IsOpen = !run.IsOpen;
                    Refresh(0f);
                });
                Mini(actions.transform, HudIcon.Close, "Scrap this run (no refund)", () =>
                {
                    string error;
                    if (Game.Sim.TryRemoveRun(run.Id, out error))
                    {
                        Game.Visuals.RemoveRunVisual(run.Id);
                        Game.SelectedRunId = -1;
                        Game.SetStatus(Game.Sim.Message, 5f, 1);
                    }
                    else
                    {
                        Game.SetStatus(error, 5f, 2);
                    }
                    Refresh(0f);
                });
                UGuiKit.Spacer(actions.transform, 1f, 1f, 1f);

                _tabRefreshers.Add(() =>
                {
                    ResortSim sim = Game.Sim;
                    bool selected = Game.SelectedRunId == run.Id;
                    TintButton(select, selected ? new Color(0.95f, 0.62f, 0.2f, 1f) : Color.white);
                    difficulty.color = DifficultyColor(run.DifficultyLabel);
                    status.text = run.IsOpen ? (run.Served ? "OPEN" : "NO LIFT") : "CLOSED";
                    status.color = run.IsOpen ? (run.Served ? HudPalette.Good : HudPalette.Warm) : HudPalette.Bad;
                    stats.text = Mathf.RoundToInt((float)run.LengthM) + " m - " + Mathf.RoundToInt((float)run.VerticalM) +
                        " v - " + Mathf.RoundToInt((float)run.SnowQuality) + " quality";
                    quality.Amount = Mathf.Clamp01((float)run.SnowQuality / 100f);
                    quality.Fill = QualityColor(run.SnowQuality);
                    quality.SetVerticesDirty();
                    visits.Amount = Mathf.Clamp01((float)run.VisitsYesterday / Mathf.Max(1f, (float)sim.PeakGuests));
                    visits.SetVerticesDirty();
                    autoLabel.text = run.AutoGroom ? "auto" : "manual";
                });
            }
        }

        private void BuildLiftsCard(RectTransform parent)
        {
            UGuiKit.Card(parent, "LIFTS", out RectTransform body);
            if (Game.Sim.Lifts.Count == 0)
                UGuiKit.Line(body, "No lifts. Nothing can reach the top of the mountain.", 10, HudPalette.Faint, 18f);

            for (int i = 0; i < Game.Sim.Lifts.Count; i++)
            {
                Lift lift = Game.Sim.Lifts[i];
                if (i > 0)
                    Divider(body);

                HorizontalLayoutGroup head = TabRow(body, 18f);
                Text name = UGuiKit.Line(head.transform, lift.Name, 11, HudPalette.Text, 16f);
                UGuiKit.Flexible(name, 1f, 0f);
                Text riders = UGuiKit.Line(head.transform, "", 9, HudPalette.Dim, 16f);
                UGuiKit.Size(riders, 56f, 16f);
                Text upkeep = UGuiKit.Line(head.transform, "", 9, HudPalette.Faint, 16f);
                UGuiKit.Size(upkeep, 60f, 16f);

                Text condition = UGuiKit.Line(body, "", 9, HudPalette.Faint, 14f);

                HorizontalLayoutGroup actions = TabRow(body, 22f);
                Mini(actions.transform, HudIcon.Hammer, "Repair this lift", () =>
                {
                    string error;
                    if (!Game.Sim.TryRepairLift(lift.Id, out error))
                        Game.SetStatus(error, 5f, 2);
                    else
                        Game.SetStatus(Game.Sim.Message, 4f, 1);
                    Refresh(0f);
                });
                Mini(actions.transform, lift.IsOpen ? HudIcon.Pause : HudIcon.Play, lift.IsOpen ? "Stop this lift" : "Run this lift", () =>
                {
                    lift.IsOpen = !lift.IsOpen;
                    Refresh(0f);
                });
                Mini(actions.transform, HudIcon.Close, "Scrap this lift", () =>
                {
                    string error;
                    if (Game.Sim.TryRemoveLift(lift.Id, out error))
                    {
                        Game.Visuals.RemoveLiftVisual(lift.Id);
                        Game.SetStatus(Game.Sim.Message, 5f, 1);
                    }
                    else
                    {
                        Game.SetStatus(error, 5f, 2);
                    }
                    Refresh(0f);
                });

                _tabRefreshers.Add(() =>
                {
                    riders.text = Mathf.RoundToInt((float)lift.RidersPerHour) + "/hr";
                    upkeep.text = UGuiKit.Money(lift.DailyUpkeep) + "/day";
                    condition.text = "condition " + Mathf.RoundToInt((float)(lift.Condition * 100f)) + "% - " + (lift.IsOpen ? "running" : "stopped");
                    condition.color = lift.Condition > 0.7 ? HudPalette.Dim : HudPalette.Bad;
                });
            }
        }

        private void BuildFacilitiesCard(RectTransform parent)
        {
            UGuiKit.Card(parent, "FACILITIES", out RectTransform body);
            if (Game.Sim.Facilities.Count == 0)
                UGuiKit.Line(body, "No buildings yet. The Build tab has restaurants, rentals and more.", 10, HudPalette.Faint, 18f);

            for (int i = 0; i < Game.Sim.Facilities.Count; i++)
            {
                Facility facility = Game.Sim.Facilities[i];
                if (i > 0)
                    Divider(body);
                HorizontalLayoutGroup row = TabRow(body, 20f);
                Image glyph = UGuiKit.Image("Icon", row.transform, null, 0, HudPalette.Warm);
                glyph.sprite = UGuiKit.IconSprite(FacilityIcon(facility.Kind), true);
                glyph.preserveAspect = true;
                UGuiKit.Size(glyph, 16f, 16f);
                Text name = UGuiKit.Line(row.transform, facility.Spec.Name + " " + facility.LevelLabel, 10, HudPalette.Text, 18f);
                UGuiKit.Flexible(name, 1f, 0f);
                Text revenue = UGuiKit.Line(row.transform, "+" + UGuiKit.Money(facility.RevenuePerGuest) + "/g", 9, HudPalette.Good, 18f);
                UGuiKit.Size(revenue, 70f, 18f);
                Text upkeep = UGuiKit.Line(row.transform, "-" + UGuiKit.Money(facility.DailyUpkeep), 9, HudPalette.Bad, 18f);
                UGuiKit.Size(upkeep, 54f, 18f);
                Mini(row.transform, HudIcon.Close, "Demolish " + facility.Spec.Name + " for a 40% refund", () =>
                {
                    string error;
                    if (!Game.Sim.TryRemoveFacility(facility.Id, out error))
                    {
                        Game.SetStatus(error, 5f, 2);
                    }
                    else
                    {
                        Game.Visuals.SyncResort(Game.Sim, false);
                        Game.SetStatus(Game.Sim.Message, 5f, 1);
                    }
                    Refresh(0f);
                }, 20);

                if (facility.Level < 2)
                {
                    HorizontalLayoutGroup up = TabRow(body, 22f);
                    Text label = UGuiKit.Line(up.transform, "Upgrade - " + UGuiKit.Money(facility.UpgradeCost), 9, HudPalette.Dim, 16f);
                    UGuiKit.Flexible(label, 1f, 0f);
                    Mini(up.transform, HudIcon.Plus, "Upgrade for " + UGuiKit.Money(facility.UpgradeCost), () =>
                    {
                        string error;
                        if (!Game.Sim.TryUpgradeFacility(facility.Id, out error))
                        {
                            Game.SetStatus(error, 5f, 2);
                        }
                        else
                        {
                            Game.Visuals.RebuildFacilityVisuals(Game.Sim);
                            Game.SetStatus(Game.Sim.Message, 5f, 1);
                        }
                        Refresh(0f);
                    });
                }
            }
        }

        private void BuildOperationsCard(RectTransform parent)
        {
            UGuiKit.Card(parent, "OPERATIONS", out RectTransform body);
            Text staff = UGuiKit.Wrapped(body, "", 10, HudPalette.Dim, 26f);

            HorizontalLayoutGroup crew = TabRow(body, 22f);
            Mini(crew.transform, HudIcon.Plus, "Hire one member of staff", () => Act(() => Game.Sim.TryHire(1, out string error) ? null : error));
            Mini(crew.transform, HudIcon.Fast, "Hire five staff at once", () => Act(() => Game.Sim.TryHire(5, out string error) ? null : error));
            Mini(crew.transform, HudIcon.Minus, "Let one member of staff go", () => Act(() => Game.Sim.TryFire(1, out string error) ? null : error));
            UGuiKit.Spacer(crew.transform, 4f, 1f, 0f);
            Mini(crew.transform, HudIcon.Groomer, "Buy a winch cat - +2 grooming slots a night", () => Act(() => Game.Sim.TryBuyGroomer(out string error) ? null : error));
            Button snow = Mini(crew.transform, HudIcon.Snow, "Toggle the snowmaking cannons", () =>
            {
                Game.ToggleSnowmaking();
                Refresh(0f);
            });
            Text cats = UGuiKit.Line(crew.transform, "", 9, HudPalette.Faint, 16f);
            UGuiKit.Flexible(cats, 1f, 0f);

            Text ticket = UGuiKit.Line(body, "", 10, HudPalette.Text, 16f);
            Slider ticketSlider = UGuiKit.Slider(body, 35f, 180f, (float)Game.Sim.TicketPrice, value =>
            {
                Game.Sim.TicketPrice = Mathf.RoundToInt(value);
            });
            HorizontalLayoutGroup passRow = TabRow(body, 22f);
            Text pass = UGuiKit.Line(passRow.transform, "", 9, HudPalette.Cold, 18f);
            UGuiKit.Flexible(pass, 1f, 0f);
            Mini(passRow.transform, HudIcon.Ticket, "Sell one five-day pass", () => Act(() => Game.Sim.TrySellSeasonPass(out string error) ? null : error));

            Text marketing = UGuiKit.Line(body, "", 10, HudPalette.Text, 16f);
            Slider marketingSlider = UGuiKit.Slider(body, 0f, 8000f, (float)Game.Sim.MarketingSpend, value =>
            {
                Game.Sim.MarketingSpend = Mathf.Round(value / 250f) * 250f;
            });
            Text demand = UGuiKit.Wrapped(body, "", 10, HudPalette.Dim, 26f);

            _tabRefreshers.Add(() =>
            {
                ResortSim sim = Game.Sim;
                staff.text = "Staff " + sim.Staff + " / needed " + sim.RequiredStaff +
                    (sim.StaffingRatio < 1.0 ? " - understaffed, lifts run slow" : "");
                staff.color = sim.StaffingRatio < 1.0 ? HudPalette.Warm : HudPalette.Dim;
                cats.text = "cats " + sim.EffectiveGroomers + " - " + sim.MaxGroomSlots + " runs/night";
                snow.image.color = sim.SnowmakingEnabled ? HudPalette.Warm : Color.white;
                ticket.text = "Ticket " + UGuiKit.Money(sim.TicketPrice) + " - demand " + Mathf.RoundToInt((float)sim.DemandAt(sim.TicketPrice));
                if (Mathf.Abs(ticketSlider.value - (float)sim.TicketPrice) > 0.5f)
                    ticketSlider.SetValueWithoutNotify((float)sim.TicketPrice);
                pass.text = "5-day pass " + UGuiKit.Money(ResortSim.SeasonPassPrice) + " - " +
                    sim.SeasonPassDaysRemaining + " days left - " + sim.SeasonPassDaysRedeemed + " redeemed / " + sim.SeasonPassesSold + " sold";
                marketing.text = "Marketing " + UGuiKit.Money(sim.MarketingSpend) + "/day";
                if (Mathf.Abs(marketingSlider.value - (float)sim.MarketingSpend) > 1f)
                    marketingSlider.SetValueWithoutNotify((float)sim.MarketingSpend);
                demand.text = "Demand " + Mathf.RoundToInt((float)sim.LastDemand) + " skiers - uphill capacity " +
                    Mathf.RoundToInt((float)sim.LastCapacity) + " - fixed costs " + UGuiKit.Money(sim.DailyFixedCosts) + "/day";
            });
        }

        // ---- Build tab ------------------------------------------------------

        private void BuildBuildTab(RectTransform parent)
        {
            ResortSim sim = Game.Sim;

            UGuiKit.Card(parent, "SNOWMAKING", out RectTransform snowmaking);
            double cannonBatchCost = SnowCannonBuildRules.BatchCost;
            string snowSubtitle = "BUY FOUR · " + UGuiKit.Money(cannonBatchCost) +
                " · OWNED " + sim.SnowCannonUnits + " · CASH " + UGuiKit.Money(sim.Cash);
            if (!sim.CanBuildSnowCannons && sim.HasSnowCannonUnlock)
                snowSubtitle += " · NEED " + UGuiKit.Money(cannonBatchCost - sim.Cash) + " MORE";
            BuildTile(snowmaking, HudIcon.Snow, "BUILD FOUR SNOW CANNONS", snowSubtitle,
                true, false, Color.white, () =>
                {
                    if (Game.BuildSnowCannons())
                        _rebuildRequested = true;
                });

            UGuiKit.Card(parent, "TERRAIN", out RectTransform terrain);
            HorizontalLayoutGroup terrainRow = TabRow(terrain, 56f);
            BuildTile(terrainRow.transform, HudIcon.Run, "Cut a run",
                UGuiKit.Money(8000) + " + 24/m of piste", true, Game.Tool == BuildTool.Run, Color.white,
                () => Game.ArmRunTool());
            BuildTile(terrainRow.transform, HudIcon.Mountain, "Piste map", "open the resort tab", true, false, Color.white,
                () =>
                {
                    _tab = 0;
                    _panelOpen = true;
                    _rebuildRequested = true;
                });

            UGuiKit.Card(parent, "SNOWMAKING VARIANTS", out RectTransform snowVariants);
            string lanceCost = UGuiKit.Money(ResortSim.SnowLancesPerBuild * ResortSim.SnowLanceUnitCost);
            BuildTile(snowVariants, HudIcon.Snow, "Install six snow lances",
                (sim.Tech.SnowLancesUnlocked ? lanceCost + " - quieter high-altitude coverage" : "locked - research Snow Lances") +
                    " - owned " + sim.SnowCannonUnits,
                sim.Tech.SnowLancesUnlocked, false, Color.white, () => Act(() =>
                {
                    if (!Game.Sim.TryBuildSnowLances(out string error))
                        return error;
                    Game.Visuals.RefreshSnowCannonVisuals(Game.Sim.SnowCannonUnits, Game.Sim.HighPressureFanUnits, true);
                    return null;
                }));
            UGuiKit.Line(snowVariants, "Buy Snow Cannons in the Mountain branch to unlock additional cannon batches.", 9, HudPalette.Faint, 18f);
            string fanCost = UGuiKit.Money(ResortSim.HighPressureFansPerBuild * ResortSim.HighPressureFanUnitCost);
            BuildTile(snowVariants, HudIcon.Groomer, "Install three high-pressure fans",
                (sim.Tech.HighPressureFansUnlocked ? fanCost + " - stronger plumes, faster production" : "locked - research High-Pressure Fan Guns") +
                    " - high-pressure " + sim.HighPressureFanUnits,
                sim.Tech.HighPressureFansUnlocked, false, Color.white, () => Act(() =>
                {
                    if (!Game.Sim.TryBuildHighPressureFans(out string error))
                        return error;
                    Game.Visuals.RefreshSnowCannonVisuals(Game.Sim.SnowCannonUnits, Game.Sim.HighPressureFanUnits, Game.Sim.Tech.SnowLancesUnlocked);
                    return null;
                }));

            UGuiKit.Card(parent, "LIFTS", out RectTransform lifts);
            HorizontalLayoutGroup liftRow = null;
            for (int i = 0; i < LiftSpec.All.Length; i++)
            {
                LiftKind kind = LiftSpec.All[i];
                LiftSpec spec = LiftSpec.Get(kind);
                if (i % 2 == 0)
                    liftRow = TabRow(lifts, 56f);
                bool unlocked = sim.Tech.CanBuildLift(kind);
                bool active = Game.Tool == BuildTool.Lift && Game.ToolLiftKind == kind;
                string subtitle = unlocked
                    ? UGuiKit.Money(spec.BuildBase) + " - " + Mathf.RoundToInt((float)spec.RidersPerHour) + "/hr"
                    : "locked - needs " + LockedLiftName(kind);
                LiftKind captured = kind;
                BuildTile(liftRow.transform, HudIcon.Lift, spec.Name, subtitle, unlocked, active, Color.white, () =>
                {
                    if (sim.Tech.CanBuildLift(captured))
                    {
                        Game.ArmLiftTool(captured);
                    }
                    else
                    {
                        Game.SetStatus(spec.Name + " needs the " + LockedLiftName(captured) + " unlock.", 6f);
                        _tab = 4;
                        _panelOpen = true;
                        _rebuildRequested = true;
                    }
                });
            }
            if (LiftSpec.All.Length % 2 == 1)
                UGuiKit.Spacer(liftRow != null ? liftRow.transform : lifts, 1f, 1f, 1f);

            UGuiKit.Card(parent, "FACILITIES", out RectTransform facilities);
            HorizontalLayoutGroup facilityRow = null;
            for (int i = 0; i < FacilitySpec.All.Length; i++)
            {
                FacilityKind kind = FacilitySpec.All[i];
                FacilitySpec spec = FacilitySpec.Get(kind);
                if (i % 2 == 0)
                    facilityRow = TabRow(facilities, 56f);
                bool unlocked = sim.Tech.CanBuildFacility(kind);
                string subtitle = unlocked
                    ? UGuiKit.Money(spec.Cost) + " - +" + UGuiKit.Money(spec.RevenuePerGuest) + "/guest"
                    : "locked - needs " + sim.Tech.FacilityRequirementName(kind);
                FacilityKind captured = kind;
                BuildTile(facilityRow.transform, FacilityIcon(kind), spec.Name, subtitle, unlocked, false, Color.white,
                    () => Act(() =>
                    {
                        if (!Game.Sim.TryBuildFacility(captured, out string error))
                            return error;
                        Game.Visuals.SyncResort(Game.Sim, false);
                        return null;
                    }));
            }
            if (FacilitySpec.All.Length % 2 == 1)
                UGuiKit.Spacer(facilityRow != null ? facilityRow.transform : facilities, 1f, 1f, 1f);

            UGuiKit.Card(parent, "HOW BUILDING WORKS", out RectTransform help);
            UGuiKit.Wrapped(help, "Pick a run or lift, then click two points on the mountain. A run only earns when a lift tops out within 140 m of it. Right-drag orbits, scroll zooms, Esc cancels.", 10, HudPalette.Dim, 52f);
        }

        private static string LockedLiftName(LiftKind kind)
        {
            return kind == LiftKind.Gondola ? "Gondola Terminal" : "Express Detachables";
        }

        // ---- Finance tab ----------------------------------------------------

        private void BuildFinanceTab(RectTransform parent)
        {
            ResortSim sim = Game.Sim;

            UGuiKit.Card(parent, "FINANCE", out RectTransform finance);
            Text cash = UGuiKit.Line(finance, "", 11, HudPalette.Text, 18f);
            Text credit = UGuiKit.Line(finance, "", 10, HudPalette.Dim, 16f);
            Text yesterday = UGuiKit.Line(finance, "", 10, HudPalette.Amber, 16f);

            List<Text> lines = new List<Text>();
            List<Text> values = new List<Text>();
            string[] lineNames = { "Lift tickets", "Food, rentals, lessons", "Payroll", "Lift upkeep", "Grooming", "Snowmaking", "Marketing", "Interest", "Principal repaid" };
            for (int i = 0; i < lineNames.Length; i++)
            {
                HorizontalLayoutGroup row = TabRow(finance, 15f);
                Text label = UGuiKit.Line(row.transform, lineNames[i], 9, HudPalette.Dim, 15f);
                UGuiKit.Flexible(label, 1f, 0f);
                Text value = UGuiKit.Line(row.transform, "", 9, HudPalette.Text, 15f);
                UGuiKit.Size(value, 92f, 15f);
                value.alignment = TextAnchor.MiddleRight;
                lines.Add(label);
                values.Add(value);
            }

            Text net = UGuiKit.Line(finance, "", 11, HudPalette.Text, 18f);
            net.fontStyle = FontStyle.Bold;

            Text chartLabel = UGuiKit.Line(finance, "LAST 30 DAYS - DAILY PROFIT", 9, HudPalette.Amber, 14f);
            chartLabel.fontStyle = FontStyle.Bold;
            RectTransform chartRect = UGuiKit.Node("Chart", finance);
            UGuiKit.Size(chartRect, -1f, 66f);
            HudChart chart = chartRect.gameObject.AddComponent<HudChart>();
            chart.Line = new Color(0.55f, 0.85f, 1f, 1f);
            chart.raycastTarget = false;

            UGuiKit.Card(parent, "CAPACITY", out RectTransform capacity);
            HudBar gauge = Meter(capacity, 10f, HudPalette.Cold);
            Text capacityText = UGuiKit.Wrapped(capacity, "", 10, HudPalette.Dim, 30f);

            UGuiKit.Card(parent, "BANKS", out RectTransform banks);
            HorizontalLayoutGroup amountRow = TabRow(banks, 22f);
            UGuiKit.Line(amountRow.transform, "Amount", 9, HudPalette.Faint, 16f);
            UGuiKit.Field(amountRow.transform, _loanAmount, 84f, value => _loanAmount = value);
            Small(amountRow.transform, "50k", () => { _loanAmount = "50000"; _rebuildRequested = true; }, 40f);
            Small(amountRow.transform, "150k", () => { _loanAmount = "150000"; _rebuildRequested = true; }, 46f);
            Small(amountRow.transform, "400k", () => { _loanAmount = "400000"; _rebuildRequested = true; }, 46f);

            HorizontalLayoutGroup termRow = TabRow(banks, 22f);
            UGuiKit.Line(termRow.transform, "Term", 9, HudPalette.Faint, 16f);
            for (int i = 0; i < TermNames.Length; i++)
            {
                int index = i;
                Small(termRow.transform, TermNames[i], () =>
                {
                    _termIndex = index;
                    _rebuildRequested = true;
                }, 40f, _termIndex == index);
            }

            for (int i = 0; i < sim.Loans.Banks.Count; i++)
            {
                int index = i;
                Bank bank = sim.Loans.Banks[index];
                Divider(banks);
                HorizontalLayoutGroup row = TabRow(banks, 18f);
                Text name = UGuiKit.Line(row.transform, bank.Name, 10, HudPalette.Text, 16f);
                UGuiKit.Flexible(name, 1f, 0f);
                Text rate = UGuiKit.Line(row.transform, "", 9, HudPalette.Dim, 16f);
                UGuiKit.Size(rate, 96f, 16f);
                Mini(row.transform, HudIcon.Coin, "Borrow from " + bank.Name, () =>
                {
                    double amount;
                    double.TryParse(_loanAmount, out amount);
                    string error;
                    if (!Game.Sim.TryBorrow(index, amount, TermDays[_termIndex], out error))
                        Game.SetStatus(error, 6f, 2);
                    else
                        Game.SetStatus(Game.Sim.Message, 5f, 1);
                    Refresh(0f);
                });
                Text blurb = UGuiKit.Line(banks, bank.Blurb, 9, HudPalette.Faint, 24f);
                blurb.verticalOverflow = VerticalWrapMode.Truncate;
                Text maxBorrow = UGuiKit.Line(banks, "", 9, HudPalette.Faint, 13f);

                _tabRefreshers.Add(() =>
                {
                    LoanBook book = Game.Sim.Loans;
                    rate.text = book.RateFor(bank).ToString("0.00") + "% APR";
                    maxBorrow.text = "max " + UGuiKit.Money(book.MaxBorrowFor(bank)) + " - credit " +
                        Mathf.RoundToInt((float)book.CreditScore) + " " + book.CreditBand;
                });
            }

            UGuiKit.Card(parent, "YOUR LOANS", out RectTransform loans);
            HorizontalLayoutGroup repayRow = TabRow(loans, 22f);
            UGuiKit.Line(repayRow.transform, "Repay", 9, HudPalette.Faint, 16f);
            UGuiKit.Field(repayRow.transform, _repayAmount, 84f, value => _repayAmount = value);
            Small(repayRow.transform, "All debt", () =>
            {
                _repayAmount = Mathf.RoundToInt((float)Game.Sim.Loans.TotalDebt).ToString();
                _rebuildRequested = true;
            }, 62f);

            Text debtFree = UGuiKit.Line(loans, "", 10, HudPalette.Faint, 18f);
            List<Text> loanTexts = new List<Text>();
            for (int i = 0; i < sim.Loans.Loans.Count; i++)
            {
                Loan loan = sim.Loans.Loans[i];
                Divider(loans);
                HorizontalLayoutGroup head = TabRow(loans, 18f);
                Text name = UGuiKit.Line(head.transform, loan.BankName, 10, HudPalette.Text, 16f);
                UGuiKit.Flexible(name, 1f, 0f);
                Text rate = UGuiKit.Line(head.transform, loan.AnnualRate.ToString("0.00") + "%", 9, HudPalette.Dim, 16f);
                UGuiKit.Size(rate, 52f, 16f);
                Mini(head.transform, HudIcon.Coin, "Repay the amount above", () =>
                {
                    double amount;
                    double.TryParse(_repayAmount, out amount);
                    string error;
                    if (!Game.Sim.TryRepay(loan.Id, amount, out error))
                        Game.SetStatus(error, 5f, 2);
                    else
                        Game.SetStatus(Game.Sim.Message, 5f, 1);
                    Refresh(0f);
                });
                Mini(head.transform, HudIcon.Check, "Pay this loan off in full", () =>
                {
                    string error;
                    if (!Game.Sim.TryRepay(loan.Id, loan.Balance, out error))
                        Game.SetStatus(error, 5f, 2);
                    else
                        Game.SetStatus(Game.Sim.Message, 5f, 1);
                    Refresh(0f);
                });
                Text detail = UGuiKit.Line(loans, "", 9, HudPalette.Faint, 26f);
                loanTexts.Add(detail);
            }

            _tabRefreshers.Add(() =>
            {
                ResortSim state = Game.Sim;
                cash.text = "Cash " + UGuiKit.Money(state.Cash) + " - debt " + UGuiKit.Money(state.Loans.TotalDebt);
                cash.color = state.Cash >= 0.0 ? HudPalette.Text : HudPalette.Bad;
                credit.text = "Credit score " + Mathf.RoundToInt((float)state.Loans.CreditScore) + " (" + state.Loans.CreditBand + ")";

                DayReport report = state.Last;
                yesterday.text = report.Day > 0 ? "YESTERDAY - DAY " + report.Day : "NO COMPLETED DAY YET";
                double[] amounts =
                {
                    report.TicketRevenue, report.AncillaryRevenue, -report.StaffCost, -report.LiftCost, -report.GroomingCost,
                    -report.SnowCost, -report.MarketingCost, -report.InterestCost, -report.PrincipalPaid
                };
                for (int i = 0; i < amounts.Length; i++)
                {
                    bool show = System.Math.Abs(amounts[i]) >= 0.5;
                    lines[i].text = show ? lineNames[i] : "";
                    values[i].text = show ? (amounts[i] >= 0 ? "+" : "") + UGuiKit.Money(amounts[i]) : "";
                    values[i].color = amounts[i] >= 0 ? HudPalette.Good : HudPalette.Bad;
                }
                net.text = (report.Net >= 0 ? "Profit " : "Loss ") + UGuiKit.Money(System.Math.Abs(report.Net)) +
                    " on " + Mathf.RoundToInt((float)report.Guests) + " guests";
                net.color = report.Net >= 0 ? HudPalette.Good : HudPalette.Bad;

                chart.Values.Clear();
                int start = Mathf.Max(0, state.History.Count - 30);
                for (int i = start; i < state.History.Count; i++)
                    chart.Values.Add(state.History[i].Net);
                chart.SetVerticesDirty();

                gauge.Amount = Mathf.Clamp01((float)(state.LastDemand / System.Math.Max(1.0, state.LastCapacity)));
                gauge.Fill = state.LastDemand > state.LastCapacity ? HudPalette.Bad : HudPalette.Good;
                gauge.SetVerticesDirty();
                capacityText.text = "Demand " + Mathf.RoundToInt((float)state.LastDemand) + " skiers - uphill capacity " +
                    Mathf.RoundToInt((float)state.LastCapacity) + " - at a ticket " + UGuiKit.Money(state.TicketPrice + 20.0) +
                    " the estimate is " + Mathf.RoundToInt((float)state.DemandAt(state.TicketPrice + 20.0));

                debtFree.text = state.Loans.Loans.Count == 0 ? "Debt free. Nice." : "";
                for (int i = 0; i < loanTexts.Count && i < state.Loans.Loans.Count; i++)
                {
                    Loan loan = state.Loans.Loans[i];
                    loanTexts[i].text = "Balance " + UGuiKit.Money(loan.Balance) + " - interest " +
                        UGuiKit.Money(loan.DailyInterest) + "/day - payment " + UGuiKit.Money(loan.MonthlyPayment) + "/month";
                }
            });
        }

        // ---- Stocks tab -----------------------------------------------------

        private void BuildStocksTab(RectTransform parent)
        {
            ResortSim sim = Game.Sim;

            UGuiKit.Card(parent, "MARKET", out RectTransform market);
            Text portfolio = UGuiKit.Line(market, "", 11, HudPalette.Text, 18f);
            Text profit = UGuiKit.Line(market, "", 10, HudPalette.Dim, 16f);
            Text news = UGuiKit.Wrapped(market, "", 10, HudPalette.Dim, 26f);

            List<HudChart> charts = new List<HudChart>();
            List<Text> prices = new List<Text>();
            List<Text> changes = new List<Text>();
            List<Text> positions = new List<Text>();

            for (int i = 0; i < sim.Market.Stocks.Count; i++)
            {
                Stock stock = sim.Market.Stocks[i];
                UGuiKit.Card(parent, stock.Symbol + "  " + stock.Name, out RectTransform row);
                HorizontalLayoutGroup head = TabRow(row, 18f);
                Text price = UGuiKit.Line(head.transform, "", 12, HudPalette.Text, 18f);
                price.fontStyle = FontStyle.Bold;
                UGuiKit.Size(price, 74f, 18f);
                Text change = UGuiKit.Line(head.transform, "", 10, HudPalette.Dim, 18f);
                UGuiKit.Size(change, 62f, 18f);
                Text position = UGuiKit.Line(head.transform, "", 9, HudPalette.Faint, 18f);
                UGuiKit.Flexible(position, 1f, 0f);

                RectTransform chartRect = UGuiKit.Node("Spark", row);
                UGuiKit.Size(chartRect, -1f, 28f);
                HudChart chart = chartRect.gameObject.AddComponent<HudChart>();
                chart.Points = 40;
                chart.raycastTarget = false;

                HorizontalLayoutGroup actions = TabRow(row, 24f);
                Mini(actions.transform, HudIcon.Plus, "Buy 10 " + stock.Symbol, () => Trade(() => Game.Sim.TryBuyStock(stock.Symbol, 10, out string error) ? null : error));
                Mini(actions.transform, HudIcon.Minus, "Sell 10 " + stock.Symbol, () => Trade(() => Game.Sim.TrySellStock(stock.Symbol, 10, out string error) ? null : error));
                Mini(actions.transform, HudIcon.Staff, "Buy as many " + stock.Symbol + " as cash allows", () =>
                {
                    int afford = stock.Price > 0.01 ? Mathf.Max(1, (int)(Game.Sim.Cash / stock.Price)) : 0;
                    Trade(() => Game.Sim.TryBuyStock(stock.Symbol, afford, out string error) ? null : error);
                });
                Mini(actions.transform, HudIcon.Close, "Sell the whole " + stock.Symbol + " position", () =>
                {
                    Holding holding = Game.Sim.Market.FindHolding(stock.Symbol);
                    Trade(() => Game.Sim.TrySellStock(stock.Symbol, holding != null ? holding.Shares : 0, out string error) ? null : error);
                });
                UGuiKit.Spacer(actions.transform, 1f, 1f, 1f);

                charts.Add(chart);
                prices.Add(price);
                changes.Add(change);
                positions.Add(position);

                _tabRefreshers.Add(() =>
                {
                    Holding holding = Game.Sim.Market.FindHolding(stock.Symbol);
                    price.text = "$" + stock.Price.ToString("0.00");
                    double delta = stock.DayChangePercent;
                    change.text = (delta >= 0 ? "+" : "") + delta.ToString("0.0") + "%";
                    change.color = delta >= 0 ? HudPalette.Good : HudPalette.Bad;
                    position.text = holding != null
                        ? holding.Shares + " sh @" + holding.AverageCost.ToString("0.00")
                        : "no position";
                    chart.Line = delta >= 0 ? new Color(0.4f, 0.9f, 0.6f, 1f) : new Color(1f, 0.5f, 0.45f, 1f);
                    chart.Values.Clear();
                    for (int h = 0; h < stock.History.Count; h++)
                        chart.Values.Add(stock.History[h]);
                    chart.SetVerticesDirty();
                });
            }

            UGuiKit.Wrapped(parent, "Share prices drift with weather and resort sentiment. Powder days lift equipment and grooming stocks.", 9, HudPalette.Faint, 28f);

            _tabRefreshers.Add(() =>
            {
                ResortSim state = Game.Sim;
                portfolio.text = "Portfolio " + UGuiKit.Money(state.Market.PositionValue) + " - invested " + UGuiKit.Money(state.Market.PositionCost);
                double unrealised = state.Market.UnrealisedProfit;
                profit.text = (unrealised >= 0 ? "Unrealised gain " : "Unrealised loss ") + UGuiKit.Money(System.Math.Abs(unrealised));
                profit.color = unrealised >= 0 ? HudPalette.Good : HudPalette.Bad;
                news.text = string.IsNullOrEmpty(state.Market.LastNews) ? "No market news today." : state.Market.LastNews;
            });
        }

        private void Trade(System.Func<string> action)
        {
            string error = action();
            if (!string.IsNullOrEmpty(error))
                Game.SetStatus(error, 5f, 2);
            else
                Game.SetStatus(Game.Sim.Message, 4f, 1);
            Refresh(0f);
        }

        // ---- Unlocks tab ----------------------------------------------------

        private void BuildUnlockTab(RectTransform parent)
        {
            ResortSim sim = Game.Sim;
            int owned = sim.Tech.OwnedIds.Count;
            CardTitleWithCount(parent, "UNLOCKS", owned + " / " + sim.Tech.Nodes.Count + " owned");
            UGuiKit.Line(parent, "Pay once, own it forever. Tap a node to read it.", 9, HudPalette.Faint, 14f);

            for (int branch = 0; branch < TechBranches.Length; branch++)
            {
                string branchName = TechBranches[branch];
                UGuiKit.Card(parent, branchName.ToUpperInvariant(), out RectTransform body);
                HorizontalLayoutGroup nodeRow = null;
                int placed = 0;
                for (int i = 0; i < sim.Tech.Nodes.Count; i++)
                {
                    TechNode node = sim.Tech.Nodes[i];
                    if (node.Branch != branchName)
                        continue;
                    if (placed % 2 == 0)
                        nodeRow = TabRow(body, 56f);
                    placed++;

                    bool owns = sim.Tech.Has(node.Id);
                    bool ready = !owns && sim.Tech.PrereqsMet(node);
                    Color tint = owns ? new Color(0.72f, 1f, 0.8f) : ready ? new Color(1f, 0.9f, 0.72f) : new Color(0.62f, 0.66f, 0.72f);
                    string subtitle = owns ? "owned" : UGuiKit.Money(node.Cost) + (ready ? " - ready" : " - needs " + sim.Tech.RequirementNames(node));
                    TechNode captured = node;
                    Button tile = BuildTile(nodeRow.transform, TechIcon(node), node.Name, subtitle, true, _techSelected == node.Id, tint, () =>
                    {
                        _techSelected = captured.Id;
                        _rebuildRequested = true;
                    });
                    UGuiKit.Tip(tile.gameObject, node.Name + " - " + (owns ? "owned" : UGuiKit.Money(node.Cost)));
                }
                if (placed % 2 == 1 && nodeRow != null)
                    UGuiKit.Spacer(nodeRow.transform, 1f, 1f, 1f);
            }

            TechNode selected = string.IsNullOrEmpty(_techSelected) ? null : sim.Tech.Find(_techSelected);
            if (selected == null)
            {
                UGuiKit.Card(parent, "DETAIL", out RectTransform empty);
                UGuiKit.Line(empty, "Tap a node to read it and buy the unlock.", 10, HudPalette.Faint, 18f);
                return;
            }

            UGuiKit.Card(parent, "DETAIL", out RectTransform detail);
            Text title = UGuiKit.Line(detail, selected.Name, 12, HudPalette.Text, 18f);
            title.fontStyle = FontStyle.Bold;
            UGuiKit.Wrapped(detail, selected.Blurb, 10, HudPalette.Dim, 40f);
            bool has = sim.Tech.Has(selected.Id);
            bool available = !has && sim.Tech.PrereqsMet(selected);
            Text priceLine = UGuiKit.Wrapped(detail, has ? "OWNED" : "Price " + UGuiKit.Money(selected.Cost) +
                (available ? " - one payment" : " - needs " + sim.Tech.RequirementNames(selected)), 10,
                has ? HudPalette.Good : HudPalette.Dim, 26f);
            Button buy = UGuiKit.Button(detail, "Buy unlock - " + UGuiKit.Money(selected.Cost), () =>
            {
                string error;
                if (!Game.Sim.TryUnlockTech(selected.Id, out error))
                    Game.SetStatus(error, 6f, 2);
                else
                {
                    Game.Visuals.SyncResort(Game.Sim, false);
                    Game.SetStatus(Game.Sim.Message, 5f, 1);
                }
                _rebuildRequested = true;
            }, true, 11);
            UGuiKit.Size(buy, -1f, 28f);
            buy.interactable = available;
            if (has)
                buy.gameObject.SetActive(false);

            _tabRefreshers.Add(() =>
            {
                priceLine.color = Game.Sim.Tech.Has(selected.Id) ? HudPalette.Good : HudPalette.Dim;
            });
        }

        private static HudIcon TechIcon(TechNode node)
        {
            switch (node.Id)
            {
                case "snowmaking":
                case "snow_lances":
                case "high_pressure_fans":
                case "precision_snowmaking": return HudIcon.Snow;
                case "groomfleet": return HudIcon.Groomer;
                case "avalanche": return HudIcon.Warning;
                case "night": return HudIcon.Moon;
                case "express":
                case "gondola": return HudIcon.Lift;
                case "restaurant": return HudIcon.Food;
                case "rental": return HudIcon.Ski;
                case "lodge":
                case "hotel": return HudIcon.Bed;
                case "park": return HudIcon.Bolt;
                case "spa": return HudIcon.Lamp;
                case "marketing": return HudIcon.Chart;
                case "finance": return HudIcon.Finance;
                default: return HudIcon.Research;
            }
        }
    }
}
