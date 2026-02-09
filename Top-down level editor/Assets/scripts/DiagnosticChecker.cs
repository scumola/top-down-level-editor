using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Diagnostic tool to check scene state and help debug visibility issues
/// Press F1 to dump diagnostic info to console/log
/// </summary>
public class DiagnosticChecker : MonoBehaviour
{
    [Header("References")]
    public Camera mainCamera;
    public ImageManager imageManager;
    public PlayerGrid playerGrid;

    void Start()
    {
        DebugLogger.InitializeLogger();

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (imageManager == null)
        {
            imageManager = FindObjectOfType<ImageManager>();
        }

        if (playerGrid == null)
        {
            playerGrid = FindObjectOfType<PlayerGrid>();
        }

        // Initial diagnostic
        Debug.Log("=== INITIAL DIAGNOSTICS ===");
        LogCameraInfo();
        Debug.Log($"Debug log file location: {DebugLogger.GetLogFilePath()}");
    }

    void Update()
    {
        // Press F1 to dump diagnostics
        if (Input.GetKeyDown(KeyCode.F1))
        {
            DumpDiagnostics();
        }
    }

    void DumpDiagnostics()
    {
        Debug.Log("\n=== DIAGNOSTIC DUMP ===");

        LogCameraInfo();
        LogPlacedImages();
        LogPlayerGrid();
        LogRenderers();

        Debug.Log("=== END DIAGNOSTICS ===\n");
    }

    void LogCameraInfo()
    {
        if (mainCamera == null)
        {
            Debug.LogError("Main camera is NULL!");
            return;
        }

        Debug.Log($"Camera: {mainCamera.name}");
        Debug.Log($"  Position: {mainCamera.transform.position}");
        Debug.Log($"  Rotation: {mainCamera.transform.rotation.eulerAngles}");
        Debug.Log($"  Projection: {mainCamera.orthographic} (ortho={mainCamera.orthographic})");
        if (mainCamera.orthographic)
        {
            Debug.Log($"  Orthographic Size: {mainCamera.orthographicSize}");
        }
        Debug.Log($"  Near Clip: {mainCamera.nearClipPlane}, Far Clip: {mainCamera.farClipPlane}");
        Debug.Log($"  Clear Flags: {mainCamera.clearFlags}");
        Debug.Log($"  Culling Mask: {LayerMaskToString(mainCamera.cullingMask)}");
    }

    void LogPlacedImages()
    {
        if (imageManager == null)
        {
            Debug.LogWarning("ImageManager not found");
            return;
        }

        List<PlacedImage> images = imageManager.GetPlacedImages();
        Debug.Log($"Placed Images Count: {images.Count}");

        foreach (PlacedImage img in images)
        {
            if (img == null) continue;

            MeshRenderer renderer = img.GetComponent<MeshRenderer>();
            MeshFilter filter = img.GetComponent<MeshFilter>();

            Debug.Log($"  Image: {img.name}");
            Debug.Log($"    Position: {img.transform.position}");
            Debug.Log($"    Scale: {img.transform.localScale}");
            Debug.Log($"    Layer: {img.layerOrder}");
            Debug.Log($"    Active: {img.gameObject.activeSelf}");
            Debug.Log($"    Renderer: {(renderer != null ? (renderer.enabled ? "ENABLED" : "DISABLED") : "NULL")}");

            if (renderer != null && renderer.material != null)
            {
                Debug.Log($"    Material: {renderer.material.shader.name}");
                Debug.Log($"    Color: {renderer.material.color}");
                Debug.Log($"    Has Texture: {renderer.material.mainTexture != null}");
                Debug.Log($"    Render Queue: {renderer.material.renderQueue}");
            }

            if (filter != null && filter.mesh != null)
            {
                Debug.Log($"    Mesh: vertices={filter.mesh.vertexCount}, bounds={filter.mesh.bounds}");
            }

            // Check if in camera frustum
            if (mainCamera != null && renderer != null)
            {
                Plane[] planes = GeometryUtility.CalculateFrustumPlanes(mainCamera);
                bool inFrustum = GeometryUtility.TestPlanesAABB(planes, renderer.bounds);
                Debug.Log($"    In Camera Frustum: {inFrustum}");
            }
        }
    }

    void LogPlayerGrid()
    {
        if (playerGrid == null)
        {
            Debug.LogWarning("PlayerGrid not found");
            return;
        }

        MeshRenderer renderer = playerGrid.GetComponent<MeshRenderer>();
        MeshFilter filter = playerGrid.GetComponent<MeshFilter>();

        Debug.Log($"PlayerGrid: {playerGrid.name}");
        Debug.Log($"  Position: {playerGrid.transform.position}");
        Debug.Log($"  Active: {playerGrid.gameObject.activeSelf}");
        Debug.Log($"  Visible (isVisible): {playerGrid.isVisible}");
        Debug.Log($"  Renderer: {(renderer != null ? (renderer.enabled ? "ENABLED" : "DISABLED") : "NULL")}");
        Debug.Log($"  Grid Color: {playerGrid.gridColor}");
        Debug.Log($"  Layer Order: {playerGrid.layerOrder}");

        if (renderer != null && renderer.material != null)
        {
            Debug.Log($"  Material: {renderer.material.shader.name}");
            Debug.Log($"  Material Color: {renderer.material.color}");
            Debug.Log($"  Render Queue: {renderer.material.renderQueue}");
        }

        if (filter != null && filter.mesh != null)
        {
            Debug.Log($"  Mesh: vertices={filter.mesh.vertexCount}");
        }
    }

    void LogRenderers()
    {
        MeshRenderer[] allRenderers = FindObjectsOfType<MeshRenderer>();
        Debug.Log($"Total MeshRenderers in scene: {allRenderers.Length}");

        var enabledRenderers = allRenderers.Where(r => r.enabled).ToArray();
        var disabledRenderers = allRenderers.Where(r => !r.enabled).ToArray();

        Debug.Log($"  Enabled: {enabledRenderers.Length}");
        Debug.Log($"  Disabled: {disabledRenderers.Length}");

        foreach (MeshRenderer r in enabledRenderers)
        {
            Debug.Log($"    Enabled Renderer: {r.gameObject.name} at {r.transform.position}");
        }
    }

    string LayerMaskToString(int mask)
    {
        if (mask == -1) return "Everything";
        if (mask == 0) return "Nothing";

        List<string> layers = new List<string>();
        for (int i = 0; i < 32; i++)
        {
            if ((mask & (1 << i)) != 0)
            {
                string layerName = LayerMask.LayerToName(i);
                if (!string.IsNullOrEmpty(layerName))
                {
                    layers.Add(layerName);
                }
            }
        }
        return string.Join(", ", layers);
    }
}
