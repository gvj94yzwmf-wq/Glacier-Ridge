using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AlpineResort.Sim
{
    /// <summary>
    /// Versioned, human-readable save format for a whole season. Tab-separated records keep it easy to
    /// diff and easy to survive a field being added in a later version (unknown records are ignored).
    /// </summary>
    public static class SaveCodec
    {
        public const int Version = 5;
        private const string Magic = "GLACIER-RIDGE";

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private static string N(double value)
        {
            return value.ToString("R", Invariant);
        }

        private static string B(bool value)
        {
            return value ? "1" : "0";
        }

        private static string Clean(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";
            return value.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
        }

        public static string Save(ResortSim sim)
        {
            StringBuilder text = new StringBuilder(8192);
            text.Append(Magic).Append('\t').Append(Version).Append('\n');

            text.Append("sim\t").Append(sim.Day)
                .Append('\t').Append(N(sim.Cash))
                .Append('\t').Append(N(sim.PeakCash))
                .Append('\t').Append(N(sim.Reputation))
                .Append('\t').Append(N(sim.TicketPrice))
                .Append('\t').Append(N(sim.MarketingSpend))
                .Append('\t').Append(sim.Staff)
                .Append('\t').Append(sim.GroomerUnits)
                .Append('\t').Append(B(sim.SnowmakingEnabled))
                .Append('\t').Append(N(sim.SeasonGuests))
                .Append('\t').Append(N(sim.SeasonRevenue))
                .Append('\t').Append(sim.SeasonPassesSold)
                .Append('\t').Append(N(sim.SeasonPassRevenue))
                .Append('\t').Append(sim.SeasonPassDaysRedeemed)
                .Append('\t').Append(sim.SeasonPassDaysRemaining)
                .Append('\t').Append(N(sim.PeakGuests))
                .Append('\t').Append(B(sim.Bankruptcy))
                .Append('\t').Append(B(sim.SeasonComplete))
                .Append('\t').Append(N(sim.BaseDepthCm))
                .Append('\t').Append(N(sim.SeasonSnowCm))
                .Append('\t').Append(N(sim.LifetimeGuests))
                .Append('\t').Append(N(sim.LifetimeRevenue))
                .Append('\t').Append(N(sim.BestDayGuests))
                .Append('\t').Append(N(sim.BestDayNet))
                .Append('\t').Append(sim.BestDay)
                .Append('\t').Append(sim._nextRunId)
                .Append('\t').Append(sim._nextLiftId)
                .Append('\t').Append(sim._nextFacilityId)
                .Append('\t').Append(sim._runNameIndex)
                .Append('\t').Append(Clean(sim.LastEvent))
                .Append('\t').Append((int)sim.Difficulty)
                .Append('\t').Append(sim.SnowCannonUnits)
                .Append('\t').Append(sim.HighPressureFanUnits)
                .Append('\n');

            uint[] rng = sim.Rng.GetState();
            text.Append("rng\t").Append(rng[0]).Append('\t').Append(rng[1])
                .Append('\t').Append(rng[2]).Append('\t').Append(rng[3]).Append('\n');

            uint[] weatherRng = sim.Weather.Stream.GetState();
            text.Append("weather\t").Append((int)sim.Weather.Current)
                .Append('\t').Append(N(sim.Weather.Temperature))
                .Append('\t').Append(N(sim.Weather.FreshSnowCm))
                .Append('\t').Append(Clean(sim.Weather.Forecast))
                .Append('\t').Append(weatherRng[0]).Append('\t').Append(weatherRng[1])
                .Append('\t').Append(weatherRng[2]).Append('\t').Append(weatherRng[3]).Append('\n');

            text.Append("credit\t").Append(N(sim.Loans.CreditScore))
                .Append('\t').Append(sim.Loans.NextLoanId).Append('\n');

            text.Append("tech\t").Append(string.Join(",", sim.Tech.OwnedIds.ToArray())).Append('\n');

            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                text.Append("run\t").Append(run.Id)
                    .Append('\t').Append(Clean(run.Name))
                    .Append('\t').Append(N(run.TopX)).Append('\t').Append(N(run.TopZ))
                    .Append('\t').Append(N(run.BottomX)).Append('\t').Append(N(run.BottomZ))
                    .Append('\t').Append(N(run.LengthM)).Append('\t').Append(N(run.VerticalM))
                    .Append('\t').Append(N(run.SteepnessDeg)).Append('\t').Append(N(run.SnowQuality))
                    .Append('\t').Append(B(run.IsOpen)).Append('\t').Append(B(run.AutoGroom))
                    .Append('\t').Append(B(run.Served))
                    .Append('\t').Append(N(run.VisitsYesterday)).Append('\t').Append(N(run.LifetimeVisits))
                    .Append('\t').Append(N(run.BestTimeSeconds)).Append('\t').Append(N(run.BestSpeedKmh))
                    .Append('\n');
            }

            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                text.Append("lift\t").Append(lift.Id)
                    .Append('\t').Append(Clean(lift.Name))
                    .Append('\t').Append((int)lift.Kind)
                    .Append('\t').Append(N(lift.BaseX)).Append('\t').Append(N(lift.BaseZ))
                    .Append('\t').Append(N(lift.TopX)).Append('\t').Append(N(lift.TopZ))
                    .Append('\t').Append(N(lift.LengthM)).Append('\t').Append(N(lift.VerticalM))
                    .Append('\t').Append(N(lift.Condition)).Append('\t').Append(B(lift.IsOpen))
                    .Append('\n');
            }

            for (int i = 0; i < sim.Facilities.Count; i++)
            {
                Facility facility = sim.Facilities[i];
                text.Append("facility\t").Append(facility.Id)
                    .Append('\t').Append((int)facility.Kind)
                    .Append('\t').Append(facility.Slot)
                    .Append('\t').Append(facility.BuiltDay)
                    .Append('\t').Append(facility.Level)
                    .Append('\n');
            }

            for (int i = 0; i < sim.Loans.Loans.Count; i++)
            {
                Loan loan = sim.Loans.Loans[i];
                text.Append("loan\t").Append(loan.Id)
                    .Append('\t').Append(Clean(loan.BankName))
                    .Append('\t').Append(N(loan.OriginalPrincipal))
                    .Append('\t').Append(N(loan.Balance))
                    .Append('\t').Append(N(loan.AnnualRate))
                    .Append('\t').Append(loan.TermDays)
                    .Append('\t').Append(loan.DaysElapsed)
                    .Append('\t').Append(N(loan.InterestPaid))
                    .Append('\t').Append(N(loan.PrincipalPaid))
                    .Append('\n');
            }

            for (int i = 0; i < sim.Market.Stocks.Count; i++)
            {
                Stock stock = sim.Market.Stocks[i];
                text.Append("stock\t").Append(Clean(stock.Symbol))
                    .Append('\t').Append(N(stock.Price))
                    .Append('\t').Append(N(stock.PreviousPrice))
                    .Append('\t').Append(N(stock.StartingPrice))
                    .Append('\t').Append(N(stock.Volatility))
                    .Append('\t').Append(N(stock.Drift))
                    .Append('\t').Append(Clean(stock.LastNews))
                    .Append('\t');
                for (int h = 0; h < stock.History.Count; h++)
                {
                    if (h > 0)
                        text.Append(',');
                    text.Append(N(stock.History[h]));
                }
                text.Append('\n');
            }

            for (int i = 0; i < sim.Market.Holdings.Count; i++)
            {
                Holding holding = sim.Market.Holdings[i];
                text.Append("holding\t").Append(Clean(holding.Symbol))
                    .Append('\t').Append(holding.Shares)
                    .Append('\t').Append(N(holding.CostBasis))
                    .Append('\n');
            }

            for (int i = 0; i < sim.Goals.Goals.Count; i++)
            {
                SeasonGoal goal = sim.Goals.Goals[i];
                text.Append("goal\t").Append(Clean(goal.Id))
                    .Append('\t').Append(B(goal.Completed)).Append('\n');
            }
            foreach (string achievement in sim.Achievements)
                text.Append("achievement\t").Append(Clean(achievement)).Append('\n');

            int from = Math.Max(0, sim.History.Count - 40);
            for (int i = from; i < sim.History.Count; i++)
            {
                DayReport report = sim.History[i];
                text.Append("report\t").Append(report.Day)
                    .Append('\t').Append((int)report.Weather)
                    .Append('\t').Append(N(report.Temperature))
                    .Append('\t').Append(N(report.Guests))
                    .Append('\t').Append(N(report.Capacity))
                    .Append('\t').Append(N(report.TicketRevenue))
                    .Append('\t').Append(N(report.AncillaryRevenue))
                    .Append('\t').Append(N(report.FacilityRevenue))
                    .Append('\t').Append(N(report.FacilityCost))
                    .Append('\t').Append(N(report.StaffCost))
                    .Append('\t').Append(N(report.LiftCost))
                    .Append('\t').Append(N(report.GroomingCost))
                    .Append('\t').Append(N(report.SnowCost))
                    .Append('\t').Append(N(report.MarketingCost))
                    .Append('\t').Append(N(report.InterestCost))
                    .Append('\t').Append(N(report.PrincipalPaid))
                    .Append('\t').Append(N(report.Net))
                    .Append('\t').Append(N(report.Cash))
                    .Append('\t').Append(N(report.Reputation))
                    .Append('\t').Append(N(report.AverageQuality))
                    .Append('\t').Append(report.RunsServed)
                    .Append('\t').Append(report.RunsGroomed)
                    .Append('\t').Append(Clean(report.Headline))
                    .Append('\t').Append(Clean(report.Event))
                    .Append('\n');
            }

            return text.ToString();
        }

        public static bool TryLoad(string text, out ResortSim sim, out string error)
        {
            sim = null;
            error = null;
            if (string.IsNullOrEmpty(text))
            {
                error = "The save file is empty.";
                return false;
            }

            string[] lines = text.Split('\n');
            if (lines.Length == 0)
            {
                error = "The save file is empty.";
                return false;
            }
            string[] header = lines[0].Trim().Split('\t');
            if (header.Length < 2 || header[0] != Magic)
            {
                error = "That file is not a Glacier Ridge save.";
                return false;
            }
            int version;
            if (!int.TryParse(header[1], NumberStyles.Integer, Invariant, out version) || version > Version)
            {
                error = "That save was written by a newer version of the game.";
                return false;
            }

            try
            {
                ResortSim loaded = new ResortSim(1);
                loaded.Runs.Clear();
                loaded.Lifts.Clear();
                loaded.Facilities.Clear();
                loaded.History.Clear();
                loaded.Loans.Loans.Clear();
                loaded.Market.Holdings.Clear();
                loaded.Tech.Clear();
                loaded.Last = new DayReport();

                bool sawSim = false;
                for (int i = 1; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line.Length == 0)
                        continue;
                    string[] f = line.Split('\t');
                    switch (f[0])
                    {
                        case "sim":
                            sawSim = true;
                            loaded.Day = I(f, 1);
                            loaded.Cash = D(f, 2);
                            loaded.PeakCash = D(f, 3);
                            loaded.Reputation = D(f, 4);
                            loaded.TicketPrice = D(f, 5);
                            loaded.MarketingSpend = D(f, 6);
                            loaded.Staff = I(f, 7);
                            loaded.GroomerUnits = I(f, 8);
                            loaded.SnowmakingEnabled = B(f, 9);
                            loaded.SeasonGuests = D(f, 10);
                            loaded.SeasonRevenue = D(f, 11);
                            if (version >= 2)
                            {
                                loaded.SeasonPassesSold = I(f, 12);
                                loaded.SeasonPassRevenue = D(f, 13);
                                loaded.SeasonPassDaysRedeemed = I(f, 14);
                                loaded.SeasonPassDaysRemaining = Math.Max(0, Math.Min(ResortSim.SeasonPassDays, I(f, 15)));
                            }
                            int shift = version >= 2 ? 4 : 0;
                            loaded.PeakGuests = D(f, 12 + shift);
                            loaded.Bankruptcy = B(f, 13 + shift);
                            loaded.SeasonComplete = B(f, 14 + shift);
                            loaded.BaseDepthCm = D(f, 15 + shift);
                            loaded.SeasonSnowCm = D(f, 16 + shift);
                            loaded.LifetimeGuests = D(f, 17 + shift);
                            loaded.LifetimeRevenue = D(f, 18 + shift);
                            loaded.BestDayGuests = D(f, 19 + shift);
                            loaded.BestDayNet = D(f, 20 + shift);
                            loaded.BestDay = I(f, 21 + shift);
                            loaded._nextRunId = Math.Max(1, I(f, 22 + shift));
                            loaded._nextLiftId = Math.Max(1, I(f, 23 + shift));
                            loaded._nextFacilityId = Math.Max(1, I(f, 24 + shift));
                            loaded._runNameIndex = I(f, 25 + shift);
                            loaded.LastEvent = S(f, 26 + shift);
                            if (version >= 3)
                                loaded.SetDifficulty((DifficultyPreset)I(f, 27 + shift));
                            if (version >= 4 && f.Length > 28 + shift)
                                loaded.SnowCannonUnits = Math.Max(0, I(f, 28 + shift));
                            if (version >= 5 && f.Length > 29 + shift)
                                loaded.HighPressureFanUnits = Math.Max(0, I(f, 29 + shift));
                            break;
                        case "rng":
                            loaded.Rng.SetState(U(f, 1), U(f, 2), U(f, 3), U(f, 4));
                            break;
                        case "weather":
                            loaded.Weather.Current = (WeatherKind)I(f, 1);
                            loaded.Weather.Temperature = D(f, 2);
                            loaded.Weather.FreshSnowCm = D(f, 3);
                            loaded.Weather.Forecast = S(f, 4);
                            loaded.Weather.Stream.SetState(U(f, 5), U(f, 6), U(f, 7), U(f, 8));
                            break;
                        case "credit":
                            loaded.Loans.CreditScore = D(f, 1);
                            loaded.Loans.NextLoanId = Math.Max(1, I(f, 2));
                            break;
                        case "tech":
                        {
                            string[] ids = f.Length > 1 ? f[1].Split(',') : new string[0];
                            for (int t = 0; t < ids.Length; t++)
                                if (ids[t].Length > 0)
                                    loaded.Tech.Unlock(ids[t]);
                            break;
                        }
                        case "run":
                            loaded.Runs.Add(new Run
                            {
                                Id = I(f, 1),
                                Name = S(f, 2),
                                TopX = (float)D(f, 3),
                                TopZ = (float)D(f, 4),
                                BottomX = (float)D(f, 5),
                                BottomZ = (float)D(f, 6),
                                LengthM = D(f, 7),
                                VerticalM = D(f, 8),
                                SteepnessDeg = D(f, 9),
                                SnowQuality = D(f, 10),
                                IsOpen = B(f, 11),
                                AutoGroom = B(f, 12),
                                Served = B(f, 13),
                                VisitsYesterday = D(f, 14),
                                LifetimeVisits = D(f, 15),
                                BestTimeSeconds = D(f, 16),
                                BestSpeedKmh = D(f, 17)
                            });
                            break;
                        case "lift":
                            loaded.Lifts.Add(new Lift
                            {
                                Id = I(f, 1),
                                Name = S(f, 2),
                                Kind = (LiftKind)I(f, 3),
                                BaseX = (float)D(f, 4),
                                BaseZ = (float)D(f, 5),
                                TopX = (float)D(f, 6),
                                TopZ = (float)D(f, 7),
                                LengthM = D(f, 8),
                                VerticalM = D(f, 9),
                                Condition = D(f, 10),
                                IsOpen = B(f, 11)
                            });
                            break;
                        case "facility":
                            loaded.Facilities.Add(new Facility
                            {
                                Id = I(f, 1),
                                Kind = (FacilityKind)I(f, 2),
                                Slot = I(f, 3),
                                BuiltDay = I(f, 4),
                                Level = Math.Max(1, I(f, 5))
                            });
                            break;
                        case "loan":
                            loaded.Loans.Loans.Add(new Loan
                            {
                                Id = I(f, 1),
                                BankName = S(f, 2),
                                OriginalPrincipal = D(f, 3),
                                Balance = D(f, 4),
                                AnnualRate = D(f, 5),
                                TermDays = I(f, 6),
                                DaysElapsed = I(f, 7),
                                InterestPaid = D(f, 8),
                                PrincipalPaid = D(f, 9)
                            });
                            break;
                        case "stock":
                        {
                            Stock stock = loaded.Market.Find(S(f, 1));
                            if (stock == null)
                                break;
                            stock.Price = D(f, 2);
                            stock.PreviousPrice = D(f, 3);
                            stock.StartingPrice = D(f, 4);
                            stock.Volatility = D(f, 5);
                            stock.Drift = D(f, 6);
                            stock.LastNews = S(f, 7);
                            stock.History.Clear();
                            if (f.Length > 8 && f[8].Length > 0)
                            {
                                string[] points = f[8].Split(',');
                                for (int p = 0; p < points.Length; p++)
                                {
                                    double value;
                                    if (double.TryParse(points[p], NumberStyles.Float, Invariant, out value))
                                        stock.History.Add(value);
                                }
                            }
                            if (stock.History.Count < 2)
                                stock.History.Add(stock.Price);
                            break;
                        }
                        case "holding":
                            loaded.Market.Holdings.Add(new Holding
                            {
                                Symbol = S(f, 1),
                                Shares = I(f, 2),
                                CostBasis = D(f, 3)
                            });
                            break;
                        case "achievement":
                            if (f.Length > 1 && f[1].Length > 0)
                                loaded.Achievements.Add(f[1]);
                            break;
                        case "goal":
                        {
                            SeasonGoal goal = loaded.Goals.Find(S(f, 1));
                            if (goal != null)
                                goal.Completed = B(f, 2);
                            break;
                        }
                        case "report":
                        {
                            DayReport report = new DayReport
                            {
                                Day = I(f, 1),
                                Weather = (WeatherKind)I(f, 2),
                                Temperature = D(f, 3),
                                Guests = D(f, 4),
                                Capacity = D(f, 5),
                                TicketRevenue = D(f, 6),
                                AncillaryRevenue = D(f, 7),
                                FacilityRevenue = D(f, 8),
                                FacilityCost = D(f, 9),
                                StaffCost = D(f, 10),
                                LiftCost = D(f, 11),
                                GroomingCost = D(f, 12),
                                SnowCost = D(f, 13),
                                MarketingCost = D(f, 14),
                                InterestCost = D(f, 15),
                                PrincipalPaid = D(f, 16),
                                Net = D(f, 17),
                                Cash = D(f, 18),
                                Reputation = D(f, 19),
                                AverageQuality = D(f, 20),
                                RunsServed = I(f, 21),
                                RunsGroomed = I(f, 22),
                                Headline = S(f, 23),
                                Event = S(f, 24)
                            };
                            loaded.History.Add(report);
                            loaded.Last = report;
                            break;
                        }
                    }
                }

                if (!sawSim)
                {
                    error = "The save file has no resort data.";
                    return false;
                }

                loaded.Goals.Update(loaded);
                // The weather object exists before save records are read; re-apply the loaded preset.
                loaded.Weather.SetDifficulty(loaded.Difficulty);
                sim = loaded;
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not read the save: " + exception.Message;
                return false;
            }
        }

        private static double D(string[] fields, int index)
        {
            if (fields == null || index >= fields.Length)
                return 0.0;
            double value;
            return double.TryParse(fields[index], NumberStyles.Float, Invariant, out value) ? value : 0.0;
        }

        private static int I(string[] fields, int index)
        {
            if (fields == null || index >= fields.Length)
                return 0;
            int value;
            return int.TryParse(fields[index], NumberStyles.Integer, Invariant, out value) ? value : 0;
        }

        private static uint U(string[] fields, int index)
        {
            if (fields == null || index >= fields.Length)
                return 0u;
            uint value;
            return uint.TryParse(fields[index], NumberStyles.Integer, Invariant, out value) ? value : 0u;
        }

        private static bool B(string[] fields, int index)
        {
            return I(fields, index) != 0;
        }

        private static string S(string[] fields, int index)
        {
            return fields != null && index < fields.Length ? fields[index] : "";
        }
    }
}
