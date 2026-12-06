using System.Collections.Generic;
using AlpineResort.Game;
using AlpineResort.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace AlpineResort.Graphics
{
    /// <summary>
    /// The small moving things that make a still frame feel alive: wood smoke off the lodge chimney,
    /// exhaust off the parked groomer, snow drifting across the ground, wind stripping the ridges,
    /// steam off the hot tub and a flock of birds working the valley.
    /// </summary>
    public sealed class DetailFx : MonoBehaviour
    {
        private ParticleSystem _chimneySmoke;
        private ParticleSystem _exhaust;
        private ParticleSystem _blizzard;
        private ParticleSystem _spindrift;
        private ParticleSystem _steam;
        private GameObject _birds;
        private Transform _birdRoot;
        private float _birdPhase;
        private float _windStrength = 1f;
        private float _snowIntensity = 1f;
        private Material _smokeMaterial;
        private Material _snowMaterial;

        public void Build()
        {
            _smokeMaterial = ParticleMaterial("smoke", new Color(0.82f, 0.84f, 0.88f, 0.32f), GraphicsKit.Glow(64, 0.02f, 2.2f));
            _snowMaterial = ParticleMaterial("snow pfx", new Color(1f, 1f, 1f, 0.5f), GraphicsKit.Flake(32));

            _chimneySmoke = MakeSmoke("Lodge chimney smoke", new Vector3(2f, 0f, 462f), 15.5f, 0.55f);
            _exhaust = MakeSmoke("Snowcat exhaust", new Vector3(-96f, 0f, 500f), 3.2f, 0.16f);
            _steam = MakeSmoke("Hot tub steam", new Vector3(-204f, 0f, 506f), 3.4f, 0.3f);

            _blizzard = MakeGroundBlizzard();
            _spindrift = MakeSpindrift();
            BuildBirds();
            SetWeather(WeatherKind.Flurries, 0.4f, false);
        }

        private static Material ParticleMaterial(string key, Color tint, Texture2D texture)
        {
            return GraphicsKit.Transparent(texture, tint, false, key);
        }

        private ParticleSystem MakeSmoke(string name, Vector3 groundPosition, float height, float rate)
        {
            groundPosition.y = AlpineTerrain.SampleHeight(groundPosition.x, groundPosition.z) + height;
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = groundPosition;

            ParticleSystem system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 8.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.4f, 5.2f);
            main.maxParticles = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.012f;
            main.startColor = new Color(1f, 1f, 1f, 0.7f);

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate * 18f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.35f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystem.ColorOverLifetimeModule colour = system.colorOverLifetime;
            colour.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.9f, 0.92f, 0.96f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colour.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            AnimationCurve curve = new AnimationCurve();
            curve.AddKey(0f, 0.35f);
            curve.AddKey(1f, 1.6f);
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);

            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.material = _smokeMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return system;
        }

        private ParticleSystem MakeGroundBlizzard()
        {
            GameObject go = new GameObject("Ground blizzard");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 40f, 100f);

            ParticleSystem system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            main.maxParticles = 1400;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.01f;
            main.startColor = new Color(1f, 1f, 1f, 0.55f);

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 120f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1800f, 90f, 1800f);

            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-14f, -6f);
            velocity.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);

            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.material = _snowMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        /// <summary>Snow torn off the ridge lines by the wind, visible from the management camera.</summary>
        private ParticleSystem MakeSpindrift()
        {
            GameObject go = new GameObject("Ridge spindrift");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(60f, AlpineTerrain.SampleHeight(60f, -360f) + 20f, -360f);

            ParticleSystem system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(10f, 26f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 5.5f);
            main.maxParticles = 500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(1f, 1f, 1f, 0.16f);

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 40f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(420f, 24f, 160f);

            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-26f, -12f);
            velocity.y = new ParticleSystem.MinMaxCurve(-2f, 3f);

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.3f, 1f, 1.4f));

            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.material = _smokeMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private void BuildBirds()
        {
            _birds = new GameObject("Birds");
            _birds.transform.SetParent(transform, false);
            _birdRoot = _birds.transform;
            MeshBuilder builder = new MeshBuilder();
            // Two swept wings per bird, drawn as thin triangles.
            builder.AddTriangle(new Vector3(0f, 0f, 0f), new Vector3(-1.2f, 0.18f, 0.3f), new Vector3(-0.2f, 0f, 0.1f), Vector3.up, Vector2.zero, Vector2.one, Vector2.one);
            builder.AddTriangle(new Vector3(0f, 0f, 0f), new Vector3(0.2f, 0f, 0.1f), new Vector3(1.2f, 0.18f, 0.3f), Vector3.up, Vector2.zero, Vector2.one, Vector2.one);
            Mesh mesh = builder.ToMesh("Bird");
            Material material = GraphicsKit.Pbr(null, null, new Color(0.1f, 0.11f, 0.13f), 0.1f, 0f, Vector2.one, "bird");
            for (int i = 0; i < 9; i++)
            {
                GameObject bird = MeshKit.Create("Bird", mesh, material, _birdRoot);
                bird.transform.localScale = Vector3.one * 1.5f;
                MeshRenderer renderer = bird.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                bird.AddComponent<BirdFlight>().Phase = i / 9f;
            }
            _birds.SetActive(false);
        }

        /// <summary>Weather drives the particles: a storm fills the air, a clear day has almost none.</summary>
        public void SetWeather(WeatherKind weather, float day, bool snowmaking)
        {
            float drift = 0.15f;
            float spindrift = 0.1f;
            switch (weather)
            {
                case WeatherKind.Storm:
                    drift = 1f;
                    spindrift = 1f;
                    break;
                case WeatherKind.PowderDump:
                    drift = 0.7f;
                    spindrift = 0.6f;
                    break;
                case WeatherKind.Flurries:
                    drift = 0.35f;
                    spindrift = 0.3f;
                    break;
                case WeatherKind.Overcast:
                    drift = 0.2f;
                    spindrift = 0.25f;
                    break;
                case WeatherKind.WarmSpell:
                    drift = 0.1f;
                    spindrift = 0.05f;
                    break;
                case WeatherKind.Clear:
                    drift = 0.12f;
                    spindrift = 0.18f;
                    break;
            }
            _snowIntensity = drift;
            _windStrength = drift;

            if (_blizzard != null)
            {
                ParticleSystem.EmissionModule emission = _blizzard.emission;
                emission.rateOverTime = Mathf.Lerp(60f, 1400f, drift);
            }
            if (_spindrift != null)
            {
                ParticleSystem.EmissionModule emission = _spindrift.emission;
                emission.rateOverTime = Mathf.Lerp(6f, 90f, spindrift);
            }
            if (_birds != null)
                _birds.SetActive(day > 0.55f && weather != WeatherKind.Storm);
            if (_steam != null)
                _steam.gameObject.SetActive(snowmaking || weather == WeatherKind.WarmSpell);
        }

        private void Update()
        {
            // Birds work a slow circle over the valley and flap a little as they go.
            if (_birds != null && _birds.activeSelf)
            {
                _birdPhase += Time.unscaledDeltaTime * 0.12f;
                float radius = 260f;
                Vector3 centre = new Vector3(40f, 210f, 120f);
                _birdRoot.position = centre;
                _birdRoot.rotation = Quaternion.Euler(0f, _birdPhase * 60f, 0f);
                for (int i = 0; i < _birdRoot.childCount; i++)
                {
                    Transform bird = _birdRoot.GetChild(i);
                    float angle = (float)i / _birdRoot.childCount * Mathf.PI * 2f;
                    float bob = Mathf.Sin(_birdPhase * 6f + i) * 4f;
                    bird.localPosition = new Vector3(Mathf.Cos(angle) * radius, bob + Mathf.Sin(angle * 2f) * 18f, Mathf.Sin(angle) * radius);
                    bird.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, Mathf.Sin(_birdPhase * 9f + i) * 14f);
                }
            }

            // Ground drift winds pick up and drop off rather than holding constant.
            if (_blizzard != null)
            {
                ParticleSystem.VelocityOverLifetimeModule velocity = _blizzard.velocityOverLifetime;
                float gust = 1f + Mathf.Sin(Time.unscaledTime * 0.7f) * 0.35f + Mathf.Sin(Time.unscaledTime * 2.3f) * 0.15f;
                velocity.x = new ParticleSystem.MinMaxCurve(-(10f + _windStrength * 16f) * gust, -6f * gust);
            }
        }
    }

    /// <summary>Circling flight for a single bird, so the flock does not look like one rigid object.</summary>
    public sealed class BirdFlight : MonoBehaviour
    {
        public float Phase;
    }
}
