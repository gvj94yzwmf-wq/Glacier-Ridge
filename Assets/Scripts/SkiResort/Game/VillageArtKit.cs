using System.Collections.Generic;
using UnityEngine;

namespace AlpineResort.Game
{
    /// <summary>Reusable procedural art set for the resort's hero base village.</summary>
    public static class VillageArtKit
    {
        public static void Build(Transform root)
        {
            Material timber = Lit(new Color(0.3f, 0.16f, 0.09f), 0.03f);
            Material siding = Lit(new Color(0.62f, 0.37f, 0.22f), 0.05f);
            Material roof = Lit(new Color(0.16f, 0.22f, 0.29f), 0.04f);
            Material stone = Lit(new Color(0.34f, 0.39f, 0.45f), 0.025f);
            Material snow = Lit(new Color(0.95f, 0.975f, 1f), 0.02f);
            Material glass = Emissive(new Color(1f, 0.63f, 0.25f), new Color(1f, 0.42f, 0.12f), 1.25f);
            Material sign = Emissive(new Color(0.72f, 0.31f, 0.09f), new Color(1f, 0.29f, 0.04f), 0.55f);
            Material asphalt = Lit(new Color(0.16f, 0.2f, 0.25f), 0.08f);
            Material paint = Lit(new Color(0.88f, 0.78f, 0.57f), 0.02f);
            Material iron = Lit(new Color(0.2f, 0.26f, 0.32f), 0.3f, 0.55f);

            BuildBuildings(root, timber, siding, roof, stone, snow, glass, sign);
            BuildRoadAndParking(root, asphalt, paint, snow);
            BuildParkedCars(root, glass, iron);
            BuildFurniture(root, timber, iron, snow);
            BuildLamps(root, iron);
            BuildAlpineBeacon(root, iron);
        }

        /// <summary>A faceted ice-and-steel landmark that gives the base plaza a readable focal point.</summary>
        private static void BuildAlpineBeacon(Transform root, Material iron)
        {
            Vector3 ground = OnSnow(9f, 184f);
            Material ice = Emissive(new Color(0.23f, 0.67f, 0.88f), new Color(0.12f, 0.62f, 1f), 0.8f);
            Material silver = Lit(new Color(0.52f, 0.69f, 0.76f), 0.58f, 0.72f);
            MeshBuilder plinth = new MeshBuilder();
            MeshBuilder frame = new MeshBuilder();
            MeshBuilder crystal = new MeshBuilder();

            plinth.AddCylinder(ground, 4.2f, 0.85f, 10);
            plinth.AddCylinder(ground + Vector3.up * 0.85f, 3.25f, 0.3f, 10);
            frame.AddCylinder(ground + Vector3.up * 1.15f, 0.18f, 7.8f, 8);
            // Six radial arms and their short branches make the landmark read as a snowflake from above.
            for (int arm = 0; arm < 6; arm++)
            {
                float angle = arm * 60f;
                Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
                Vector3 direction = rotation * Vector3.forward;
                Vector3 center = ground + Vector3.up * 5.1f + direction * 2.05f;
                frame.AddBox(center, new Vector3(0.28f, 0.28f, 4.6f), rotation);
                Vector3 tip = ground + Vector3.up * 5.1f + direction * 4.2f;
                crystal.AddCone(tip, 0.66f, 1.4f, 6, Quaternion.Euler(90f, angle, 0f));
                for (int branch = -1; branch <= 1; branch += 2)
                {
                    Vector3 branchCenter = ground + Vector3.up * 5.1f + direction * 1.55f
                        + rotation * new Vector3(branch * 0.82f, 0f, 0.55f);
                    frame.AddBox(branchCenter, new Vector3(0.2f, 0.2f, 1.75f),
                        Quaternion.Euler(0f, angle + branch * 42f, 0f));
                }
            }

            MeshKit.Create("Plaza beacon / stone plinth", plinth.ToMesh("Beacon stone plinth"), iron, root);
            MeshKit.Create("Plaza beacon / brushed steel arms", frame.ToMesh("Beacon steel arms"), silver, root);
            MeshKit.Create("Plaza beacon / ice tips", crystal.ToMesh("Beacon ice tips"), ice, root);

            GameObject glow = new GameObject("Plaza beacon / arctic glow");
            glow.transform.SetParent(root, false);
            glow.transform.position = ground + Vector3.up * 5.2f;
            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.28f, 0.72f, 1f);
            light.intensity = 3.2f;
            light.range = 27f;
            light.shadows = LightShadows.None;
        }

        private static void BuildBuildings(Transform root, Material timber, Material siding, Material roof,
            Material stone, Material snow, Material glass, Material sign)
        {
            MeshBuilder walls = new MeshBuilder();
            MeshBuilder foundations = new MeshBuilder();
            MeshBuilder roofs = new MeshBuilder();
            MeshBuilder snowCaps = new MeshBuilder();
            MeshBuilder beams = new MeshBuilder();
            MeshBuilder frames = new MeshBuilder();
            MeshBuilder panes = new MeshBuilder();
            MeshBuilder doors = new MeshBuilder();
            MeshBuilder signs = new MeshBuilder();

            Vector3 lodge = OnSnow(-2f, 178f);
            Vector3 ticket = OnSnow(34f, 160f);
            Vector3 rental = OnSnow(-34f, 158f);
            Vector3 chalet = OnSnow(46f, 196f);
            Vector3 cafe = OnSnow(-60f, 179f);
            Vector3 taproom = OnSnow(68f, 178f);
            Vector3 westCabin = OnSnow(-62f, 207f);
            Vector3 eastCabin = OnSnow(68f, 207f);
            AddBuilding(walls, foundations, roofs, snowCaps, beams, frames, panes, doors, signs,
                lodge, new Vector3(30f, 11f, 18f), 0f, true);
            AddBuilding(walls, foundations, roofs, snowCaps, beams, frames, panes, doors, signs,
                ticket, new Vector3(12f, 6f, 9f), 18f, false);
            AddBuilding(walls, foundations, roofs, snowCaps, beams, frames, panes, doors, signs,
                rental, new Vector3(14f, 6.5f, 10f), -12f, false);
            AddBuilding(walls, foundations, roofs, snowCaps, beams, frames, panes, doors, signs,
                chalet, new Vector3(16f, 9f, 13f), 30f, false);
            // A compact ring of distinct village businesses gives the base a lived-in resort silhouette.
            AddBuilding(walls, foundations, roofs, snowCaps, beams, frames, panes, doors, signs,
                cafe, new Vector3(18f, 8f, 13f), -10f, false);
            AddBuilding(walls, foundations, roofs, snowCaps, beams, frames, panes, doors, signs,
                taproom, new Vector3(19f, 9f, 14f), 12f, false);
            AddBuilding(walls, foundations, roofs, snowCaps, beams, frames, panes, doors, signs,
                westCabin, new Vector3(13f, 7f, 11f), -18f, false);
            AddBuilding(walls, foundations, roofs, snowCaps, beams, frames, panes, doors, signs,
                eastCabin, new Vector3(13f, 7.5f, 11f), 20f, false);

            MeshKit.Create("Village / siding", walls.ToMesh("Village siding"), siding, root);
            MeshKit.Create("Village / stone foundations", foundations.ToMesh("Village foundations"), stone, root);
            MeshKit.Create("Village / gable roofs", roofs.ToMesh("Village roofs"), roof, root);
            MeshKit.Create("Village / roof snow", snowCaps.ToMesh("Village roof snow"), snow, root);
            MeshKit.Create("Village / timber framing", beams.ToMesh("Village timber"), timber, root);
            MeshKit.Create("Village / window frames", frames.ToMesh("Village window frames"), timber, root);
            MeshKit.Create("Village / amber window lights", panes.ToMesh("Village windows"), glass, root);
            MeshKit.Create("Village / doors", doors.ToMesh("Village doors"), timber, root);
            MeshKit.Create("Village / sign plaques", signs.ToMesh("Village plaques"), sign, root);

            AddLettering(root, "GLACIER  LODGE", lodge + new Vector3(0f, 10.4f, -9.7f), 180f, 0.07f, new Color(1f, 0.76f, 0.38f));
            AddLettering(root, "TICKETS", ticket + new Vector3(0f, 5.8f, -5f), 198f, 0.052f, Color.white);
            AddLettering(root, "RENTALS", rental + new Vector3(0f, 6.1f, -5.6f), 168f, 0.052f, Color.white);
            AddLettering(root, "COCOA  CAFE", cafe + new Vector3(0f, 7.3f, -7.3f), -10f, 0.046f, new Color(1f, 0.82f, 0.56f));
            AddLettering(root, "PINE  TAPROOM", taproom + new Vector3(0f, 8.3f, -7.8f), 12f, 0.044f, new Color(1f, 0.82f, 0.56f));
            AddLettering(root, "NORTH  CHALET", westCabin + new Vector3(0f, 6.5f, -6.3f), -18f, 0.04f, Color.white);
            AddLettering(root, "RIDGE  CABIN", eastCabin + new Vector3(0f, 7f, -6.3f), 20f, 0.04f, Color.white);
        }

        private static void AddBuilding(MeshBuilder walls, MeshBuilder foundations, MeshBuilder roofs,
            MeshBuilder snow, MeshBuilder beams, MeshBuilder frames, MeshBuilder panes, MeshBuilder doors,
            MeshBuilder signs, Vector3 ground, Vector3 size, float yaw, bool hero)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            float halfX = size.x * 0.5f;
            float halfZ = size.z * 0.5f;
            float roofY = size.y + (hero ? 2.2f : 1.6f);
            foundations.AddBox(ground + Vector3.up * 0.55f, new Vector3(size.x + 1.4f, 1.1f, size.z + 1.2f), rotation);
            walls.AddBox(ground + Vector3.up * (0.9f + size.y * 0.5f), size, rotation);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int face = -1; face <= 1; face += 2)
                {
                    Vector3 corner = ground + rotation * new Vector3(side * (halfX - 0.24f), 0f, face * (halfZ + 0.07f));
                    beams.AddBox(corner + Vector3.up * (0.9f + size.y * 0.5f), new Vector3(0.42f, size.y + 0.2f, 0.32f), rotation);
                }
                Vector3 facade = ground + rotation * new Vector3(0f, 0f, side * (halfZ + 0.08f));
                beams.AddBox(facade + Vector3.up * 1.12f, new Vector3(size.x + 0.15f, 0.32f, 0.26f), rotation);
                beams.AddBox(facade + Vector3.up * (size.y + 0.32f), new Vector3(size.x + 0.15f, 0.38f, 0.26f), rotation);
                int rows = Mathf.Clamp(Mathf.RoundToInt(size.y / 1.3f), 3, 8);
                for (int row = 0; row < rows; row++)
                {
                    float y = 0.9f + (row + 0.5f) * size.y / rows;
                    beams.AddBox(facade + Vector3.up * y, new Vector3(size.x - 0.45f, 0.075f, 0.1f), rotation);
                }
            }

            int windowCount = Mathf.Clamp(Mathf.RoundToInt(size.x / 5.2f), 2, 6);
            for (int face = -1; face <= 1; face += 2)
            {
                for (int i = 0; i < windowCount; i++)
                {
                    float x = ((i + 0.5f) / windowCount - 0.5f) * (size.x - 2.1f);
                    if (face < 0 && Mathf.Abs(x) < 2f)
                        continue;
                    Vector3 center = ground + rotation * new Vector3(x, 0.9f + size.y * 0.48f, face * (halfZ + 0.16f));
                    frames.AddBox(center, new Vector3(2.55f, 2.1f, 0.3f), rotation);
                    panes.AddBox(center + rotation * new Vector3(0f, 0f, face * 0.19f), new Vector3(2.05f, 1.6f, 0.12f), rotation);
                    frames.AddBox(center + rotation * new Vector3(0f, 0f, face * 0.25f), new Vector3(0.12f, 1.8f, 0.12f), rotation);
                    frames.AddBox(center + rotation * new Vector3(0f, 0f, face * 0.25f), new Vector3(2.25f, 0.12f, 0.12f), rotation);
                    frames.AddBox(center + rotation * new Vector3(0f, -1.08f, face * 0.27f), new Vector3(2.8f, 0.22f, 0.42f), rotation);
                }
            }

            Vector3 door = ground + rotation * new Vector3(0f, 2.45f, -halfZ - 0.2f);
            doors.AddBox(door, new Vector3(2.15f, 4.8f, 0.34f), rotation);
            frames.AddBox(door + rotation * new Vector3(0f, 0.2f, -0.2f), new Vector3(2.6f, 5.05f, 0.2f), rotation);
            panes.AddBox(door + rotation * new Vector3(0f, 0.7f, -0.22f), new Vector3(0.7f, 1.2f, 0.08f), rotation);
            foundations.AddBox(ground + rotation * new Vector3(0f, 0.22f, -halfZ - 1.1f), new Vector3(4.2f, 0.42f, 2.5f), rotation);

            if (hero)
            {
                // A sheltered, timber-framed arrival porch gives the main lodge a clear focal entrance.
                Vector3 porch = ground + rotation * new Vector3(0f, 0f, -halfZ - 3.2f);
                foundations.AddBox(porch + Vector3.up * 0.28f, new Vector3(13.5f, 0.55f, 5.8f), rotation);
                roofs.AddBox(porch + Vector3.up * 5.7f, new Vector3(14.8f, 0.48f, 6.8f), rotation);
                snow.AddBox(porch + Vector3.up * 6.02f, new Vector3(15.1f, 0.2f, 7.1f), rotation);
                for (int post = -1; post <= 1; post += 2)
                {
                    Vector3 support = porch + rotation * new Vector3(post * 5.8f, 2.9f, -0.15f);
                    beams.AddBox(support, new Vector3(0.42f, 5.8f, 0.42f), rotation);
                    beams.AddBox(support + rotation * new Vector3(0f, 2.6f, 0.7f), new Vector3(0.32f, 0.32f, 2.2f), rotation);
                }
                for (int step = 0; step < 3; step++)
                {
                    Vector3 stair = porch + rotation * new Vector3(0f, 0.2f - step * 0.07f, -3.0f - step * 0.65f);
                    foundations.AddBox(stair, new Vector3(7.0f, 0.3f, 1.0f), rotation);
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Quaternion tilt = Quaternion.Euler(-22f * side, yaw, 0f);
                Vector3 offset = rotation * new Vector3(side * halfX * 0.53f, 0f, 0f) + Vector3.up * roofY;
                roofs.AddBox(ground + offset, new Vector3(size.x * 0.61f, 0.55f, size.z + 2.2f), tilt);
                snow.AddBox(ground + offset + Vector3.up * 0.36f, new Vector3(size.x * 0.61f, 0.25f, size.z + 2.45f), tilt);
                for (int rafter = -1; rafter <= 1; rafter++)
                {
                    Vector3 rafterOffset = rotation * new Vector3(rafter * halfX * 0.55f, 0f, side * (halfZ + 0.4f));
                    beams.AddBox(ground + rafterOffset + Vector3.up * (roofY * 0.96f), new Vector3(0.3f, 0.42f, 0.55f), tilt);
                }
            }

            Vector3 chimney = ground + rotation * new Vector3(halfX * 0.55f, roofY + 1f, 0f);
            foundations.AddBox(chimney, new Vector3(1.8f, 4.2f, 1.8f), rotation);
            snow.AddBox(chimney + Vector3.up * 2.2f, new Vector3(2.4f, 0.34f, 2.4f), rotation);
            float signWidth = hero ? 10f : Mathf.Min(size.x - 1f, 7.4f);
            Vector3 plaque = ground + rotation * new Vector3(0f, size.y + 0.15f, -halfZ - 0.4f);
            signs.AddBox(plaque, new Vector3(signWidth, 1.85f, 0.3f), rotation);
            beams.AddBox(plaque + rotation * new Vector3(0f, -1.02f, -0.02f), new Vector3(signWidth + 0.45f, 0.16f, 0.4f), rotation);
        }

        private static void BuildRoadAndParking(Transform root, Material asphalt, Material paint, Material snow)
        {
            MeshBuilder road = new MeshBuilder();
            MeshBuilder markings = new MeshBuilder();
            MeshBuilder snowBanks = new MeshBuilder();
            Vector3 lot = OnSnow(4f, 218f);
            road.AddBox(lot + Vector3.up * 0.08f, new Vector3(72f, 0.22f, 37f));
            for (int i = 0; i < 11; i++)
            {
                float t = i / 10f;
                float z = Mathf.Lerp(226f, 184f, t);
                float x = 7f + Mathf.Sin(t * Mathf.PI * 0.8f) * 4.5f;
                Vector3 path = OnSnow(x, z);
                road.AddBox(path + Vector3.up * 0.075f, new Vector3(9f, 0.16f, 5.5f), Quaternion.Euler(0f, -Mathf.Sin(t * Mathf.PI) * 12f, 0f));
                if (i > 0 && i < 10)
                    markings.AddBox(path + Vector3.up * 0.17f, new Vector3(0.18f, 0.025f, 1.8f));
            }
            for (int row = 0; row < 2; row++)
            {
                float z = lot.z - 10f + row * 17f;
                for (int bay = 0; bay < 7; bay++)
                    markings.AddBox(new Vector3(-28f + bay * 9f, lot.y + 0.23f, z), new Vector3(0.16f, 0.025f, 7.2f));
                markings.AddBox(new Vector3(0f, lot.y + 0.23f, z - 3.6f), new Vector3(60f, 0.025f, 0.16f));
            }
            for (int i = 0; i < 18; i++)
            {
                Vector3 bank = OnSnow(-48f + i * 5.8f, 202f + Mathf.Sin(i * 1.45f) * 1.8f);
                snowBanks.AddBox(bank + Vector3.up * 0.48f, new Vector3(4.8f, 1.15f, 1.9f));
            }
            MeshKit.Create("Village / asphalt apron", road.ToMesh("Village roads and car park"), asphalt, root);
            MeshKit.Create("Village / parking markings", markings.ToMesh("Parking markings"), paint, root);
            MeshKit.Create("Village / road snowbanks", snowBanks.ToMesh("Village snowbanks"), snow, root);
        }

        private static void BuildFurniture(Transform root, Material wood, Material iron, Material snow)
        {
            MeshBuilder benches = new MeshBuilder();
            MeshBuilder racks = new MeshBuilder();
            MeshBuilder skis = new MeshBuilder();
            MeshBuilder queue = new MeshBuilder();
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = OnSnow(-17f + i * 11.5f, 166f + (i % 2) * 6f);
                benches.AddBox(p + Vector3.up * 1.2f, new Vector3(5.2f, 0.34f, 1.25f));
                benches.AddBox(p + Vector3.up * 2.25f + Vector3.back * 0.5f, new Vector3(5.2f, 1.9f, 0.32f));
                benches.AddBox(p + Vector3.up * 0.65f + Vector3.left * 1.9f, new Vector3(0.32f, 1.3f, 0.38f));
                benches.AddBox(p + Vector3.up * 0.65f + Vector3.right * 1.9f, new Vector3(0.32f, 1.3f, 0.38f));
            }
            Vector3 rental = OnSnow(-34f, 151f);
            for (int rack = 0; rack < 3; rack++)
            {
                Vector3 p = rental + Vector3.right * (rack * 4.4f);
                racks.AddBox(p + Vector3.up * 0.8f, new Vector3(3.6f, 0.2f, 0.25f));
                racks.AddBox(p + Vector3.up * 1.9f, new Vector3(3.6f, 0.2f, 0.25f));
                racks.AddBox(p + Vector3.up * 0.95f + Vector3.back * 0.8f, new Vector3(0.2f, 2.2f, 0.2f));
                racks.AddBox(p + Vector3.up * 0.95f + Vector3.forward * 0.55f, new Vector3(0.2f, 2.2f, 0.2f));
                for (int ski = 0; ski < 8; ski++)
                    skis.AddBox(p + new Vector3(-1.45f + ski * 0.42f, 2.4f, -0.12f), new Vector3(0.09f, 0.12f, 2.8f), Quaternion.Euler(0f, 0f, (ski % 2 == 0) ? -4f : 4f));
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = OnSnow(-42f + i * 12f, 187f + (i % 2) * 4f);
                queue.AddBox(p + Vector3.up * 1.5f, new Vector3(0.2f, 3f, 0.2f));
                if (i < 7)
                    queue.AddBox(p + Vector3.up * 2.7f + Vector3.right * 6f, new Vector3(12f, 0.22f, 0.22f));
            }
            MeshKit.Create("Village / benches", benches.ToMesh("Village benches"), wood, root);
            MeshKit.Create("Village / ski racks", racks.ToMesh("Rental ski racks"), iron, root);
            MeshKit.Create("Village / rental skis", skis.ToMesh("Rental skis"), snow, root);
            MeshKit.Create("Village / queue rails", queue.ToMesh("Queue rails"), iron, root);
        }

        private static void BuildParkedCars(Transform root, Material glass, Material wheels)
        {
            Color[] paint =
            {
                new Color(0.72f, 0.16f, 0.13f),
                new Color(0.14f, 0.35f, 0.55f),
                new Color(0.77f, 0.73f, 0.6f),
                new Color(0.19f, 0.24f, 0.28f)
            };
            MeshBuilder[] bodies = new MeshBuilder[paint.Length];
            MeshBuilder windows = new MeshBuilder();
            MeshBuilder tires = new MeshBuilder();
            for (int i = 0; i < bodies.Length; i++)
                bodies[i] = new MeshBuilder();

            for (int car = 0; car < 8; car++)
            {
                int row = car / 4;
                int column = car % 4;
                float x = -24f + column * 16f;
                float z = row == 0 ? 207f : 225f;
                Vector3 ground = OnSnow(x, z);
                MeshBuilder body = bodies[car % bodies.Length];
                Quaternion facing = Quaternion.Euler(0f, (car % 2 == 0) ? 0f : 180f, 0f);
                body.AddBox(ground + Vector3.up * 1.05f, new Vector3(2.35f, 1.1f, 4.9f), facing);
                body.AddBox(ground + Vector3.up * 1.82f + facing * Vector3.back * 0.1f, new Vector3(1.8f, 0.85f, 2.35f), facing);
                body.AddBox(ground + Vector3.up * 0.73f + facing * Vector3.forward * 2.42f, new Vector3(2.45f, 0.28f, 0.24f), facing);
                body.AddBox(ground + Vector3.up * 0.73f + facing * Vector3.back * 2.42f, new Vector3(2.45f, 0.28f, 0.24f), facing);

                Vector3 cabin = ground + Vector3.up * 1.85f;
                windows.AddBox(cabin + facing * new Vector3(0f, 0f, -1.2f), new Vector3(1.48f, 0.55f, 0.1f), facing);
                windows.AddBox(cabin + facing * new Vector3(0f, 0f, 1.2f), new Vector3(1.48f, 0.55f, 0.1f), facing);
                windows.AddBox(cabin + facing * new Vector3(-0.91f, 0f, 0f), new Vector3(0.1f, 0.55f, 1.8f), facing);
                windows.AddBox(cabin + facing * new Vector3(0.91f, 0f, 0f), new Vector3(0.1f, 0.55f, 1.8f), facing);

                for (int side = -1; side <= 1; side += 2)
                {
                    Quaternion wheelTurn = Quaternion.Euler(0f, 0f, side > 0 ? 90f : -90f);
                    for (int axle = -1; axle <= 1; axle += 2)
                    {
                        Vector3 wheel = ground + facing * new Vector3(side * 1.2f, 0.53f, axle * 1.55f);
                        tires.AddCylinder(wheel, 0.48f, 0.28f, 8, wheelTurn);
                    }
                }
            }

            for (int i = 0; i < bodies.Length; i++)
            {
                Material carPaint = Lit(paint[i], 0.26f, 0.08f);
                MeshKit.Create("Village / parked car color " + i, bodies[i].ToMesh("Parked car body " + i), carPaint, root);
            }
            MeshKit.Create("Village / car windows", windows.ToMesh("Parked car glass"), glass, root);
            MeshKit.Create("Village / car tires", tires.ToMesh("Parked car tires"), wheels, root);
        }

        private static void BuildLamps(Transform root, Material iron)
        {
            MeshBuilder poles = new MeshBuilder();
            MeshBuilder heads = new MeshBuilder();
            Material glow = Emissive(new Color(1f, 0.72f, 0.35f), new Color(1f, 0.45f, 0.16f), 2f);
            List<Vector3> bulbs = new List<Vector3>();
            for (int i = 0; i < 7; i++)
            {
                float x = i < 3 ? -35f : 36f;
                Vector3 p = OnSnow(x, 225f - i * 9f);
                poles.AddCylinder(p, 0.22f, 6.4f, 8);
                poles.AddBox(p + new Vector3(x < 0 ? 0.65f : -0.65f, 6.1f, 0f), new Vector3(1.4f, 0.16f, 0.16f));
                Vector3 bulb = p + new Vector3(x < 0 ? 1.2f : -1.2f, 5.8f, 0f);
                heads.AddBox(bulb, new Vector3(1f, 0.45f, 0.7f));
                bulbs.Add(bulb);
            }
            MeshKit.Create("Village / iron lamps", poles.ToMesh("Village lamp posts"), iron, root);
            MeshKit.Create("Village / warm lamp heads", heads.ToMesh("Village lamp heads"), glow, root);
            for (int i = 0; i < bulbs.Count; i += 2)
            {
                GameObject source = new GameObject("Village warm pool light");
                source.transform.SetParent(root, false);
                source.transform.position = bulbs[i] + Vector3.down * 0.3f;
                Light light = source.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.65f, 0.32f);
                light.intensity = 2.2f;
                light.range = 24f;
                light.shadows = LightShadows.None;
            }
        }

        private static void AddLettering(Transform root, string label, Vector3 position, float yaw, float size, Color color)
        {
            // Unity 6 removed Arial.ttf from its built-in resources. LegacyRuntime is the supported runtime font.
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                return;
            GameObject go = new GameObject("Village lettering / " + label);
            go.transform.SetParent(root, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            TextMesh text = go.AddComponent<TextMesh>();
            text.text = label;
            text.font = font;
            text.fontSize = 100;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Vector3 OnSnow(float x, float z)
        {
            // The artwork was authored around the original synthetic base at z~180.
            // Shift it south onto Whistler Village's real bench (z~270) for the DEM.
            float worldZ = z + (AlpineTerrain.ActiveProfile == MountainProfile.WhistlerBlackcomb ? 86f : 0f);
            return new Vector3(x, AlpineTerrain.SampleHeight(x, worldZ), worldZ);
        }

        private static Material Lit(Color color, float smoothness, float metallic = 0f)
        {
            return MeshKit.Lit(color, smoothness, metallic);
        }

        private static Material Emissive(Color baseColor, Color emissionColor, float intensity)
        {
            Material material = MeshKit.Lit(baseColor, 0.16f);
            material.EnableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor"))
                material.SetColor("_EmissionColor", emissionColor * intensity);
            return material;
        }
    }
}
