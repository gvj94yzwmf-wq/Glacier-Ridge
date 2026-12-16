using System;
using System.Collections.Generic;
using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.UI
{
    public sealed partial class ResortHud
    {
        private static readonly string[] DeckTutorialShort = { "Welcome", "Look around", "Build", "Run the day", "Ski it yourself" };

        private void DrawDeckMenu()
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _deckBackdrop, ScaleMode.StretchToFill, false);
            GUI.color = new Color(0.004f, 0.012f, 0.022f, 0.46f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width * 0.74f, Screen.height), _deckMenuScrim, ScaleMode.StretchToFill, true);
            GUI.color = new Color(1f, 1f, 1f, 0.12f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float contentWidth = Mathf.Min(1280f, Screen.width - 56f);
            float left = (Screen.width - contentWidth) * 0.5f;
            float top = Mathf.Max(24f, Screen.height * 0.055f);
            bool split = Screen.width >= 1120f;
            MountainProfile selected = _mountainChoice == 0 ? MountainProfile.Stratton
                : _mountainChoice == 2 ? MountainProfile.WhistlerBlackcomb : MountainProfile.DenverFrontRange;

            if (split)
            {
                float heroWidth = Mathf.Clamp(contentWidth * 0.28f, 300f, 350f);
                float gap = 38f;
                DrawDeckMenuHero(new Rect(left, top, heroWidth, Screen.height - top - 46f));
                DrawDeckMenuChooser(new Rect(left + heroWidth + gap, top, contentWidth - heroWidth - gap, Screen.height - top - 46f), selected);
            }
            else
            {
                DrawDeckMenuCompactHeader(new Rect(left, top, contentWidth, 82f));
                DrawDeckMenuChooser(new Rect(left, top + 94f, contentWidth, Screen.height - top - 94f - 38f), selected);
            }

            GUI.Label(new Rect(left, Screen.height - 31f, contentWidth, 18f),
                "WASD PAN   ·   SHIFT FAST PAN   ·   MOUSE WHEEL OR +/- ZOOM   ·   RIGHT MOUSE ORBIT", _deckTopMetric);

            if (Game.SlotTransitionInProgress || !string.IsNullOrEmpty(Game.SlotTransitionMessage))
            {
                float width = Mathf.Min(430f, Screen.width - 32f);
                Rect loading = new Rect((Screen.width - width) * 0.5f, Screen.height - 92f, width, 46f);
                DrawDeckPanel(loading, new Color(0.025f, 0.055f, 0.08f, 0.98f), true);
                string message = string.IsNullOrEmpty(Game.SlotTransitionMessage) ? "Preparing the mountain..." : Game.SlotTransitionMessage;
                GUI.Label(new Rect(loading.x + 16f, loading.y + 8f, loading.width - 32f, 30f), message, _centerLabel);
            }
        }

        private void DrawDeckMenuHero(Rect rect)
        {
            float y = rect.y;
            GUI.Label(new Rect(rect.x, y, rect.width, 52f), "GLACIER", _deckDisplay);
            GUI.Label(new Rect(rect.x, y + 47f, rect.width, 52f), "RIDGE", _deckDisplay);
            GUI.color = DeckAccent;
            GUI.DrawTexture(new Rect(rect.x + 2f, y + 104f, 54f, 3f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x, y + 122f, rect.width, 24f), "ALPINE RESORT OPERATIONS", _deckEyebrow);
            GUI.Label(new Rect(rect.x, y + 151f, rect.width - 12f, 76f),
                "Build a resort on real mountain terrain. Read the weather, shape the network, and ski your own lines.",
                new GUIStyle(_wrap) { fontSize = Mathf.RoundToInt(15f * Mathf.Max(0.9f, _hudScale)) });

            float featureY = y + 254f;
            DrawDeckMenuFeature(rect.x, featureY, "01", "REAL TERRAIN",
                "Whistler, Stratton, and Front Range elevation data.");
            DrawDeckMenuFeature(rect.x, featureY + 62f, "02", "LIVE OPERATIONS",
                "Weather, crowds, lifts, snow, and money on one clock.");
            DrawDeckMenuFeature(rect.x, featureY + 124f, "03", "ONE MORE RUN",
                "Drop in and ski the pistes you built.");
            // Keep this caption clear of the footer control hint on short windows.
            GUI.Label(new Rect(rect.x, rect.yMax - 22f, rect.width, 18f), "SEASON MANAGEMENT  /  PC", _deckTopMetric);
        }

        private void DrawDeckMenuFeature(float x, float y, string number, string title, string detail)
        {
            GUI.Label(new Rect(x, y, 32f, 16f), number, _deckEyebrow);
            GUI.Label(new Rect(x + 36f, y - 2f, 260f, 20f), title, _label);
            GUI.Label(new Rect(x + 36f, y + 17f, 270f, 32f), detail, _small);
        }

        private void DrawDeckMenuCompactHeader(Rect rect)
        {
            GUI.Label(new Rect(rect.x, rect.y, rect.width, 48f), "GLACIER RIDGE", _deckDisplay);
            GUI.Label(new Rect(rect.x, rect.y + 49f, rect.width, 20f), "ALPINE RESORT OPERATIONS  /  BUILD YOUR WINTER", _deckEyebrow);
        }

        private void DrawDeckMenuChooser(Rect rect, MountainProfile selected)
        {
            // Save cards shrink to fit before the chooser scrolls, so the layout row and
            // save buttons stay visible at normal heights; very short windows still scroll.
            float width = Mathf.Max(200f, rect.width - 16f);
            float cardY = 53f;
            float saveY = cardY + 166f;
            float saveCardY = saveY + 23f;
            float slotCardHeight = Mathf.Clamp(rect.height - saveCardY - 8f, 168f, 226f);
            float contentHeight = saveCardY + slotCardHeight + 8f;
            float maxScroll = Mathf.Max(0f, contentHeight - rect.height);
            _deckMenuChooserScroll.y = Mathf.Clamp(_deckMenuChooserScroll.y, 0f, maxScroll);
            _deckMenuChooserScroll = GUI.BeginScrollView(rect, _deckMenuChooserScroll,
                new Rect(0f, 0f, width, contentHeight), false, maxScroll > 0f);

            GUI.Label(new Rect(0f, 0f, width - 10f, 16f), "NEW RESORT  /  START HERE", _deckEyebrow);
            GUI.Label(new Rect(0f, 18f, width - 10f, 27f), "Choose your mountain", _h2);

            float gap = 12f;
            float cardWidth = (width - gap * 2f) / 3f;
            DrawDeckMenuMountain(new Rect(0f, cardY, cardWidth, 78f), "STRATTON  /  VERMONT",
                "2,000 ft vertical · classic New England", selected == MountainProfile.Stratton, 0);
            DrawDeckMenuMountain(new Rect(cardWidth + gap, cardY, cardWidth, 78f), "WHISTLER  /  BC",
                "Two peaks · big alpine terrain", selected == MountainProfile.WhistlerBlackcomb, 2);
            DrawDeckMenuMountain(new Rect((cardWidth + gap) * 2f, cardY, cardWidth, 78f), "DENVER  /  FRONT RANGE",
                "High plains · Rocky Mountain foothills", selected == MountainProfile.DenverFrontRange, 1);

            DrawDeckMenuLayout(new Rect(0f, cardY + 91f, width, 58f));

            GUI.Label(new Rect(0f, saveY, width - 10f, 16f), "CONTINUE A RESORT", _deckEyebrow);
            float saveGap = 10f;
            float saveWidth = (width - saveGap * 2f) / 3f;
            for (int i = 0; i < SaveSlotStore.SlotCount; i++)
            {
                ResortSlotData data = SaveSlotStore.LoadSummary(i, out string loadError);
                DrawDeckSaveSlot(new Rect(i * (saveWidth + saveGap), saveCardY, saveWidth, slotCardHeight),
                    i, data, loadError, selected);
            }
            GUI.EndScrollView();
        }

        private void DrawDeckMenuMountain(Rect rect, string title, string subtitle, bool selected, int index)
        {
            DrawDeckPanel(rect, selected ? DeckSurfaceActive : DeckSurface, false);
            if (selected)
            {
                GUI.color = DeckAccent;
                GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + 12f, 3f, rect.height - 24f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            GUI.Label(new Rect(rect.x + 14f, rect.y + 12f, rect.width - 28f, 20f), title,
                new GUIStyle(_label) { fontSize = Mathf.RoundToInt(12f * Mathf.Max(0.9f, _hudScale)), fontStyle = FontStyle.Bold });
            GUI.Label(new Rect(rect.x + 14f, rect.y + 35f, rect.width - 28f, 30f), subtitle, _small);
            if (selected)
                GUI.Label(new Rect(rect.xMax - 92f, rect.yMax - 27f, 80f, 17f), "SELECTED", _deckSelectedTag);
            if (GUI.Button(rect, new GUIContent("", title), _deckInvisible))
                _mountainChoice = index;
        }

        private void DrawDeckMenuLayout(Rect rect)
        {
            GUI.Label(new Rect(rect.x, rect.y, 150f, 16f), "DAY-ONE LAYOUT", _deckEyebrow);
            Rect row = new Rect(rect.x, rect.y + 18f, rect.width, 40f);
            float gap = 10f;
            float width = (row.width - gap) * 0.5f;
            if (GUI.Button(new Rect(row.x, row.y, width, row.height),
                "STARTER  ·  1 LIFT + 2 PISTES", _layoutChoice == 0 ? _deckChoiceActive : _deckChoice))
                _layoutChoice = 0;
            if (GUI.Button(new Rect(row.x + width + gap, row.y, width, row.height),
                "FULL MOUNTAIN  ·  REAL NETWORK", _layoutChoice == 1 ? _deckChoiceActive : _deckChoice))
                _layoutChoice = 1;
        }

        private void DrawDeckSaveSlot(Rect card, int slot, ResortSlotData data, string loadError, MountainProfile selected)
        {
            DrawDeckPanel(card, DeckCard, false);
            GUI.Label(new Rect(card.x + 14f, card.y + 12f, card.width - 28f, 14f), "SAVE SLOT  " + (slot + 1).ToString("00"), _deckEyebrow);
            GUI.color = new Color(1f, 1f, 1f, 0.08f);
            GUI.DrawTexture(new Rect(card.x + 14f, card.y + 32f, card.width - 28f, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float contentY = card.y + 43f;
            bool tight = card.height < 196f;
            if (data == null || data.Simulation == null)
            {
                if (string.IsNullOrEmpty(loadError))
                {
                    if (tight)
                    {
                        GUI.Label(new Rect(card.x + 14f, contentY, card.width - 28f, 20f), "EMPTY SLOT", _label);
                    }
                    else
                    {
                        GUI.Label(new Rect(card.x + 14f, contentY + 7f, card.width - 28f, 30f), "+", new GUIStyle(_deckDisplay) { alignment = TextAnchor.MiddleLeft, normal = { textColor = DeckAccent } });
                        GUI.Label(new Rect(card.x + 14f, contentY + 40f, card.width - 28f, 22f), "EMPTY SLOT", _label);
                        GUI.Label(new Rect(card.x + 14f, contentY + 61f, card.width - 28f, 34f), "Ready for a new resort.", _small);
                    }
                }
                else
                {
                    GUI.Label(new Rect(card.x + 14f, contentY, card.width - 28f, 20f), "SAVE NEEDS ATTENTION", _label);
                    if (!tight)
                        GUI.Label(new Rect(card.x + 14f, contentY + 23f, card.width - 28f, 52f), loadError, _small);
                }
            }
            else
            {
                GUI.Label(new Rect(card.x + 14f, contentY, card.width - 28f, 22f),
                    string.IsNullOrEmpty(data.ResortName) ? "GLACIER RIDGE" : data.ResortName.ToUpperInvariant(), _label);
                if (!tight)
                {
                    GUI.Label(new Rect(card.x + 14f, contentY + 24f, card.width - 28f, 38f),
                        data.HoursPlayed.ToString("0.0") + " hours  ·  " + data.SeasonsCompleted + " seasons\n" +
                        "Day " + data.Day + "  ·  " + MountainLabel(data.Mountain), _small);
                    GUI.Label(new Rect(card.x + 14f, contentY + 70f, card.width - 28f, 18f),
                        MountainNetwork.LayoutName(data.Layout), _deckTopMetric);
                }
            }

            float buttonY = card.yMax - 43f;
            if (data != null && data.Simulation != null)
            {
                if (GUI.Button(new Rect(card.x + 12f, buttonY, card.width * 0.47f - 6f, 30f), "CONTINUE", _button))
                    Game.ContinueSlot(slot);
                if (GUI.Button(new Rect(card.x + card.width * 0.52f, buttonY, card.width * 0.48f - 12f, 30f), "REPLACE", _smallButton))
                    Game.BeginNewSlot(slot, selected, SelectedLayout);
            }
            else if (GUI.Button(new Rect(card.x + 12f, buttonY, card.width - 24f, 30f),
                string.IsNullOrEmpty(loadError) ? "CREATE RESORT" : "REPLACE SAVE", _button))
            {
                Game.BeginNewSlot(slot, selected, SelectedLayout);
            }
        }

        private void DrawDeckTutorial()
        {
            GUI.color = new Color(0.004f, 0.014f, 0.026f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = Mathf.Min(860f, Screen.width - 24f);
            float height = Mathf.Min(440f, Screen.height - 24f);
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            DrawDeckPanel(panel, new Color(0.027f, 0.05f, 0.075f, 0.995f), true);

            GUI.Label(new Rect(panel.x + 22f, panel.y + 17f, panel.width - 44f, 14f),
                "GETTING STARTED  /  " + (_tutorialStep + 1).ToString("00") + " OF " + TutorialTitles.Length.ToString("00"), _deckEyebrow);
            GUI.Label(new Rect(panel.x + 22f, panel.y + 34f, panel.width - 44f, 26f), "MOUNTAIN BASICS", _h2);
            GUI.color = DeckAccent;
            GUI.DrawTexture(new Rect(panel.x + 22f, panel.y + 66f, 54f, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            bool showRail = panel.width >= 720f;
            float railWidth = showRail ? 214f : 0f;
            if (showRail)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.07f);
                GUI.DrawTexture(new Rect(panel.x + railWidth + 12f, panel.y + 84f, 1f, panel.height - 144f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                for (int i = 0; i < DeckTutorialShort.Length; i++)
                {
                    Rect item = new Rect(panel.x + 18f, panel.y + 88f + i * 54f, railWidth - 30f, 44f);
                    bool active = i == _tutorialStep;
                    if (active)
                    {
                        GUI.color = DeckSurfaceActive;
                        GUI.DrawTexture(item, Texture2D.whiteTexture);
                        GUI.color = DeckAccent;
                        GUI.DrawTexture(new Rect(item.x, item.y + 8f, 3f, item.height - 16f), Texture2D.whiteTexture);
                        GUI.color = Color.white;
                    }
                    GUI.Label(new Rect(item.x + 12f, item.y + 8f, 25f, 14f), (i + 1).ToString("00"), _deckEyebrow);
                    GUI.Label(new Rect(item.x + 38f, item.y + 8f, item.width - 44f, 20f), DeckTutorialShort[i], active ? _label : _small);
                }
            }

            float bodyX = showRail ? panel.x + railWidth + 34f : panel.x + 24f;
            float bodyWidth = showRail ? panel.xMax - bodyX - 28f : panel.width - 48f;
            GUI.Label(new Rect(bodyX, panel.y + 92f, bodyWidth, 34f), TutorialTitles[Mathf.Clamp(_tutorialStep, 0, TutorialTitles.Length - 1)], _h2);
            GUI.Label(new Rect(bodyX, panel.y + 134f, bodyWidth, 176f), TutorialBodies[Mathf.Clamp(_tutorialStep, 0, TutorialBodies.Length - 1)], _wrap);

            Rect progress = new Rect(bodyX, panel.yMax - 92f, bodyWidth, 5f);
            DrawDeckBar(progress, (_tutorialStep + 1f) / TutorialTitles.Length, DeckAccent);
            GUI.Label(new Rect(bodyX, panel.yMax - 81f, bodyWidth, 16f),
                "STEP " + (_tutorialStep + 1) + "  /  " + TutorialTitles.Length + "   ·   CLOSE WHEN YOU ARE READY", _deckTopMetric);

            float buttonY = panel.yMax - 48f;
            if (GUI.Button(new Rect(panel.x + 22f, buttonY, 84f, 31f), "SKIP", _smallButton))
                CloseTutorial();
            if (_tutorialStep > 0 && GUI.Button(new Rect(panel.xMax - 238f, buttonY, 88f, 31f), "BACK", _smallButton))
                _tutorialStep--;
            string next = _tutorialStep >= TutorialTitles.Length - 1 ? "FINISH" : "NEXT";
            if (GUI.Button(new Rect(panel.xMax - 142f, buttonY, 120f, 31f), next, _button))
            {
                if (_tutorialStep >= TutorialTitles.Length - 1)
                    CloseTutorial();
                else
                    _tutorialStep++;
            }
        }

        private void DrawDeckSeasonEnd()
        {
            if (!Game.Sim.Bankruptcy && !Game.Sim.SeasonReviewPending)
                return;

            GUI.color = new Color(0.004f, 0.014f, 0.026f, 0.76f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (Game.Sim.Bankruptcy)
            {
                DrawDeckPanel(_seasonCard, new Color(0.035f, 0.06f, 0.09f, 0.99f), true);
                GUI.Label(new Rect(_seasonCard.x + 22f, _seasonCard.y + 17f, _seasonCard.width - 44f, 14f), "SEASON ENDED", _deckEyebrow);
                GUI.Label(new Rect(_seasonCard.x + 22f, _seasonCard.y + 35f, _seasonCard.width - 44f, 32f), "RESORT CLOSED", _h1);
                GUI.Label(new Rect(_seasonCard.x + 22f, _seasonCard.y + 81f, _seasonCard.width - 44f, 38f),
                    "Net worth  " + LoanBook.FormatMoney(Game.Sim.NetWorth) + "     ·     " + LoanBook.FormatMoney(Game.Sim.Cash) + " cash", _label);
                GUI.Label(new Rect(_seasonCard.x + 22f, _seasonCard.y + 121f, _seasonCard.width - 44f, 32f),
                    "The mountain is quiet. Review the run, then begin again from the resort menu.", _small);
                if (GUI.Button(new Rect(_seasonCard.x + 22f, _seasonCard.yMax - 52f,
                    _seasonCard.width - 44f, 34f), "MAIN MENU", _button))
                    Game.MenuOpen = true;
                return;
            }

            Rect review = DeckSeasonReviewRect();
            DrawDeckPanel(review, new Color(0.027f, 0.05f, 0.075f, 0.995f), true);
            GUI.Label(new Rect(review.x + 24f, review.y + 18f, review.width - 48f, 16f), "WINTER  /  SEASON RECAP", _deckEyebrow);
            GUI.Label(new Rect(review.x + 24f, review.y + 38f, review.width - 48f, 40f), "THE SEASON IN REVIEW", _h1);
            GUI.color = DeckAccent;
            GUI.DrawTexture(new Rect(review.x + 24f, review.y + 82f, 62f, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(review.x + review.width - 174f, review.y + 40f, 150f, 18f),
                "SEASON " + (Game.Sim.SeasonsCompleted + 1).ToString("00") + "  /  COMPLETE", _deckTopMetric);

            Rect body = new Rect(review.x + 24f, review.y + 102f, review.width - 48f, review.height - 218f);
            float contentHeight = Mathf.Max(body.height, _wrap.CalcHeight(new GUIContent(Game.Sim.LastSeasonReview), body.width - 16f));
            _seasonReviewScroll = GUI.BeginScrollView(body, _seasonReviewScroll,
                new Rect(0f, 0f, body.width - 5f, contentHeight), false, contentHeight > body.height);
            GUI.Label(new Rect(0f, 0f, body.width - 20f, contentHeight), Game.Sim.LastSeasonReview, _wrap);
            GUI.EndScrollView();

            GUI.Label(new Rect(review.x + 24f, review.yMax - 111f, review.width - 48f, 18f),
                "YOUR NEXT SEASON BRINGS A NEW RESORT CHALLENGE.", _deckTopMetric);
            if (GUI.Button(new Rect(review.x + 24f, review.yMax - 74f, review.width - 48f, 42f),
                "CONTINUE TO SEASON " + (Game.Sim.SeasonsCompleted + 1), _button))
                Game.BeginNextSeason();
        }

        private Rect _boardMeetingRect;
        private Vector2 _deckMenuChooserScroll;
        private bool _deckMenuWasOpen;

        /// <summary>The monthly C-class board room: three projects, one funded per meeting.</summary>
        private void DrawBoardMeeting()
        {
            if (Game == null || Game.Sim == null || !Game.Sim.BoardMeetingPending)
                return;

            GUI.color = new Color(0.004f, 0.014f, 0.026f, 0.76f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = Mathf.Min(600f, Screen.width - 28f);
            float height = Mathf.Min(348f, Screen.height - 24f);
            _boardMeetingRect = new Rect((Screen.width - width) * 0.5f,
                Mathf.Max(12f, (Screen.height - height) * 0.5f), width, height);
            bool shortPanel = height < 340f;
            DrawDeckPanel(_boardMeetingRect, new Color(0.027f, 0.05f, 0.075f, 0.995f), true);

            GUI.Label(new Rect(_boardMeetingRect.x + 24f, _boardMeetingRect.y + 20f,
                _boardMeetingRect.width - 48f, 16f), "C-CLASS BOARD ROOM", _deckEyebrow);
            GUI.Label(new Rect(_boardMeetingRect.x + 24f, _boardMeetingRect.y + 40f,
                _boardMeetingRect.width - 48f, 34f), "THREE PROJECTS ON THE TABLE", _h1);
            if (!shortPanel)
            {
                GUI.Label(new Rect(_boardMeetingRect.x + 24f, _boardMeetingRect.y + 84f,
                    _boardMeetingRect.width - 48f, 18f), "Fund one project this month, or decline and keep the cash.", _small);
            }

            float buttonHeight = shortPanel ? 30f : 38f;
            float step = shortPanel ? 38f : 46f;
            float y = _boardMeetingRect.y + (shortPanel ? 78f : 112f);
            if (GUI.Button(new Rect(_boardMeetingRect.x + 24f, y, _boardMeetingRect.width - 48f, buttonHeight),
                "Open a new groomed piste", _deckChoice))
                AcceptBoard("new_run");
            y += step;
            if (GUI.Button(new Rect(_boardMeetingRect.x + 24f, y, _boardMeetingRect.width - 48f, buttonHeight),
                "Build a level-4 chairlift", _deckChoice))
                AcceptBoard("new_lift");
            y += step;
            if (GUI.Button(new Rect(_boardMeetingRect.x + 24f, y, _boardMeetingRect.width - 48f, buttonHeight),
                "Install a snowmaking machine", _deckChoice))
                AcceptBoard("snow_cannons");

            if (GUI.Button(new Rect(_boardMeetingRect.x + 24f, _boardMeetingRect.yMax - (shortPanel ? 50f : 62f),
                _boardMeetingRect.width - 48f, buttonHeight), "Decline this month's proposals", _button))
            {
                Game.Sim.DeclineBoardMeeting();
                Game.SetStatus(Game.Sim.Message, 6f);
            }
        }

        private void AcceptBoard(string projectId)
        {
            if (!Game.Sim.AcceptBoardUpgrade(projectId))
            {
                Game.SetStatus(Game.Sim.Message, 6f);
                return;
            }
            Game.Sim.RefreshServedRuns();
            if (Game.Visuals != null)
            {
                // SyncResort adds new runs and lifts but not snow cannons.
                for (int i = 0; i < Game.Sim.SnowCannons.Count; i++)
                    Game.Visuals.AddSnowCannon(Game.Sim.SnowCannons[i]);
                Game.Visuals.SyncResort(Game.Sim, false);
            }
            Game.RefreshMapOverlay();
            Game.SetStatus(Game.Sim.Message, 6f);
        }

        private void RequestDeckGraphicsPreset(int preset)
        {
            preset = Mathf.Clamp(preset, 0, 2);
            if (preset == 0 || preset == Game.GraphicsPreset)
            {
                Game.SetGraphicsPreset(preset);
                return;
            }
            OpenDeckPerformanceWarning(preset);
        }

        private void OpenDeckPerformanceWarning(int preset)
        {
            _deckPendingGraphicsPreset = Mathf.Clamp(preset, 1, 2);
            _deckPerformanceWarningOpen = true;
            _deckWarningResumePaused = Game.Paused;
            Game.Paused = true;
            GUI.FocusControl(null);
        }

        private void CloseDeckPerformanceWarning()
        {
            _deckPerformanceWarningOpen = false;
            Game.Paused = _deckWarningResumePaused;
        }

        private void ApplyDeckGraphicsPreset(int preset)
        {
            CloseDeckPerformanceWarning();
            Game.SetGraphicsPreset(preset);
        }

        private void DrawDeckStat(Rect rect, string label, string value)
        {
            DrawDeckPanel(rect, new Color(0.045f, 0.075f, 0.1f, 0.96f), false);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 14f), label, _deckTopMetric);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 23f, rect.width - 24f, 22f), value, _label);
        }

        private void DrawDeckPerformanceWarning()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                CloseDeckPerformanceWarning();
                Event.current.Use();
                return;
            }

            GUI.color = new Color(0.004f, 0.014f, 0.026f, 0.82f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = Mathf.Min(760f, Screen.width - 24f);
            float height = Mathf.Min(520f, Screen.height - 24f);
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            DrawDeckPanel(panel, new Color(0.035f, 0.058f, 0.082f, 0.995f), true);

            GUI.color = DeckAccentWarm;
            GUI.DrawTexture(new Rect(panel.x + 1f, panel.y + 22f, 4f, panel.height - 44f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            int target = Mathf.Clamp(_deckPendingGraphicsPreset, 1, 2);
            string[] names = { "PERFORMANCE", "HIGH", "ULTRA" };
            string[] details =
            {
                "Short shadow range · 1,024 shadow map · 2 cascades · 2× MSAA",
                "Balanced mountain shadows · 2,048 shadow map · 4 cascades · 4× MSAA",
                "Long-range shadows · 4,096 shadow map · 4 cascades · 4× MSAA"
            };

            float x = panel.x + 26f;
            float contentWidth = panel.width - 52f;
            GUI.Label(new Rect(x, panel.y + 20f, contentWidth, 16f), "PERFORMANCE ADVISORY  /  RENDER QUALITY", _deckEyebrow);
            GUI.Label(new Rect(x, panel.y + 42f, contentWidth, 34f), "HIGH DETAIL CAN CAUSE LAG", _h1);
            GUI.color = DeckAccentWarm;
            GUI.DrawTexture(new Rect(x, panel.y + 80f, 58f, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(x, panel.y + 96f, contentWidth, 58f),
                "High and Ultra raise shadow draw distance, shadow-map resolution, and anti-aliasing. On older laptops or integrated graphics, camera movement can stutter, frame rate can drop, and the machine can run hot.",
                _wrap);

            float comparisonY = panel.y + 162f;
            float comparisonWidth = (contentWidth - 10f) * 0.5f;
            DrawDeckPanel(new Rect(x, comparisonY, comparisonWidth, 54f), new Color(0.045f, 0.075f, 0.1f, 0.96f), false);
            DrawDeckPanel(new Rect(x + comparisonWidth + 10f, comparisonY, comparisonWidth, 54f), new Color(0.055f, 0.095f, 0.12f, 0.96f), false);
            GUI.Label(new Rect(x + 12f, comparisonY + 8f, comparisonWidth - 24f, 14f), "CURRENT", _deckTopMetric);
            GUI.Label(new Rect(x + 12f, comparisonY + 23f, comparisonWidth - 24f, 22f), names[Mathf.Clamp(Game.GraphicsPreset, 0, 2)], _label);
            GUI.Label(new Rect(x + comparisonWidth + 22f, comparisonY + 8f, comparisonWidth - 24f, 14f), "REQUESTED", _deckTopMetric);
            GUI.Label(new Rect(x + comparisonWidth + 22f, comparisonY + 23f, comparisonWidth - 24f, 22f), names[target], _label);

            GUI.Label(new Rect(x, comparisonY + 68f, contentWidth, 16f), details[target], _small);

            string[] shadowRange = { "720 m", "1,120 m", "1,500 m" };
            string[] shadowMap = { "1,024²", "2,048²", "4,096²" };
            string[] samples = { "2× MSAA", "4× MSAA", "4× MSAA" };
            float statY = comparisonY + 94f;
            float statWidth = (contentWidth - 20f) / 3f;
            DrawDeckStat(new Rect(x, statY, statWidth, 54f), "SHADOW RANGE", shadowRange[target]);
            DrawDeckStat(new Rect(x + statWidth + 10f, statY, statWidth, 54f), "SHADOW MAP", shadowMap[target]);
            DrawDeckStat(new Rect(x + (statWidth + 10f) * 2f, statY, statWidth, 54f), "ANTI-ALIASING", samples[target]);

            Rect advice = new Rect(x, statY + 68f, contentWidth, 62f);
            DrawDeckPanel(advice, new Color(0.15f, 0.105f, 0.075f, 0.92f), false);
            GUI.color = DeckAccentWarm;
            GUI.DrawTexture(new Rect(advice.x + 12f, advice.y + 13f, 4f, advice.height - 26f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(advice.x + 26f, advice.y + 10f, advice.width - 38f, 15f), "IF THE MOUNTAIN STUTTERS", _deckEyebrow);
            GUI.Label(new Rect(advice.x + 26f, advice.y + 27f, advice.width - 38f, 30f),
                "Lower the preset to Performance at any time in Presentation. Your resort and save data are not affected.", _deckWrapClip);

            float buttonY = panel.yMax - 56f;
            float applyWidth = Mathf.Min(200f, contentWidth - 92f - 158f - 16f);
            float performanceX = x + contentWidth - applyWidth - 158f;
            if (GUI.Button(new Rect(x, buttonY, 92f, 34f), "CANCEL", _smallButton))
                CloseDeckPerformanceWarning();
            if (GUI.Button(new Rect(performanceX, buttonY, 150f, 34f), "USE PERFORMANCE", _smallButton))
                ApplyDeckGraphicsPreset(0);
            if (GUI.Button(new Rect(performanceX + 158f, buttonY, applyWidth, 34f), "APPLY " + names[target] + " ANYWAY", _button))
                ApplyDeckGraphicsPreset(target);

            GUI.Label(new Rect(x, panel.yMax - 17f, contentWidth, 12f), "YOU CAN REOPEN THIS WARNING FROM PRESENTATION  /  RENDER QUALITY.", _deckTopMetric);
        }

        private void ShowDeckResearchImplemented(string name)
        {
            _deckResearchNoticeName = string.IsNullOrEmpty(name) ? "Research" : name;
            _deckResearchNoticeOpen = true;
            _deckResearchNoticeResumePaused = Game.Paused;
            Game.Paused = true;
            GUI.FocusControl(null);
        }

        private void CloseDeckResearchImplemented()
        {
            _deckResearchNoticeOpen = false;
            Game.Paused = _deckResearchNoticeResumePaused;
        }

        private void DrawDeckResearchImplementedNotice()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                CloseDeckResearchImplemented();
                Event.current.Use();
                return;
            }

            GUI.color = new Color(0.004f, 0.014f, 0.026f, 0.68f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = Mathf.Min(460f, Screen.width - 24f);
            float height = Mathf.Min(226f, Screen.height - 24f);
            Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            DrawDeckPanel(panel, new Color(0.035f, 0.058f, 0.082f, 0.995f), true);

            GUI.color = DeckAccent;
            GUI.DrawTexture(new Rect(panel.x + 1f, panel.y + 22f, 4f, panel.height - 44f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float x = panel.x + 24f;
            float contentWidth = panel.width - 48f;
            GUI.Label(new Rect(x, panel.y + 18f, contentWidth, 14f), "C-CLASS STAFF  /  RESEARCH DESK", _deckEyebrow);
            GUI.Label(new Rect(x, panel.y + 38f, contentWidth, 30f), "RESEARCH IMPLEMENTED", _h2);
            GUI.Label(new Rect(x, panel.y + 82f, contentWidth, 42f),
                "The " + _deckResearchNoticeName + " has been implemented.", _wrap);
            GUI.Label(new Rect(x, panel.y + 128f, contentWidth, 34f),
                "Your C-class analyst completed the work instantly. No cash or research days were spent.", _small);

            if (GUI.Button(new Rect(panel.xMax - 148f, panel.yMax - 52f, 124f, 34f), "CONTINUE", _button))
                CloseDeckResearchImplemented();
            GUI.Label(new Rect(x, panel.yMax - 46f, 140f, 16f), "ESC  CLOSE", _deckTopMetric);
        }

        private void DrawDeckSkiOverlay()
        {
            if (Game.Skier == null)
                return;

            float speed = Mathf.Max(0f, Game.Skier.SpeedKmh);
            Rect speedRect = DeckSkiSpeedRect();
            DrawDeckPanel(speedRect, new Color(0.03f, 0.065f, 0.095f, 0.96f), true);
            GUI.Label(new Rect(speedRect.x + 18f, speedRect.y + 13f, speedRect.width - 36f, 14f), "MOUNTAIN RADIO  /  LIVE RUN", _deckEyebrow);
            GUI.color = new Color(1f, 1f, 1f, 0.09f);
            GUI.DrawTexture(new Rect(speedRect.x + 18f, speedRect.y + 31f, speedRect.width - 36f, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(speedRect.x + 16f, speedRect.y + 40f, speedRect.width - 100f, 58f), Mathf.RoundToInt(speed).ToString(), _deckDisplay);
            GUI.Label(new Rect(speedRect.xMax - 83f, speedRect.y + 58f, 66f, 22f), "KM/H", _h2);
            DrawDeckBar(new Rect(speedRect.x + 18f, speedRect.y + 99f, speedRect.width - 36f, 8f),
                speed / 100f, speed > 70f ? DeckBad : DeckAccent);
            GUI.Label(new Rect(speedRect.x + 18f, speedRect.y + 111f, speedRect.width - 36f, 18f),
                "VERT " + Mathf.RoundToInt(Game.Skier.Vertical) + " m     /     TOP " + Mathf.RoundToInt(Game.Skier.TopSpeedKmh) + " km/h", _deckTopMetric);

            Rect controls = DeckSkiControlsRect();
            DrawDeckPanel(controls, new Color(0.03f, 0.065f, 0.095f, 0.9f), true);
            GUI.Label(new Rect(controls.x + 16f, controls.y + 12f, controls.width - 32f, 14f), "CONTROLS", _deckEyebrow);
            GUI.Label(new Rect(controls.x + 16f, controls.y + 31f, controls.width - 32f, 18f),
                Screen.width < 560f ? "A/D CARVE   W TUCK   S BRAKE" : "A / D  CARVE      W  TUCK / ACCELERATE      S  BRAKE", _deckTopMetric);
            GUI.Label(new Rect(controls.x + 16f, controls.y + 50f, controls.width - 32f, 20f),
                Screen.width < 560f ? "SPACE JUMP   ·   F RETURN" : "SPACE  JUMP      F  RETURN TO RESORT", _deckClip);

            GUI.Box(new Rect(Screen.width * 0.5f - 98f, 16f, 196f, 25f), GUIContent.none, _deckPill);
            GUI.color = DeckAccent;
            GUI.DrawTexture(new Rect(Screen.width * 0.5f - 88f, 27f, 4f, 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(Screen.width * 0.5f - 76f, 20f, 160f, 16f), "SKI MODE  /  LIVE", _deckTopMetric);

            if (Game.Skier.Finished)
            {
                float width = Mathf.Min(490f, Screen.width - 24f);
                Rect result = new Rect((Screen.width - width) * 0.5f, Screen.height * 0.35f, width, 108f);
                DrawDeckPanel(result, new Color(0.03f, 0.07f, 0.1f, 0.99f), true);
                GUI.Label(new Rect(result.x + 20f, result.y + 14f, result.width - 40f, 14f), "RUN COMPLETE", _deckEyebrow);
                GUI.Label(new Rect(result.x + 20f, result.y + 34f, result.width - 40f, 40f), Game.Skier.Result, _label);
                GUI.Label(new Rect(result.x + 20f, result.y + 78f, result.width - 40f, 18f), "Returning to the resort...", _small);
            }
        }

        private void DrawDeckToast()
        {
            if (!Game.StatusVisible)
                return;
            _deckToastRect = DeckToastRect();
            DrawDeckPanel(_deckToastRect, new Color(0.028f, 0.055f, 0.082f, 0.98f), true);
            GUI.color = DeckAccentWarm;
            GUI.DrawTexture(new Rect(_deckToastRect.x, _deckToastRect.y + 12f, 3f, _deckToastRect.height - 24f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(_deckToastRect.x + 15f, _deckToastRect.y + 8f, _deckToastRect.width - 30f, 14f), "MOUNTAIN LOG", _deckEyebrow);
            GUI.Label(new Rect(_deckToastRect.x + 15f, _deckToastRect.y + 23f, _deckToastRect.width - 30f, 24f), Game.Status,
                new GUIStyle(_small) { wordWrap = true, clipping = TextClipping.Clip, normal = { textColor = DeckText } });
        }

        private void DrawDeckTooltip()
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(GUI.tooltip))
                return;
            float width = Mathf.Min(330f, Screen.width - 24f);
            float height = Mathf.Clamp(_tooltipStyle.CalcHeight(new GUIContent(GUI.tooltip), width - 20f) + 4f, 32f, 116f);
            Vector2 mouse = GuiMousePosition();
            float x = Mathf.Clamp(mouse.x + 16f, 12f, Screen.width - width - 12f);
            float y = mouse.y + height + 20f > Screen.height ? mouse.y - height - 14f : mouse.y + 16f;
            y = Mathf.Clamp(y, 12f, Screen.height - height - 12f);
            Rect rect = new Rect(x, y, width, height);
            DrawDeckPanel(rect, new Color(0.02f, 0.045f, 0.07f, 0.995f), true);
            GUI.color = DeckAccent;
            GUI.DrawTexture(new Rect(rect.x, rect.y + 9f, 2f, rect.height - 18f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 12f, rect.y + 6f, rect.width - 24f, rect.height - 12f), GUI.tooltip, _tooltipStyle);
        }
    }
}
