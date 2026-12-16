using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    /// <summary>Corridor-wide terrain risk for a proposed lift line.</summary>
    public sealed class LiftCorridorReport
    {
        public double Risk;
        public double MaxSideSlopeDeg;
        public int HazardStations;
        public int StationCount;
        public double WidthM;
        public string Summary = "";
        public string Warning = "";

        public string RiskLabel
        {
            get { return LiftCorridorModel.RiskLabel(Risk); }
        }
    }

    /// <summary>
    /// Corridor build-risk model for lift lines. The survey samples a terrain transect
    /// across the corridor at each station instead of looking only at the straight
    /// centre line. Side slopes, cliff-size height jumps and a centre drainage dip raise
    /// the raw risk at a station; the risk then propagates to neighbouring stations with
    /// decay, because one awkward crossing still changes access and footing work along
    /// the rest of that corridor.
    /// </summary>
    public static class LiftCorridorModel
    {
        public const double PropagationDecay = 0.6;
        public const double HazardThreshold = 0.5;

        /// <summary>
        /// Analyses cross-sections in order from one end of the corridor to the other.
        /// Each transect holds terrain heights in metres, left to right, at equal spacing.
        /// </summary>
        public static LiftCorridorReport Analyze(IList<double[]> transects, double sampleSpacingM, double halfWidthM = 18.0)
        {
            LiftCorridorReport report = new LiftCorridorReport
            {
                WidthM = Math.Max(0.0, halfWidthM * 2.0),
                StationCount = transects != null ? transects.Count : 0,
                Summary = "corridor not surveyed"
            };
            if (transects == null || transects.Count == 0 || sampleSpacingM <= 0.01)
                return report;

            int stations = transects.Count;
            double[] raw = new double[stations];
            double maxSideSlope = 0.0;
            for (int station = 0; station < stations; station++)
            {
                double[] row = transects[station];
                if (row == null || row.Length < 3)
                    continue;
                int lanes = row.Length - 1;
                double widthM = lanes * sampleSpacingM;
                double midLane = lanes * 0.5;
                double stationRisk = 0.0;
                for (int i = 1; i < row.Length; i++)
                {
                    double delta = Math.Abs(row[i] - row[i - 1]);
                    double slopeDeg = Math.Atan2(delta, sampleSpacingM) * 180.0 / Math.PI;
                    if (slopeDeg > maxSideSlope)
                        maxSideSlope = slopeDeg;
                    // Inner lanes sit under the line itself and count more than the outer edge.
                    double laneDistance = Math.Abs((i - 0.5) - midLane) / Math.Max(0.5, midLane);
                    double laneWeight = 1.0 - 0.25 * laneDistance;
                    double slopeRisk = MathUtil.Clamp((slopeDeg - 15.0) / 30.0, 0.0, 1.0) * laneWeight;
                    double jumpRisk = MathUtil.Clamp((delta - 5.0) / 8.0, 0.0, 1.0);
                    stationRisk = Math.Max(stationRisk, Math.Max(slopeRisk, jumpRisk * 1.1));
                }
                // A deep dip under the line means a drainage or gully crossing.
                if (widthM > 1.0)
                {
                    int mid = row.Length / 2;
                    double shoulder = (row[0] + row[row.Length - 1]) * 0.5;
                    double dip = shoulder - row[mid];
                    double dipRisk = MathUtil.Clamp((dip - 6.0) / 12.0, 0.0, 1.0) * 0.8;
                    stationRisk = Math.Max(stationRisk, dipRisk);
                }
                raw[station] = MathUtil.Clamp(stationRisk, 0.0, 1.0);
            }

            // Propagate risk along the corridor in both directions with decay.
            double[] propagated = new double[stations];
            Array.Copy(raw, propagated, stations);
            for (int i = 1; i < stations; i++)
                propagated[i] = Math.Max(propagated[i], propagated[i - 1] * PropagationDecay);
            for (int i = stations - 2; i >= 0; i--)
                propagated[i] = Math.Max(propagated[i], propagated[i + 1] * PropagationDecay);

            double peak = 0.0;
            double sum = 0.0;
            int hazards = 0;
            for (int i = 0; i < stations; i++)
            {
                if (propagated[i] > peak) peak = propagated[i];
                sum += raw[i];
                if (propagated[i] >= HazardThreshold) hazards++;
            }
            double average = stations > 0 ? sum / stations : 0.0;
            report.Risk = MathUtil.Clamp(peak * 0.72 + average * 0.28, 0.0, 1.0);
            report.MaxSideSlopeDeg = maxSideSlope;
            report.HazardStations = hazards;
            report.Summary = "corridor " + Math.Round(report.WidthM) + " m · steepest side slope " +
                Math.Round(maxSideSlope) + "° · risk " + RiskLabel(report.Risk) +
                (hazards > 0 ? " (" + hazards + " hazard station" + (hazards == 1 ? "" : "s") + ")" : "");
            if (report.Risk >= 0.68)
                report.Warning = "The lift corridor crosses very steep side slopes; expect major retaining works along the line.";
            else if (report.Risk >= 0.42)
                report.Warning = "The lift corridor crosses steep side slopes; expect retaining footings along the line.";
            return report;
        }

        public static string RiskLabel(double risk)
        {
            if (risk >= 0.68) return "HIGH";
            if (risk >= 0.42) return "WATCH";
            return "LOW";
        }
    }
}
