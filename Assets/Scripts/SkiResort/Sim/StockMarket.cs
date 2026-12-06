using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    [Serializable]
    public sealed class Stock
    {
        public string Symbol;
        public string Name;
        public string Sector;
        public double Price;
        public double StartingPrice;
        public double PreviousPrice;
        public double Volatility;
        public double Drift;
        public List<double> History = new List<double>();
        public string LastNews = "";

        public double DayChangePercent
        {
            get { return PreviousPrice <= 0.0 ? 0.0 : (Price / PreviousPrice - 1.0) * 100.0; }
        }

        public double TotalChangePercent
        {
            get { return StartingPrice <= 0.0 ? 0.0 : (Price / StartingPrice - 1.0) * 100.0; }
        }
    }

    [Serializable]
    public sealed class Holding
    {
        public string Symbol;
        public int Shares;
        public double CostBasis;

        public double AverageCost
        {
            get { return Shares <= 0 ? 0.0 : CostBasis / Shares; }
        }
    }

    public sealed class StockMarket
    {
        public readonly List<Stock> Stocks = new List<Stock>();
        public readonly List<Holding> Holdings = new List<Holding>();
        public string LastNews = "";

        public StockMarket()
        {
            AddStock("GLCR", "Glacier Resorts Group", "Resorts", 46.0, 0.016, 0.00055);
            AddStock("SNOW", "SnowTech Systems", "Lifts", 118.0, 0.026, 0.00075);
            AddStock("PWF", "Powder Works Ltd", "Grooming", 27.5, 0.023, 0.0005);
            AddStock("FRST", "Frost Energy", "Snowmaking", 63.0, 0.021, 0.0004);
            AddStock("ALT", "Alpine Lodging Trust", "Lodging", 88.0, 0.015, 0.0006);
            AddStock("WYND", "Wyndham Peak Capital", "Finance", 154.0, 0.019, 0.0007);
        }

        private void AddStock(string symbol, string name, string sector, double price, double volatility, double drift)
        {
            Stock stock = new Stock
            {
                Symbol = symbol,
                Name = name,
                Sector = sector,
                Price = price,
                StartingPrice = price,
                PreviousPrice = price,
                Volatility = volatility,
                Drift = drift
            };
            for (int i = 0; i < 30; i++)
                stock.History.Add(price);
            Stocks.Add(stock);
        }

        public Stock Find(string symbol)
        {
            for (int i = 0; i < Stocks.Count; i++)
                if (Stocks[i].Symbol == symbol)
                    return Stocks[i];
            return null;
        }

        public int SharesOf(string symbol)
        {
            for (int i = 0; i < Holdings.Count; i++)
                if (Holdings[i].Symbol == symbol)
                    return Holdings[i].Shares;
            return 0;
        }

        public Holding FindHolding(string symbol)
        {
            for (int i = 0; i < Holdings.Count; i++)
                if (Holdings[i].Symbol == symbol)
                    return Holdings[i];
            return null;
        }

        public double PositionValue
        {
            get
            {
                double total = 0.0;
                for (int i = 0; i < Holdings.Count; i++)
                {
                    Stock stock = Find(Holdings[i].Symbol);
                    if (stock != null)
                        total += Holdings[i].Shares * stock.Price;
                }
                return total;
            }
        }

        public double PositionCost
        {
            get
            {
                double total = 0.0;
                for (int i = 0; i < Holdings.Count; i++)
                    total += Holdings[i].CostBasis;
                return total;
            }
        }

        public double UnrealisedProfit
        {
            get { return PositionValue - PositionCost; }
        }

        public double AverageIndex
        {
            get
            {
                double sum = 0.0;
                for (int i = 0; i < Stocks.Count; i++)
                    sum += Stocks[i].Price / Stocks[i].StartingPrice;
                return Stocks.Count == 0 ? 1.0 : sum / Stocks.Count;
            }
        }

        public void Tick(WeatherKind weather, Rng rng, int day)
        {
            double market = rng.Gaussian() * 0.0075 + 0.00035;
            double sectorShift = WeatherShift(weather);
            LastNews = "";

            for (int i = 0; i < Stocks.Count; i++)
            {
                Stock stock = Stocks[i];
                stock.PreviousPrice = stock.Price;
                double noise = rng.Gaussian() * stock.Volatility;
                double shift = 0.0;
                switch (stock.Sector)
                {
                    case "Resorts":
                        shift = sectorShift * 1.4;
                        break;
                    case "Lifts":
                        shift = sectorShift * 0.6 + 0.0002;
                        break;
                    case "Grooming":
                        shift = sectorShift * 0.8;
                        break;
                    case "Snowmaking":
                        shift = -sectorShift * 0.5 + 0.0003;
                        break;
                    case "Lodging":
                        shift = sectorShift * 1.1;
                        break;
                    default:
                        shift = 0.0002;
                        break;
                }
                // Roughly once every 9 stock-days a name makes a move on news.
                string news = "";
                if (rng.Chance(0.012f))
                {
                    bool good = rng.Chance(0.5f);
                    double jump = rng.Range(0.05f, 0.14f) * (good ? 1.0 : -1.0);
                    shift += jump;
                    news = stock.Symbol + (good ? " rallies on strong earnings" : " slides after a profit warning") + " (" + (jump >= 0 ? "+" : "") + (jump * 100.0).ToString("0") + "%)";
                    stock.LastNews = news;
                    LastNews = news;
                }
                stock.Price = Math.Max(1.5, stock.Price * Math.Exp(stock.Drift + market + shift + noise));
                stock.History.Add(stock.Price);
                if (stock.History.Count > 90)
                    stock.History.RemoveAt(0);
                if (news.Length > 0)
                    stock.LastNews = news;
                else if (rng.Chance(0.15f))
                    stock.LastNews = "";
            }
        }

        private static double WeatherShift(WeatherKind weather)
        {
            switch (weather)
            {
                case WeatherKind.PowderDump:
                    return 0.0125;
                case WeatherKind.Flurries:
                    return 0.0035;
                case WeatherKind.Clear:
                    return 0.0015;
                case WeatherKind.Overcast:
                    return -0.0015;
                case WeatherKind.WarmSpell:
                    return -0.0105;
                case WeatherKind.Storm:
                    return -0.0185;
                default:
                    return -0.0235;
            }
        }

        public bool Buy(string symbol, int shares, double availableCash, out double cost, out string error)
        {
            cost = 0.0;
            error = null;
            Stock stock = Find(symbol);
            if (stock == null)
            {
                error = "Unknown ticker.";
                return false;
            }
            if (shares <= 0)
            {
                error = "Buy at least one share.";
                return false;
            }
            cost = shares * stock.Price;
            if (cost > availableCash + 0.001)
            {
                error = "Not enough cash for " + shares + " " + symbol + ".";
                return false;
            }
            Holding holding = FindHolding(symbol);
            if (holding == null)
            {
                holding = new Holding { Symbol = symbol, Shares = 0, CostBasis = 0.0 };
                Holdings.Add(holding);
            }
            holding.Shares += shares;
            holding.CostBasis += cost;
            return true;
        }

        public bool Sell(string symbol, int shares, out double proceeds, out string error)
        {
            proceeds = 0.0;
            error = null;
            Stock stock = Find(symbol);
            Holding holding = FindHolding(symbol);
            if (stock == null || holding == null || holding.Shares <= 0)
            {
                error = "You do not own any " + symbol + ".";
                return false;
            }
            if (shares <= 0)
            {
                error = "Sell at least one share.";
                return false;
            }
            shares = Math.Min(shares, holding.Shares);
            proceeds = shares * stock.Price;
            double costPortion = holding.AverageCost * shares;
            holding.Shares -= shares;
            holding.CostBasis = Math.Max(0.0, holding.CostBasis - costPortion);
            if (holding.Shares == 0)
                Holdings.Remove(holding);
            return true;
        }
    }
}
