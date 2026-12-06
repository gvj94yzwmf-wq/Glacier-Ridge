using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed partial class AlpineTycoon
{
    private void HandleCameraInput(float delta)
    {
        Vector2 pointerDelta = Vector2.zero;
        float zoom = 0f;
        bool orbit = false;
        bool pan = false;
        Vector2 movement = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            pointerDelta = Mouse.current.delta.ReadValue();
            zoom = Mouse.current.scroll.ReadValue().y * 0.01f;
            orbit = Mouse.current.rightButton.isPressed;
            pan = Mouse.current.leftButton.isPressed || Mouse.current.middleButton.isPressed;
        }
        if (Keyboard.current != null)
        {
            movement.x = (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed ? 1f : 0f) -
                (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed ? 1f : 0f);
            movement.y = (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed ? 1f : 0f) -
                (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed ? 1f : 0f);
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        pointerDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 50f;
        zoom = Input.GetAxisRaw("Mouse ScrollWheel") * 20f;
        orbit = Input.GetMouseButton(1);
        pan = Input.GetMouseButton(0) || Input.GetMouseButton(2);
        movement.x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) -
            (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        movement.y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) -
            (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
#endif
        if (gameCamera == null)
            return;

        if (orbit)
        {
            cameraYaw += pointerDelta.x * 0.24f;
            cameraPitch = Mathf.Clamp(cameraPitch - pointerDelta.y * 0.20f, 10f, 75f);
        }
        if (pan)
        {
            Quaternion panRotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
            Vector3 panRight = panRotation * Vector3.right;
            Vector3 panForward = panRotation * Vector3.forward;
            panRight.y = 0f;
            panForward.y = 0f;
            cameraTarget += (-panRight * pointerDelta.x - panForward * pointerDelta.y) * (cameraDistance * 0.003f);
        }
        cameraDistance = Mathf.Clamp(cameraDistance - zoom, 8f, 180f);
        Vector3 flatForward = Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.forward;
        Vector3 flatRight = Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.right;
        Vector3 travel = flatRight * movement.x + flatForward * movement.y;
        if (travel.sqrMagnitude > 1f)
            travel.Normalize();
        float speed = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed ? 90f : 36f;
        cameraTarget += travel * (delta * speed);
        cameraTarget.x = Mathf.Clamp(cameraTarget.x, -300f, 300f);
        cameraTarget.z = Mathf.Clamp(cameraTarget.z, -300f, 300f);
        cameraTarget.y = Mathf.Clamp(cameraTarget.y, 1.5f, 140f);
        Quaternion rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
        gameCamera.transform.position = cameraTarget - rotation * Vector3.forward * cameraDistance;
        gameCamera.transform.rotation = rotation;
    }

    private void SetupPixelCamera()
    {
        gameCamera = Camera.main;
        if (gameCamera == null)
            gameCamera = FindAnyObjectByType<Camera>();
        if (gameCamera == null)
        {
            GameObject cameraObject = new GameObject("Alpine camera");
            gameCamera = cameraObject.AddComponent<Camera>();
        }

        cameraDistance = 48f;
        Quaternion initialRotation = Quaternion.Euler(cameraPitch, cameraYaw, 0f);
        cameraTarget = new Vector3(0f, 0f, 0f);
        gameCamera.transform.position = cameraTarget - initialRotation * Vector3.forward * cameraDistance;
        gameCamera.transform.rotation = initialRotation;
        gameCamera.enabled = true;
        gameCamera.targetTexture = null;
        gameCamera.targetDisplay = 0;
        gameCamera.rect = new Rect(0f, 0f, 1f, 1f);
        gameCamera.clearFlags = CameraClearFlags.Skybox;
        gameCamera.fieldOfView = 55f;
        gameCamera.nearClipPlane = 0.1f;
        gameCamera.farClipPlane = 120f;
        gameCamera.allowMSAA = false;
        gameCamera.allowHDR = false;
    }
}