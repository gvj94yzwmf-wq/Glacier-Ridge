using System;

namespace AlpineResort.Sim
{
    /// <summary>Deterministic park trick scoring that can be exercised outside Unity.</summary>
    public static class TerrainParkScoring
    {
        public static int ApplyComboMultiplier(int trickPoints, int comboCount)
        {
            if (trickPoints <= 0)
                return 0;
            float multiplier = 1f + Math.Max(0, comboCount - 1) * 0.25f;
            return (int)Math.Round(trickPoints * multiplier, MidpointRounding.AwayFromZero);
        }

        public static bool EvaluateLanding(float airtime, float spinDegrees, float impactSpeed,
            float approachSpeed, out string trickName, out int points)
        {
            trickName = "";
            points = 0;
            if (airtime < 0.18f || approachSpeed < 7f)
                return false;

            int fullSpins = (int)Math.Floor(spinDegrees / 360f);
            int halfSpins = (int)Math.Floor((spinDegrees % 360f) / 180f);
            if (fullSpins > 0)
                trickName = fullSpins + "x 360" + (halfSpins > 0 ? " + 180" : "");
            else if (halfSpins > 0)
                trickName = "180 spin";
            else if (airtime >= 0.75f)
                trickName = "Big air";
            else
                return false;

            float cleanLimit = Math.Max(5.5f, Math.Min(7.2f, 4.8f + airtime * 1.4f));
            bool clean = impactSpeed <= cleanLimit;
            if (!clean)
            {
                trickName = "Sketchy " + trickName;
                return false;
            }

            int spinUnits = (int)Math.Floor(spinDegrees / 180f);
            points = (int)Math.Round((100f + airtime * 120f + spinUnits * 90f) * 1.5f,
                MidpointRounding.AwayFromZero);
            return true;
        }
    }
}
