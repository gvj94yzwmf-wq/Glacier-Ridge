using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AlpineResort.Game
{
    /// <summary>You, on skis. Press F from the resort view to drop in on a run.</summary>
    public sealed class SkiPlayer : MonoBehaviour
    {
        private const float BodyClearanceM = 0.6f;
        private const float TrackClearanceM = 0.15f;

        public bool Active;
        public bool Finished;
        public float SpeedKmh;
        public float TopSpeedKmh;
        public float Vertical;
        public float ElapsedSeconds;
        public int GatesPassed;
        public int GatesTotal;
        public string Result = "";
        public event Action RunCompleted;

        private Camera _camera;
        private Transform _body;
        private SkiTracks _tracks;
        private float _surfaceTimer;
        private List<Vector3> _path;
        private Vector3 _position;
        private Vector3 _bottom;
        private float _speed;
        private float _yaw;
        private float _verticalVelocity;
        private bool _grounded = true;
        private float _startHeight;
        private float _finishTimer;
        private readonly List<Vector3> _gatePoints = new List<Vector3>(3);
        private readonly List<Vector3> _gateTangents = new List<Vector3>(3);
        private readonly List<bool> _gatePassed = new List<bool>(3);
        private readonly List<GameObject> _gateVisuals = new List<GameObject>(3);
        private Transform _gateRoot;

        public void Initialize(Camera camera)
        {
            _camera = camera;
            _body = BuildBody().transform;
            _body.SetParent(transform, false);
            _body.gameObject.SetActive(false);

            // Keep both trail centres 0.15 m above the snow in the same vertical units
            // as the body, so uneven terrain cannot hide them on any profile.
            _tracks = SkiTracks.Attach(_body.gameObject,
                (TrackClearanceM - BodyClearanceM) / CurrentVerticalWorldToMeters);
        }

        private GameObject BuildBody()
        {
            MeshBuilder builder = new MeshBuilder();
            builder.AddBox(new Vector3(-0.22f, 0.04f, 0.15f), new Vector3(0.12f, 0.05f, 1.8f));
            builder.AddBox(new Vector3(0.22f, 0.04f, 0.15f), new Vector3(0.12f, 0.05f, 1.8f));
            builder.AddBox(new Vector3(-0.22f, 0.12f, -0.02f), new Vector3(0.18f, 0.08f, 0.24f));
            builder.AddBox(new Vector3(0.22f, 0.12f, -0.02f), new Vector3(0.18f, 0.08f, 0.24f));
            builder.AddBox(new Vector3(-0.22f, 0.31f, 0.02f), new Vector3(0.24f, 0.38f, 0.34f));
            builder.AddBox(new Vector3(0.22f, 0.31f, 0.02f), new Vector3(0.24f, 0.38f, 0.34f));
            builder.AddBox(new Vector3(0f, 0.75f, 0.05f), new Vector3(0.55f, 1.05f, 0.44f));
            builder.AddBox(new Vector3(-0.38f, 0.85f, 0.16f), new Vector3(0.16f, 0.72f, 0.16f));
            builder.AddBox(new Vector3(0.38f, 0.85f, 0.16f), new Vector3(0.16f, 0.72f, 0.16f));
            builder.AddBox(new Vector3(-0.46f, 0.48f, 0.38f), new Vector3(0.14f, 0.14f, 0.14f));
            builder.AddBox(new Vector3(0.46f, 0.48f, 0.38f), new Vector3(0.14f, 0.14f, 0.14f));
            builder.AddCylinder(new Vector3(-0.48f, 0.45f, 0.48f), 0.018f, 1.15f, 8);
            builder.AddCylinder(new Vector3(0.48f, 0.45f, 0.48f), 0.018f, 1.15f, 8);
            builder.AddCylinder(new Vector3(0f, 1.5f, 0.02f), 0.28f, 0.34f, 16);
            builder.AddBox(new Vector3(0f, 1.5f, -0.24f), new Vector3(0.38f, 0.12f, 0.035f));
            builder.AddBox(new Vector3(0f, 0.95f, 0.36f), new Vector3(0.36f, 0.46f, 0.16f));
            // Bright jacket so you can find yourself.
            GameObject body = MeshKit.Create("Player skier", builder.ToMesh("Player skier", 30000),
                MeshKit.Lit(new Color(0.98f, 0.75f, 0.1f), 0.3f), null);
            body.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return body;
        }

        public void Launch(List<Vector3> path, Vector3 bottom)
        {
            if (path == null || path.Count < 2)
                return;
            _path = path;
            _bottom = bottom;
            // Drop in just below the top terminal: the third-person camera sits 13 units
            // behind the skier and would otherwise look straight through the station.
            const float cameraClearance = 22f;
            int startIndex = 0;
            float cleared = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                cleared += new Vector2(path[i].x - path[i - 1].x, path[i].z - path[i - 1].z).magnitude;
                startIndex = i;
                if (cleared >= cameraClearance)
                    break;
            }
            if (startIndex >= path.Count - 1)
                startIndex = 0;
            _position = path[startIndex] + Vector3.up * 0.6f;
            Vector3 startDirection = path[Mathf.Min(startIndex + 1, path.Count - 1)] - path[startIndex];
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
            ElapsedSeconds = 0f;
            GatesPassed = 0;
            _gatePoints.Clear();
            _gateTangents.Clear();
            _gatePassed.Clear();
            BuildGates(path);
            for (int g = 0; g < _gatePoints.Count; g++)
                _gatePassed.Add(false);
            GatesTotal = _gatePoints.Count;
            CreateGateVisuals();
            Finished = false;
            Result = "";
            _finishTimer = 0f;
            Active = true;
            _body.gameObject.SetActive(true);
            _body.position = _position;
            _body.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (_tracks != null)
                _tracks.Clear();
            ConfigureTrackSurface();
            SnapCamera();
        }

        public void Stop()
        {
            Active = false;
            Finished = false;
            if (_body != null)
                _body.gameObject.SetActive(false);
            if (_tracks != null)
                _tracks.Clear();
            ClearGateVisuals();
        }

        private void Update()
        {
            if (!Active || _path == null)
                return;

            float delta = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (delta <= 0f)
                return;
            if (!Finished)
                ElapsedSeconds += delta;

            ReadInput(delta);
            Simulate(delta);
            UpdateCamera(delta);

            _surfaceTimer -= delta;
            if (_surfaceTimer <= 0f)
            {
                _surfaceTimer = 0.8f;
                ConfigureTrackSurface();
            }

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
                tuck = Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed;
                brake = Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed;
                jump = Keyboard.current.spaceKey.wasPressedThisFrame;
                restart = Keyboard.current.rKey.wasPressedThisFrame;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            steer = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            tuck = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            jump = Input.GetKeyDown(KeyCode.Space);
            restart = Input.GetKeyDown(KeyCode.R);
#endif

            _tuck = tuck;
            _brake = brake;

            if (restart)
            {
                Launch(_path, _bottom);
                return;
            }

            float turnRate = Mathf.Lerp(120f, 62f, Mathf.Clamp01(_speed / 45f));
            _yaw += steer * turnRate * delta;

            if (jump && _grounded)
            {
                _verticalVelocity = 6.4f / CurrentVerticalWorldToMeters;
                _grounded = false;
            }
        }

        private bool _tuck;
        private bool _brake;

        private void Simulate(float delta)
        {
            float worldToMeters = CurrentWorldToMeters;
            float verticalToMeters = CurrentVerticalWorldToMeters;
            Vector3 normal = AlpineTerrain.SampleNormal(_position.x, _position.z);
            float slopeDegrees = Vector3.Angle(normal, Vector3.up);
            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, normal);
            downhill.y = 0f;
            if (downhill.sqrMagnitude > 0.0001f)
                downhill.Normalize();

            Vector3 forward = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            float alignment = Vector3.Dot(downhill, forward);

            float gravityAccel = (9.81f / worldToMeters) * Mathf.Sin(slopeDegrees * Mathf.Deg2Rad) * alignment * 1.35f;
            if (slopeDegrees < 1.5f)
                gravityAccel = 0f;

            _speed += gravityAccel * delta;

            // Skating on flat ground, paddling forward.
            if (slopeDegrees < 4f && !_brake)
                _speed += (5.5f / worldToMeters) * delta;
            if (_tuck)
                _speed += (2.4f / worldToMeters) * delta;
            if (_brake)
                _speed -= (22f / worldToMeters) * delta;

            float drag = 0.0019f * (1f + (1f - alignment) * 0.9f);
            _speed -= drag * _speed * _speed * delta;
            _speed = Mathf.Clamp(_speed, 0f, 62f);

            Vector3 horizontal = forward * (_speed * delta / worldToMeters);
            _position += horizontal;

            float half = AlpineTerrain.Size * 0.5f - 12f;
            _position.x = Mathf.Clamp(_position.x, -half, half);
            _position.z = Mathf.Clamp(_position.z, -half, half);

            float terrainHeight = AlpineTerrain.SampleHeight(_position.x, _position.z)
                + BodyClearanceM / verticalToMeters;
            if (_grounded)
            {
                _position.y = Mathf.Lerp(_position.y, terrainHeight, 1f - Mathf.Exp(-25f * delta));
                if (_speed > 0.2f && _position.y > terrainHeight + 0.35f)
                    _grounded = false;
            }
            else
            {
                _verticalVelocity -= (9.81f / verticalToMeters) * delta;
                _position.y += _verticalVelocity * delta;
                if (_position.y <= terrainHeight)
                {
                    _position.y = terrainHeight;
                    _verticalVelocity = 0f;
                    _grounded = true;
                    _speed *= 0.94f;
                }
            }

            // Lean into the turn for a bit of life.
            float pitch = _grounded ? Mathf.Clamp(-slopeDegrees * 0.35f, -18f, 8f) : 6f;
            _body.position = _position;
            _body.rotation = Quaternion.Slerp(_body.rotation,
                Quaternion.Euler(pitch, _yaw, 0f), 1f - Mathf.Exp(-14f * delta));

            SpeedKmh = _speed * 3.6f;
            Vertical = Mathf.Max(0f, _startHeight - _position.y) * verticalToMeters;
            if (SpeedKmh > TopSpeedKmh)
                TopSpeedKmh = SpeedKmh;

            if (!Finished && _gatePoints.Count > 0)
            {
                for (int g = 0; g < _gatePoints.Count; g++)
                {
                    if (_gatePassed[g])
                        continue;
                    float gx = _gatePoints[g].x - _position.x;
                    float gz = _gatePoints[g].z - _position.z;
                    if (gx * gx + gz * gz < 18f * 18f)
                    {
                        _gatePassed[g] = true;
                        GatesPassed++;
                        if (g < _gateVisuals.Count && _gateVisuals[g] != null)
                            _gateVisuals[g].SetActive(false);
                    }
                }
            }

            if (!Finished && Vertical > 15f)
            {
                float dx = _bottom.x - _position.x;
                float dz = _bottom.z - _position.z;
                if (dx * dx + dz * dz < 55f * 55f)
                    Finish();
            }
        }

        private void BuildGates(List<Vector3> path)
        {
            if (path == null || path.Count < 2)
                return;
            float total = 0f;
            for (int i = 1; i < path.Count; i++)
                total += new Vector2(path[i].x - path[i - 1].x, path[i].z - path[i - 1].z).magnitude;
            if (total < 10f)
                return;
            float[] fractions = { 0.30f, 0.55f, 0.80f };
            int gate = 0;
            float walked = 0f;
            for (int i = 1; i < path.Count && gate < fractions.Length; i++)
            {
                float segment = new Vector2(path[i].x - path[i - 1].x, path[i].z - path[i - 1].z).magnitude;
                while (gate < fractions.Length && walked + segment >= total * fractions[gate] && segment > 0.0001f)
                {
                    float t = Mathf.Clamp01((total * fractions[gate] - walked) / segment);
                    Vector3 point = Vector3.Lerp(path[i - 1], path[i], t);
                    point.y = AlpineTerrain.SampleHeight(point.x, point.z);
                    _gatePoints.Add(point);
                    Vector3 tangent = path[i] - path[i - 1];
                    tangent.y = 0f;
                    _gateTangents.Add(tangent.sqrMagnitude > 0.0001f ? tangent.normalized : Vector3.forward);
                    gate++;
                }
                walked += segment;
            }
        }

        private void CreateGateVisuals()
        {
            ClearGateVisuals();
            if (_gatePoints.Count == 0)
                return;
            GameObject root = new GameObject("Ski gates");
            _gateRoot = root.transform;
            Material postMaterial = MeshKit.Lit(new Color(0.96f, 0.46f, 0.12f), 0.25f);
            for (int g = 0; g < _gatePoints.Count; g++)
            {
                Vector3 point = _gatePoints[g];
                Vector3 tangent = _gateTangents[g];
                Vector3 across = new Vector3(-tangent.z, 0f, tangent.x);
                GameObject gate = new GameObject("Ski gate " + (g + 1));
                gate.transform.SetParent(root.transform, false);
                gate.transform.position = point;
                MeshBuilder builder = new MeshBuilder();
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 local = across * (side * 6.5f);
                    local.y = AlpineTerrain.SampleHeight(point.x + local.x, point.z + local.z) - point.y;
                    builder.AddCylinder(local, 0.16f, 2.8f, 8);
                }
                builder.AddBox(new Vector3(0f, 2.7f, 0f), new Vector3(13f, 0.26f, 0.26f),
                    Quaternion.FromToRotation(Vector3.right, across));
                MeshKit.Create("Gate frame", builder.ToMesh("Ski gate", 5000), postMaterial, gate.transform);
                _gateVisuals.Add(gate);
            }
        }

        private void ClearGateVisuals()
        {
            if (_gateRoot != null)
                Destroy(_gateRoot.gameObject);
            _gateRoot = null;
            _gateVisuals.Clear();
        }

        private void ConfigureTrackSurface()
        {
            if (_tracks == null || ResortGame.Instance == null || ResortGame.Instance.Visuals == null)
                return;
            _tracks.Configure(ResortGame.Instance.Visuals.SurfaceAt(_position.x, _position.z));
        }

        private static float CurrentWorldToMeters
        {
            get { return AlpineTerrain.HorizontalWorldToMeters; }
        }

        private static float CurrentVerticalWorldToMeters
        {
            get { return AlpineTerrain.VerticalWorldToMeters; }
        }

        private void Finish()
        {
            Finished = true;
            Result = "Run complete: " + Mathf.RoundToInt(Vertical) + " m vertical, top speed " +
                     Mathf.RoundToInt(TopSpeedKmh) + " km/h, time " +
                     AlpineResort.Sim.ResortSim.FormatSkiTime(ElapsedSeconds) +
                     (GatesTotal > 0 ? ", gates " + GatesPassed + "/" + GatesTotal : "") + ".";
        }

        private void SnapCamera()
        {
            if (_camera == null)
                return;
            Quaternion yawRotation = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 desired = _body.position - yawRotation * Vector3.forward * 13f + Vector3.up * 5.5f;
            float ground = AlpineTerrain.SampleHeight(desired.x, desired.z);
            if (desired.y < ground + 2.5f)
                desired.y = ground + 2.5f;
            _camera.transform.position = desired;
            Vector3 lookAt = _body.position + yawRotation * Vector3.forward * 12f + Vector3.up * 1.4f;
            _camera.transform.rotation = Quaternion.LookRotation(lookAt - desired, Vector3.up);
        }

        private void UpdateCamera(float delta)
        {
            if (_camera == null)
                return;
            Quaternion yawRotation = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 desired = _body.position - yawRotation * Vector3.forward * 13f + Vector3.up * 5.5f;
            float ground = AlpineTerrain.SampleHeight(desired.x, desired.z);
            if (desired.y < ground + 2.5f)
                desired.y = ground + 2.5f;
            _camera.transform.position = Vector3.Lerp(_camera.transform.position, desired, 1f - Mathf.Exp(-7f * delta));
            Vector3 lookAt = _body.position + yawRotation * Vector3.forward * 12f + Vector3.up * 1.4f;
            _camera.transform.rotation = Quaternion.Slerp(_camera.transform.rotation,
                Quaternion.LookRotation(lookAt - _camera.transform.position, Vector3.up),
                1f - Mathf.Exp(-8f * delta));
        }
    }
}
