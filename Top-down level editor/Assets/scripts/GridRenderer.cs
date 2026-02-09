using UnityEngine;

/// <summary>
/// Renders an infinite grid background with dynamic tiling
/// Uses DynamicGridTiler for truly unlimited map size
/// </summary>
public class GridRenderer : MonoBehaviour
{
    [Header("Grid Settings")]
    [Tooltip("Size of each grid cell in world units")]
    public float gridCellSize = 1f;

    [Tooltip("Color of the grid lines")]
    public Color gridLineColor = new Color(0.3f, 0.2f, 0.1f, 0.5f); // Dark brown

    [Tooltip("Color of the background")]
    public Color backgroundColor = new Color(0.76f, 0.7f, 0.5f); // Sand/tan color

    [Tooltip("Width of the grid lines")]
    [Range(0.01f, 0.1f)]
    public float lineWidth = 0.02f;

    [Header("Tiling Settings")]
    [Tooltip("Size of each tile in world units")]
    public float tileSize = 100f;

    [Tooltip("Tile radius around camera")]
    public int tileRadius = 1;

    [Tooltip("The camera to track")]
    public Camera targetCamera;

    private Material gridMaterial;
    private DynamicGridTiler tiler;

    void Start()
    {
        // Find camera if not assigned
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        // Setup dynamic tiling system
        SetupDynamicTiling();

        // Create material once (will be reused for all tiles)
        CreateGridMaterial();
    }

    void Update()
    {
        // Update shader properties if changed in inspector
        if (gridMaterial != null)
        {
            gridMaterial.SetFloat("_GridSize", gridCellSize);
            gridMaterial.SetColor("_GridColor", gridLineColor);
            gridMaterial.SetColor("_BaseColor", backgroundColor);
            gridMaterial.SetFloat("_LineWidth", lineWidth);
        }
    }

    /// <summary>
    /// Sets up the dynamic tiling system
    /// </summary>
    void SetupDynamicTiling()
    {
        // Add DynamicGridTiler component
        tiler = gameObject.AddComponent<DynamicGridTiler>();
        tiler.tileSize = tileSize;
        tiler.tileRadius = tileRadius;
        tiler.yOffset = -1f; // Below all images
        tiler.targetCamera = targetCamera;
        tiler.updateInterval = 0.5f;

        // Register callback for when tiles are created
        tiler.onTileCreated = OnTileCreated;
    }

    /// <summary>
    /// Called when a new tile is created by the tiler
    /// </summary>
    void OnTileCreated(GameObject tile, Vector2Int tileCoord)
    {
        MeshRenderer renderer = tile.GetComponent<MeshRenderer>();
        if (renderer != null && gridMaterial != null)
        {
            // Each tile gets a copy of the material
            renderer.material = new Material(gridMaterial);
        }
    }

    /// <summary>
    /// Creates the grid material with custom shader
    /// Falls back to a simple unlit material if shader not found
    /// Material will be copied to each tile
    /// </summary>
    void CreateGridMaterial()
    {
        Debug.Log($"Platform: {Application.platform}, IsWebGL: {Application.platform == RuntimePlatform.WebGLPlayer}");

        // For WebGL, use simple color material
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            Debug.Log("Using solid color material for WebGL");
            CreateSimpleMaterial();
            return;
        }

        // Try to load custom grid shader
        Shader gridShader = Shader.Find("Custom/GridShader");

        if (gridShader != null)
        {
            gridMaterial = new Material(gridShader);
            gridMaterial.SetFloat("_GridSize", gridCellSize);
            gridMaterial.SetColor("_GridColor", gridLineColor);
            gridMaterial.SetColor("_BaseColor", backgroundColor);
            gridMaterial.SetFloat("_LineWidth", lineWidth);
        }
        else
        {
            // Fallback to simple material if custom shader not found
            Debug.LogWarning("Custom/GridShader not found. Using fallback material.");
            CreateSimpleMaterial();
        }
    }

    /// <summary>
    /// Creates a simple solid color material
    /// </summary>
    void CreateSimpleMaterial()
    {
        Shader shader = Shader.Find("Unlit/Color");
        if (shader == null)
        {
            shader = Shader.Find("Legacy Shaders/Diffuse");
        }

        if (shader != null)
        {
            gridMaterial = new Material(shader);
            gridMaterial.color = backgroundColor;
            Debug.Log("Using solid color background (grid lines require custom shader)");
        }
        else
        {
            Debug.LogError("Could not find any suitable shader for grid background!");
        }
    }

    void OnDestroy()
    {
        // Clean up created material
        if (gridMaterial != null)
        {
            Destroy(gridMaterial);
        }
    }
}
