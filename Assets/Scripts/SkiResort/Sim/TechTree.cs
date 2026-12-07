using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    public sealed class TechNode
    {
        public string Id;
        public string Name;
        public string Blurb;
        public string Branch;
        public double Cost;
        public int Days;
        public string[] Requires;
        public int Row;
        /// <summary>Horizontal position in the drawn tree, filled in by the UI.</summary>
        public int Column;
    }

    public sealed class TechTree
    {
        public readonly List<TechNode> Nodes = new List<TechNode>();
        private readonly HashSet<string> _unlocked = new HashSet<string>();
        public string ResearchingId;
        public int DaysRemaining;
        public bool StaffResearchOfferUsed;
        public string Message = "";

        public TechTree()
        {
            Add("snowmaking", "Snow Cannons", "Snowmaking plant lets you patch thin cover and survive warm spells.", "Mountain", 55000, 3, null, 0);
            Add("snow_lances", "Snow Lances", "Add quiet high-elevation lances to the fan-gun battery and serve one extra run per cat.", "Mountain", 80000, 3, new[] { "snowmaking" }, 1);
            Add("high_pressure_fans", "High-Pressure Fan Guns", "High-pressure fan guns add 25% snow output and snow quality recovery, with 25% higher fan operating costs.", "Mountain", 145000, 5, new[] { "snowmaking" }, 2);
            Add("groomfleet", "Grooming Fleet", "A second winch cat doubles how many runs you can groom each night.", "Mountain", 85000, 4, new[] { "snowmaking" }, 1);
            Add("avalanche", "Avalanche Control", "Avalanche control limits storm-related melt on served pistes, helping them stay open longer.", "Mountain", 120000, 5, new[] { "groomfleet" }, 2);
            Add("night", "Night Skiing", "Light the lower mountain and sell two extra hours of lift capacity every day.", "Mountain", 190000, 6, new[] { "avalanche" }, 3);
            Add("express", "Express Detachables", "High-speed quads: unlock them and speed up every lift you already run.", "Mountain", 260000, 8, new[] { "night" }, 4);
            Add("gondola", "Gondola Terminal", "A gondola moves crowds, shelters them from weather and looks expensive.", "Mountain", 340000, 9, new[] { "express" }, 5);

            Add("skischool", "Ski School", "Certified instructors: lessons, and beginners who actually come back.", "Guest", 45000, 2, null, 0);
            Add("rental", "Rental Shop", "Unlocks the rental shop at the base area: a fleet of demo skis earning on every guest.", "Guest", 60000, 3, new[] { "skischool" }, 1);
            Add("lodge", "Base Lodge Restaurant", "Unlocks the base restaurant and the lodge building. Hot food and a bar with a view.", "Guest", 110000, 5, new[] { "rental" }, 2);
            Add("park", "Terrain Park", "Unlocks the terrain park: kickers, rails and a boardercross line pull in a younger crowd.", "Guest", 130000, 5, new[] { "lodge" }, 3);
            Add("hotel", "Slope-side Hotel", "Unlocks the slope-side hotel: multi-day guests who spend on everything.", "Guest", 280000, 10, new[] { "park" }, 4);
            Add("spa", "Alpine Spa", "Unlocks the alpine spa. A pool turns a ski day into a weekend.", "Guest", 200000, 7, new[] { "hotel" }, 5);

            Add("marketing", "Marketing Department", "Social, print and partnerships get far more from the same ad spend.", "Business", 40000, 2, null, 0);
            Add("pricing", "Dynamic Pricing", "Yield management: fill midweek without giving away Saturdays.", "Business", 90000, 4, new[] { "marketing" }, 1);
            Add("treasury", "Treasury Office", "Better credit, cheaper money, and a larger line with every bank.", "Business", 140000, 6, new[] { "pricing" }, 2);
            Add("insight", "Market Insight Desk", "Analyst research: price forecasts and zero-fee trading.", "Business", 165000, 6, new[] { "treasury" }, 3);
            Add("brand", "Brand Partnerships", "A signature brand deal compounds every bit of guest goodwill.", "Business", 210000, 7, new[] { "insight" }, 4);
            Add("concierge", "Concierge Services", "Valet, lessons booking and guided first tracks, sold at a premium.", "Business", 240000, 8, new[] { "brand" }, 5);

            Add("staff_c", "C-Class Staff", "A C-class operations analyst joins the resort. Their first available research is implemented immediately, at no cost.", "Staff", 95000, 4, null, 0);

            // Mountain is the only branch that splits into parallel specialisms. Give each
            // row-one node its own lane so the drawn tree reads as a tree, not a list.
            Find("snow_lances").Column = -1;
            Find("groomfleet").Column = 1;
            Find("avalanche").Column = 1;
            Find("night").Column = 1;
            Find("express").Column = 1;
            Find("gondola").Column = 1;
        }

        private void Add(string id, string name, string blurb, string branch, double cost, int days, string[] requires, int row)
        {
            Nodes.Add(new TechNode
            {
                Id = id,
                Name = name,
                Blurb = blurb,
                Branch = branch,
                Cost = cost,
                Days = days,
                Requires = requires ?? Array.Empty<string>(),
                Row = row
            });
        }

        public bool Has(string id)
        {
            return _unlocked.Contains(id);
        }

        public string[] CaptureUnlocked()
        {
            string[] ids = new string[_unlocked.Count];
            _unlocked.CopyTo(ids);
            return ids;
        }

        public void RestoreState(string[] unlocked, string researchingId, int daysRemaining, string message, bool staffResearchOfferUsed = false)
        {
            _unlocked.Clear();
            if (unlocked != null)
                for (int i = 0; i < unlocked.Length; i++)
                    if (!string.IsNullOrEmpty(unlocked[i]))
                        _unlocked.Add(unlocked[i]);
            ResearchingId = researchingId;
            DaysRemaining = daysRemaining;
            StaffResearchOfferUsed = staffResearchOfferUsed;
            Message = message ?? string.Empty;
        }

        public TechNode Find(string id)
        {
            for (int i = 0; i < Nodes.Count; i++)
                if (Nodes[i].Id == id)
                    return Nodes[i];
            return null;
        }

        public bool PrereqsMet(TechNode node)
        {
            for (int i = 0; i < node.Requires.Length; i++)
                if (!Has(node.Requires[i]))
                    return false;
            return true;
        }

        /// <summary>Everything is bought outright: pay the price, own it. No research timers.</summary>
        public bool CanPurchase(TechNode node, out string error)
        {
            error = null;
            if (node == null)
            {
                error = "Unknown unlock.";
                return false;
            }
            if (Has(node.Id))
            {
                error = node.Name + " is already owned.";
                return false;
            }
            if (!PrereqsMet(node))
            {
                error = "Buy " + RequirementNames(node) + " first.";
                return false;
            }
            return true;
        }

        public bool Purchase(TechNode node, out string error)
        {
            if (!CanPurchase(node, out error))
                return false;
            _unlocked.Add(node.Id);
            Message = node.Name + " unlocked.";
            return true;
        }

        public string RequirementNames(TechNode node)
        {
            if (node.Requires.Length == 0)
                return "nothing";
            string text = "";
            for (int i = 0; i < node.Requires.Length; i++)
            {
                TechNode requirement = Find(node.Requires[i]);
                if (i > 0)
                    text += " + ";
                text += requirement != null ? requirement.Name : node.Requires[i];
            }
            return text;
        }

        /// <summary>Grants a node without research. Used to seed the resort with plant it already owns.</summary>
        public void Unlock(string id)
        {
            if (Find(id) != null)
                _unlocked.Add(id);
        }

        /// <summary>Wipes ownership. The caller re-unlocks whatever a save file says you own.</summary>
        public void Clear()
        {
            _unlocked.Clear();
        }

        public List<string> OwnedIds
        {
            get
            {
                List<string> ids = new List<string>();
                for (int i = 0; i < Nodes.Count; i++)
                    if (_unlocked.Contains(Nodes[i].Id))
                        ids.Add(Nodes[i].Id);
                return ids;
            }
        }

        /// <summary>Facilities need their matching unlock before the building can go up.</summary>
        public bool CanBuildFacility(FacilityKind kind)
        {
            string requirement = FacilitySpec.Get(kind).RequiresTech;
            return string.IsNullOrEmpty(requirement) || Has(requirement);
        }

        public string FacilityRequirementName(FacilityKind kind)
        {
            string requirement = FacilitySpec.Get(kind).RequiresTech;
            if (string.IsNullOrEmpty(requirement))
                return "";
            TechNode node = Find(requirement);
            return node != null ? node.Name : requirement;
        }

        public bool IsResearching
        {
            get { return !string.IsNullOrEmpty(ResearchingId); }
        }

        public bool StaffResearchOfferAvailable
        {
            get { return Has("staff_c") && !StaffResearchOfferUsed; }
        }

        /// <summary>Implements one available node instantly for a C-class staff member, with no cash or day cost.</summary>
        public bool ImplementWithStaffOffer(TechNode node, out string error)
        {
            error = null;
            if (!Has("staff_c"))
            {
                error = "Research C-Class Staff before using their research offer.";
                return false;
            }
            if (StaffResearchOfferUsed)
            {
                error = "The C-class staff research offer has already been used.";
                return false;
            }
            if (node == null)
            {
                error = "Unknown research.";
                return false;
            }
            if (Has(node.Id))
            {
                error = node.Name + " is already owned.";
                return false;
            }
            if (ResearchingId == node.Id)
            {
                error = node.Name + " is already being researched by the lab.";
                return false;
            }
            if (!PrereqsMet(node))
            {
                error = "Research " + RequirementNames(node) + " first.";
                return false;
            }
            _unlocked.Add(node.Id);
            StaffResearchOfferUsed = true;
            Message = node.Name + " has been implemented.";
            return true;
        }

        /// <summary>Checks whether a node can be studied now: unowned, prerequisites met, no other study running.</summary>
        public bool CanStart(TechNode node, out string error)
        {
            error = null;
            if (node == null)
            {
                error = "Unknown research.";
                return false;
            }
            if (Has(node.Id))
            {
                error = node.Name + " is already researched.";
                return false;
            }
            if (!PrereqsMet(node))
            {
                error = "Research " + RequirementNames(node) + " first.";
                return false;
            }
            if (IsResearching)
            {
                TechNode current = Find(ResearchingId);
                error = "The lab is already studying " + (current != null ? current.Name : ResearchingId) + ".";
                return false;
            }
            return true;
        }

        /// <summary>Starts a study. The caller pays the node's cost before calling this.</summary>
        public bool Begin(TechNode node, out string error)
        {
            if (!CanStart(node, out error))
                return false;
            ResearchingId = node.Id;
            DaysRemaining = node.Days;
            Message = "Researching " + node.Name + ".";
            return true;
        }

        /// <summary>Advances an in-progress study by one day and returns the id that finished, if any.</summary>
        public string TickDay()
        {
            if (!IsResearching)
                return null;
            DaysRemaining--;
            if (DaysRemaining > 0)
                return null;
            string completed = ResearchingId;
            _unlocked.Add(completed);
            ResearchingId = null;
            DaysRemaining = 0;
            return completed;
        }

        // ---- Derived effects -------------------------------------------------

        public double AncillaryPerGuest
        {
            get
            {
                double value = 18.0;
                if (Has("skischool")) value += 8.0;
                if (Has("rental")) value += 5.0;
                if (Has("lodge")) value += 6.0;
                if (Has("hotel")) value += 9.0;
                if (Has("spa")) value += 6.0;
                if (Has("concierge")) value += 14.0;
                return value;
            }
        }

        public double AppealMultiplier
        {
            get
            {
                double value = 1.0;
                if (Has("park")) value += 0.08;
                if (Has("hotel")) value += 0.12;
                if (Has("spa")) value += 0.05;
                if (Has("concierge")) value += 0.04;
                return value;
            }
        }

        public double MarketingEfficiency
        {
            get { return Has("marketing") ? 1.45 : 1.0; }
        }

        public double InterestDiscount
        {
            get { return Has("treasury") ? 1.25 : 0.0; }
        }

        public double CreditLimitBonus
        {
            get { return Has("treasury") ? 250000.0 : 0.0; }
        }

        public double ReputationGainMultiplier
        {
            get { return Has("brand") ? 1.25 : 1.0; }
        }

        public int ExtraGroomers
        {
            get { return Has("groomfleet") ? 1 : 0; }
        }

        public bool SnowmakingUnlocked
        {
            get { return Has("snowmaking"); }
        }

        public bool SnowLancesUnlocked
        {
            get { return Has("snow_lances"); }
        }

        public bool HighPressureFansUnlocked
        {
            get { return Has("high_pressure_fans"); }
        }

        public int SnowmakingSlotsPerGroomer
        {
            get { return SnowLancesUnlocked ? 3 : 2; }
        }

        public double SnowmakingQualityGain
        {
            get { return HighPressureFansUnlocked ? 24.0 : 15.0; }
        }

        public double SnowmakingCostMultiplier
        {
            get { return HighPressureFansUnlocked ? 1.25 : 1.0; }
        }

        public double SnowmakingMaxTemperature
        {
            get { return -2.0; }
        }

        public bool NightSkiing
        {
            get { return Has("night"); }
        }

        public bool AvalancheControl
        {
            get { return Has("avalanche"); }
        }

        public bool StockInsight
        {
            get { return Has("insight"); }
        }

        public double Elasticity
        {
            get { return Has("pricing") ? 0.62 : 0.85; }
        }

        public double LiftThroughputBonus
        {
            get { return Has("express") ? 0.18 : 0.0; }
        }

        public bool CanBuildLift(LiftKind kind)
        {
            if (kind == LiftKind.HighSpeedQuad && !Has("express"))
                return false;
            if (kind == LiftKind.Gondola && !Has("gondola"))
                return false;
            return true;
        }

        public bool CanBuildSnowGun(SnowGunType type)
        {
            if (!SnowmakingUnlocked)
                return false;
            return type != SnowGunType.Lance || SnowLancesUnlocked;
        }
    }
}
