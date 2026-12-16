using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    /// <summary>
    /// Uniform grid over the mountain plane. Each item sits in every cell its point or
    /// axis-aligned segment box touches, so a radius query only looks at nearby cells
    /// instead of walking the whole resort. Cell coordinates use a 64-bit key so negative
    /// and large coordinates cannot collide.
    /// </summary>
    public sealed class SpatialHashGrid<T>
    {
        private readonly Dictionary<long, List<T>> _cells = new Dictionary<long, List<T>>();
        private readonly List<T> _empty = new List<T>(0);

        public float CellSize { get; private set; }
        public int Count { get; private set; }

        public SpatialHashGrid(float cellSize)
        {
            CellSize = Math.Max(0.01f, cellSize);
        }

        public void Clear()
        {
            _cells.Clear();
            Count = 0;
        }

        public void Insert(float x, float z, T item)
        {
            long key = Key(CellIndex(x), CellIndex(z));
            List<T> bucket;
            if (!_cells.TryGetValue(key, out bucket))
            {
                bucket = new List<T>(4);
                _cells[key] = bucket;
            }
            bucket.Add(item);
            Count++;
        }

        /// <summary>Inserts the item into every cell touched by the segment's bounding box.</summary>
        public void InsertSegment(float x1, float z1, float x2, float z2, T item)
        {
            int minX = CellIndex(Math.Min(x1, x2));
            int maxX = CellIndex(Math.Max(x1, x2));
            int minZ = CellIndex(Math.Min(z1, z2));
            int maxZ = CellIndex(Math.Max(z1, z2));
            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    long key = Key(x, z);
                    List<T> bucket;
                    if (!_cells.TryGetValue(key, out bucket))
                    {
                        bucket = new List<T>(4);
                        _cells[key] = bucket;
                    }
                    bucket.Add(item);
                    Count++;
                }
            }
        }

        /// <summary>
        /// Returns the bucket for a cell without allocating. Callers must not modify it.
        /// </summary>
        public IList<T> Cell(float x, float z)
        {
            List<T> bucket;
            if (_cells.TryGetValue(Key(CellIndex(x), CellIndex(z)), out bucket))
                return bucket;
            return _empty;
        }

        /// <summary>Cell buckets that overlap the square [x-radius, x+radius] × [z-radius, z+radius].</summary>
        public void QueryCells(float x, float z, float radius, List<IList<T>> results)
        {
            if (results == null)
                return;
            results.Clear();
            float safeRadius = Math.Max(0f, radius);
            int minX = CellIndex(x - safeRadius);
            int maxX = CellIndex(x + safeRadius);
            int minZ = CellIndex(z - safeRadius);
            int maxZ = CellIndex(z + safeRadius);
            for (int cz = minZ; cz <= maxZ; cz++)
            {
                for (int cx = minX; cx <= maxX; cx++)
                {
                    List<T> bucket;
                    if (_cells.TryGetValue(Key(cx, cz), out bucket))
                        results.Add(bucket);
                }
            }
        }

        private int CellIndex(float value)
        {
            return (int)Math.Floor(value / CellSize);
        }

        private static long Key(int x, int z)
        {
            return ((long)x << 32) ^ (uint)z;
        }
    }
}
