using System;
using System.Collections.Generic;
using AlpineResort.Graphics;
using AlpineResort.Sim;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AlpineResort.Game
{
    /// <summary>You, on skis. Press F from the resort view to drop in on a run.</summary>
    public sealed class SkiPlayer : MonoBehaviour
    {
        public bool Active;
        public bool Finished;
        public float SpeedKmh;
        public float TopSpeedKmh;
        public float Vertical;
        public float Elapsed;
        public int RunId = -1;
        public int TrickScore;
        public int BestTrickScore;
        public int ComboScore;
        public int ComboCount;
        public float Airtime;
        public string TrickStatus = "";
        public string Result = "";
        public event Action RunCompleted;

        private Camera _camera;
        private Transform _body;
        private TrailRenderer _trail;
        private ParticleSystem _spray;
        private List<Vector3> _path;
        private Vector3 _position;
        private Vector3 _bottom;
        private float _speed;
        private float _yaw;
        private float _verticalVelocity;
        private bool _grounded = true;
        private float _startHeight;
        private float _finishTimer;
        private float _airtime;
        private float _spinDegrees;
        private float _lastAirYaw;
        private bool _landedCleanly;

        public void Initialize(Camera camera)
        {
            _camera = camera;
            _body = BuildBody().transform;
            _body.SetParent(transform, false);
            _body.gameObject.SetActive(false);

            GameObject trailObject = new GameObject("Trail");
            trailObject.transform.SetParent(_body, false);
            _trail = trailObject.AddComponent<TrailRenderer>();
            _trail.time = 1.6f;
            _trail.startWidth = 0.55f;
            _trail.endWidth = 0.05f;
            _trail.material = GraphicsKit.Transparent(GraphicsKit.Glow(32, 0.55f, 1.5f), new Color(0.95f, 0.98f, 1f, 0.5f), false, "player trail");
            _trail.numCapVertices = 2;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            BuildSpray();
        }

        /// <summary>Powder thrown off the edges: the single biggest thing missing from ski mode.</summary>
        private void BuildSpray()
        {
            GameObject sprayObject = new GameObject("Snow spray");
            sprayObject.transform.SetParent(_body, false);
            sprayObject.transform.localPosition = new Vector3(0f, 0.12f, -0.4f);
            _spray = sprayObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = _spray.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.85f);
            main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.55f;
            main.startColor = new Color(1f, 1f, 1f, 0.6f);

            ParticleSystem.EmissionModule emission = _spray.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = _spray.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.3f;
            shape.angle = 26f;
            shape.rotation = new Vector3(112f, 0f, 0f);

            ParticleSystemRenderer renderer = _spray.GetComponent<ParticleSystemRenderer>();
            renderer.material = GraphicsKit.Transparent(GraphicsKit.Glow(32, 0.5f, 1.6f), new Color(1f, 1f, 1f, 0.75f), false, "ski spray");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public float SpeedNormalized
        {
            get { return Mathf.Clamp01(SpeedKmh / 110f); }
        }

        private GameObject BuildBody()
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddBox(new Vector3(-0.22f, 0.04f, 0.15f), new Vector3(0.12f, 0.05f, 1.8f));
            builder.AddBox(new Vector3(0.22f, 0.04f, 0.15f), new Vector3(0.12f, 0.05f, 1.8f));
            builder.AddBox(new Vector3(0f, 0.75f, 0.05f), new Vector3(0.55f, 1.05f, 0.44f));
            builder.AddBox(new Vector3(-0.38f, 0.85f, 0.16f), new Vector3(0.16f, 0.72f, 0.16f));
            builder.AddBox(new Vector3(0.38f, 0.85f, 0.16f), new Vector3(0.16f, 0.72f, 0.16f));
            builder.AddBox(new Vector3(0f, 1.5f, 0.02f), new Vector3(0.44f, 0.42f, 0.46f));
            // Bright jacket so you can find yourself.
            GameObject body = MeshKit.Create("Player skier", builder.ToMesh("Player skier"),
                MeshKit.Lit(new Color(0.98f, 0.75f, 0.1f), 0.3f), null);
            body.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return body;
        }

        public void Launch(List<Vector3> path, Vector3 bottom, int runId = -1)
        {
            if (path == null || path.Count < 2)
                return;
            _path = path;
            _bottom = bottom;
            RunId = runId;
            Elapsed = 0f;
            _position = path[0] + Vector3.up * 0.6f;
            Vector3 startDirection = path[1] - path[0];
            startDirection.y = 0f;
            _yaw = startDirection.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(startDirection.normalized, Vector3.up).eulerAngles.y
                : 0f;
            _speed = 8f;
            _verticalVelocity = 0f;
            _grounded = true;
            _startHeight = _position.y;
            TopSpeedKmh = 0f;
            Vertical = 0f;
            SpeedKmh = 0f;
            TrickScore = 0;
            BestTrickScore = 0;
            ComboScore = 0;
            ComboCount = 0;
            Airtime = 0f;
            TrickStatus = SkiKicker.Count > 0
                ? "Find a kicker and spin in the air"
                : "Space to jump, then spin in the air";
            _airtime = 0f;
            _spinDegrees = 0f;
            _lastAirYaw = _yaw;
            _landedCleanly = false;
            Finished = false;
            Result = "";
            _finishTimer = 0f;
            Active = true;
            _body.gameObject.SetActive(true);
            _body.position = _position;
            _body.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _trail.Clear();
        }

        public void Stop()
        {
            Active = false;
            Finished = false;
            if (_body != null)
                _body.gameObject.SetActive(false);
            if (_trail != null)
                _trail.Clear();
            _airtime = 0f;
            _spinDegrees = 0f;
            _landedCleanly = false;
            ComboScore = 0;
            ComboCount = 0;
        }

        private void Update()
        {
            if (!Active || _path == null)
                return;

            float delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (delta <= 0f)
                return;

            if (!Finished)
                Elapsed += delta;

            ReadInput(delta);
            Simulate(delta);
            UpdateCamera(delta);

            if (Finished)
            {
                _finishTimer += delta;
                if (_finishTimer > 2.5f)
                {
                    string message = Result;
                    Stop();
                    if (RunCompleted != null)
                    {
                        RunCompleted();
                        Result = message;
                    }
                }
            }
        }

        private void ReadInput(float delta)
        {
            float steer = 0f;
            bool tuck = false;
            bool brake = false;
            bool jump = false;
            bool restart = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                steer = (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed ? 1f : 0f)
                    - (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed ? 1f : 0f);
                tuck = Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed ||
                    Keyboard.current.leftShiftKey.isPressed;
                brake = Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed;
                jump = Keyboard.current.spaceKey.wasPressedThisFrame;
                restart = Keyboard.current.rKey.wasPressedThisFrame;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            steer = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            tuck = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.LeftShift);
            brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            jump = Input.GetKeyDown(KeyCode.Space);
            restart = Input.GetKeyDown(KeyCode.R);
#endif

            _tuck = tuck;
            _brake = brake;

            if (restart)
            {
                Launch(_path, _bottom, RunId);
                return;
            }

            float turnRate = Mathf.Lerp(120f, 62f, Mathf.Clamp01(_speed / 45f));
            // Give airborne steering enough authority to complete park spins during a normal jump.
            if (!_grounded)
                turnRate *= 2.7f;
            _yaw += steer * turnRate * delta;
            if (!_grounded)
            {
                _spinDegrees += Mathf.Abs(Mathf.DeltaAngle(_lastAirYaw, _yaw));
                _lastAirYaw = _yaw;
            }

            if (jump && _grounded)
            {
                if (SkiKicker.TryLaunch(_position, Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward, _speed,
                    out float kickerBoost, out string kickerName))
                {
                    _verticalVelocity = kickerBoost;
                    _airtime = 0f;
                    _spinDegrees = 0f;
                    _lastAirYaw = _yaw;
                    _landedCleanly = false;
                    TrickStatus = "Takeoff: " + kickerName;
                }
                else
                {
                    _verticalVelocity = 6.4f;
                    _airtime = 0f;
                    _spinDegrees = 0f;
                    _lastAirYaw = _yaw;
                    _landedCleanly = false;
                    TrickStatus = "Straight air";
                }
                _grounded = false;
            }
        }

        private bool _tuck;
        private bool _brake;

        private void Simulate(float delta)
        {
            Vector3 ground = new Vector3(_position.x, AlpineTerrain.SampleHeight(_position.x, _position.z), _position.z);
            Vector3 normal = AlpineTerrain.SampleNormal(_position.x, _position.z);
            float slopeDegrees = Vector3.Angle(normal, Vector3.up);
            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, normal);
            downhill.y = 0f;
            if (downhill.sqrMagnitude > 0.0001f)
                downhill.Normalize();

            Vector3 forward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            float alignment = Vector3.Dot(downhill, forward);

            float gravityAccel = 9.81f * Mathf.Sin(slopeDegrees * Mathf.Deg2Rad) * alignment * 1.35f;
            if (slopeDegrees < 1.5f)
                gravityAccel = 0f;

            _speed += gravityAccel * delta;

            // Skating on flat ground, paddling forward.
            if (slopeDegrees < 4f && !_brake)
                _speed += 5.5f * delta;
            if (_tuck)
                _speed += 2.4f * delta;
            if (_brake)
                _speed -= 22f * delta;

            float drag = 0.0019f * (1f + (1f - alignment) * 0.9f);
            _speed -= drag * _speed * _speed * delta;
            _speed = Mathf.Clamp(_speed, 0f, 62f);

            Vector3 horizontal = forward * (_speed * delta);
            _position += horizontal;

            float half = AlpineTerrain.Size * 0.5f - 12f;
            _position.x = Mathf.Clamp(_position.x, -half, half);
            _position.z = Mathf.Clamp(_position.z, -half, half);

            float terrainHeight = AlpineTerrain.SampleHeight(_position.x, _position.z) + 0.6f;
            if (_grounded)
            {
                _position.y = Mathf.Lerp(_position.y, terrainHeight, 1f - Mathf.Exp(-25f * delta));
                if (_speed > 0.2f && _position.y > terrainHeight + 0.35f)
                    _grounded = false;
            }
            else
            {
                _airtime += delta;
                Airtime = _airtime;
                _verticalVelocity -= 9.81f * delta;
                _position.y += _verticalVelocity * delta;
                if (_position.y <= terrainHeight)
                {
                    _position.y = terrainHeight;
                    float landingImpact = Mathf.Abs(_verticalVelocity);
                    _verticalVelocity = 0f;
                    _grounded = true;
                    _landedCleanly = EvaluateLanding(_airtime, _spinDegrees, landingImpact, _speed, out string landingText, out int landingPoints);
                    if (landingPoints > 0)
                    {
                        landingPoints = TerrainParkScoring.ApplyComboMultiplier(landingPoints, ComboCount + 1);
                        TrickScore += landingPoints;
                        ComboScore += landingPoints;
                        ComboCount++;
                        BestTrickScore = Mathf.Max(BestTrickScore, ComboScore);
                        TrickStatus = "CLEAN · " + landingText + "  +" + landingPoints + "  |  SCORE " + TrickScore;
                    }
                    else
                    {
                        if (_airtime > 0.12f || _spinDegrees > 90f)
                        {
                            ComboCount = 0;
                            ComboScore = 0;
                            TrickStatus = "BAIL · rough landing - combo lost";
                        }
                        else if (SkiKicker.NearKicker(_position))
                        {
                            TrickStatus = "Kicker ahead - build speed and press Space at the lip";
                        }
                        _landedCleanly = false;
                    }
                    _airtime = 0f;
                    Airtime = 0f;
                    _spinDegrees = 0f;
                    if (_landedCleanly)
                        TrickStatus = "CLEAN · " + landingText + "  |  PARK " + TrickScore;
                    _speed *= landingPoints > 0 ? 0.985f : 0.94f;
                    // A burst of snow on touchdown.
                    if (_spray != null && _speed > 6f)
                        _spray.Emit(Mathf.RoundToInt(Mathf.Clamp(_speed * 3f, 18f, 90f)));
                }
            }

            // Lean into the turn for a bit of life.
            float pitch = _grounded ? Mathf.Clamp(-slopeDegrees * 0.35f, -18f, 8f) : 6f;
            _body.position = _position;
            _body.rotation = Quaternion.Slerp(_body.rotation,
                Quaternion.Euler(pitch, _yaw, 0f), 1f - Mathf.Exp(-14f * delta));

            SpeedKmh = _speed * 3.6f;
            if (_spray != null)
            {
                ParticleSystem.EmissionModule emission = _spray.emission;
                float intensity = _grounded ? Mathf.Clamp01((_speed - 5f) / 26f) : 0f;
                emission.rateOverTime = intensity * 340f;
            }
            Vertical = Mathf.Max(0f, _startHeight - _position.y);
            if (SpeedKmh > TopSpeedKmh)
                TopSpeedKmh = SpeedKmh;

            if (!Finished && Vertical > 15f)
            {
                float dx = _bottom.x - _position.x;
                float dz = _bottom.z - _position.z;
                if (dx * dx + dz * dz < 55f * 55f)
                    Finish();
            }
        }

        public static bool EvaluateLanding(float airtime, float spinDegrees, float impactSpeed,
            float approachSpeed, out string trickName, out int points)
        {
            return TerrainParkScoring.EvaluateLanding(airtime, spinDegrees, impactSpeed,
                approachSpeed, out trickName, out points);
        }

        private void Finish()
        {
            Finished = true;
            Result = "Run complete: " + Mathf.RoundToInt(Vertical) + " m vertical, top speed " +
                     Mathf.RoundToInt(TopSpeedKmh) + " km/h, time " + Elapsed.ToString("0.0") + "s. " +
                     "Park score " + TrickScore + " (best combo " + BestTrickScore + ").";
        }

        private void UpdateCamera(float delta)
        {
            if (_camera == null)
                return;
            Quaternion yawRotation = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 desired = _body.position - yawRotation * Vector3.forward * 13f + Vector3.up * 5.5f;
            // A touch of camera shake that grows with speed, so the run has weight.
            float shake = Mathf.Clamp01(_speed / 50f) * 0.09f;
            desired += new Vector3(
                Mathf.PerlinNoise(Time.unscaledTime * 9f, 0.4f) - 0.5f,
                Mathf.PerlinNoise(0.7f, Time.unscaledTime * 7.5f) - 0.5f,
                0f) * shake;
            float ground = AlpineTerrain.SampleHeight(desired.x, desired.z);
            if (desired.y < ground + 2.5f)
                desired.y = ground + 2.5f;
            _camera.transform.position = Vector3.Lerp(_camera.transform.position, desired, 1f - Mathf.Exp(-7f * delta));
            // A little FOV stretch with speed is what sells the sensation of going fast.
            float targetFov = 55f + Mathf.Clamp01(_speed / 48f) * 13f;
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, targetFov, 1f - Mathf.Exp(-3.5f * delta));
            Vector3 lookAt = _body.position + yawRotation * Vector3.forward * 12f + Vector3.up * 1.4f;
            _camera.transform.rotation = Quaternion.Slerp(_camera.transform.rotation,
                Quaternion.LookRotation(lookAt - _camera.transform.position, Vector3.up),
                1f - Mathf.Exp(-8f * delta));
        }
    }
}
