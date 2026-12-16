using System.Collections.Generic;
using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>Terrain survey for a proposed or existing lift line.</summary>
    public sealed class LiftSurvey
    {
        public LiftTower[] Towers = new LiftTower[0];
        public readonly List<Vector3> TowerPositions = new List<Vector3>();
        public float LengthM;
        public float RiseM;
        public float AverageGradePercent;
        public float MinSpanM;
        public float MaxSpanM;
        public float AverageSpanM;
        public float MinClearanceM;
        public float MaxFootingGradePercent;
        public float MaxCrossSlopeDeg;
        public int WorstFootingTower = -1;
        public float CorridorRisk;
        public float CorridorMaxSideSlopeDeg;
        public float CorridorWidthM;
        public int CorridorHazardStations;
        public string CorridorSummary = "";
        public string CorridorWarning = "";
        public bool HasWarnings;
        public string Summary = "";
        public string Warning = "";

        public int TowerCount
        {
            get { return Towers.Length; }
        }
    }

    /// <summary>
    /// Samples the mountain along a lift line so tower spacing, footing grades and cable
    /// clearance are checked against the real terrain instead of a straight interpolation.
    /// The survey is shared by the construction preview, the inspector and the 3D tower builder.
    /// </summary>
    public static class LiftAlignment
    {
        public const int MaxSurveyTowers = 28;
        private const int ClearanceSamples = 60;

        public static float WorldToMeters
        {
            get { return AlpineTerrain.HorizontalWorldToMeters; }
        }

        public static float VerticalToMeters
        {
            get { return AlpineTerrain.VerticalWorldToMeters; }
        }

        public static LiftSurvey Survey(List<Vector3> route, LiftKind kind)
        {
            LiftSurvey survey = new LiftSurvey();
            if (route == null || route.Count < 2)
            {
                survey.Warning = "Lift line could not be sampled on the mountain.";
                survey.HasWarnings = true;
                return survey;
            }

            Vector3 first = route[0];
            Vector3 last = route[route.Count - 1];
            float horizontalScale = AlpineTerrain.HorizontalWorldToMeters;
            float verticalScale = AlpineTerrain.VerticalWorldToMeters;
            float lengthMeters = 0f;
            for (int i = 1; i < route.Count; i++)
            {
                Vector3 step = route[i] - route[i - 1];
                float run = new Vector2(step.x, step.z).magnitude * horizontalScale;
                float rise = step.y * verticalScale;
                lengthMeters += Mathf.Sqrt(run * run + rise * rise);
            }
            survey.LengthM = lengthMeters;
            survey.RiseM = (last.y - first.y) * verticalScale;
            float flat = new Vector2(last.x - first.x, last.z - first.z).magnitude * horizontalScale;
            survey.AverageGradePercent = flat > 0.5f ? survey.RiseM / flat * 100f : 0f;

            LiftSpec spec = LiftSpec.Get(kind);
            int spans = Mathf.Max(2, Mathf.RoundToInt(survey.LengthM / Mathf.Max(20f, (float)spec.TowerSpacingM)));
            spans = Mathf.Max(spans, Mathf.CeilToInt(survey.LengthM / Mathf.Max(40f, (float)spec.MaxSpanM)));
            int towerCount = Mathf.Clamp(spans - 1, 1, MaxSurveyTowers);
            spans = towerCount + 1;

            float clearance = (float)LiftEngineering.ClearanceFor(kind);
            float baseGroundM = first.y * verticalScale;
            float topGroundM = last.y * verticalScale;
            float baseCableM = baseGroundM + clearance;
            float topCableM = topGroundM + clearance;

            Vector3 flatDirection = new Vector3(last.x - first.x, 0f, last.z - first.z);
            if (flatDirection.sqrMagnitude < 0.001f)
                flatDirection = Vector3.forward;
            flatDirection.Normalize();
            Vector3 across = Vector3.Cross(Vector3.up, flatDirection);

            LiftTower[] towers = new LiftTower[towerCount];
            survey.MinSpanM = float.MaxValue;
            survey.MinClearanceM = float.MaxValue;
            float previousDistance = 0f;
            for (int i = 0; i < towerCount; i++)
            {
                float t = (i + 1f) / spans;
                Vector3 point = Vector3.Lerp(first, last, t);
                float groundWorld = AlpineTerrain.SampleHeight(point.x, point.z);
                float groundM = groundWorld * verticalScale;
                float cableM = Mathf.Lerp(baseCableM, topCableM, t);
                float distance = survey.LengthM * t;
                float span = distance - previousDistance;
                survey.MinSpanM = Mathf.Min(survey.MinSpanM, span);
                survey.MaxSpanM = Mathf.Max(survey.MaxSpanM, span);
                previousDistance = distance;

                // Footing grade along the line and the side slope the tower pads sit across.
                float stepWorld = Mathf.Max(1f, 4f / Mathf.Max(1f, horizontalScale));
                float ahead = AlpineTerrain.SampleHeight(point.x + flatDirection.x * stepWorld, point.z + flatDirection.z * stepWorld);
                float behind = AlpineTerrain.SampleHeight(point.x - flatDirection.x * stepWorld, point.z - flatDirection.z * stepWorld);
                float alongGrade = (ahead - behind) * verticalScale / (stepWorld * 2f * horizontalScale) * 100f;
                float left = AlpineTerrain.SampleHeight(point.x + across.x * stepWorld, point.z + across.z * stepWorld);
                float right = AlpineTerrain.SampleHeight(point.x - across.x * stepWorld, point.z - across.z * stepWorld);
                float cross = Mathf.Abs(left - right) * verticalScale / (stepWorld * 2f * horizontalScale) * 100f;

                towers[i] = new LiftTower
                {
                    Index = i,
                    DistanceM = distance,
                    GroundM = groundM,
                    CableM = cableM,
                    HeightM = Mathf.Max(0f, cableM - groundM),
                    SpanFromPreviousM = span,
                    FootingGrade = Mathf.Max(Mathf.Abs(alongGrade), cross)
                };
                survey.TowerPositions.Add(new Vector3(point.x, groundWorld, point.z));

                if (towers[i].FootingGrade > survey.MaxFootingGradePercent)
                {
                    survey.MaxFootingGradePercent = (float)towers[i].FootingGrade;
                    survey.WorstFootingTower = i + 1;
                }
                survey.MaxCrossSlopeDeg = Mathf.Max(survey.MaxCrossSlopeDeg, Mathf.Atan2(cross / 100f, 1f) * Mathf.Rad2Deg);
            }
            survey.AverageSpanM = survey.LengthM / spans;
            survey.Towers = towers;

            // Walk the whole line and compare the cable envelope with the ground.
            for (int i = 0; i <= ClearanceSamples; i++)
            {
                float t = (float)i / ClearanceSamples;
                Vector3 point = Vector3.Lerp(first, last, t);
                float groundM = AlpineTerrain.SampleHeight(point.x, point.z) * verticalScale;
                float cableM = Mathf.Lerp(baseCableM, topCableM, t);
                int spanIndex = Mathf.Clamp(Mathf.FloorToInt(t * spans), 0, spans - 1);
                float spanStart = (float)spanIndex / spans;
                float spanEnd = (float)(spanIndex + 1) / spans;
                float withinSpan = Mathf.InverseLerp(spanStart, spanEnd, t);
                float sag = (float)LiftEngineering.SpanSagM(spec, survey.LengthM / spans) *
                    Mathf.Sin(Mathf.PI * withinSpan);
                cableM -= sag;
                survey.MinClearanceM = Mathf.Min(survey.MinClearanceM, cableM - groundM);
            }

            if (survey.MinSpanM == float.MaxValue)
                survey.MinSpanM = survey.LengthM;
            if (survey.MinClearanceM == float.MaxValue)
                survey.MinClearanceM = clearance;

            // Sample a full corridor transect at each station, not only the centre line.
            const int corridorStations = 13;
            const float corridorHalfWidthM = 18f;
            const float laneSpacingM = 9f;
            float[] laneOffsetsM = { -corridorHalfWidthM, -corridorHalfWidthM * 0.5f, 0f, corridorHalfWidthM * 0.5f, corridorHalfWidthM };
            List<double[]> transects = new List<double[]>(corridorStations);
            for (int station = 0; station < corridorStations; station++)
            {
                float t = corridorStations == 1 ? 0.5f : station / (float)(corridorStations - 1);
                Vector3 center = Vector3.Lerp(first, last, t);
                double[] row = new double[laneOffsetsM.Length];
                for (int lane = 0; lane < laneOffsetsM.Length; lane++)
                {
                    float offsetWorld = laneOffsetsM[lane] / Mathf.Max(0.001f, horizontalScale);
                    float sampleX = center.x + across.x * offsetWorld;
                    float sampleZ = center.z + across.z * offsetWorld;
                    row[lane] = AlpineTerrain.SampleHeight(sampleX, sampleZ) * verticalScale;
                }
                transects.Add(row);
            }
            LiftCorridorReport corridor = LiftCorridorModel.Analyze(transects, laneSpacingM, corridorHalfWidthM);
            survey.CorridorRisk = (float)corridor.Risk;
            survey.CorridorMaxSideSlopeDeg = (float)corridor.MaxSideSlopeDeg;
            survey.CorridorWidthM = (float)corridor.WidthM;
            survey.CorridorHazardStations = corridor.HazardStations;
            survey.CorridorSummary = corridor.Summary;
            survey.CorridorWarning = corridor.Warning;

            survey.Summary = towerCount + " tower" + (towerCount == 1 ? "" : "s") +
                " · spans " + Mathf.RoundToInt(survey.MinSpanM) + "-" + Mathf.RoundToInt(survey.MaxSpanM) + " m" +
                " · min clearance " + Mathf.Max(0f, survey.MinClearanceM).ToString("0.0") + " m" +
                " · worst footing " + Mathf.RoundToInt(survey.MaxFootingGradePercent) + "%" +
                " · " + corridor.Summary;

            if (survey.MaxSpanM > spec.MaxSpanM + 1f)
            {
                survey.Warning = "Longest span " + Mathf.RoundToInt(survey.MaxSpanM) + " m exceeds the " +
                    Mathf.RoundToInt((float)spec.MaxSpanM) + " m design limit. The survey will add support towers.";
                survey.HasWarnings = true;
            }
            else if (survey.MinClearanceM < 2.0f)
            {
                survey.Warning = "Cable clearance falls to " + survey.MinClearanceM.ToString("0.0") +
                    " m at midspan; add a tower or move the line.";
                survey.HasWarnings = true;
            }
            else if (survey.MaxFootingGradePercent > 45f)
            {
                survey.Warning = "Tower " + survey.WorstFootingTower + " sits on a " +
                    Mathf.RoundToInt(survey.MaxFootingGradePercent) + "% grade; relocate the tower or add retaining works.";
                survey.HasWarnings = true;
            }
            else if (survey.MaxCrossSlopeDeg > 38f)
            {
                survey.Warning = "The lift corridor crosses a " + Mathf.RoundToInt(survey.MaxCrossSlopeDeg) +
                    "-degree side slope; expect retaining footings.";
                survey.HasWarnings = true;
            }
            if (!string.IsNullOrEmpty(survey.CorridorWarning))
            {
                survey.Warning = string.IsNullOrEmpty(survey.Warning)
                    ? survey.CorridorWarning
                    : survey.Warning + " " + survey.CorridorWarning;
                survey.HasWarnings = true;
            }
            return survey;
        }

        /// <summary>Stores the surveyed tower plan on the lift so the simulation and inspector agree.</summary>
        public static void Apply(Lift lift, LiftSurvey survey)
        {
            if (lift == null || survey == null)
                return;
            LiftTower[] towers = new LiftTower[survey.Towers.Length];
            for (int i = 0; i < survey.Towers.Length; i++)
            {
                LiftTower source = survey.Towers[i];
                towers[i] = new LiftTower
                {
                    Index = i,
                    DistanceM = source.DistanceM,
                    GroundM = source.GroundM,
                    CableM = source.CableM,
                    HeightM = source.HeightM,
                    SpanFromPreviousM = source.SpanFromPreviousM,
                    FootingGrade = source.FootingGrade
                };
            }
            lift.CorridorRisk = survey.CorridorRisk;
            lift.CorridorMaxSideSlopeDeg = survey.CorridorMaxSideSlopeDeg;
            lift.CorridorWidthM = survey.CorridorWidthM;
            LiftEngineering.ApplyTowerSurvey(lift, towers);
        }

        /// <summary>Survey an existing lift from its stored endpoints, re-sampling the current terrain.</summary>
        public static LiftSurvey SurveyLift(Lift lift)
        {
            if (lift == null)
                return new LiftSurvey();
            List<Vector3> route = new List<Vector3>(24);
            Vector3 basePoint = new Vector3(lift.BaseX, 0f, lift.BaseZ);
            Vector3 topPoint = new Vector3(lift.TopX, 0f, lift.TopZ);
            for (int i = 0; i <= 20; i++)
            {
                Vector3 point = Vector3.Lerp(basePoint, topPoint, i / 20f);
                point.y = AlpineTerrain.SampleHeight(point.x, point.z);
                route.Add(point);
            }
            return Survey(route, lift.Kind);
        }
    }
}
