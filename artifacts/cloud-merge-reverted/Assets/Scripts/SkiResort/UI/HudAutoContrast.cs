using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;

namespace AlpineResort.UI
{
    /// <summary>
    /// Raises the HUD to its high-contrast palette while the camera is looking at sunlit snow, and
    /// lowers it again once the view stops being washed out.
    ///
    /// The score is measured from things the game already knows rather than by reading pixels back
    /// from the GPU: how high the sun is, how much light the weather lets through, how much of the
    /// view ray actually lands on the snowfield, and whether the camera is pointed into the sun. That
    /// keeps it free of a second scene render and of any RenderTexture readback stall.
    ///
    /// Contrast is baked into the widget tree when the HUD is built, so a change rebuilds the canvas.
    /// That is why this debounces instead of following the score: a sustained 0.9 s of glare engages,
    /// 2.5 s of relief releases, and a change is never followed by another for 8 s, so panning across
    /// a sunlit face cannot make the interface flicker and rebuild every frame.
    /// </summary>
    public static class HudAutoContrast
    {
        private const float EngageScore = 0.62f;
        private const float ReleaseScore = 0.42f;
        private const float EngageDwell = 0.9f;
        private const float ReleaseDwell = 2.5f;
        private const float Cooldown = 8f;
        private const float SampleInterval = 0.25f;

        private static float _glareTimer;
        private static float _clearTimer;
        private static float _cooldown;
        private static float _sampleTimer;

        /// <summary>Last measured glare score, 0 to 1. Exposed for the settings row and for tuning.</summary>
        public static float Score { get; private set; }

        /// <summary>The conditions that produced <see cref="Score"/>, for the diagnostic line.</summary>
        public static string Reading { get; private set; } = "idle";

        /// <summary>Forgets the timers. Called when the player turns the feature off or changes style.</summary>
        public static void Reset()
        {
            _glareTimer = 0f;
            _clearTimer = 0f;
            _cooldown = 0f;
            _sampleTimer = 0f;
            Score = 0f;
            Reading = "idle";
        }

        public static void Tick(ResortGame game, float delta)
        {
            if (game == null || delta <= 0f)
                return;

            if (_cooldown > 0f)
                _cooldown -= delta;

            if (!HudStyle.AutoContrast || game.UsesLegacyHud || !game.Ready || game.Sim == null)
            {
                _glareTimer = 0f;
                _clearTimer = 0f;
                return;
            }

            _sampleTimer -= delta;
            if (_sampleTimer <= 0f)
            {
                _sampleTimer = SampleInterval;
                Score = Measure(game);
            }

            if (HudStyle.AutoContrastActive)
            {
                if (Score > ReleaseScore)
                {
                    _clearTimer = 0f;
                    return;
                }

                _clearTimer += delta;
                if (_clearTimer < ReleaseDwell || _cooldown > 0f)
                    return;

                Release(game);
                return;
            }

            if (Score < EngageScore)
            {
                _glareTimer = 0f;
                return;
            }

            _glareTimer += delta;
            if (_glareTimer < EngageDwell || _cooldown > 0f)
                return;

            Engage(game);
        }

        private static void Engage(ResortGame game)
        {
            _glareTimer = 0f;
            _cooldown = Cooldown;
            game.SetHudAutoContrast(true);
        }

        private static void Release(ResortGame game)
        {
            _clearTimer = 0f;
            _cooldown = Cooldown;
            game.SetHudAutoContrast(false);
        }

        /// <summary>0 when the view cannot be washed out, 1 when it is as bright as it gets.</summary>
        private static float Measure(ResortGame game)
        {
            float sun = Daylight(game.Hour) * Transmission(game.Sim.CurrentWeather);
            if (sun <= 0.02f)
            {
                Reading = "night";
                return 0f;
            }

            Camera camera = game.GameCamera;
            if (camera == null)
            {
                Reading = "no camera";
                return 0f;
            }

            float distance = game.Orbit != null ? game.Orbit.Distance : 900f;
            Vector3 forward = camera.transform.forward;
            float snow = SnowCover(camera.transform.position, forward, camera.fieldOfView, distance);
            float glare = Glare(forward);

            // Glare adds a little: looking into a low sun over snow is the worst case of the three.
            float score = Mathf.Clamp01(sun * snow * (1f + 0.18f * glare) / 1.18f);

            Reading = "sun " + sun.ToString("0.00") + ", snow " + snow.ToString("0.00") +
                ", glare " + glare.ToString("0.00");
            return score;
        }

        /// <summary>The same sunrise and sunset curve the lighting uses, so night never triggers it.</summary>
        private static float Daylight(float hour)
        {
            float sunrise = Mathf.Clamp01((hour - 5.6f) / 2.2f);
            float sunset = 1f - Mathf.Clamp01((hour - 17.2f) / 2.4f);
            return Mathf.SmoothStep(0f, 1f, sunrise) * Mathf.SmoothStep(0f, 1f, sunset);
        }

        /// <summary>How much of the sunlight reaches the snow through today's weather.</summary>
        private static float Transmission(WeatherKind weather)
        {
            switch (weather)
            {
                case WeatherKind.Clear: return 1f;
                case WeatherKind.WarmSpell: return 0.92f;
                case WeatherKind.Flurries: return 0.78f;
                case WeatherKind.Overcast: return 0.55f;
                case WeatherKind.PowderDump: return 0.5f;
                case WeatherKind.Rain: return 0.36f;
                default: return 0.3f;
            }
        }

        /// <summary>
        /// How much of the frame is snowfield. The main term is geometric: a camera tilted down by the
        /// pitch angle with a vertical field of view shows exactly <c>0.5 + pitch / fov</c> of its height
        /// below the horizon, and on this map everything below the horizon is snow. Five samples along
        /// the view ray then confirm there is ground out there at all, so a shot over the ridge into
        /// empty sky is discounted even though its geometry says "down".
        /// </summary>
        private static float SnowCover(Vector3 origin, Vector3 forward, float fieldOfView, float distance)
        {
            float pitch = Mathf.Asin(Mathf.Clamp(-forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            float fov = fieldOfView > 1f ? fieldOfView : 55f;
            float belowHorizon = Mathf.Clamp01(0.5f + pitch / fov);

            float reach = Mathf.Clamp(distance * 1.4f, 400f, 4000f);
            bool grounded = false;
            for (int i = 1; i <= 5 && !grounded; i++)
            {
                Vector3 point = origin + forward * (reach * (i / 5f));
                if (point.y <= AlpineTerrain.SampleHeight(point.x, point.z) + 1.5f)
                    grounded = true;
            }

            return grounded ? belowHorizon : belowHorizon * 0.55f;
        }

        /// <summary>How directly the camera looks into the sun, which is when snow flares worst.</summary>
        private static float Glare(Vector3 forward)
        {
            Light sun = RenderSettings.sun;
            if (sun == null)
                return 0f;

            Vector3 toSun = -sun.transform.forward;
            toSun.y = Mathf.Max(toSun.y, 0f);
            return Mathf.Clamp01(Vector3.Dot(forward, toSun));
        }
    }
}
