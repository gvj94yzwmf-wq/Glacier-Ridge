using NUnit.Framework;
using AlpineResort.Sim;

namespace AlpineResort.Tests
{
    public sealed class SnowSurfaceTests
    {
        private static Run NewRun(double quality, double depth, int lastGroomedDay, double visits = 100.0)
        {
            return new Run
            {
                Id = 1,
                Name = "Test piste",
                SnowQuality = quality,
                SnowDepthCm = depth,
                LastGroomedDay = lastGroomedDay,
                VisitsYesterday = visits
            };
        }

        [Test]
        public void FreshColdSnowClassifiesAsPowder()
        {
            Run run = NewRun(92.0, 105.0, -1);
            Assert.That(SnowSurfaceModel.Classify(run, WeatherKind.PowderDump, -6.0, 12),
                Is.EqualTo(SnowSurface.Powder));
            Assert.That(SnowSurfaceModel.Label(SnowSurface.Powder), Is.EqualTo("Powder"));
        }

        [Test]
        public void RecentCatPassClassifiesAsGroomed()
        {
            Run run = NewRun(82.0, 90.0, 12);
            Assert.That(SnowSurfaceModel.Classify(run, WeatherKind.Clear, -3.0, 12),
                Is.EqualTo(SnowSurface.Groomed));
        }

        [Test]
        public void DeepRecentGroomStaysGroomedUnlessFreshSnowFalls()
        {
            // Deep, high-quality snow used to hit the powder fallback before the cat pass.
            Run run = NewRun(97.0, 115.0, 12, 0.0);
            Assert.That(SnowSurfaceModel.Classify(run, WeatherKind.Clear, -8.0, 12),
                Is.EqualTo(SnowSurface.Groomed));
            Assert.That(SnowSurfaceModel.Classify(run, WeatherKind.PowderDump, -8.0, 12),
                Is.EqualTo(SnowSurface.Powder));
        }

        [Test]
        public void ThinOrScrapedCoverClassifiesAsIce()
        {
            Assert.That(SnowSurfaceModel.Classify(NewRun(34.0, 80.0, -1), WeatherKind.Clear, -4.0, 5),
                Is.EqualTo(SnowSurface.Ice));
            Assert.That(SnowSurfaceModel.Classify(NewRun(74.0, 30.0, 5), WeatherKind.Clear, -4.0, 5),
                Is.EqualTo(SnowSurface.Ice));
            Assert.That(SnowSurfaceModel.Classify(NewRun(60.0, 90.0, -1), WeatherKind.WarmSpell, 5.0, 5),
                Is.EqualTo(SnowSurface.Ice));
        }

        [Test]
        public void OlderUntouchedSnowClassifiesAsPacked()
        {
            Run run = NewRun(72.0, 100.0, 2, 600.0);
            Assert.That(SnowSurfaceModel.Classify(run, WeatherKind.Overcast, -2.0, 8),
                Is.EqualTo(SnowSurface.Packed));
            Assert.That(SnowSurfaceModel.Description(SnowSurface.Packed), Does.Contain("packed"));
        }

        [Test]
        public void PreSeededNetworkKeepsItsNamesWithoutResearchOrCash()
        {
            var sim = new ResortSim(11);
            sim.Cash = 0.0;

            Lift lift = sim.SeedLift(LiftKind.Gondola, "Whistler Village Gondola",
                0f, 290f, -300f, -360f, 1800.0, 620.0);
            Run run = sim.SeedRun("Dave Murray Downhill", -320f, -360f, -100f, 250f,
                1500.0, 620.0, 24.0, 22.0, 31.0);

            Assert.That(lift.Name, Is.EqualTo("Whistler Village Gondola"));
            Assert.That(sim.Lifts.Count, Is.EqualTo(1));
            Assert.That(run.Name, Is.EqualTo("Dave Murray Downhill"));
            Assert.That(run.Surface, Is.EqualTo(SnowSurface.Powder));
            Assert.That(sim.Cash, Is.EqualTo(0.0));
            Assert.That(sim.Runs.Count, Is.EqualTo(1));
        }
    }
}
