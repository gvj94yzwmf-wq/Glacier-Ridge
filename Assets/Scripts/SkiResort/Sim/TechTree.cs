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
        /// <summary>Drawn lane: 0 is the main line, -1 is the left lane, 1 is the right lane.</summary>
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
            Add("snow_pumps", "Water Pumps", "Pumps refill the snowmaking reservoir 40% faster.", "Mountain", 120000, 5, new[] { "snow_lances" }, 2);
            Add("snow_fences", "Snow Fences", "Snow fences cut natural trail melt by 20%.", "Mountain", 150000, 6, new[] { "snow_pumps" }, 3);
            Add("snow_quality", "Ice Crystal Lab", "Snow lab adds +8 quality to every cannon pass.", "Mountain", 160000, 6, new[] { "high_pressure_fans" }, 3);
            Add("snow_automation", "Automated Snow Plant", "Plant runs to -1°C and cuts fan power cost 20%.", "Mountain", 190000, 7, new[] { "snow_quality" }, 4);
            Add("lift_automation", "Lift Command Center", "Lift failures -35% and lift energy cost -12%.", "Mountain", 360000, 10, new[] { "gondola" }, 6);

            Add("skischool", "Ski School", "Certified instructors: lessons, and beginners who actually come back.", "Guest", 45000, 2, null, 0);
            Add("rental", "Rental Shop", "Unlocks the rental shop at the base area: a fleet of demo skis earning on every guest.", "Guest", 60000, 3, new[] { "skischool" }, 1);
            Add("lodge", "Base Lodge Restaurant", "Unlocks the base restaurant and the lodge building. Hot food and a bar with a view.", "Guest", 110000, 5, new[] { "rental" }, 2);
            Add("park", "Terrain Park", "Unlocks the terrain park: kickers, rails and a boardercross line pull in a younger crowd.", "Guest", 130000, 5, new[] { "lodge" }, 3);
            Add("hotel", "Slope-side Hotel", "Unlocks the slope-side hotel: multi-day guests who spend on everything.", "Guest", 280000, 10, new[] { "park" }, 4);
            Add("spa", "Alpine Spa", "Unlocks the alpine spa. A pool turns a ski day into a weekend.", "Guest", 200000, 7, new[] { "hotel" }, 5);
            Add("ice_rink", "Ice Rink", "Unlocks the ice rink: a floodlit outdoor skate pad that keeps families at the base longer.", "Guest", 240000, 8, new[] { "spa" }, 6);
            Add("ice_show", "Ice Show Nights", "Ice shows add 4% appeal and $4 spend per guest.", "Guest", 160000, 6, new[] { "ice_rink" }, 7);
            Add("learn_to_ski", "Learn-to-Ski Program", "Learn-to-ski program lifts beginner service by 6%.", "Guest", 55000, 3, new[] { "skischool" }, 1);
            Add("kids_zone", "Kids Snow Zone", "Kids snow zone lifts family service by 7%.", "Guest", 85000, 4, new[] { "learn_to_ski" }, 2);
            Add("family_pass", "Family Season Pass", "Family pass adds $3 spend and +4% family service.", "Guest", 115000, 5, new[] { "kids_zone" }, 3);
            Add("loyalty_club", "Guest Loyalty Club", "Loyalty club adds $2 spend and +8% reputation gain.", "Guest", 145000, 6, new[] { "family_pass" }, 4);
            Add("first_tracks", "First Tracks Club", "First Tracks: 4% appeal, +2 satisfaction, $4 spend.", "Guest", 170000, 6, new[] { "loyalty_club" }, 5);
            Add("village_shuttle", "Village Shuttle", "Village shuttle lifts appeal 5% and adds $2 spend.", "Guest", 130000, 5, new[] { "first_tracks" }, 6);

            Add("marketing", "Marketing Department", "Social, print and partnerships get far more from the same ad spend.", "Business", 40000, 2, null, 0);
            Add("pricing", "Dynamic Pricing", "Yield management: fill midweek without giving away Saturdays.", "Business", 90000, 4, new[] { "marketing" }, 1);
            Add("treasury", "Treasury Office", "Better credit, cheaper money, and a larger line with every bank.", "Business", 140000, 6, new[] { "pricing" }, 2);
            Add("insight", "Market Insight Desk", "Analyst research: price forecasts and zero-fee trading.", "Business", 165000, 6, new[] { "treasury" }, 3);
            Add("brand", "Brand Partnerships", "A signature brand deal compounds every bit of guest goodwill.", "Business", 210000, 7, new[] { "insight" }, 4);
            Add("concierge", "Concierge Services", "Valet, lessons booking and guided first tracks, sold at a premium.", "Business", 240000, 8, new[] { "brand" }, 5);
            Add("asset_finance", "Asset Finance", "Asset finance cuts lift and facility upkeep by 10%.", "Business", 260000, 8, new[] { "concierge" }, 6);
            Add("reserve_fund", "Reserve Fund", "Reserve fund earns 4% yearly interest on idle cash.", "Business", 300000, 9, new[] { "asset_finance" }, 7);
            Add("marketing_analytics", "Marketing Analytics", "Ad analytics lift marketing efficiency by 15%.", "Business", 75000, 3, new[] { "marketing" }, 1);
            Add("viral_campaigns", "Viral Campaigns", "Viral ads add 10% efficiency and raise the ad cap.", "Business", 120000, 5, new[] { "marketing_analytics" }, 2);
            Add("corporate_partners", "Corporate Partners", "Sponsors add 25% event income and cut event costs 15%.", "Business", 155000, 6, new[] { "viral_campaigns" }, 3);
            Add("resort_app", "Resort App", "Resort app adds $3 spend per guest and 4% appeal.", "Business", 175000, 6, new[] { "corporate_partners" }, 4);
            Add("membership_passes", "Membership Passes", "Membership adds $4 spend per guest and 3% appeal.", "Business", 210000, 7, new[] { "resort_app" }, 5);
            Add("data_platform", "Guest Data Platform", "Guest data boosts ads 10% and adds +2 satisfaction.", "Business", 190000, 6, new[] { "membership_passes" }, 6);
            Add("global_events", "Global Event Series", "Global events add 50% event income and 5% appeal.", "Business", 320000, 9, new[] { "data_platform" }, 7);

            Add("staff_c", "C-Class Staff", "A C-class operations analyst joins the resort. Their first available research is implemented immediately, at no cost.", "Staff", 95000, 4, null, 0);
            Add("staff_training", "Staff Training", "Training boosts staffing effectiveness by 8%.", "Staff", 70000, 3, new[] { "staff_c" }, 1);
            Add("staff_housing", "Staff Housing", "Staff housing cuts daily wage costs by 10%.", "Staff", 120000, 5, new[] { "staff_training" }, 2);
            Add("ops_manager", "Operations Manager", "Operations manager cuts required staff by 2.", "Staff", 150000, 6, new[] { "staff_housing" }, 3);
            Add("service_training", "Service Training", "Service training adds +2 guest satisfaction.", "Staff", 65000, 3, new[] { "staff_c" }, 1);
            Add("staff_retention", "Staff Retention", "Retention lifts staffing effectiveness by 6%.", "Staff", 100000, 4, new[] { "service_training" }, 2);
            Add("maintenance_crew", "Maintenance Crew", "Maintenance crew cuts lift breakdowns by 20%.", "Staff", 110000, 5, new[] { "staff_retention" }, 3);
            Add("safety_audit", "Safety Audit", "Safety audit cuts emergency repair bills by 25%.", "Staff", 135000, 5, new[] { "maintenance_crew" }, 4);
            Add("staff_benefits", "Staff Benefits", "Benefits cut wages 6% and add +1 satisfaction.", "Staff", 180000, 7, new[] { "safety_audit" }, 5);

            // Every branch splits into parallel lanes so the drawn tree reads as a tree,
            // not a long list. Lane 0 is the main line; side lanes sit left or right.
            Find("snow_lances").Column = -1;
            Find("snow_pumps").Column = -1;
            Find("snow_fences").Column = -1;
            Find("groomfleet").Column = 1;
            Find("avalanche").Column = 1;
            Find("night").Column = 1;
            Find("express").Column = 1;
            Find("gondola").Column = 1;
            Find("lift_automation").Column = 1;

            Find("learn_to_ski").Column = 1;
            Find("kids_zone").Column = 1;
            Find("family_pass").Column = 1;
            Find("loyalty_club").Column = 1;
            Find("first_tracks").Column = 1;
            Find("village_shuttle").Column = 1;

            Find("marketing_analytics").Column = 1;
            Find("viral_campaigns").Column = 1;
            Find("corporate_partners").Column = 1;
            Find("resort_app").Column = 1;
            Find("membership_passes").Column = 1;
            Find("data_platform").Column = 1;
            Find("global_events").Column = 1;

            Find("service_training").Column = 1;
            Find("staff_retention").Column = 1;
            Find("maintenance_crew").Column = 1;
            Find("safety_audit").Column = 1;
            Find("staff_benefits").Column = 1;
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
                if (Has("family_pass")) value += 3.0;
                if (Has("loyalty_club")) value += 2.0;
                if (Has("first_tracks")) value += 4.0;
                if (Has("village_shuttle")) value += 2.0;
                if (Has("ice_show")) value += 4.0;
                if (Has("resort_app")) value += 3.0;
                if (Has("membership_passes")) value += 4.0;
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
                if (Has("first_tracks")) value += 0.04;
                if (Has("village_shuttle")) value += 0.05;
                if (Has("ice_show")) value += 0.04;
                if (Has("resort_app")) value += 0.04;
                if (Has("membership_passes")) value += 0.03;
                if (Has("global_events")) value += 0.05;
                return value;
            }
        }

        public double BeginnerServiceBonus
        {
            get { return Has("learn_to_ski") ? 0.06 : 0.0; }
        }

        public double FamilyServiceBonus
        {
            get
            {
                double value = 0.0;
                if (Has("kids_zone")) value += 0.07;
                if (Has("family_pass")) value += 0.04;
                return value;
            }
        }

        public double SatisfactionBonus
        {
            get
            {
                double value = 0.0;
                if (Has("first_tracks")) value += 2.0;
                if (Has("data_platform")) value += 2.0;
                if (Has("service_training")) value += 2.0;
                if (Has("staff_benefits")) value += 1.0;
                return value;
            }
        }

        public double MarketingEfficiency
        {
            get
            {
                double value = 1.0;
                if (Has("marketing")) value *= 1.45;
                if (Has("marketing_analytics")) value *= 1.15;
                if (Has("viral_campaigns")) value *= 1.10;
                if (Has("data_platform")) value *= 1.10;
                return value;
            }
        }

        public double MarketingCap
        {
            get { return Has("viral_campaigns") ? 2.6 : 2.3; }
        }

        public double EventRevenueMultiplier
        {
            get
            {
                double value = 1.0;
                if (Has("corporate_partners")) value *= 1.25;
                if (Has("global_events")) value *= 1.50;
                return value;
            }
        }

        public double EventCostMultiplier
        {
            get { return Has("corporate_partners") ? 0.85 : 1.0; }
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
            get
            {
                double value = Has("brand") ? 1.25 : 1.0;
                if (Has("loyalty_club")) value *= 1.08;
                return value;
            }
        }

        public int ExtraGroomers
        {
            get { return Has("groomfleet") ? 1 : 0; }
        }

        public double UpkeepMultiplier
        {
            get { return Has("asset_finance") ? 0.9 : 1.0; }
        }

        public double CashYieldRate
        {
            get { return Has("reserve_fund") ? 0.04 : 0.0; }
        }

        public double StaffEfficiencyBonus
        {
            get
            {
                double value = 0.0;
                if (Has("staff_training")) value += 0.08;
                if (Has("staff_retention")) value += 0.06;
                return value;
            }
        }

        public double StaffWageMultiplier
        {
            get
            {
                double value = 1.0;
                if (Has("staff_housing")) value *= 0.90;
                if (Has("staff_benefits")) value *= 0.94;
                return value;
            }
        }

        public int RequiredStaffDiscount
        {
            get { return Has("ops_manager") ? 2 : 0; }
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
            get
            {
                double value = HighPressureFansUnlocked ? 24.0 : 15.0;
                if (Has("snow_quality")) value += 8.0;
                return value;
            }
        }

        public double SnowmakingCostMultiplier
        {
            get
            {
                double value = HighPressureFansUnlocked ? 1.25 : 1.0;
                if (Has("snow_automation")) value *= 0.8;
                return value;
            }
        }

        public double SnowmakingMaxTemperature
        {
            get { return Has("snow_automation") ? -1.0 : -2.0; }
        }

        public double SnowmakingWaterRefillMultiplier
        {
            get { return Has("snow_pumps") ? 1.4 : 1.0; }
        }

        public double SnowMeltMultiplier
        {
            get { return Has("snow_fences") ? 0.8 : 1.0; }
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

        public double BreakdownRiskMultiplier
        {
            get
            {
                double value = 1.0;
                if (Has("maintenance_crew")) value *= 0.80;
                if (Has("lift_automation")) value *= 0.65;
                return value;
            }
        }

        public double EmergencyCostMultiplier
        {
            get { return Has("safety_audit") ? 0.75 : 1.0; }
        }

        public double LiftEnergyCostMultiplier
        {
            get { return Has("lift_automation") ? 0.88 : 1.0; }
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
