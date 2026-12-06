using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AlpineResort.Game
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        public Camera Camera;
        public Vector3 Target = new Vector3(-145f, 220f, -80f);
        public float Yaw = 186f;
        public float Pitch = 26f;
        public float Distance = 330f;
        public float MinimumDistance = 72f;
        public float MaximumDistance = 900f;
        public bool InputEnabled = true;
        public bool PointerInputEnabled = true;
        public bool PanEnabled = true;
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

#if ENABLE_INPUT_SYSTEM
            if (PointerInputEnabled)
            {
                if (Mouse.current != null)
                {
                    pointer = Mouse.current.delta.ReadValue();
                    float rawScroll = Mouse.current.scroll.ReadValue().y;
                    scroll = Mathf.Abs(rawScroll) > 8f ? rawScroll / 120f : rawScroll / 10f;
                    orbit = Mouse.current.rightButton.isPressed;
                    pan = Mouse.current.leftButton.isPressed || Mouse.current.middleButton.isPressed;
                }
            }
            if (InputEnabled && Keyboard.current != null)
            {
                movement.x = (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed ? 1f : 0f)
                    - (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed ? 1f : 0f);
                movement.y = (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed ? 1f : 0f)
                    - (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed ? 1f : 0f);
                speedBoost = Keyboard.current.leftShiftKey.isPressed ? 3.2f : 1f;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (PointerInputEnabled)
            {
                pointer = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 22f;
                scroll = Input.GetAxisRaw("Mouse ScrollWheel") * 10f;
                orbit = Input.GetMouseButton(1);
                pan = Input.GetMouseButton(0) || Input.GetMouseButton(2);
            }
            if (InputEnabled)
            {
                movement.x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                movement.y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                speedBoost = Input.GetKey(KeyCode.LeftShift) ? 3.2f : 1f;
            }
#endif

#if ENABLE_INPUT_SYSTEM
            if (InputEnabled && Keyboard.current != null)
            {
                if (Keyboard.current.equalsKey.wasPressedThisFrame || Keyboard.current.numpadPlusKey.wasPressedThisFrame)
                    Zoom(-1f);
                if (Keyboard.current.minusKey.wasPressedThisFrame || Keyboard.current.numpadMinusKey.wasPressedThisFrame)
                    Zoom(1f);
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (InputEnabled)
            {
                if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) Zoom(-1f);
                if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) Zoom(1f);
            }
#endif

            if (orbit)
            {
                Yaw += pointer.x * 0.22f;
                Pitch = Mathf.Clamp(Pitch - pointer.y * 0.18f, 6f, 82f);
            }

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

            if (scroll != 0f)
                Distance *= Mathf.Pow(0.9f, scroll);
            Distance = Mathf.Clamp(Distance, MinimumDistance, MaximumDistance);

            Vector3 keys = Quaternion.Euler(0f, Yaw, 0f) * (Vector3.forward * movement.y + Vector3.right * movement.x);
            float speed = Mathf.Max(90f, Distance * 0.72f) * speedBoost;
            Target += keys * (delta * speed);

            Target += _targetVelocity * delta;
            _targetVelocity = Vector3.Lerp(_targetVelocity, Vector3.zero, 1f - Mathf.Exp(-6f * delta));

            float half = AlpineTerrain.Size * 0.5f - 20f;
            Target.x = Mathf.Clamp(Target.x, -half, half);
            Target.z = Mathf.Clamp(Target.z, -half, half);
            float ground = AlpineTerrain.SampleHeight(Target.x, Target.z);
            Target.y = Mathf.Clamp(Target.y, ground + 8f, 420f);
            if (Target.y < ground + 8f)
                Target.y = ground + 8f;

            Apply(delta);
        }

        public void Zoom(float direction)
        {
            Distance = Mathf.Clamp(Distance * (direction < 0f ? 0.84f : 1.19f), MinimumDistance, MaximumDistance);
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
    }
}
