using UnityEngine;

/// <summary>
/// Automatically disables/enables this GameObject based on camera frustum visibility
/// Improves performance by not rendering off-screen objects
/// </summary>
[RequireComponent(typeof(Renderer))]
public class FrustumCuller : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("The camera to check visibility against")]
    public Camera targetCamera;

    [Tooltip("How often to check visibility (in seconds)")]
    public float checkInterval = 0.1f;

    [Tooltip("Base margin around frustum (prevents popping at edges)")]
    public float baseCullingMargin = 2f;

    [Tooltip("Reference zoom level for margin calculation (typically default orthographic size)")]
    public float referenceZoom = 10f;

    [Tooltip("If true, scales margin with camera zoom level")]
    public bool zoomAwareMargin = true;

    private Renderer rendererComponent;
    private float nextCheckTime;
    private bool wasVisible = true;
    private bool isInitialized = false;

    void Awake()
    {
        rendererComponent = GetComponent<Renderer>();

        // Find main camera if not assigned
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    void Start()
    {
        // Ensure renderer starts enabled
        if (rendererComponent != null)
        {
            rendererComponent.enabled = true;
        }

        // Delay first check by 1 second to let object settle
        nextCheckTime = Time.time + 1f;
        isInitialized = true;
    }

    void Update()
    {
        if (!isInitialized || targetCamera == null || rendererComponent == null)
            return;

        // Check visibility at intervals (not every frame for performance)
        if (Time.time >= nextCheckTime)
        {
            nextCheckTime = Time.time + checkInterval;
            UpdateVisibility();
        }
    }

    /// <summary>
    /// Checks if the object is within the camera's frustum and enables/disables accordingly
    /// </summary>
    void UpdateVisibility()
    {
        // Get the bounds of the renderer
        Bounds bounds = rendererComponent.bounds;

        // Calculate effective margin based on zoom level
        float effectiveMargin = baseCullingMargin;
        if (zoomAwareMargin && targetCamera.orthographic)
        {
            // Scale margin with zoom: larger margin when zoomed out, smaller when zoomed in
            float zoomScale = targetCamera.orthographicSize / referenceZoom;
            effectiveMargin = baseCullingMargin * zoomScale;
        }

        // Expand bounds by margin to prevent popping
        bounds.Expand(effectiveMargin);

        // Check if bounds intersect with camera frustum
        Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(targetCamera);
        bool isVisible = GeometryUtility.TestPlanesAABB(frustumPlanes, bounds);

        // Only update if visibility changed (to avoid unnecessary calls)
        if (isVisible != wasVisible)
        {
            rendererComponent.enabled = isVisible;
            wasVisible = isVisible;
        }
    }

    /// <summary>
    /// Force visibility check (useful after teleporting camera)
    /// </summary>
    public void ForceVisibilityCheck()
    {
        UpdateVisibility();
    }
}
