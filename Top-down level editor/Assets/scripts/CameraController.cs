using UnityEngine;

/// <summary>
/// Controls orthographic camera for top-down map viewing
/// Supports WASD, middle mouse drag, and touch controls for panning
/// Supports mouse wheel and pinch-to-zoom for zooming
/// </summary>
public class CameraController : MonoBehaviour
{
    [Header("Pan Settings")]
    [Tooltip("Speed of panning with WASD keys")]
    public float keyboardPanSpeed = 10f;

    [Tooltip("Speed of panning with mouse drag")]
    public float mousePanSpeed = 0.5f;

    [Tooltip("Speed of panning with touch drag")]
    public float touchPanSpeed = 0.5f;

    [Header("Zoom Settings")]
    [Tooltip("Minimum orthographic size (most zoomed in)")]
    public float minZoom = 2f;

    [Tooltip("Maximum orthographic size (most zoomed out)")]
    public float maxZoom = 20f;

    [Tooltip("Speed of zoom with mouse wheel")]
    public float zoomSpeed = 2f;

    [Tooltip("Speed of pinch-to-zoom")]
    public float pinchZoomSpeed = 0.5f;

    [Header("References")]
    [Tooltip("Reference to TextLabelManager (to check if dialog is open)")]
    public TextLabelManager textLabelManager;

    [Tooltip("Reference to SaveMapDialog (to check if dialog is open)")]
    public SaveMapDialog saveMapDialog;

    [Tooltip("Reference to LoadMapDialog (to check if dialog is open)")]
    public LoadMapDialog loadMapDialog;

    private Camera cam;
    private Vector3 lastMousePosition;
    private bool isPanning = false;

    // Touch input tracking
    private Vector2[] lastTouchPositions = new Vector2[2];
    private float lastPinchDistance = 0f;

    void Start()
    {
        cam = GetComponent<Camera>();

        // Ensure camera is orthographic
        if (!cam.orthographic)
        {
            cam.orthographic = true;
            cam.orthographicSize = 10f; // Default zoom level
        }

        // Find dialog references if not assigned
        if (textLabelManager == null)
        {
            textLabelManager = FindObjectOfType<TextLabelManager>();
        }

        if (saveMapDialog == null)
        {
            saveMapDialog = FindObjectOfType<SaveMapDialog>();
        }

        if (loadMapDialog == null)
        {
            loadMapDialog = FindObjectOfType<LoadMapDialog>();
        }
    }

    void Update()
    {
        // Don't process input if any dialog is open
        if (textLabelManager != null && textLabelManager.IsDialogOpen)
            return;

        if (saveMapDialog != null && saveMapDialog.IsDialogOpen)
            return;

        if (loadMapDialog != null && loadMapDialog.IsDialogOpen)
            return;

        HandleKeyboardPan();
        HandleMousePan();
        HandleMouseZoom();
        HandleTouchInput();
    }

    /// <summary>
    /// Handle WASD keyboard panning
    /// </summary>
    void HandleKeyboardPan()
    {
        // Don't process WASD if Alt is held (to avoid conflicts with Ctrl+Alt+S/L)
        bool altPressed = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        if (altPressed)
            return;

        float horizontal = 0f;
        float vertical = 0f;

        if (Input.GetKey(KeyCode.W)) vertical += 1f;
        if (Input.GetKey(KeyCode.S)) vertical -= 1f;
        if (Input.GetKey(KeyCode.A)) horizontal -= 1f;
        if (Input.GetKey(KeyCode.D)) horizontal += 1f;

        if (horizontal != 0f || vertical != 0f)
        {
            Vector3 movement = new Vector3(horizontal, 0f, vertical) * keyboardPanSpeed * Time.deltaTime;
            transform.position += movement;
        }
    }

    /// <summary>
    /// Handle middle mouse button drag panning
    /// </summary>
    void HandleMousePan()
    {
        // Start panning with middle mouse button
        if (Input.GetMouseButtonDown(2))
        {
            isPanning = true;
            lastMousePosition = Input.mousePosition;
        }

        // Stop panning
        if (Input.GetMouseButtonUp(2))
        {
            isPanning = false;
        }

        // Pan the camera
        if (isPanning)
        {
            Vector3 delta = Input.mousePosition - lastMousePosition;

            // Convert screen space to world space movement
            // Negative because dragging right should move camera left
            Vector3 movement = new Vector3(-delta.x, 0f, -delta.y) * mousePanSpeed * cam.orthographicSize * 0.01f;

            transform.position += movement;
            lastMousePosition = Input.mousePosition;
        }
    }

    /// <summary>
    /// Handle mouse wheel zoom
    /// </summary>
    void HandleMouseZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (scroll != 0f)
        {
            cam.orthographicSize -= scroll * zoomSpeed;
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
        }
    }

    /// <summary>
    /// Handle touch input for both panning and pinch-to-zoom
    /// </summary>
    void HandleTouchInput()
    {
        // No touch input on desktop
        if (Input.touchCount == 0)
        {
            lastPinchDistance = 0f;
            return;
        }

        // Single finger drag for panning
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Moved)
            {
                Vector2 delta = touch.deltaPosition;

                // Convert screen space to world space movement
                Vector3 movement = new Vector3(-delta.x, 0f, -delta.y) * touchPanSpeed * cam.orthographicSize * 0.01f;

                transform.position += movement;
            }
        }

        // Two finger pinch for zooming
        if (Input.touchCount == 2)
        {
            Touch touch0 = Input.GetTouch(0);
            Touch touch1 = Input.GetTouch(1);

            // Calculate current distance between touches
            float currentPinchDistance = Vector2.Distance(touch0.position, touch1.position);

            if (lastPinchDistance > 0f)
            {
                // Calculate zoom delta
                float deltaPinch = lastPinchDistance - currentPinchDistance;

                cam.orthographicSize += deltaPinch * pinchZoomSpeed * Time.deltaTime;
                cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
            }

            lastPinchDistance = currentPinchDistance;
        }
        else
        {
            lastPinchDistance = 0f;
        }
    }
}
