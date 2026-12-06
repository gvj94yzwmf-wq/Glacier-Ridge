using System.Collections.Generic;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>World-space park kicker registry used to give visual ramps matching ski takeoffs.</summary>
    public static class SkiKicker
    {
        private sealed class Zone
        {
            public Vector3 Start;
            public Vector3 End;
            public Vector3 Forward;
            public float HalfWidth;
            public float Boost;
            public string Name;
        }

        private static readonly List<Zone> Zones = new List<Zone>();

        public static int Count { get { return Zones.Count; } }

        public static void Clear() { Zones.Clear(); }

        public static void Register(Vector3 start, Vector3 end, float width, float boost, string name = "Terrain park kicker")
        {
            Vector3 forward = end - start;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f || width <= 0f || boost <= 0f)
                return;
            Zones.Add(new Zone
            {
                Start = start,
                End = end,
                Forward = forward.normalized,
                HalfWidth = width * 0.5f,
                Boost = boost,
                Name = name
            });
        }

        public static bool NearKicker(Vector3 position)
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                Zone zone = Zones[i];
                Vector3 relative = position - zone.Start;
                float along = Vector3.Dot(relative, zone.Forward);
                float side = Mathf.Abs(Vector3.Cross(zone.Forward, relative).y);
                if (along >= -2f && along <= Vector3.Distance(zone.Start, zone.End) + 3f && side <= zone.HalfWidth + 2f)
                    return true;
            }
            return false;
        }

        public static bool TryLaunch(Vector3 position, Vector3 heading, float speed, out float verticalBoost, out string name)
        {
            verticalBoost = 0f;
            name = "";
            Vector3 direction = heading;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                return false;
            direction.Normalize();

            for (int i = 0; i < Zones.Count; i++)
            {
                Zone zone = Zones[i];
                Vector3 relative = position - zone.Start;
                float along = Vector3.Dot(relative, zone.Forward);
                float side = Mathf.Abs(Vector3.Cross(zone.Forward, relative).y);
                float length = Vector3.Distance(zone.Start, zone.End);
                if (along < -1f || along > length + 1f || side > zone.HalfWidth || Vector3.Dot(direction, zone.Forward) < 0.55f || speed < 5f)
                    continue;
                float lip = Mathf.Clamp01(along / Mathf.Max(1f, length));
                verticalBoost = zone.Boost * Mathf.Lerp(0.78f, 1.12f, lip) * Mathf.Clamp(speed / 14f, 0.65f, 1.55f);
                name = zone.Name;
                return true;
            }
            return false;
        }
    }
}
