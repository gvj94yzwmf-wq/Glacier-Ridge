using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AlpineResort.Game
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        public Camera Camera;
        public Vector3 Target = new Vector3(0f, 70f, -60f);
        public float Yaw = 186f;
        public float Pitch = 26f;
        public float Distance = 330f;
        public bool InputEnabled = true;
        public bool PanEnabled = true;
        public bool CinematicOrbit;
        public float CinematicOrbitDegreesPerSecond = 2.5f;
        /// <summary>Closest the camera may get to its target. Low enough to inspect a lift station.</summary>
        public float MinDistance = 45f;
        /// <summary>Furthest the camera may pull back - the whole valley from above the ridge.</summary>
        public float MaxDistance = 2600f;
        /// <summary>Fraction of the distance changed per wheel notch: 0.22 is about 20% closer.</summary>
        public float ZoomStep = 0.22f;
        /// <summary>Shifts the framing sideways so the resort clears the management panel. 0 centres it.</summary>
        public float ScreenShift = 0.3f;

        private Vector3 _targetVelocity;
        private float _distanceTarget;

        private void Awake()
        {
            if (Camera == null)
                Camera = GetComponent<Camera>();
            _distanceTarget = Distance;
        }

        public void Snap()
        {
            _targetVelocity = Vector3.zero;
            _distanceTarget = Distance;
            Apply(1f);
        }

        private void Update()
        {
            if (Camera == null)
                return;

            float delta = Time.unscaledDeltaTime;
            Vector2 pointer = Vector2.zero;
            float scroll = 0f;
            bool orbit = false;
            bool pan = false;
            Vector2 movement = Vector2.zero;
            float speedBoost = 1f;
            float turn = 0f;
            float zoomKeys = 0f;
            bool resetView = false;

#if ENABLE_INPUT_SYSTEM
            if (InputEnabled)
            {
                if (Mouse.current != null)
                {
                    pointer = Mouse.current.delta.ReadValue();
                    // A wheel notch reports 120 units in the Input System; convert to notches so the
                    // zoom step is the same on a wheel and a trackpad.
                    scroll = Mouse.current.scroll.ReadValue().y / 120f;
                    orbit = Mouse.current.rightButton.isPressed;
                    pan = Mouse.current.leftButton.isPressed || Mouse.current.middleButton.isPressed;
                }
                if (Keyboard.current != null)
                {
                    movement.x = (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed ? 1f : 0f)
                        - (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed ? 1f : 0f);
                    movement.y = (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed ? 1f : 0f)
                        - (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed ? 1f : 0f);
                    speedBoost = Keyboard.current.leftShiftKey.isPressed ? 3.2f : 1f;
                    turn = (Keyboard.current.eKey.isPressed ? 1f : 0f) - (Keyboard.current.qKey.isPressed ? 1f : 0f);
                    if (Keyboard.current.equalsKey.isPressed || Keyboard.current.numpadPlusKey.isPressed ||
                        Keyboard.current.pageUpKey.isPressed)
                        zoomKeys += 1f;
                    if (Keyboard.current.minusKey.isPressed || Keyboard.current.numpadMinusKey.isPressed ||
                        Keyboard.current.pageDownKey.isPressed)
                        zoomKeys -= 1f;
                    resetView = Keyboard.current.rKey.wasPressedThisFrame;
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (InputEnabled)
            {
                pointer = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 22f;
                // The legacy wheel axis reads 0.1 per notch, so this also lands on notches.
                scroll = Input.GetAxisRaw("Mouse ScrollWheel") * 10f;
                orbit = Input.GetMouseButton(1);
                pan = Input.GetMouseButton(0) || Input.GetMouseButton(2);
                movement.x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                movement.y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                speedBoost = Input.GetKey(KeyCode.LeftShift) ? 3.2f : 1f;
                turn = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
                if (Input.GetKey(KeyCode.Equals) || Input.GetKey(KeyCode.KeypadPlus) || Input.GetKey(KeyCode.PageUp))
                    zoomKeys += 1f;
                if (Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus) || Input.GetKey(KeyCode.PageDown))
                    zoomKeys -= 1f;
                resetView = Input.GetKeyDown(KeyCode.R);
            }
#endif

            if (orbit)
            {
                Yaw += pointer.x * 0.22f;
                Pitch = Mathf.Clamp(Pitch - pointer.y * 0.18f, 6f, 82f);
            }

            // Keep the mountain moving gently in a clean photo composition without requiring input.
            if (CinematicOrbit)
                Yaw += CinematicOrbitDegreesPerSecond * delta;

            // Keyboard orbit so the camera works on a trackpad or one hand on WASD.
            Yaw += turn * 78f * delta;
            if (resetView)
                ResetView();

            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            if (pan && PanEnabled)
            {
                Vector3 right = rotation * Vector3.right;
                Vector3 forward = rotation * Vector3.forward;
                right.y = 0f;
                forward.y = 0f;
                right.Normalize();
                forward.Normalize();
                float scale = Distance * 0.0022f;
                Vector3 deltaMove = (-right * pointer.x - forward * pointer.y) * scale;
                _targetVelocity += deltaMove / Mathf.Max(delta, 0.0001f) * 0.35f;
            }

            // Zoom is multiplicative: one notch moves the same proportion of the current distance,
            // so it stays usable at 45 m and at 2.6 km alike. A fixed step per notch was invisible
            // from the default framing (0.7 units out of 1500) which made the wheel feel dead.
            if (Mathf.Abs(scroll) > 0.0001f)
                Distance *= Mathf.Exp(-scroll * ZoomStep);
            if (zoomKeys != 0f)
                Distance *= Mathf.Exp(-zoomKeys * 1.9f * delta);
            Distance = Mathf.Clamp(Distance, MinDistance, MaxDistance);

            Vector3 keys = Quaternion.Euler(0f, Yaw, 0f) * (Vector3.forward * movement.y + Vector3.right * movement.x);
            float speed = Distance * 0.55f * speedBoost;
            Target += keys * (delta * speed);

            Target += _targetVelocity * delta;
            _targetVelocity = Vector3.Lerp(_targetVelocity, Vector3.zero, 1f - Mathf.Exp(-6f * delta));

            float half = AlpineTerrain.Size * 0.5f - 20f;
            Target.x = Mathf.Clamp(Target.x, -half, half);
            Target.z = Mathf.Clamp(Target.z, -half, half);
            float ground = AlpineTerrain.SampleHeight(Target.x, Target.z);
            Target.y = Mathf.Clamp(Target.y, ground + 8f, 950f);
            if (Target.y < ground + 8f)
                Target.y = ground + 8f;

            Apply(delta);
        }

        private void Apply(float delta)
        {
            Quaternion rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 right = rotation * Vector3.right;
            float halfWidth = Mathf.Tan((Camera != null ? Camera.fieldOfView : 55f) * 0.5f * Mathf.Deg2Rad) * Distance *
                (Camera != null ? Mathf.Max(1f, Camera.aspect) : 1.777f);
            Vector3 shift = right * (halfWidth * ScreenShift);
            Vector3 focus = Target - shift;
            Vector3 desired = focus - rotation * Vector3.forward * Distance;
            float ground = AlpineTerrain.SampleHeight(desired.x, desired.z);
            if (desired.y < ground + 6f)
                desired.y = ground + 6f;
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-9f * delta));
            transform.rotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);
        }

        public void FocusOn(Vector3 point, float distance)
        {
            Target = point;
            Distance = distance;
            Snap();
        }

        public void ResetView()
        {
            Target = new Vector3(40f, 140f, -110f);
            Yaw = 181f;
            Pitch = 30f;
            Distance = 1500f;
            _targetVelocity = Vector3.zero;
            Snap();
        }
    }
}
