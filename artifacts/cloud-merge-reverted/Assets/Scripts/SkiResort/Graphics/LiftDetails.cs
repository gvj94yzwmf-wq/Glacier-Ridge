using System.Collections.Generic;
using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlpineResort.Graphics
{
    /// <summary>
    /// Lift hardware. A chairlift drawn as a line and eight identical seats reads as a diagram; this
    /// adds turning bullwheels, sheave trains on every tower, real chair variants with safety bars and
    /// passengers, gondola cabins, station name boards and a proper sag in the cable between towers.
    /// </summary>
    public static class LiftDetails
    {
        private static readonly Color[] Jackets =
        {
            new Color(0.95f, 0.42f, 0.14f),
            new Color(0.16f, 0.48f, 0.9f),
            new Color(0.93f, 0.78f, 0.12f),
            new Color(0.65f, 0.18f, 0.68f),
            new Color(0.12f, 0.72f, 0.62f),
            new Color(0.9f, 0.9f, 0.92f)
        };

        /// <summary>Seat mesh matching the lift type: a two, four or six pack, or a gondola cabin.</summary>
        public static Mesh ChairMesh(LiftKind kind)
        {
            if (kind == LiftKind.Gondola)
                return BuildGondola();
            int seats = kind == LiftKind.Chair2 ? 2 : kind == LiftKind.HighSpeedQuad ? 4 : 4;
            return BuildChair(seats);
        }

        private static Mesh BuildChair(int seats)
        {
            MeshBuilder builder = new MeshBuilder();
            float width = seats * 0.62f;
            builder.AddBox(new Vector3(0f, 0f, 0f), new Vector3(width, 0.22f, 1.05f));
            builder.AddBox(new Vector3(0f, 0.62f, -0.48f), new Vector3(width, 1.05f, 0.18f));
            // Hanger arm up to the grip.
            builder.AddCylinder(new Vector3(0f, 0.1f, -0.1f), 0.11f, 2.5f, 4);
            builder.AddBox(new Vector3(0f, 2.62f, -0.1f), new Vector3(0.9f, 0.22f, 0.5f));
            // Drop bars either side of the seat.
            builder.AddBox(new Vector3(-width * 0.5f, 0.4f, 0.1f), new Vector3(0.08f, 0.9f, 0.08f));
            builder.AddBox(new Vector3(width * 0.5f, 0.4f, 0.1f), new Vector3(0.08f, 0.9f, 0.08f));
            // Restraining bar, folded down across the laps.
            builder.AddBox(new Vector3(0f, 0.72f, 0.46f), new Vector3(width * 0.95f, 0.09f, 0.09f));
            builder.AddBox(new Vector3(-width * 0.45f, 0.55f, 0.4f), new Vector3(0.07f, 0.4f, 0.07f));
            builder.AddBox(new Vector3(width * 0.45f, 0.55f, 0.4f), new Vector3(0.07f, 0.4f, 0.07f));
            return builder.ToMesh("Chair " + seats);
        }

        private static Mesh BuildGondola()
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddBox(new Vector3(0f, 0.95f, 0f), new Vector3(2.1f, 2.1f, 2.3f));
            builder.AddBox(new Vector3(0f, 2.05f, 0f), new Vector3(2.25f, 0.2f, 2.45f));
            builder.AddBox(new Vector3(0f, -0.1f, 0f), new Vector3(2.15f, 0.24f, 2.35f));
            builder.AddCylinder(new Vector3(0f, 2.1f, 0f), 0.1f, 1.6f, 4);
            builder.AddBox(new Vector3(0f, 3.66f, 0f), new Vector3(0.9f, 0.2f, 0.4f));
            // Dark window band, drawn as a slightly proud inset.
            builder.AddBox(new Vector3(0f, 1.35f, -1.16f), new Vector3(1.7f, 0.75f, 0.04f));
            builder.AddBox(new Vector3(0f, 1.35f, 1.16f), new Vector3(1.7f, 0.75f, 0.04f));
            return builder.ToMesh("Gondola cabin");
        }

        /// <summary>A seated passenger, seen from behind: torso, helmet, arms and skis on the footrest.</summary>
        public static Mesh PassengerMesh(bool withSkis)
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddBox(new Vector3(0f, 0.62f, 0.02f), new Vector3(0.52f, 0.78f, 0.36f));
            builder.AddBox(new Vector3(0f, 1.12f, 0.02f), new Vector3(0.38f, 0.32f, 0.38f));
            builder.AddBox(new Vector3(-0.34f, 0.66f, 0.12f), new Vector3(0.14f, 0.62f, 0.14f));
            builder.AddBox(new Vector3(0.34f, 0.66f, 0.12f), new Vector3(0.14f, 0.62f, 0.14f));
            if (withSkis)
            {
                builder.AddBox(new Vector3(-0.16f, 0.02f, 0.42f), new Vector3(0.1f, 0.05f, 1.5f));
                builder.AddBox(new Vector3(0.16f, 0.02f, 0.42f), new Vector3(0.1f, 0.05f, 1.5f));
            }
            return builder.ToMesh("Lift passenger");
        }

        public static Color JacketColour(int index)
        {
            return Jackets[Mathf.Abs(index) % Jackets.Length];
        }

        /// <summary>The catenary sag of the rope between towers, shared with the towers and chairs.</summary>
        public static float Sag(float baseX, float baseZ, float topX, float topZ, float t)
        {
            float dx = topX - baseX;
            float dz = topZ - baseZ;
            float length = Mathf.Sqrt(dx * dx + dz * dz);
            float spans = Mathf.Max(2f, Mathf.Round(length / 48f));
            float local = Mathf.Repeat(t * spans, 1f);
            return Mathf.Sin(local * Mathf.PI) * Mathf.Min(3.6f, spans * 0.55f);
        }

        /// <summary>Bullwheels, sheave trains, station boards and a warning sign per station.</summary>
        public static void Decorate(LiftVisual visual, Transform parent, Material metal, Material timber, Material lamp)
        {
            Lift lift = visual.Lift;
            Vector3 basePosition = new Vector3(lift.BaseX, AlpineTerrain.SampleHeight(lift.BaseX, lift.BaseZ), lift.BaseZ);
            Vector3 topPosition = new Vector3(lift.TopX, AlpineTerrain.SampleHeight(lift.TopX, lift.TopZ), lift.TopZ);

            BuildBullwheel(visual, basePosition, topPosition, metal, "Base bullwheel", lift.BaseX < lift.TopX ? 1 : -1);
            BuildBullwheel(visual, topPosition, basePosition, metal, "Top bullwheel", -1);

            MeshBuilder sheaves = new MeshBuilder();
            int towers = Mathf.Max(2, Mathf.RoundToInt((float)lift.LengthM / 48f));
            for (int i = 1; i <= towers; i++)
            {
                float t = (float)i / (towers + 1);
                Vector3 cable = ResortVisuals.CablePoint(basePosition, topPosition, t, 0f);
                Vector3 foot = new Vector3(cable.x, AlpineTerrain.SampleHeight(cable.x, cable.z), cable.z);
                float height = Mathf.Max(9f, cable.y - foot.y + 1.0f);
                // Sheave train: a row of small wheels hanging under the cross-arm.
                for (int s = -2; s <= 2; s++)
                {
                    Vector3 wheel = foot + Vector3.up * (height - 0.55f) + Vector3.right * (s * 0.55f);
                    sheaves.AddCylinder(wheel, 0.26f, 0.16f, 6, Quaternion.Euler(0f, 0f, 90f));
                }
                // Ladder rungs up the tower, a small but very legible detail.
                for (int r = 0; r < 6; r++)
                    sheaves.AddBox(foot + Vector3.up * (1.4f + r * 1.15f), new Vector3(0.55f, 0.06f, 0.06f));
            }
            if (sheaves.Triangles.Count > 0)
                MeshKit.Create("Tower sheaves", sheaves.ToMesh("Tower sheaves"), metal, parent);

            // Station name boards.
            MeshBuilder boards = new MeshBuilder();
            MeshBuilder boardFaces = new MeshBuilder();
            Vector3[] stations = { basePosition, topPosition };
            for (int i = 0; i < stations.Length; i++)
            {
                Vector3 towards = i == 0 ? topPosition : basePosition;
                Vector3 direction = towards - stations[i];
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.001f)
                    direction = Vector3.forward;
                direction.Normalize();
                Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
                Vector3 boardPosition = stations[i] + rotation * new Vector3(7.2f, 3.2f, 0f);
                boards.AddCylinder(boardPosition, 0.09f, 3.2f, 5);
                boardFaces.AddBox(stations[i] + rotation * new Vector3(7.2f, 3.4f, 0f), new Vector3(5.4f, 1.5f, 0.12f), rotation);
            }
            MeshKit.Create("Station boards", boards.ToMesh("Station board posts"), timber, parent);
            MeshKit.Create("Station board faces", boardFaces.ToMesh("Station boards"), lamp, parent);

            // Lift number flag on the top station.
            MeshBuilder flag = new MeshBuilder();
            Vector3 flagFoot = topPosition + Vector3.up * 7.5f;
            flag.AddCylinder(flagFoot, 0.1f, 4f, 5);
            flag.AddBox(flagFoot + Vector3.up * 3.4f + Vector3.right * 1.4f, new Vector3(2.8f, 1.6f, 0.08f));
            MeshKit.Create("Top flag", flag.ToMesh("Top flag"), lamp, parent);
        }

        private static void BuildBullwheel(LiftVisual visual, Vector3 position, Vector3 towards, Material metal, string name, int direction)
        {
            Vector3 direction3 = towards - position;
            direction3.y = 0f;
            if (direction3.sqrMagnitude < 0.001f)
                direction3 = Vector3.forward;
            direction3.Normalize();
            Quaternion rotation = Quaternion.LookRotation(direction3, Vector3.up);
            Vector3 centre = position + Vector3.up * 9.2f;

            // Built around the local origin so the spinner rotates the wheel in place.
            MeshBuilder wheel = new MeshBuilder();
            wheel.AddCylinder(Vector3.zero, 2.1f, 0.28f, 14);
            wheel.AddCylinder(Vector3.up * 0.3f, 1.2f, 0.2f, 10);
            for (int i = 0; i < 8; i++)
            {
                float angle = i / 8f * Mathf.PI * 2f;
                Vector3 spoke = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.0f;
                wheel.AddBox(spoke, new Vector3(0.16f, 0.16f, 1.6f), Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f));
            }
            GameObject wheelObject = MeshKit.Create(name, wheel.ToMesh(name), metal, visual.Root.transform);
            wheelObject.transform.position = centre;
            Spinner spinner = wheelObject.AddComponent<Spinner>();
            spinner.Axis = Vector3.up;
            spinner.DegreesPerSecond = 22f * direction;
        }
    }

    /// <summary>Rotates its object around a local axis, used for bullwheels and lift drive shafts.</summary>
    public sealed class Spinner : MonoBehaviour
    {
        public Vector3 Axis = Vector3.up;
        public float DegreesPerSecond = 20f;
        public bool Reversed;

        private void Update()
        {
            transform.Rotate(Axis, DegreesPerSecond * Time.unscaledDeltaTime, Space.Self);
        }
    }
}
