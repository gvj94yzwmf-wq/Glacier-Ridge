namespace AlpineResort.Sim
{
    /// <summary>Shared purchase rules for the snow-cannon batch and its user-interface availability.</summary>
    public static class SnowCannonBuildRules
    {
        public static double BatchCost
        {
            get { return ResortSim.SnowCannonsPerBuild * ResortSim.SnowCannonUnitCost; }
        }

        public static bool CanBuild(ResortSim sim)
        {
            return sim != null && sim.Tech.SnowmakingUnlocked && sim.Cash >= BatchCost;
        }

        public static string UnavailableReason(ResortSim sim)
        {
            if (sim == null)
                return "The resort is still loading. Try again in a moment.";
            if (!sim.Tech.SnowmakingUnlocked)
            {
                TechNode unlock = sim.Tech.Find("snowmaking");
                string price = unlock != null ? LoanBook.FormatMoney(unlock.Cost) : "the listed price";
                return "Snow cannons are locked. Buy Snow Cannons in Unlocks > Mountain (" + price + "), then return to Build.";
            }
            if (sim.Cash < BatchCost)
                return "Need " + LoanBook.FormatMoney(BatchCost - sim.Cash) + " more cash for four snow cannons (" +
                    LoanBook.FormatMoney(BatchCost) + " total). Open Finance > Banks to borrow, then return to Build.";
            return null;
        }
    }
}
