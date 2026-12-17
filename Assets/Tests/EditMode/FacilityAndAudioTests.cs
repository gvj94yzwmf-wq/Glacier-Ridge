using NUnit.Framework;
using AlpineResort.Sim;

namespace AlpineResort.Tests
{
    public sealed class FacilityAndAudioTests
    {
        private static ResortSim NewResort()
        {
            var sim = new ResortSim(20261201);
            Assert.That(sim.TryBuildLift(LiftKind.Chair4, 10f, 180f, -318f, -347f,
                1100, 152, true, out _, out string error), Is.True, error);
            Assert.That(sim.TryBuildRun(-318f, -347f, 10f, 180f, 1120, 152, 22,
                true, out _, out error), Is.True, error);
            Assert.That(sim.TryBuildRun(-318f, -347f, -65f, 175f, 1050, 152, 20,
                true, out _, out error), Is.True, error);
            sim.RefreshServedRuns();
            return sim;
        }

        [Test]
        public void FacilityNeedsResearchThenAddsStaffAndUpkeep()
        {
            var sim = new ResortSim(20261201);
            int requiredBefore = sim.RequiredStaff;
            double fixedBefore = sim.DailyFixedCosts;
            double assetsBefore = sim.AssetValue;

            Assert.That(sim.TryBuildFacility(FacilityKind.RentalShop, out _, out string error), Is.False);
            Assert.That(error, Does.Contain("Research"));

            sim.Tech.Unlock("rental");
            Assert.That(sim.TryBuildFacility(FacilityKind.RentalShop, out Facility shop, out error), Is.True, error);
            Assert.That(shop, Is.Not.Null);
            Assert.That(sim.RequiredStaff, Is.EqualTo(requiredBefore + 2));
            Assert.That(sim.DailyFixedCosts, Is.EqualTo(fixedBefore + 300.0).Within(0.01));
            Assert.That(sim.AssetValue, Is.EqualTo(assetsBefore + 45000.0).Within(0.01));
            Assert.That(sim.HasFacility(FacilityKind.RentalShop), Is.True);
            Assert.That(sim.HasFacility(FacilityKind.BaseLodge), Is.False);
        }

        [Test]
        public void FacilityEarnsRevenueAndCostIsReportedDaily()
        {
            var sim = NewResort();
            sim.Tech.Unlock("rental");
            Assert.That(sim.TryBuildFacility(FacilityKind.RentalShop, out Facility shop, out string error), Is.True, error);
            sim.Tick();

            Assert.That(sim.Last.FacilityRevenue, Is.GreaterThan(0.0));
            Assert.That(sim.Last.FacilityCost, Is.EqualTo(300.0).Within(0.01));
            Assert.That(shop.RevenueYesterday, Is.EqualTo(sim.Last.FacilityRevenue).Within(0.01));
            Assert.That(shop.UpkeepYesterday, Is.EqualTo(300.0).Within(0.01));
            Assert.That(shop.LifetimeRevenue, Is.EqualTo(shop.RevenueYesterday).Within(0.01));
            Assert.That(sim.Last.Guests, Is.GreaterThan(0.0));
        }

        [Test]
        public void FacilityStateSurvivesCaptureAndRestore()
        {
            var sim = new ResortSim(20261201);
            sim.Tech.Unlock("rental");
            sim.Tech.Unlock("lodge");
            Assert.That(sim.TryBuildFacility(FacilityKind.RentalShop, out Facility shop, out string error), Is.True, error);
            sim.Tick();
            ResortSimState saved = sim.CaptureState();

            Assert.That(sim.TryBuildFacility(FacilityKind.BaseLodge, out Facility lodge, out error), Is.True, error);
            Assert.That(lodge.Id, Is.Not.EqualTo(shop.Id));
            Assert.That(sim.Facilities.Count, Is.EqualTo(2));

            sim.RestoreState(saved);
            Assert.That(sim.Facilities.Count, Is.EqualTo(1));
            Assert.That(sim.HasFacility(FacilityKind.RentalShop), Is.True);
            Assert.That(sim.HasFacility(FacilityKind.BaseLodge), Is.False);
            Assert.That(sim.FindFacility(FacilityKind.RentalShop).LifetimeRevenue,
                Is.EqualTo(saved.Facilities[0].LifetimeRevenue).Within(0.01));

            Assert.That(sim.TryBuildFacility(FacilityKind.BaseLodge, out Facility rebuilt, out error), Is.True, error);
            Assert.That(rebuilt.Id, Is.EqualTo(2));
        }

        [Test]
        public void IceRinkNeedsResearchThenEarnsRevenueAndAddsStaff()
        {
            var sim = NewResort();
            TechNode node = sim.Tech.Find("ice_rink");
            Assert.That(node, Is.Not.Null);
            Assert.That(node.Requires, Contains.Item("spa"));
            Assert.That(sim.TryBuildFacility(FacilityKind.IceRink, out _, out string error), Is.False);
            Assert.That(error, Does.Contain("Research"));

            sim.Tech.Unlock("ice_rink");
            int requiredBefore = sim.RequiredStaff;
            double fixedBefore = sim.DailyFixedCosts;
            Assert.That(sim.TryBuildFacility(FacilityKind.IceRink, out Facility rink, out error), Is.True, error);
            Assert.That(sim.HasFacility(FacilityKind.IceRink), Is.True);
            Assert.That(sim.RequiredStaff, Is.EqualTo(requiredBefore + 4));
            Assert.That(sim.DailyFixedCosts, Is.EqualTo(fixedBefore + 780.0).Within(0.01));

            sim.Tick();
            Assert.That(rink.RevenueYesterday, Is.GreaterThan(0.0));
            Assert.That(rink.UpkeepYesterday, Is.EqualTo(780.0).Within(0.01));
        }

        [Test]
        public void IceRinkStateSurvivesJsonRoundTripAndRestore()
        {
            var sim = NewResort();
            sim.Tech.Unlock("ice_rink");
            Assert.That(sim.TryBuildFacility(FacilityKind.IceRink, out Facility rink, out string error), Is.True, error);
            sim.Tick();

            ResortSimState saved = sim.CaptureState();
            string json = UnityEngine.JsonUtility.ToJson(saved);
            ResortSimState parsed = UnityEngine.JsonUtility.FromJson<ResortSimState>(json);
            Assert.That(parsed.Facilities, Has.Length.EqualTo(1));
            Assert.That(parsed.Facilities[0].Kind, Is.EqualTo(FacilityKind.IceRink));

            sim.RestoreState(parsed);
            Assert.That(sim.HasFacility(FacilityKind.IceRink), Is.True);
            Assert.That(sim.FindFacility(FacilityKind.IceRink).Id, Is.EqualTo(rink.Id));
            Assert.That(sim.FindFacility(FacilityKind.IceRink).LifetimeRevenue, Is.GreaterThan(0.0));
            Assert.That(FacilitySpec.Get(FacilityKind.IceRink).Name, Is.EqualTo("Ice Rink"));
        }

        [Test]
        public void ProceduralAudioBuffersAreBoundedAndDeterministic()
        {
            float[] windA = ProceduralAudio.WindLoop(0.5f, 11, 380.0, 8000);
            float[] windB = ProceduralAudio.WindLoop(0.5f, 11, 380.0, 8000);
            float[] windOther = ProceduralAudio.WindLoop(0.5f, 12, 380.0, 8000);
            Assert.That(windA.Length, Is.EqualTo(4000));
            CollectionAssert.AreEqual(windA, windB);
            CollectionAssert.AreNotEqual(windA, windOther);
            Assert.That(ProceduralAudio.Rms(windA), Is.GreaterThan(0.01f));
            Assert.That(ProceduralAudio.Peak(windA), Is.LessThanOrEqualTo(0.56f));
            Assert.That(Mathf(windA[0]), Is.LessThan(0.001f));
            Assert.That(Mathf(windA[windA.Length - 1]), Is.LessThan(0.001f));

            float[] hum = ProceduralAudio.LiftHum(0.5f, 55.0, 8000);
            Assert.That(hum.Length, Is.EqualTo(4000));
            Assert.That(ProceduralAudio.Rms(hum), Is.GreaterThan(0.05f));
            Assert.That(ProceduralAudio.Peak(hum), Is.LessThanOrEqualTo(0.51f));

            float[] tick = ProceduralAudio.UiTick(8000);
            Assert.That(tick.Length, Is.GreaterThan(100));
            Assert.That(ProceduralAudio.Rms(tick), Is.GreaterThan(0.005f));
            Assert.That(ProceduralAudio.Peak(tick), Is.LessThanOrEqualTo(0.51f));

            float[] a = { 0.4f, -0.2f, 0.1f };
            float[] b = { 0.8f, 0.9f };
            float[] mixed = ProceduralAudio.Mix(a, b, 1f, 1f);
            Assert.That(mixed.Length, Is.EqualTo(3));
            Assert.That(mixed[0], Is.EqualTo(1f).Within(0.0001f));
            Assert.That(mixed[1], Is.EqualTo(0.7f).Within(0.0001f));
            Assert.That(mixed[2], Is.EqualTo(0.1f).Within(0.0001f));

            float[] normalized = { 0.1f, -0.05f, 0.0f };
            ProceduralAudio.Normalize(normalized, 0.5f);
            Assert.That(ProceduralAudio.Peak(normalized), Is.EqualTo(0.5f).Within(0.0001f));
            ProceduralAudio.FadeEdges(normalized, 0.01f, 8000);
            Assert.That(Mathf(normalized[0]), Is.LessThan(0.001f));
            Assert.That(Mathf(normalized[2]), Is.LessThan(0.001f));
            Assert.That(ProceduralAudio.Rms(null), Is.EqualTo(0f));
            Assert.That(ProceduralAudio.Peak(null), Is.EqualTo(0f));
        }

        private static float Mathf(float value)
        {
            return value < 0f ? -value : value;
        }
    }
}
