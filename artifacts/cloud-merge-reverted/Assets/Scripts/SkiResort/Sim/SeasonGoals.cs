using System.Collections.Generic;

namespace AlpineResort.Sim
{
    public sealed class SeasonGoal
    {
        public string Id;
        public string Label;
        public string Blurb;
        public double Target;
        public bool Completed;
        public double Progress;
    }

    /// <summary>Four season-long targets. Progress is derived from the resort; completion never un-completes.</summary>
    public sealed class SeasonGoals
    {
        public readonly List<SeasonGoal> Goals = new List<SeasonGoal>();

        public SeasonGoals()
        {
            Add("guests", "Fill the hill", "Draw 25,000 skier visits", 25000.0);
            Add("worth", "Build real value", "Reach $2.5M net worth", 2500000.0);
            Add("reputation", "Become a destination", "Reach 82 reputation", 82.0);
            Add("village", "Build the village", "Open four facilities", 4.0);
        }

        private void Add(string id, string label, string blurb, double target)
        {
            Goals.Add(new SeasonGoal { Id = id, Label = label, Blurb = blurb, Target = target });
        }

        public SeasonGoal Find(string id)
        {
            for (int i = 0; i < Goals.Count; i++)
                if (Goals[i].Id == id)
                    return Goals[i];
            return null;
        }

        public int CompletedCount
        {
            get
            {
                int total = 0;
                for (int i = 0; i < Goals.Count; i++)
                    if (Goals[i].Completed)
                        total++;
                return total;
            }
        }

        /// <summary>Refreshes progress and returns the label of a goal finished this update, or null.</summary>
        public string Update(ResortSim sim)
        {
            string finished = null;

            SeasonGoal guests = Find("guests");
            if (guests != null)
                finished = Track(guests, sim.SeasonGuests) ?? finished;

            SeasonGoal worth = Find("worth");
            if (worth != null)
                finished = Track(worth, sim.NetWorth) ?? finished;

            SeasonGoal reputation = Find("reputation");
            if (reputation != null)
                finished = Track(reputation, sim.Reputation) ?? finished;

            SeasonGoal village = Find("village");
            if (village != null)
                finished = Track(village, sim.Facilities.Count) ?? finished;

            return finished;
        }

        private static string Track(SeasonGoal goal, double value)
        {
            goal.Progress = goal.Target <= 0.0 ? 1.0 : MathUtil.Clamp(value / goal.Target, 0.0, 1.0);
            if (goal.Completed || goal.Progress < 1.0)
                return null;
            goal.Completed = true;
            return goal.Label;
        }
    }
}
