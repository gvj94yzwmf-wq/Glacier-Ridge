using UnityEngine;

public sealed partial class AlpineTycoon : MonoBehaviour
{
    private Camera gameCamera;
    private float cameraDistance = 35f;
    private float cameraYaw;
    private float cameraPitch = 24f;
    private Vector3 cameraTarget = new Vector3(0f, 4.3f, 1f);

    private void Awake()
    {
        SetupPixelCamera();
    }

    private void Update()
    {
        HandleCameraInput(Time.unscaledDeltaTime);
    }
}
