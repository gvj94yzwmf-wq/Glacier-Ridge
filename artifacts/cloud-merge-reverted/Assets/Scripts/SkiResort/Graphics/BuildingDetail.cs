using AlpineResort.Game;
using UnityEngine;

namespace AlpineResort.Graphics
{
    /// <summary>
    /// Dresses a procedural building. The boxes had bare red roofs and no detail at all; snow on the
    /// roof, icicles along the eaves, a chimney, gable trim, a balcony and drifts against the walls are
    /// what make the base area read as a resort rather than a stack of crates.
    /// </summary>
    public static class BuildingDetail
    {
        public static void Decorate(MeshBuilder snow, MeshBuilder ice, MeshBuilder trim,
            Vector3 ground, Vector3 size, float yaw)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            const float slope = 18f;
            float halfWidth = size.x * 0.5f;
            float roofHeight = size.y + 1.4f;

            for (int side = -1; side <= 1; side += 2)
            {
                Quaternion tilt = Quaternion.Euler(-slope * side, yaw, 0f);
                Vector3 offset = rotation * new Vector3(side * halfWidth * 0.55f, 0f, 0f) + Vector3.up * roofHeight;
                Vector3 centre = ground + offset;
                // The snow layer sits just above the roof slab and overhangs the eaves a little.
                snow.AddBox(centre + Vector3.up * 0.36f, new Vector3(size.x * 0.64f, 0.26f, size.z + 1.9f), tilt);
                // Fascia board along the eave.
                Vector3 eave = centre + tilt * new Vector3(0f, -0.1f, 0f) + Vector3.down * 0.36f;
                trim.AddBox(eave, new Vector3(0.22f, 0.42f, size.z + 1.8f), Quaternion.Euler(0f, yaw, 0f));

                // Icicles hanging off the eave line, longest under the shaded slope.
                float eaveX = side * halfWidth * 1.02f;
                for (int i = 0; i < 7; i++)
                {
                    float t = (i + 0.5f) / 7f - 0.5f;
                    Vector3 local = new Vector3(eaveX, size.y + 1.1f, t * (size.z + 1.2f));
                    Vector3 position = ground + rotation * local;
                    float length = 0.7f + Mathf.PerlinNoise(i * 0.7f, yaw) * 1.6f;
                    ice.AddCone(position, 0.14f, length, 5, Quaternion.Euler(180f, 0f, 0f));
                }
            }

            // Chimney with a snow cap, off centre so the ridge line is not symmetric.
            Vector3 chimney = ground + rotation * new Vector3(size.x * 0.22f, size.y * 1.02f, -size.z * 0.18f);
            trim.AddBox(chimney, new Vector3(1.5f, 2.8f, 1.5f), rotation);
            snow.AddBox(chimney + Vector3.up * 1.55f, new Vector3(1.8f, 0.3f, 1.8f), rotation);
            ice.AddBox(chimney + Vector3.up * 1.72f, new Vector3(1.2f, 0.12f, 1.2f), rotation);

            // Add warm, dark-edged glazing to the public-facing wall; the fascia receives matching timber frames.
            Vector3 facade = ground + rotation * new Vector3(0f, size.y * 0.56f, -size.z * 0.5f - 0.16f);
            float windowWidth = Mathf.Clamp(size.x * 0.13f, 1.4f, 4.2f);
            float windowHeight = Mathf.Clamp(size.y * 0.25f, 1.5f, 3.2f);
            int windowCount = Mathf.Clamp(Mathf.FloorToInt(size.x / (windowWidth + 2.1f)), 2, 7);
            for (int i = 0; i < windowCount; i++)
            {
                float x = (i - (windowCount - 1) * 0.5f) * (size.x - 3f) / windowCount;
                Vector3 centre = facade + rotation * new Vector3(x, 0f, 0f);
                trim.AddBox(centre, new Vector3(windowWidth + 0.42f, windowHeight + 0.42f, 0.22f), rotation);
                ice.AddBox(centre + rotation * Vector3.forward * 0.13f,
                    new Vector3(windowWidth, windowHeight, 0.08f), rotation);
                trim.AddBox(centre + rotation * new Vector3(0f, 0f, -0.08f),
                    new Vector3(0.12f, windowHeight, 0.08f), rotation);
                trim.AddBox(centre + rotation * new Vector3(0f, 0f, -0.08f),
                    new Vector3(windowWidth, 0.12f, 0.08f), rotation);
            }

            // A readable front entrance: recessed dark surround, timber door and a projecting hood.
            Vector3 entrance = ground + rotation * new Vector3(size.x * 0.28f, size.y * 0.28f, -size.z * 0.5f - 0.24f);
            float doorHeight = Mathf.Clamp(size.y * 0.38f, 2.4f, 4.2f);
            trim.AddBox(entrance, new Vector3(2.8f, doorHeight + 0.5f, 0.36f), rotation);
            trim.AddBox(entrance + rotation * Vector3.forward * 0.22f,
                new Vector3(2.25f, doorHeight, 0.16f), rotation);
            trim.AddBox(entrance + rotation * new Vector3(0f, doorHeight * 0.5f + 0.56f, 0.38f),
                new Vector3(3.7f, 0.18f, 1.15f), rotation);
            ice.AddBox(entrance + rotation * new Vector3(0.72f, 0.02f, 0.32f),
                new Vector3(0.12f, 0.12f, 0.12f), rotation);

            // A covered entry gives the front door depth and a sheltered place to queue.
            float canopyY = size.y * 0.28f + doorHeight * 0.55f + 0.45f;
            float canopyZ = -size.z * 0.5f - 1.15f;
            Vector3 canopy = ground + rotation * new Vector3(size.x * 0.28f, canopyY, canopyZ);
            trim.AddBox(canopy, new Vector3(4.8f, 0.22f, 2.1f), rotation);
            snow.AddBox(canopy + Vector3.up * 0.18f,
                new Vector3(5.1f, 0.16f, 2.3f), rotation);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 post = ground + rotation * new Vector3(size.x * 0.28f + side * 2.15f, canopyY * 0.5f, canopyZ - 0.05f);
                trim.AddBox(post, new Vector3(0.18f, canopyY, 0.18f), rotation);
            }

            // Three shallow, snow-capped steps connect the entrance to the plaza.
            for (int step = 0; step < 3; step++)
            {
                float rise = 0.18f + step * 0.2f;
                float forward = -size.z * 0.5f - 0.55f - step * 0.42f;
                Vector3 stepCentre = ground + rotation * new Vector3(size.x * 0.28f, rise, forward);
                trim.AddBox(stepCentre, new Vector3(4.1f, 0.36f, 0.72f), rotation);
                snow.AddBox(stepCentre + Vector3.up * 0.22f,
                    new Vector3(4.25f, 0.08f, 0.76f), rotation);
            }

            // Wall lanterns flank the door; icy glass catches the resort's night lighting.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 lantern = ground + rotation * new Vector3(size.x * 0.28f + side * 1.9f,
                    size.y * 0.28f + doorHeight * 0.58f, -size.z * 0.5f - 0.48f);
                trim.AddBox(lantern, new Vector3(0.46f, 0.78f, 0.24f), rotation);
                ice.AddBox(lantern + rotation * Vector3.forward * 0.15f,
                    new Vector3(0.26f, 0.48f, 0.12f), rotation);
                trim.AddBox(lantern + rotation * new Vector3(0f, 0.47f, 0f),
                    new Vector3(0.72f, 0.12f, 0.38f), rotation);
            }

            // Balcony across the sunny face on anything tall enough to have a first floor.
            if (size.y > 9f)
            {
                Vector3 deck = ground + rotation * new Vector3(0f, size.y * 0.62f, -size.z * 0.5f - 1.2f);
                trim.AddBox(deck, new Vector3(size.x * 0.72f, 0.22f, 2.4f), rotation);
                for (int i = 0; i < 8; i++)
                {
                    float t = (i / 7f - 0.5f) * size.x * 0.7f;
                    Vector3 post = deck + rotation * new Vector3(t, 0.5f, -1.05f);
                    trim.AddBox(post, new Vector3(0.12f, 1f, 0.12f), rotation);
                }
                trim.AddBox(deck + rotation * new Vector3(0f, 1f, -1.05f), new Vector3(size.x * 0.72f, 0.12f, 0.12f), rotation);
                // Snow on the balcony rail.
                snow.AddBox(deck + rotation * new Vector3(0f, 1.12f, -1.05f), new Vector3(size.x * 0.72f, 0.12f, 0.2f), rotation);
            }

            // Drifts banked against the walls, which is what snow does to a building.
            for (int i = 0; i < 5; i++)
            {
                float t = (i / 4f - 0.5f);
                Vector3 position = ground + rotation * new Vector3(t * size.x * 0.9f, 0f, -size.z * 0.52f - 1.1f);
                snow.AddCone(position, 1.9f, 1.1f, 6);
                Vector3 back = ground + rotation * new Vector3(t * size.x * 0.85f, 0f, size.z * 0.52f + 1.2f);
                snow.AddCone(back, 2.2f, 1.4f, 6);
            }
        }
    }
}
