using System.Collections.Generic;

namespace AlpineResort.Sim
{
    public sealed class AchievementDefinition
    {
        public string Id;
        public string Name;
        public string Description;
    }

    /// <summary>Season milestones, evaluated after each completed operating day.</summary>
    public static class AchievementTracker
    {
        public static readonly AchievementDefinition[] All =
        {
            new AchievementDefinition { Id = "first-tracks", Name = "First Tracks", Description = "Welcome your first paying skiers." },
            new AchievementDefinition { Id = "crowd-pleaser", Name = "Crowd Pleaser", Description = "Welcome 500 skiers in one day." },
            new AchievementDefinition { Id = "powder-magnet", Name = "Powder Magnet", Description = "Reach 10,000 skier visits this season." },
            new AchievementDefinition { Id = "locals-love-you", Name = "Local Legend", Description = "Reach 80 reputation." },
            new AchievementDefinition { Id = "mountain-village", Name = "Mountain Village", Description = "Open four resort facilities." },
            new AchievementDefinition { Id = "goal-setter", Name = "Goal Setter", Description = "Complete every season goal." }
        };

        /// <summary>Records and returns the first newly earned achievement name, if any.</summary>
        public static string Update(ResortSim sim)
        {
            string unlocked = null;
            for (int i = 0; i < All.Length; i++)
            {
                AchievementDefinition achievement = All[i];
                if (sim.Achievements.Contains(achievement.Id) || !IsEarned(sim, achievement.Id))
                    continue;
                sim.Achievements.Add(achievement.Id);
                if (unlocked == null)
                    unlocked = achievement.Name;
            }
            return unlocked;
        }

        private static bool IsEarned(ResortSim sim, string id)
        {
            switch (id)
            {
                case "first-tracks": return sim.LifetimeGuests > 0.0;
                case "crowd-pleaser": return sim.BestDayGuests >= 500.0;
                case "powder-magnet": return sim.SeasonGuests >= 10000.0;
                case "locals-love-you": return sim.Reputation >= 80.0;
                case "mountain-village": return sim.Facilities.Count >= 4;
                case "goal-setter": return sim.Goals.CompletedCount == sim.Goals.Goals.Count;
                default: return false;
            }
        }
    }
}
