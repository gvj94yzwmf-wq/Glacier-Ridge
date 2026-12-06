using System.Collections.Generic;
using AlpineResort.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlpineResort.Graphics
{
    /// <summary>
    /// The base area used to be four boxes and a slab of car park. This dresses it: a full car park
    /// with painted bays and parked cars, a coach, a snowcat, lamp posts that glow at dusk, fences,
    /// banners, signage, ski racks, a terrace with umbrellas, bench seats, snowmen and a fire barrel.
    /// </summary>
    public sealed class VillageDetails : MonoBehaviour
    {
        private readonly List<GameObject> _nightObjects = new List<GameObject>();
        private readonly List<Light> _villageLamps = new List<Light>();
        private bool _night;

        private Material _carPaintRed;
        private Material _carPaintBlue;
        private Material _carPaintSilver;
        private Material _carPaintGreen;
        private Material _carPaintWhite;
        private Material _carGlass;
        private Material _tyreMaterial;
        private Material _timber;
        private Material _metal;
        private Material _snow;
        private Material _fabricRed;
        private Material _fabricBlue;
        private Material _fabricYellow;
        private Material _lampHead;
        private Material _signBoard;

        private Mesh _carBodyMesh;
        private Mesh _carCabinMesh;
        private Mesh _wheelMesh;

        public void Build()
        {
            CreateMaterials();
            BuildCarPark();
            BuildVehicles();
            BuildStreetFurniture();
            BuildLamps();
            BuildFences();
            BuildBannersAndSigns();
            BuildTerrace();
            BuildSnowProps();
            SetNight(false);
        }

        private void CreateMaterials()
        {
            _carPaintRed = GraphicsKit.Pbr(null, null, new Color(0.62f, 0.11f, 0.12f), 0.78f, 0.25f, Vector2.one, "car red");
            _carPaintBlue = GraphicsKit.Pbr(null, null, new Color(0.12f, 0.24f, 0.44f), 0.78f, 0.3f, Vector2.one, "car blue");
            _carPaintSilver = GraphicsKit.Pbr(GraphicsKit.Metal(128, 0.55f, 4), null, new Color(0.78f, 0.8f, 0.83f), 0.82f, 0.6f, Vector2.one, "car silver");
            _carPaintGreen = GraphicsKit.Pbr(null, null, new Color(0.16f, 0.3f, 0.2f), 0.78f, 0.25f, Vector2.one, "car green");
            _carPaintWhite = GraphicsKit.Pbr(null, null, new Color(0.86f, 0.87f, 0.88f), 0.72f, 0.15f, Vector2.one, "car white");
            _carGlass = GraphicsKit.Transparent(null, new Color(0.16f, 0.24f, 0.32f, 0.72f), false, "car glass");
            _tyreMaterial = GraphicsKit.Pbr(null, null, new Color(0.06f, 0.06f, 0.07f), 0.1f, 0f, Vector2.one, "tyre");
            _timber = GraphicsKit.Pbr(GraphicsKit.Timber(256, 3), GraphicsKit.NoiseNormal(128, 5, 0.8f, 8f),
                new Color(0.9f, 0.86f, 0.8f), 0.1f, 0f, new Vector2(1f, 1f), "village timber");
            _metal = GraphicsKit.Pbr(GraphicsKit.Metal(128, 0.5f, 8), null, new Color(0.62f, 0.65f, 0.68f), 0.5f, 0.6f, Vector2.one, "village metal");
            _snow = GraphicsKit.Pbr(TerrainPaint.Macro(), null, Color.white, 0.32f, 0f, new Vector2(2f, 2f), "village snow");
            _fabricRed = GraphicsKit.Pbr(null, null, new Color(0.6f, 0.1f, 0.14f), 0.05f, 0f, Vector2.one, "fabric red");
            _fabricBlue = GraphicsKit.Pbr(null, null, new Color(0.1f, 0.27f, 0.5f), 0.05f, 0f, Vector2.one, "fabric blue");
            _fabricYellow = GraphicsKit.Pbr(null, null, new Color(0.8f, 0.62f, 0.1f), 0.05f, 0f, Vector2.one, "fabric yellow");
            _lampHead = GraphicsKit.Pbr(null, null, new Color(1f, 0.86f, 0.58f), 0.4f, 0f, Vector2.one, "lamp head");
            GraphicsKit.Emission(_lampHead, new Color(1.5f, 1.2f, 0.7f));
            _signBoard = GraphicsKit.Pbr(GraphicsKit.Timber(128, 11), null, new Color(0.55f, 0.42f, 0.28f), 0.12f, 0f, Vector2.one, "sign board");

            _carBodyMesh = BuildCarBody();
            _carCabinMesh = BuildCarCabin();
            _wheelMesh = BuildWheel();
        }

        // ---- Car park --------------------------------------------------------

        private void BuildCarPark()
        {
            MeshBuilder bays = new MeshBuilder();
            Vector3 park = new Vector3(12.8f, 0f, 546.6f);
            park.y = AlpineTerrain.SampleHeight(park.x, park.z) + 0.08f;
            float left = park.x - 70f;
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 22; i++)
                {
                    float x = left + i * 6.4f;
                    float z = park.z - 22f + row * 30f;
                    bays.AddBox(new Vector3(x, park.y + 0.02f, z), new Vector3(0.22f, 0.02f, 5.2f));
                }
            }
            // Entry lane markings.
            for (int i = 0; i < 12; i++)
            {
                float x = park.x - 66f + i * 12f;
                bays.AddBox(new Vector3(x, park.y + 0.02f, park.z + 2.6f), new Vector3(5f, 0.02f, 0.24f));
            }
            Material paint = GraphicsKit.Pbr(null, null, new Color(0.82f, 0.82f, 0.8f), 0.2f, 0f, Vector2.one, "bay paint");
            GameObject markings = MeshKit.Create("Car park bays", bays.ToMesh("Car park bays"), paint, transform);
            markings.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Ploughed snow piled along the car park edges.
            MeshBuilder piles = new MeshBuilder();
            for (int i = 0; i < 18; i++)
            {
                float x = park.x - 72f + i * 8.4f;
                float h = AlpineTerrain.SampleHeight(x, park.z + 34f);
                piles.AddCone(new Vector3(x, h, park.z + 34f), 5.2f, 3.2f + (i % 3) * 0.8f, 6);
            }
            GameObject snowPiles = MeshKit.Create("Snow piles", piles.ToMesh("Snow piles"), _snow, transform);
            snowPiles.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private Mesh BuildCarBody()
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddBox(new Vector3(0f, 0.72f, 0f), new Vector3(2.0f, 0.78f, 4.5f));
            builder.AddBox(new Vector3(0f, 0.35f, 0f), new Vector3(2.05f, 0.28f, 4.4f));
            return builder.ToMesh("Car body");
        }

        private Mesh BuildCarCabin()
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddBox(new Vector3(0f, 1.34f, -0.25f), new Vector3(1.78f, 0.62f, 2.3f));
            return builder.ToMesh("Car cabin");
        }

        private Mesh BuildWheel()
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddCylinder(new Vector3(0f, -0.09f, 0f), 0.36f, 0.18f, 10, Quaternion.Euler(0f, 0f, 90f));
            return builder.ToMesh("Wheel");
        }

        private void BuildVehicles()
        {
            Vector3 park = new Vector3(12.8f, 0f, 546.6f);
            float ground = AlpineTerrain.SampleHeight(park.x, park.z) + 0.12f;
            Material[] paints = { _carPaintRed, _carPaintBlue, _carPaintSilver, _carPaintGreen, _carPaintWhite };
            int parked = 0;
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 20; i++)
                {
                    // Leave gaps: a full car park looks like a grid of clones.
                    if ((i * 7 + row * 3) % 5 == 0)
                        continue;
                    float x = park.x - 68f + i * 6.6f;
                    float z = park.z - 22f + row * 30f;
                    if (Mathf.Abs(x - 34f) < 9f && row == 0)
                        continue;
                    GameObject car = BuildCar(new Vector3(x, ground, z), (row == 0 ? 0f : 180f) + (i % 3 - 1) * 3f,
                        paints[(i + row * 2) % paints.Length]);
                    car.transform.SetParent(transform, false);
                    parked++;
                }
            }

            // Coach dropping off a school group.
            GameObject coach = BuildCoach(new Vector3(48f, AlpineTerrain.SampleHeight(48f, 512f), 512f), 92f);
            coach.transform.SetParent(transform, false);

            // Groomer parked by the maintenance shed, blade down.
            GameObject cat = BuildSnowcat(new Vector3(-96f, AlpineTerrain.SampleHeight(-96f, 500f), 500f), 28f);
            cat.transform.SetParent(transform, false);

            // A snowmobile leaning by the lift base.
            GameObject sled = BuildSnowmobile(new Vector3(96f, AlpineTerrain.SampleHeight(96f, 468f), 468f), 210f);
            sled.transform.SetParent(transform, false);

            if (parked == 0)
                Debug.LogWarning("VillageDetails: no cars were placed.");
        }

        private GameObject BuildCar(Vector3 position, float yaw, Material paint)
        {
            GameObject root = new GameObject("Parked car");
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject body = MeshKit.Create("Body", _carBodyMesh, paint, root.transform);
            body.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            MeshKit.Create("Cabin", _carCabinMesh, _carGlass, root.transform);

            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? -0.98f : 0.98f;
                float sz = i < 2 ? -1.42f : 1.42f;
                GameObject wheel = MeshKit.Create("Wheel", _wheelMesh, _tyreMaterial, root.transform);
                wheel.transform.localPosition = new Vector3(sx, 0.36f, sz);
            }

            // Snow on the roof and bonnet, plus a tail light that bloom picks up at dusk.
            MeshBuilder snow = new MeshBuilder();
            snow.AddBox(new Vector3(0f, 1.68f, -0.25f), new Vector3(1.72f, 0.1f, 2.2f));
            snow.AddBox(new Vector3(0f, 1.14f, 1.55f), new Vector3(1.9f, 0.08f, 1.1f));
            MeshKit.Create("Snow", snow.ToMesh("Car snow"), _snow, root.transform);
            return root;
        }

        private GameObject BuildCoach(Vector3 position, float yaw)
        {
            GameObject root = new GameObject("Coach");
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MeshBuilder shell = new MeshBuilder();
            shell.AddBox(new Vector3(0f, 1.9f, 0f), new Vector3(2.9f, 2.6f, 12.5f));
            shell.AddBox(new Vector3(0f, 3.3f, 0f), new Vector3(2.7f, 0.3f, 12f));
            MeshKit.Create("Shell", shell.ToMesh("Coach shell"), _carPaintWhite, root.transform);

            MeshBuilder windows = new MeshBuilder();
            for (int i = 0; i < 8; i++)
                windows.AddBox(new Vector3(0f, 2.5f, -5.2f + i * 1.5f), new Vector3(2.96f, 1.0f, 1.15f));
            MeshKit.Create("Windows", windows.ToMesh("Coach windows"), _carGlass, root.transform);

            MeshBuilder stripe = new MeshBuilder();
            stripe.AddBox(new Vector3(0f, 1.3f, 0f), new Vector3(2.96f, 0.35f, 12.4f));
            MeshKit.Create("Livery", stripe.ToMesh("Coach livery"), _fabricRed, root.transform);

            for (int i = 0; i < 6; i++)
            {
                float z = i < 3 ? -4.2f + i * 3.0f : 3.8f - (i - 3) * 3.0f;
                float sx = i % 2 == 0 ? -1.55f : 1.55f;
                GameObject wheel = MeshKit.Create("Wheel", _wheelMesh, _tyreMaterial, root.transform);
                wheel.transform.localPosition = new Vector3(sx, 0.5f, z);
                wheel.transform.localScale = Vector3.one * 1.35f;
            }
            return root;
        }

        private GameObject BuildSnowcat(Vector3 position, float yaw)
        {
            GameObject root = new GameObject("Snowcat");
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MeshBuilder body = new MeshBuilder();
            body.AddBox(new Vector3(0f, 1.5f, 0f), new Vector3(3.2f, 1.5f, 6.4f));
            body.AddBox(new Vector3(0f, 2.6f, -0.6f), new Vector3(2.4f, 1.3f, 2.6f));
            MeshKit.Create("Body", body.ToMesh("Snowcat body"), _carPaintRed, root.transform);

            MeshBuilder tracks = new MeshBuilder();
            tracks.AddBox(new Vector3(-1.85f, 0.55f, 0f), new Vector3(0.7f, 1.1f, 5.4f));
            tracks.AddBox(new Vector3(1.85f, 0.55f, 0f), new Vector3(0.7f, 1.1f, 5.4f));
            MeshKit.Create("Tracks", tracks.ToMesh("Snowcat tracks"), _tyreMaterial, root.transform);

            MeshBuilder blade = new MeshBuilder();
            blade.AddBox(new Vector3(0f, 0.85f, 3.7f), new Vector3(4.6f, 1.3f, 0.35f), Quaternion.Euler(-16f, 0f, 0f));
            MeshKit.Create("Blade", blade.ToMesh("Snowcat blade"), _metal, root.transform);

            MeshKit.Create("Cab glass", BuildBoxMesh(new Vector3(0f, 2.75f, -1.7f), new Vector3(2.1f, 0.9f, 0.16f)), _carGlass, root.transform);
            return root;
        }

        private GameObject BuildSnowmobile(Vector3 position, float yaw)
        {
            GameObject root = new GameObject("Snowmobile");
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            MeshBuilder body = new MeshBuilder();
            body.AddBox(new Vector3(0f, 0.55f, 0f), new Vector3(1.05f, 0.5f, 2.9f));
            body.AddBox(new Vector3(0f, 0.95f, -0.5f), new Vector3(0.8f, 0.35f, 1.0f));
            MeshKit.Create("Body", body.ToMesh("Snowmobile"), _fabricBlue, root.transform);
            MeshKit.Create("Skis", BuildBoxMesh(new Vector3(0f, 0.16f, 1.05f), new Vector3(1.35f, 0.1f, 1.2f)), _metal, root.transform);
            return root;
        }

        private static Mesh BuildBoxMesh(Vector3 centre, Vector3 size)
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddBox(centre, size);
            return builder.ToMesh("Box");
        }

        // ---- Street furniture ------------------------------------------------

        private void BuildStreetFurniture()
        {
            BuildBenches();
            BuildSkiRacks();
            BuildBinsAndCones();
            BuildFireBarrel();
        }

        private void BuildBenches()
        {
            Vector3[] spots =
            {
                new Vector3(30f, 0f, 500f), new Vector3(-16f, 0f, 486f),
                new Vector3(66f, 0f, 470f), new Vector3(-46f, 0f, 472f)
            };
            MeshBuilder wood = new MeshBuilder();
            MeshBuilder metal = new MeshBuilder();
            for (int i = 0; i < spots.Length; i++)
            {
                float y = AlpineTerrain.SampleHeight(spots[i].x, spots[i].z);
                Vector3 basePos = new Vector3(spots[i].x, y, spots[i].z);
                float yaw = (i * 47f) % 360f;
                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                for (int s = 0; s < 3; s++)
                    wood.AddBox(basePos + rotation * new Vector3(0f, 0.46f, -0.3f + s * 0.26f), new Vector3(2.4f, 0.08f, 0.2f), rotation);
                wood.AddBox(basePos + rotation * new Vector3(0f, 0.78f, -0.52f), new Vector3(2.4f, 0.42f, 0.1f), rotation);
                metal.AddBox(basePos + rotation * new Vector3(-1.0f, 0.23f, 0f), new Vector3(0.12f, 0.46f, 0.8f), rotation);
                metal.AddBox(basePos + rotation * new Vector3(1.0f, 0.23f, 0f), new Vector3(0.12f, 0.46f, 0.8f), rotation);
            }
            MeshKit.Create("Bench timber", wood.ToMesh("Benches"), _timber, transform);
            MeshKit.Create("Bench frames", metal.ToMesh("Bench frames"), _metal, transform);
        }

        private void BuildSkiRacks()
        {
            MeshBuilder wood = new MeshBuilder();
            MeshBuilder skis = new MeshBuilder();
            MeshBuilder boards = new MeshBuilder();
            Vector3[] racks = { new Vector3(14f, 0f, 462f), new Vector3(-22f, 0f, 452f) };
            Color skiRed = new Color(0.85f, 0.22f, 0.18f);
            for (int r = 0; r < racks.Length; r++)
            {
                float y = AlpineTerrain.SampleHeight(racks[r].x, racks[r].z);
                Vector3 basePos = new Vector3(racks[r].x, y, racks[r].z);
                wood.AddBox(basePos + Vector3.up * 0.9f, new Vector3(5.5f, 0.16f, 0.16f));
                wood.AddBox(basePos + Vector3.up * 0.45f, new Vector3(5.5f, 0.12f, 0.12f));
                wood.AddBox(basePos + new Vector3(-2.7f, 0.55f, 0f), new Vector3(0.14f, 1.1f, 0.14f));
                wood.AddBox(basePos + new Vector3(2.7f, 0.55f, 0f), new Vector3(0.14f, 1.1f, 0.14f));
                for (int i = 0; i < 9; i++)
                {
                    float x = -2.3f + i * 0.55f;
                    Quaternion lean = Quaternion.Euler(0f, 0f, (i % 3 - 1) * 6f);
                    if (i % 4 == 0)
                        boards.AddBox(basePos + new Vector3(x, 0.98f, 0.06f), new Vector3(0.32f, 1.55f, 0.06f), lean);
                    else
                        skis.AddBox(basePos + new Vector3(x, 0.98f, 0f), new Vector3(0.1f, 1.9f, 0.05f), lean);
                }
            }
            MeshKit.Create("Rack frame", wood.ToMesh("Ski rack"), _timber, transform);
            GameObject skiObject = MeshKit.Create("Skis", skis.ToMesh("Racked skis"),
                GraphicsKit.Pbr(null, null, skiRed, 0.4f, 0.1f, Vector2.one, "rack skis"), transform);
            skiObject.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            MeshKit.Create("Snowboards", boards.ToMesh("Racked boards"), _fabricYellow, transform);
        }

        private void BuildBinsAndCones()
        {
            MeshBuilder bins = new MeshBuilder();
            MeshBuilder cones = new MeshBuilder();
            Vector3[] binSpots = { new Vector3(24f, 0f, 452f), new Vector3(-8f, 0f, 470f), new Vector3(72f, 0f, 430f) };
            for (int i = 0; i < binSpots.Length; i++)
            {
                float y = AlpineTerrain.SampleHeight(binSpots[i].x, binSpots[i].z);
                bins.AddCylinder(new Vector3(binSpots[i].x, y, binSpots[i].z), 0.42f, 1.05f, 8);
                bins.AddCylinder(new Vector3(binSpots[i].x, y + 1.05f, binSpots[i].z), 0.48f, 0.1f, 8);
            }
            for (int i = 0; i < 7; i++)
            {
                float x = 6f + i * 4.5f;
                float y = AlpineTerrain.SampleHeight(x, 522f);
                cones.AddCone(new Vector3(x, y, 522f), 0.34f, 0.9f, 6);
            }
            MeshKit.Create("Bins", bins.ToMesh("Bins"), _metal, transform);
            MeshKit.Create("Cones", cones.ToMesh("Cones"),
                GraphicsKit.Pbr(null, null, new Color(0.85f, 0.42f, 0.1f), 0.3f, 0f, Vector2.one, "cone"), transform);
        }

        private void BuildFireBarrel()
        {
            float y = AlpineTerrain.SampleHeight(-4f, 496f);
            MeshBuilder barrel = new MeshBuilder();
            barrel.AddCylinder(new Vector3(-4f, y, 496f), 0.55f, 1.0f, 10);
            MeshKit.Create("Fire barrel", barrel.ToMesh("Fire barrel"), _metal, transform);

            GameObject glow = GraphicsKit.SpriteObject("Fire glow", transform, new Vector3(-4f, y + 1.2f, 496f),
                GraphicsKit.Glow(128, 0.05f, 2.2f), new Color(1f, 0.55f, 0.18f, 0.85f), 5f, "fireglow", true);
            _nightObjects.Add(glow);

            GameObject lightObject = new GameObject("Fire light");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.position = new Vector3(-4f, y + 1.4f, 496f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.6f, 0.28f);
            light.range = 22f;
            light.intensity = 2.4f;
            light.shadows = LightShadows.None;
            _villageLamps.Add(light);
            _nightObjects.Add(lightObject);
        }

        // ---- Lamps -----------------------------------------------------------

        private void BuildLamps()
        {
            Vector3[] spots =
            {
                new Vector3(24f, 0f, 516f), new Vector3(-6f, 0f, 516f), new Vector3(-36f, 0f, 516f),
                new Vector3(54f, 0f, 516f), new Vector3(82f, 0f, 500f), new Vector3(4f, 0f, 470f),
                new Vector3(-30f, 0f, 458f), new Vector3(60f, 0f, 452f), new Vector3(36f, 0f, 488f)
            };
            MeshBuilder posts = new MeshBuilder();
            MeshBuilder heads = new MeshBuilder();
            for (int i = 0; i < spots.Length; i++)
            {
                float y = AlpineTerrain.SampleHeight(spots[i].x, spots[i].z);
                Vector3 foot = new Vector3(spots[i].x, y, spots[i].z);
                posts.AddCylinder(foot, 0.13f, 5.4f, 6);
                posts.AddBox(foot + Vector3.up * 5.4f, new Vector3(0.9f, 0.16f, 0.16f));
                heads.AddBox(foot + Vector3.up * 5.2f + Vector3.right * 0.45f, new Vector3(0.62f, 0.22f, 0.5f));
                GameObject glow = GraphicsKit.SpriteObject("Lamp glow", transform, foot + Vector3.up * 5.05f + Vector3.right * 0.45f,
                    GraphicsKit.Glow(128, 0.04f, 2.3f), new Color(1f, 0.8f, 0.5f, 0.9f), 9f, "village lamp glow", true);
                _nightObjects.Add(glow);
            }
            MeshKit.Create("Lamp posts", posts.ToMesh("Lamp posts"), _metal, transform);
            MeshKit.Create("Lamp heads", heads.ToMesh("Lamp heads"), _lampHead, transform);

            // Two pool lights in the middle of the base area: cheap, and they make the snow read at night.
            for (int i = 0; i < 2; i++)
            {
                GameObject lightObject = new GameObject("Village pool light");
                lightObject.transform.SetParent(transform, false);
                Vector3 position = new Vector3(i == 0 ? 10f : 58f, AlpineTerrain.SampleHeight(10f, 470f) + 9f, 470f);
                lightObject.transform.position = position;
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.86f, 0.62f);
                light.range = 90f;
                light.intensity = 2.2f;
                light.shadows = LightShadows.None;
                _villageLamps.Add(light);
                _nightObjects.Add(lightObject);
            }
        }

        // ---- Fences and banners ---------------------------------------------

        private void BuildFences()
        {
            MeshBuilder rails = new MeshBuilder();
            // Split-rail fence along the access road and around the terrace.
            for (int segment = 0; segment < 2; segment++)
            {
                float z = segment == 0 ? 505f : 492f;
                for (int i = 0; i < 28; i++)
                {
                    float x = -96f + i * 7.4f;
                    if (segment == 1 && x > 86f)
                        break;
                    float y = AlpineTerrain.SampleHeight(x, z);
                    Vector3 foot = new Vector3(x, y, z);
                    rails.AddBox(foot + Vector3.up * 0.62f, new Vector3(0.14f, 1.25f, 0.14f));
                    rails.AddBox(foot + Vector3.up * 0.95f, new Vector3(7.5f, 0.12f, 0.1f));
                    rails.AddBox(foot + Vector3.up * 0.55f, new Vector3(7.5f, 0.1f, 0.09f));
                }
            }
            MeshKit.Create("Fences", rails.ToMesh("Split rail fence"), _timber, transform);
        }

        private void BuildBannersAndSigns()
        {
            // Entrance gantry.
            float gantryY = AlpineTerrain.SampleHeight(18f, 520f);
            MeshBuilder gantry = new MeshBuilder();
            gantry.AddCylinder(new Vector3(-4f, gantryY, 520f), 0.2f, 6.2f, 6);
            gantry.AddCylinder(new Vector3(40f, gantryY, 520f), 0.2f, 6.2f, 6);
            gantry.AddBox(new Vector3(18f, gantryY + 6.1f, 520f), new Vector3(45f, 0.35f, 0.3f));
            MeshKit.Create("Gantry", gantry.ToMesh("Entrance gantry"), _metal, transform);
            MeshBuilder board = new MeshBuilder();
            board.AddBox(new Vector3(18f, gantryY + 5.4f, 520f), new Vector3(20f, 1.6f, 0.18f));
            MeshKit.Create("Resort sign", board.ToMesh("Resort sign"), _signBoard, transform);

            // Banner poles with cloth flags down the entry lane.
            MeshBuilder poles = new MeshBuilder();
            MeshBuilder clothRed = new MeshBuilder();
            MeshBuilder clothBlue = new MeshBuilder();
            MeshBuilder clothYellow = new MeshBuilder();
            for (int i = 0; i < 9; i++)
            {
                float x = -60f + i * 13f;
                float z = 512f;
                float y = AlpineTerrain.SampleHeight(x, z);
                poles.AddCylinder(new Vector3(x, y, z), 0.12f, 6.4f, 5);
                MeshBuilder cloth = i % 3 == 0 ? clothRed : i % 3 == 1 ? clothBlue : clothYellow;
                // A vertical banner hanging from a short arm.
                cloth.AddBox(new Vector3(x + 0.9f, y + 4.6f, z), new Vector3(1.7f, 3.2f, 0.08f));
            }
            MeshKit.Create("Banner poles", poles.ToMesh("Banner poles"), _metal, transform);
            MeshKit.Create("Banners red", clothRed.ToMesh("Banners red"), _fabricRed, transform);
            MeshKit.Create("Banners blue", clothBlue.ToMesh("Banners blue"), _fabricBlue, transform);
            MeshKit.Create("Banners yellow", clothYellow.ToMesh("Banners yellow"), _fabricYellow, transform);

            // Trail map board where the pistes start.
            float mapY = AlpineTerrain.SampleHeight(-14f, 440f);
            MeshBuilder mapFrame = new MeshBuilder();
            mapFrame.AddCylinder(new Vector3(-14f, mapY, 440f), 0.16f, 3.4f, 5);
            mapFrame.AddCylinder(new Vector3(-7f, mapY, 440f), 0.16f, 3.4f, 5);
            mapFrame.AddBox(new Vector3(-10.5f, mapY + 2.6f, 440f), new Vector3(8.2f, 3.4f, 0.2f));
            MeshKit.Create("Trail map frame", mapFrame.ToMesh("Trail map frame"), _timber, transform);
            MeshBuilder mapFace = new MeshBuilder();
            mapFace.AddBox(new Vector3(-10.5f, mapY + 2.6f, 439.86f), new Vector3(7.6f, 2.9f, 0.06f));
            MeshKit.Create("Trail map", mapFace.ToMesh("Trail map"), GraphicsKit.Pbr(null, null, new Color(0.78f, 0.8f, 0.74f), 0.1f, 0f, Vector2.one, "map"), transform);
        }

        private void BuildTerrace()
        {
            float baseY = AlpineTerrain.SampleHeight(20f, 448f);
            MeshBuilder deck = new MeshBuilder();
            deck.AddBox(new Vector3(20f, baseY + 0.22f, 448f), new Vector3(24f, 0.4f, 12f));
            MeshKit.Create("Terrace deck", deck.ToMesh("Terrace deck"), _timber, transform);

            MeshBuilder posts = new MeshBuilder();
            MeshBuilder cloth = new MeshBuilder();
            MeshBuilder tables = new MeshBuilder();
            for (int i = 0; i < 4; i++)
            {
                float x = 9f + i * 7.2f;
                float z = 446f;
                posts.AddCylinder(new Vector3(x, baseY + 0.42f, z), 0.08f, 2.5f, 5);
                // Umbrella canopy: a shallow cone, alternating colours.
                cloth.AddCone(new Vector3(x, baseY + 2.85f, z), 2.2f, 0.7f, 8);
                tables.AddCylinder(new Vector3(x, baseY + 0.42f, z + 1.9f), 0.55f, 0.72f, 8);
                tables.AddCylinder(new Vector3(x, baseY + 1.14f, z + 1.9f), 0.62f, 0.06f, 8);
                tables.AddBox(new Vector3(x - 0.95f, baseY + 0.7f, z + 1.9f), new Vector3(0.42f, 0.06f, 0.42f));
                tables.AddBox(new Vector3(x + 0.95f, baseY + 0.7f, z + 1.9f), new Vector3(0.42f, 0.06f, 0.42f));
            }
            MeshKit.Create("Umbrella posts", posts.ToMesh("Umbrella posts"), _metal, transform);
            MeshKit.Create("Umbrellas", cloth.ToMesh("Umbrellas"), _fabricRed, transform);
            MeshKit.Create("Cafe tables", tables.ToMesh("Cafe tables"), _timber, transform);

            // String lights strung across the terrace: little emissive beads, on at dusk.
            MeshBuilder bulbs = new MeshBuilder();
            for (int i = 0; i < 26; i++)
            {
                float t = i / 25f;
                float x = 8f + t * 24f;
                float z = 442f + Mathf.Sin(t * Mathf.PI) * 1.6f;
                float y = baseY + 4.2f - Mathf.Sin(t * Mathf.PI) * 1.1f;
                bulbs.AddBox(new Vector3(x, y, z), new Vector3(0.18f, 0.18f, 0.18f));
            }
            GameObject lights = MeshKit.Create("String lights", bulbs.ToMesh("String lights"), _lampHead, transform);
            lights.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            _nightObjects.Add(lights);
        }

        private void BuildSnowProps()
        {
            // Two snowmen near the lodge, built from stacked spheres approximated with cylinders.
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? 40f : -26f;
                float z = s == 0 ? 478f : 486f;
                float y = AlpineTerrain.SampleHeight(x, z);
                MeshBuilder body = new MeshBuilder();
                body.AddCylinder(new Vector3(x, y, z), 1.25f, 1.5f, 10);
                body.AddCylinder(new Vector3(x, y + 1.5f, z), 0.95f, 1.2f, 10);
                body.AddCylinder(new Vector3(x, y + 2.7f, z), 0.62f, 0.85f, 10);
                MeshKit.Create("Snowman", body.ToMesh("Snowman"), _snow, transform);

                MeshBuilder hat = new MeshBuilder();
                hat.AddCylinder(new Vector3(x, y + 3.5f, z), 0.5f, 0.12f, 10);
                hat.AddCylinder(new Vector3(x, y + 3.62f, z), 0.34f, 0.55f, 10);
                MeshKit.Create("Snowman hat", hat.ToMesh("Snowman hat"), _fabricBlue, transform);

                MeshBuilder nose = new MeshBuilder();
                nose.AddCone(new Vector3(x + 0.5f, y + 3.15f, z), 0.12f, 0.55f, 5, Quaternion.Euler(0f, 0f, -90f));
                MeshKit.Create("Carrot", nose.ToMesh("Carrot"), GraphicsKit.Pbr(null, null, new Color(0.9f, 0.45f, 0.1f), 0.2f, 0f, Vector2.one, "carrot"), transform);
            }

            // Snow-covered planters flanking the lodge entrance.
            MeshBuilder planters = new MeshBuilder();
            MeshBuilder planterSnow = new MeshBuilder();
            for (int i = 0; i < 6; i++)
            {
                float x = -28f + i * 11f;
                float z = 470f;
                float y = AlpineTerrain.SampleHeight(x, z);
                planters.AddBox(new Vector3(x, y + 0.35f, z), new Vector3(1.6f, 0.7f, 0.9f));
                planterSnow.AddBox(new Vector3(x, y + 0.74f, z), new Vector3(1.5f, 0.16f, 0.84f));
                planterSnow.AddCone(new Vector3(x, y + 0.85f, z), 0.42f, 0.55f, 6);
            }
            MeshKit.Create("Planters", planters.ToMesh("Planters"), _timber, transform);
            MeshKit.Create("Planter snow", planterSnow.ToMesh("Planter snow"), _snow, transform);
        }

        /// <summary>Everything glowing in the village switches together at dusk.</summary>
        public void SetNight(bool night)
        {
            _night = night;
            for (int i = 0; i < _nightObjects.Count; i++)
            {
                if (_nightObjects[i] != null)
                    _nightObjects[i].SetActive(night);
            }
            for (int i = 0; i < _villageLamps.Count; i++)
            {
                if (_villageLamps[i] != null)
                    _villageLamps[i].enabled = night;
            }
        }

        public bool Night
        {
            get { return _night; }
        }
    }
}
