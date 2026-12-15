using System;
using System.Collections.Generic;
using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>How much of the mountain opens on day one.</summary>
    public enum ResortLayoutMode
    {
        Starter = 0,
        FullMountain = 1
    }

    public sealed class LiftRoute
    {
        public string Name;
        public LiftKind Kind;
        public Vector2 Base;
        public Vector2 Top;

        public LiftRoute(string name, LiftKind kind, float baseX, float baseZ, float topX, float topZ)
        {
            Name = name;
            Kind = kind;
            Base = new Vector2(baseX, baseZ);
            Top = new Vector2(topX, topZ);
        }
    }

    public sealed class TrailRoute
    {
        public string Name;
        public Vector2 Top;
        public Vector2 Bottom;
        // Real Whistler runs follow the OSM line instead of a generic sine-wave S.
        // Build-time routes (and non-Whistler profiles) leave this null.
        public readonly IReadOnlyList<Vector2> Points;

        public TrailRoute(string name, float topX, float topZ, float bottomX, float bottomZ,
            IReadOnlyList<Vector2> points = null)
        {
            Name = name;
            Top = new Vector2(topX, topZ);
            Bottom = new Vector2(bottomX, bottomZ);
            Points = points;
        }
    }

    /// <summary>
    /// The lift and trail rosters used by the "full mountain" start. Names and relative
    /// positions follow the real resorts; the terrain layer scales them onto the game map.
    /// </summary>
    public static class MountainNetwork
    {
        private static LiftRoute[] LiftRoster(MountainProfile profile)
        {
            switch (profile)
            {
                case MountainProfile.WhistlerBlackcomb: return WhistlerLifts();
                case MountainProfile.DenverFrontRange: return FrontRangeLifts();
                default: return StrattonLifts();
            }
        }

        private static TrailRoute[] TrailRoster(MountainProfile profile)
        {
            switch (profile)
            {
                case MountainProfile.WhistlerBlackcomb: return WhistlerTrails();
                case MountainProfile.DenverFrontRange: return FrontRangeTrails();
                default: return StrattonTrails();
            }
        }

        public static string LayoutName(ResortLayoutMode mode)
        {
            return mode == ResortLayoutMode.FullMountain ? "FULL MOUNTAIN" : "STARTER";
        }

        /// <summary>
        /// Builds every named lift and trail in one pass. This is intentionally
        /// separate from the build tools so the full network is free, pre-existing
        /// infrastructure rather than a pile of free player purchases.
        /// </summary>
        public static void Seed(ResortSim sim, ResortVisuals visuals, MountainProfile profile)
        {
            if (sim == null || visuals == null)
                return;

            LiftRoute[] lifts = LiftRoster(profile);
            int liftsBuilt = 0;
            for (int i = 0; i < lifts.Length; i++)
            {
                LiftRoute route = lifts[i];
                Vector3 basePoint = new Vector3(route.Base.x, 0f, route.Base.y);
                Vector3 topPoint = new Vector3(route.Top.x, 0f, route.Top.y);
                basePoint.y = AlpineTerrain.SampleHeight(basePoint.x, basePoint.z);
                topPoint.y = AlpineTerrain.SampleHeight(topPoint.x, topPoint.z);
                float length, vertical;
                ResortVisuals.MeasureLiftLine(basePoint, topPoint, out length, out vertical, out _);
                if (length < 120f || vertical < 25f)
                {
                    Debug.LogWarning("Skipped " + route.Name + ": line is too short or too flat for a lift.");
                    continue;
                }

                Lift lift = null;
                try
                {
                    lift = sim.SeedLift(route.Kind, route.Name,
                        basePoint.x, basePoint.z, topPoint.x, topPoint.z, length, vertical);
                    visuals.AddLift(lift);
                    liftsBuilt++;
                }
                catch (Exception exception)
                {
                    if (lift != null)
                        sim.Lifts.Remove(lift);
                    Debug.LogWarning("Could not seed " + route.Name + ": " + exception.Message);
                }
            }

            TrailRoute[] trails = TrailRoster(profile);
            int trailsBuilt = 0;
            for (int i = 0; i < trails.Length; i++)
            {
                TrailRoute route = trails[i];
                Vector3 topPoint = new Vector3(route.Top.x, 0f, route.Top.y);
                Vector3 bottomPoint = new Vector3(route.Bottom.x, 0f, route.Bottom.y);
                List<Vector3> path = route.Points != null
                    ? BuildRoutePath(route.Points)
                    : visuals.BuildPath(topPoint, bottomPoint, 96);
                float length, vertical, steepness;
                ResortVisuals.MeasurePath(path, out length, out vertical, out steepness);
                // BuildPath samples the terrain into every point; the original
                // endpoints still have y=0, so use the sampled first/last heights.
                float drop = path[0].y - path[path.Count - 1].y;
                if (length < 80f || drop < 12f || vertical < 12f)
                {
                    Debug.LogWarning("Skipped trail " + route.Name + ": it is too short to be skiable.");
                    continue;
                }

                float averagePitch, steepestPitch;
                MeasurePitch(path, out averagePitch, out steepestPitch);
                Run run = sim.SeedRun(route.Name, topPoint.x, topPoint.z, bottomPoint.x, bottomPoint.z,
                    length, vertical, steepness, averagePitch, steepestPitch);
                visuals.AddRun(run, path);
                trailsBuilt++;
            }

            sim.RefreshServedRuns();
            DressRunSurfaces(sim);

            // A pre-built resort starts with the staffing and working capital to run
            // the network it already owns instead of going bankrupt on day two.
            sim.Staff = Math.Max(sim.Staff, 28 + liftsBuilt * 2);
            sim.Cash = Math.Max(sim.Cash, 3_500_000.0);
            sim.Message = "Full mountain open: " + liftsBuilt + " named lifts and " + trailsBuilt +
                " named trails. Use the starter option for one lift and two trails.";
        }

        /// <summary>
        /// A whole mountain does not open on one snow surface. Groomed front-side
        /// pistes, wind-scoured alpine ice and untouched powder all sit beside each
        /// other so the surface materials and ski tracks read differently on day one.
        /// </summary>
        private static void DressRunSurfaces(ResortSim sim)
        {
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                string name = run.Name ?? string.Empty;
                bool windScoured = name.Contains("Glacier") || name.Contains("Horstman")
                    || name.Contains("7th Heaven");
                bool groomed = name.Contains("Dave Murray") || name.Contains("Olympic")
                    || name.Contains("Catskinner") || name.Contains("Standard")
                    || name.Contains("American") || name.Contains("Wanderer");

                if (windScoured)
                {
                    run.SnowQuality = 39.0;
                    run.SnowDepthCm = 72.0;
                    run.LastGroomedDay = -1;
                }
                else if (groomed)
                {
                    run.SnowQuality = 84.0;
                    run.SnowDepthCm = 96.0;
                    run.LastGroomedDay = sim.Day - 1;
                }
                run.Surface = SnowSurfaceModel.Classify(run, sim.CurrentWeather, sim.Temperature, sim.Day);
            }
        }

        /// <summary>Whistler's real path for a saved run, matched by name and endpoints.</summary>
        public static List<Vector3> SavedRunPath(MountainProfile profile, Run run)
        {
            if (run == null || string.IsNullOrEmpty(run.Name))
                return null;
            TrailRoute[] trails = TrailRoster(profile);
            for (int i = 0; i < trails.Length; i++)
            {
                TrailRoute route = trails[i];
                if (!string.Equals(route.Name, run.Name, StringComparison.Ordinal)
                    || route.Points == null)
                    continue;
                if (Mathf.Abs(route.Top.x - run.TopX) > 3f || Mathf.Abs(route.Top.y - run.TopZ) > 3f
                    || Mathf.Abs(route.Bottom.x - run.BottomX) > 3f
                    || Mathf.Abs(route.Bottom.y - run.BottomZ) > 3f)
                    continue;
                return BuildRoutePath(route.Points);
            }
            return null;
        }

        private static List<Vector3> BuildRoutePath(IReadOnlyList<Vector2> points)
        {
            // OSM polylines can run for hundreds of metres between vertices; sample the
            // terrain along each segment so difficulty and the ribbon see the relief.
            // Distances are world units, so convert the 12 m step for the active profile.
            float sampleStep = 12f / AlpineTerrain.HorizontalWorldToMeters;
            List<Vector3> path = new List<Vector3>(points.Count * 4);
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 point = points[i];
                path.Add(new Vector3(point.x, AlpineTerrain.SampleHeight(point.x, point.y), point.y));
                if (i + 1 >= points.Count)
                    continue;
                Vector2 next = points[i + 1];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(point, next) / sampleStep));
                for (int s = 1; s < steps; s++)
                {
                    Vector2 sample = Vector2.Lerp(point, next, (float)s / steps);
                    path.Add(new Vector3(sample.x, AlpineTerrain.SampleHeight(sample.x, sample.y), sample.y));
                }
            }
            return path;
        }

        private static void MeasurePitch(List<Vector3> path, out float averagePitch, out float steepest30m)
        {
            averagePitch = 0f;
            steepest30m = 0f;
            if (path == null || path.Count < 2)
                return;
            float totalHorizontal = 0f;
            float totalVertical = 0f;
            float windowHorizontal = 0f;
            float windowVertical = 0f;
            float horizontalScale = AlpineTerrain.HorizontalWorldToMeters;
            float verticalScale = AlpineTerrain.VerticalWorldToMeters;
            for (int i = 1; i < path.Count; i++)
            {
                float horizontal = new Vector2(path[i].x - path[i - 1].x, path[i].z - path[i - 1].z).magnitude * horizontalScale;
                float vertical = Mathf.Abs(path[i].y - path[i - 1].y) * verticalScale;
                totalHorizontal += horizontal;
                totalVertical += vertical;
                windowHorizontal += horizontal;
                windowVertical += vertical;
                if (windowHorizontal >= 30f)
                {
                    steepest30m = Mathf.Max(steepest30m, windowVertical / Mathf.Max(0.01f, windowHorizontal) * 100f);
                    windowHorizontal = 0f;
                    windowVertical = 0f;
                }
            }
            if (windowHorizontal > 0.01f)
                steepest30m = Mathf.Max(steepest30m, windowVertical / windowHorizontal * 100f);
            averagePitch = totalVertical / Mathf.Max(0.01f, totalHorizontal) * 100f;
        }

        // ---- Stratton ---------------------------------------------------------

        private static LiftRoute[] StrattonLifts()
        {
            return new[]
            {
                new LiftRoute("American Express", LiftKind.HighSpeedQuad, 10f, 180f, -332f, -575f),
                new LiftRoute("Ursa Express", LiftKind.HighSpeedQuad, -65f, 175f, -300f, -540f),
                new LiftRoute("Stratton Gondola", LiftKind.Gondola, 0f, 195f, -350f, -600f),
                new LiftRoute("Snow Bowl", LiftKind.Chair4, -180f, 150f, -400f, -520f),
                new LiftRoute("Sunriser", LiftKind.Chair4, 80f, 180f, -280f, -520f),
                new LiftRoute("Tamarack", LiftKind.Chair2, 150f, 170f, -200f, -500f),
                new LiftRoute("Villager", LiftKind.Chair2, 10f, 200f, -100f, -300f),
                new LiftRoute("Slackline", LiftKind.Drag, 80f, 190f, -80f, -350f)
            };
        }

        private static TrailRoute[] StrattonTrails()
        {
            return new[]
            {
                new TrailRoute("Wanderer", -332f, -570f, 10f, 180f),
                new TrailRoute("Lower Wanderer", -290f, -520f, -20f, 175f),
                new TrailRoute("North American", -320f, -560f, -60f, 190f),
                new TrailRoute("Standard", -300f, -545f, 30f, 185f),
                new TrailRoute("Frank's Fall Line", -280f, -530f, 90f, 180f),
                new TrailRoute("Liftline", -330f, -585f, -40f, 160f),
                new TrailRoute("World Cup", -270f, -520f, 70f, 170f),
                new TrailRoute("Spruce", -220f, -500f, 110f, 175f),
                new TrailRoute("Kidderbrook", -250f, -490f, 150f, 165f),
                new TrailRoute("Sunriser", -280f, -510f, 60f, 190f),
                new TrailRoute("Snow Bowl", -400f, -520f, -180f, 150f),
                new TrailRoute("Tamarack", -200f, -500f, 150f, 170f),
                new TrailRoute("Mike's Run", -310f, -550f, -120f, 180f),
                new TrailRoute("Pine Glade", -340f, -600f, -70f, 175f)
            };
        }

        // ---- Whistler Blackcomb ----------------------------------------------

        private static LiftRoute[] WhistlerLifts()
        {
            // Real OSM lift lines and exact summit/base coordinates live in the
            // generated data file so this roster stays readable and reviewable.
            return WhistlerRouteData.Lifts;
        }

        private static TrailRoute[] WhistlerTrails()
        {
            // Real OSM run polylines, not endpoints with a procedural S-curve.
            return WhistlerRouteData.Trails;
        }

        // ---- Front Range ------------------------------------------------------

        private static LiftRoute[] FrontRangeLifts()
        {
            return new[]
            {
                new LiftRoute("Front Range Express", LiftKind.HighSpeedQuad, -210f, 300f, -300f, -430f),
                new LiftRoute("Foothills Quad", LiftKind.Chair4, -120f, 250f, -230f, -330f),
                new LiftRoute("Summit Gondola", LiftKind.Gondola, -260f, 320f, -330f, -500f),
                new LiftRoute("Ridge Runner", LiftKind.Chair2, -360f, 260f, -430f, -420f)
            };
        }

        private static TrailRoute[] FrontRangeTrails()
        {
            return new[]
            {
                new TrailRoute("Summit Run", -300f, -430f, -210f, 300f),
                new TrailRoute("Foothill Traverse", -230f, -330f, -120f, 250f),
                new TrailRoute("Ridge Runner", -430f, -420f, -360f, 260f),
                new TrailRoute("High Plains", -330f, -400f, -180f, 290f),
                new TrailRoute("Couloir", -350f, -460f, -260f, 300f),
                new TrailRoute("Aspen Glade", -280f, -360f, -80f, 260f),
                new TrailRoute("Timberline", -260f, -380f, -40f, 250f),
                new TrailRoute("Sunset Bowl", -390f, -450f, -300f, 290f)
            };
        }
    }
}
