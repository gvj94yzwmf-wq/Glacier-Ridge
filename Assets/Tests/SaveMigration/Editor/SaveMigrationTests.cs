using System.IO;
using NUnit.Framework;
using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.Tests
{
    public sealed class SaveMigrationTests
    {
        private const int Slot = 2;
        private const string SlotKey = "GlacierRidge.SaveSlot.2";

        private static string FixturePath
        {
            get { return Path.Combine(Application.dataPath, "Tests", "SaveMigration", "Fixtures", "Schema5LegacySave.json"); }
        }

        [Test]
        public void Schema5LegacySaveLoadsWithSafeDefaultsTicksAndResigns()
        {
            string legacyJson = File.ReadAllText(FixturePath);
            string original = PlayerPrefs.GetString(SlotKey, string.Empty);
            bool hadOriginal = PlayerPrefs.HasKey(SlotKey);
            try
            {
                PlayerPrefs.SetString(SlotKey, legacyJson);
                PlayerPrefs.Save();

                SaveSlotStore.LastLoadError = "";
                ResortSlotData loaded = SaveSlotStore.Load(Slot);
                Assert.That(loaded, Is.Not.Null, SaveSlotStore.LastLoadError);
                Assert.That(SaveSlotStore.LastLoadError, Is.Empty);

                Assert.That(legacyJson, Does.Contain("\"SchemaVersion\":5"));
                Assert.That(legacyJson, Does.Not.Contain("\"Facilities\""));
                Assert.That(legacyJson, Does.Not.Contain("CorridorRisk"));
                Assert.That(legacyJson, Does.Not.Contain("BestSkiSeconds"));
                Assert.That(legacyJson, Does.Not.Contain("BestSkiTopSpeedKmh"));
                Assert.That(legacyJson, Does.Not.Contain("BestSkiDay"));

                // Schema 5 loads through the schema 6 defaults to the current schema.
                Assert.That(loaded.SchemaVersion, Is.EqualTo(SaveSlotStore.CurrentSchemaVersion));
                Assert.That(loaded.Slot, Is.EqualTo(Slot));
                Assert.That(loaded.ResortName, Is.EqualTo("Glacier Ridge"));
                Assert.That(loaded.Mountain, Is.EqualTo(MountainProfile.Stratton));
                Assert.That(loaded.Layout, Is.EqualTo(ResortLayoutMode.Starter));
                Assert.That(loaded.Day, Is.EqualTo(6));
                Assert.That(loaded.HoursPlayed, Is.EqualTo(4.5).Within(0.001));

                ResortSimState state = loaded.Simulation;
                Assert.That(state, Is.Not.Null);

                // The legacy trail and lift survive the migration.
                Assert.That(state.Runs, Has.Length.EqualTo(1));
                Run run = state.Runs[0];
                Assert.That(run.Id, Is.EqualTo(1));
                Assert.That(run.Name, Is.EqualTo("Main Street"));
                Assert.That(run.LengthM, Is.EqualTo(1120.0).Within(0.01));
                Assert.That(run.VerticalM, Is.EqualTo(152.0).Within(0.01));

                Assert.That(state.Lifts, Has.Length.EqualTo(1));
                Lift lift = state.Lifts[0];
                Assert.That(lift.Id, Is.EqualTo(1));
                Assert.That(lift.Name, Is.EqualTo("Summit Quad"));
                Assert.That(lift.Kind, Is.EqualTo(LiftKind.Chair4));
                Assert.That(lift.LengthM, Is.EqualTo(1100.0).Within(0.01));
                Assert.That(lift.VerticalM, Is.EqualTo(152.0).Within(0.01));

                // Safe schema 6 defaults: empty facilities, zero corridor survey and zero
                // values for fields that schema 5 did not store. Schema 6 defaulted its
                // per-run ski records to zero; schema 7 removed those fields, so the
                // migrated save must carry no ski-record data at all.
                Assert.That(state.Facilities, Is.Not.Null);
                Assert.That(state.Facilities, Is.Empty);
                Assert.That(lift.CorridorRisk, Is.EqualTo(0.0));
                Assert.That(lift.CorridorMaxSideSlopeDeg, Is.EqualTo(0.0));
                Assert.That(lift.CorridorWidthM, Is.EqualTo(0.0));
                Assert.That(state.Last.FacilityRevenue, Is.EqualTo(0.0));
                Assert.That(state.Last.FacilityCost, Is.EqualTo(0.0));

                string legacyChecksum = loaded.SimulationChecksum;
                Assert.That(legacyChecksum, Has.Length.EqualTo(64));

                // Restore the migrated state, tick it and confirm the defaults stay safe.
                int dayBefore = loaded.Day;
                var sim = new ResortSim(1);
                sim.RestoreState(state);
                Assert.That(sim.Facilities.Count, Is.EqualTo(0));
                Assert.That(sim.Runs.Count, Is.EqualTo(1));
                Assert.That(sim.Lifts.Count, Is.EqualTo(1));

                sim.Tick();
                Assert.That(sim.Day, Is.EqualTo(dayBefore + 1));
                Assert.That(sim.Last.Day, Is.EqualTo(dayBefore + 1));
                Assert.That(sim.Facilities.Count, Is.EqualTo(0));
                Assert.That(sim.Last.FacilityRevenue, Is.EqualTo(0.0));
                Assert.That(sim.Last.FacilityCost, Is.EqualTo(0.0));
                Assert.That(sim.Runs.Count, Is.EqualTo(1));
                Assert.That(sim.Lifts.Count, Is.EqualTo(1));
                Assert.That(sim.FindRun(1), Is.Not.Null);
                Assert.That(sim.FindLift(1), Is.Not.Null);
                Assert.That(sim.Last.RunsServed, Is.EqualTo(1));
                Assert.That(sim.Last.LiftRiders, Is.GreaterThan(0.0));

                // The next save re-signs at the current schema and loads with checksum checking.
                loaded.Simulation = sim.CaptureState();
                loaded.Day = sim.Day;
                SaveSlotStore.Save(loaded);

                string savedJson = PlayerPrefs.GetString(SlotKey, string.Empty);
                Assert.That(savedJson, Does.Not.Contain("BestSkiSeconds"));
                Assert.That(savedJson, Does.Not.Contain("BestSkiTopSpeedKmh"));
                Assert.That(savedJson, Does.Not.Contain("BestSkiDay"));
                Assert.That(savedJson, Does.Contain("\"Facilities\":[]"));
                Assert.That(savedJson, Does.Contain("\"SchemaVersion\":" + SaveSlotStore.CurrentSchemaVersion));
                ResortSlotData saved = JsonUtility.FromJson<ResortSlotData>(savedJson);
                Assert.That(saved, Is.Not.Null);
                Assert.That(saved.SimulationChecksum, Has.Length.EqualTo(64));
                Assert.That(saved.SimulationChecksum, Is.Not.EqualTo(legacyChecksum));

                SaveSlotStore.LastLoadError = "";
                ResortSlotData reloaded = SaveSlotStore.Load(Slot);
                Assert.That(reloaded, Is.Not.Null, SaveSlotStore.LastLoadError);
                Assert.That(SaveSlotStore.LastLoadError, Is.Empty);
                Assert.That(reloaded.SchemaVersion, Is.EqualTo(SaveSlotStore.CurrentSchemaVersion));
                Assert.That(reloaded.Day, Is.EqualTo(dayBefore + 1));
                Assert.That(reloaded.Simulation.Runs, Has.Length.EqualTo(1));
                Assert.That(reloaded.Simulation.Runs[0].Name, Is.EqualTo("Main Street"));
                Assert.That(reloaded.Simulation.Lifts, Has.Length.EqualTo(1));
                Assert.That(reloaded.Simulation.Lifts[0].Name, Is.EqualTo("Summit Quad"));
                Assert.That(reloaded.Simulation.Lifts[0].CorridorRisk, Is.EqualTo(0.0));
                Assert.That(reloaded.Simulation.Facilities, Is.Empty);

                // The freshly signed checksum rejects a changed save.
                string tampered = savedJson.Replace("Main Street", "Main Streex");
                Assert.That(tampered, Is.Not.EqualTo(savedJson));
                PlayerPrefs.SetString(SlotKey, tampered);
                SaveSlotStore.LastLoadError = "";
                Assert.That(SaveSlotStore.Load(Slot), Is.Null);
                Assert.That(SaveSlotStore.LastLoadError, Does.Contain("integrity"));
            }
            finally
            {
                if (hadOriginal)
                    PlayerPrefs.SetString(SlotKey, original);
                else
                    PlayerPrefs.DeleteKey(SlotKey);
                PlayerPrefs.Save();
                SaveSlotStore.LastLoadError = "";
            }
        }
    }
}
