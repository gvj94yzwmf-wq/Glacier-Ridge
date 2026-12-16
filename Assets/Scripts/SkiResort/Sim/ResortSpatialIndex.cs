using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    /// <summary>
    /// Spatial index for the mountain network: run tops, open lift tops and the straight
    /// top-to-bottom run line used for snowmaking coverage. It replaces the linear scans
    /// in served-run checks, lift connections, snow-gun coverage and network analysis.
    /// The index snapshots the current run and lift lists on every rebuild.
    /// </summary>
    public sealed class ResortSpatialIndex
    {
        public const float CellSize = 64f;

        private readonly SpatialHashGrid<int> _runTops = new SpatialHashGrid<int>(CellSize);
        private readonly SpatialHashGrid<int> _openLiftTops = new SpatialHashGrid<int>(CellSize);
        private readonly SpatialHashGrid<int> _runSegments = new SpatialHashGrid<int>(CellSize);
        private readonly List<Run> _runs = new List<Run>();
        private readonly List<Lift> _lifts = new List<Lift>();
        private readonly List<IList<int>> _bucketScratch = new List<IList<int>>();
        private readonly List<int> _candidates = new List<int>(32);
        private readonly List<int> _stamp = new List<int>();
        private int _queryStamp;
        private bool _built;

        public int RunCount { get { return _runs.Count; } }
        public int OpenLiftCount { get; private set; }

        public void Rebuild(IList<Run> runs, IList<Lift> lifts)
        {
            _runs.Clear();
            _lifts.Clear();
            _runTops.Clear();
            _openLiftTops.Clear();
            _runSegments.Clear();
            OpenLiftCount = 0;

            if (runs != null)
            {
                for (int i = 0; i < runs.Count; i++)
                {
                    Run run = runs[i];
                    _runs.Add(run);
                    if (run == null)
                        continue;
                    _runTops.Insert(run.TopX, run.TopZ, i);
                    _runSegments.InsertSegment(run.TopX, run.TopZ, run.BottomX, run.BottomZ, i);
                }
            }
            if (lifts != null)
            {
                for (int i = 0; i < lifts.Count; i++)
                {
                    Lift lift = lifts[i];
                    _lifts.Add(lift);
                    if (lift == null || !lift.IsOpen)
                        continue;
                    _openLiftTops.Insert(lift.TopX, lift.TopZ, i);
                    OpenLiftCount++;
                }
            }
            _stamp.Clear();
            for (int i = 0; i < _runs.Count; i++)
                _stamp.Add(0);
            _queryStamp = 0;
            _built = true;
        }

        public bool IsBuilt { get { return _built; } }

        /// <summary>True when an open lift top is within <paramref name="radius"/> of the point.</summary>
        public bool HasOpenLiftTopNear(float x, float z, float radius)
        {
            float limit = radius * radius;
            _openLiftTops.QueryCells(x, z, radius, _bucketScratch);
            for (int b = 0; b < _bucketScratch.Count; b++)
            {
                IList<int> bucket = _bucketScratch[b];
                for (int i = 0; i < bucket.Count; i++)
                {
                    Lift lift = _lifts[bucket[i]];
                    if (lift == null || !lift.IsOpen)
                        continue;
                    float dx = lift.TopX - x;
                    float dz = lift.TopZ - z;
                    if (dx * dx + dz * dz < limit)
                        return true;
                }
            }
            return false;
        }

        /// <summary>Fills <paramref name="results"/> with open lifts whose top is within radius of the point.</summary>
        public void QueryOpenLiftsNear(float x, float z, float radius, List<Lift> results)
        {
            if (results != null)
                results.Clear();
            float limit = radius * radius;
            _openLiftTops.QueryCells(x, z, radius, _bucketScratch);
            NextStamp();
            for (int b = 0; b < _bucketScratch.Count; b++)
            {
                IList<int> bucket = _bucketScratch[b];
                for (int i = 0; i < bucket.Count; i++)
                {
                    int index = bucket[i];
                    if (index < 0 || index >= _lifts.Count || _stamp[index] == _queryStamp)
                        continue;
                    _stamp[index] = _queryStamp;
                    Lift lift = _lifts[index];
                    if (lift == null || !lift.IsOpen)
                        continue;
                    float dx = lift.TopX - x;
                    float dz = lift.TopZ - z;
                    if (dx * dx + dz * dz <= limit)
                    {
                        if (results != null)
                            results.Add(lift);
                    }
                }
            }
        }

        /// <summary>True when a run top is within <paramref name="radius"/> of the point.</summary>
        public bool HasRunTopNear(float x, float z, float radius)
        {
            float limit = radius * radius;
            _runTops.QueryCells(x, z, radius, _bucketScratch);
            for (int b = 0; b < _bucketScratch.Count; b++)
            {
                IList<int> bucket = _bucketScratch[b];
                for (int i = 0; i < bucket.Count; i++)
                {
                    Run run = _runs[bucket[i]];
                    if (run == null)
                        continue;
                    float dx = run.TopX - x;
                    float dz = run.TopZ - z;
                    if (dx * dx + dz * dz < limit)
                        return true;
                }
            }
            return false;
        }

        /// <summary>Fills <paramref name="results"/> with runs whose top is within radius of the point.</summary>
        public void QueryRunsNearTop(float x, float z, float radius, List<Run> results)
        {
            if (results != null)
                results.Clear();
            float limit = radius * radius;
            _runTops.QueryCells(x, z, radius, _bucketScratch);
            NextStamp();
            for (int b = 0; b < _bucketScratch.Count; b++)
            {
                IList<int> bucket = _bucketScratch[b];
                for (int i = 0; i < bucket.Count; i++)
                {
                    int index = bucket[i];
                    if (index < 0 || index >= _runs.Count || _stamp[index] == _queryStamp)
                        continue;
                    _stamp[index] = _queryStamp;
                    Run run = _runs[index];
                    if (run == null)
                        continue;
                    float dx = run.TopX - x;
                    float dz = run.TopZ - z;
                    if (dx * dx + dz * dz <= limit)
                    {
                        if (results != null)
                            results.Add(run);
                    }
                }
            }
        }

        /// <summary>
        /// Finds the nearest open run whose line passes within <paramref name="range"/> of
        /// (x, z), measured to the straight top-to-bottom run line. Ties keep list order.
        /// </summary>
        public Run FindNearestOpenRun(float x, float z, double range, Run excluded)
        {
            if (range <= 0.0 || double.IsNaN(range))
                return null;
            _runSegments.QueryCells(x, z, (float)Math.Min(range, 100000.0), _bucketScratch);
            NextStamp();
            double bestDistance = range * range;
            int bestIndex = -1;
            for (int b = 0; b < _bucketScratch.Count; b++)
            {
                IList<int> bucket = _bucketScratch[b];
                for (int i = 0; i < bucket.Count; i++)
                {
                    int index = bucket[i];
                    if (index < 0 || index >= _runs.Count || _stamp[index] == _queryStamp)
                        continue;
                    _stamp[index] = _queryStamp;
                    Run run = _runs[index];
                    if (run == null || ReferenceEquals(run, excluded) || !run.IsOpen)
                        continue;
                    double distance = DistanceSquaredToRunLine(x, z, run);
                    if (distance < bestDistance || (bestIndex >= 0 && Math.Abs(distance - bestDistance) < 1e-9 && index < bestIndex))
                    {
                        bestDistance = distance;
                        bestIndex = index;
                    }
                }
            }
            return bestIndex >= 0 ? _runs[bestIndex] : null;
        }

        /// <summary>Exact squared distance from a point to the run's straight top-to-bottom line.</summary>
        public static double DistanceSquaredToRunLine(double x, double z, Run run)
        {
            double dx = run.BottomX - run.TopX;
            double dz = run.BottomZ - run.TopZ;
            double lengthSquared = dx * dx + dz * dz;
            double t = lengthSquared <= 0.001 ? 0.0 : MathUtil.Clamp(((x - run.TopX) * dx + (z - run.TopZ) * dz) / lengthSquared, 0.0, 1.0);
            double px = run.TopX + dx * t;
            double pz = run.TopZ + dz * t;
            double ox = x - px;
            double oz = z - pz;
            return ox * ox + oz * oz;
        }

        private void NextStamp()
        {
            _queryStamp++;
            if (_queryStamp == int.MaxValue)
            {
                for (int i = 0; i < _stamp.Count; i++)
                    _stamp[i] = 0;
                _queryStamp = 1;
            }
            int needed = Math.Max(_runs.Count, _lifts.Count);
            while (_stamp.Count < needed)
                _stamp.Add(0);
        }
    }
}
