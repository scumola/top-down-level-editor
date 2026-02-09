using UnityEngine;

/// <summary>
/// Manages the player grid overlay for character movement
/// Can be toggled on/off, switched between square/hex, and layer-ordered
/// Uses dynamic tiling for truly unlimited map size
/// </summary>
public class PlayerGrid : MonoBehaviour
{
    [Header("Grid Settings")]
    [Tooltip("Hex grid texture (black lines on transparent). Assign Assets/images/hex_grid.png")]
    public Texture2D hexGridTexture;

    [Tooltip("Size of each grid cell in world units")]
    public float gridCellSize = 100f;

    [Tooltip("Color of the grid lines (tints the texture)")]
    public Color gridColor = new Color(0f, 1f, 0f, 0.6f); // Bright green with transparency

    [Header("Tiling Settings")]
    [Tooltip("Size of each tile in world units")]
    public float tileSize = 100f;

    [Tooltip("Tile radius around camera")]
    public int tileRadius = 1;

    [Tooltip("The camera to track")]
    public Camera targetCamera;

    [Header("Layer Settings")]
    [Tooltip("Layer order (higher = rendered on top)")]
    public int layerOrder = 0; // Start at 0 (same level as ground/roads)

    [Tooltip("How much to change layer when pressing keys")]
    public int layerIncrement = 10;

    [Header("Controls")]
    [Tooltip("Key to toggle grid visibility")]
    public KeyCode toggleKey = KeyCode.G;

    [Tooltip("Key to increase layer (move grid up)")]
    public KeyCode layerUpKey = KeyCode.RightBracket; // ]

    [Tooltip("Key to decrease layer (move grid down)")]
    public KeyCode layerDownKey = KeyCode.LeftBracket; // [

    [Header("Current State")]
    [Tooltip("Is the grid currently visible?")]
    public bool isVisible = false;

    [Header("References")]
    [Tooltip("Reference to ImageManager for mode checking")]
    public ImageManager imageManager;

    [Tooltip("Reference to TextLabelManager (to check if dialog is open)")]
    public TextLabelManager textLabelManager;

    [Tooltip("Reference to SaveMapDialog (to check if dialog is open)")]
    public SaveMapDialog saveMapDialog;

    [Tooltip("Reference to LoadMapDialog (to check if dialog is open)")]
    public LoadMapDialog loadMapDialog;

    private Material gridMaterial;
    private DynamicGridTiler tiler;

    void Awake()
    {
        // Ensure this GameObject is positioned at origin
        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;
    }

    void Start()
    {
        // Find camera if not assigned
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        // Find ImageManager if not assigned
        if (imageManager == null)
        {
            imageManager = FindObjectOfType<ImageManager>();
        }

        // Force green color if it's still white (old default)
        if (gridColor == new Color(1f, 1f, 1f, 0.8f))
        {
            Debug.LogWarning("PlayerGrid was white, forcing to green. Please check Inspector and adjust if needed.");
            gridColor = new Color(0f, 1f, 0f, 0.6f);
        }

        // Setup dynamic tiling
        SetupDynamicTiling();

        // Create material once (will be reused for all tiles)
        CreateGridMaterial();

        // Start hidden
        SetVisibility(false);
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
        tiler.yOffset = CalculateYPosition();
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
            Material tileMaterial = new Material(gridMaterial);
            renderer.material = tileMaterial;

            // Set initial visibility based on isVisible
            renderer.enabled = isVisible;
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

        // Only allow grid controls in player mode (or editor mode for testing)
        // Toggle visibility
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleVisibility();
        }

        // Only process other controls if grid is visible
        if (isVisible)
        {
            // Layer ordering
            if (Input.GetKeyDown(layerUpKey))
            {
                IncreaseLayer();
                Debug.Log($"Grid layer increased to {layerOrder}");
            }
            if (Input.GetKeyDown(layerDownKey))
            {
                DecreaseLayer();
                Debug.Log($"Grid layer decreased to {layerOrder}");
            }
        }

        // Update shader properties if changed in inspector
        if (gridMaterial != null)
        {
            UpdateShaderProperties();
        }
    }


    /// <summary>
    /// Creates the grid material using procedural textures
    /// </summary>
    void CreateGridMaterial()
    {
        // Use Unlit/Transparent shader for texture
        Shader gridShader = Shader.Find("Unlit/Transparent");
        if (gridShader == null)
        {
            gridShader = Shader.Find("UI/Default");
        }

        if (gridShader != null)
        {
            gridMaterial = new Material(gridShader);
            gridMaterial.renderQueue = 3000 + layerOrder;

            // Generate the hex grid texture
            UpdateGridTexture();
        }
        else
        {
            Debug.LogError("Could not find suitable shader for player grid!");
        }
    }

    /// <summary>
    /// Updates or regenerates the grid texture (uses PNG hex grid)
    /// </summary>
    void UpdateGridTexture()
    {
        if (gridMaterial == null) return;

        if (hexGridTexture != null)
        {
            // Use the assigned PNG texture
            gridMaterial.mainTexture = hexGridTexture;

            // Apply color tint to the material
            gridMaterial.color = gridColor;

            // Set texture wrapping
            hexGridTexture.wrapMode = TextureWrapMode.Repeat;

            // Calculate aspect ratio of the texture
            float aspectRatio = (float)hexGridTexture.width / (float)hexGridTexture.height;

            // Set tiling based on tile size and grid size
            float tileScale = tileSize / gridCellSize;

            // Apply aspect ratio correction
            // If texture is 256x128 (2:1), we need Y to be 2x the X scale
            Vector2 textureScale = new Vector2(tileScale, tileScale * aspectRatio);

            // Set texture scale on the material
            gridMaterial.mainTextureScale = textureScale;
        }
        else
        {
            Debug.LogWarning("Hex grid texture not assigned! Please assign Assets/images/hex_grid.png in the Inspector.");
        }
    }

    /// <summary>
    /// Updates shader properties from current settings (for texture-based approach)
    /// </summary>
    void UpdateShaderProperties()
    {
        // Regenerate texture when properties change
        UpdateGridTexture();
    }

    /// <summary>
    /// Calculates Y position based on layer order
    /// </summary>
    float CalculateYPosition()
    {
        // Use same formula as placed images but with higher base
        return 0.5f + (layerOrder * 0.001f);
    }

    /// <summary>
    /// Updates the Y position of all tiles based on layer order
    /// </summary>
    void UpdateLayerPosition()
    {
        // Update the main material's renderQueue
        if (gridMaterial != null)
        {
            gridMaterial.renderQueue = 3000 + layerOrder;
            Debug.Log($"Updated grid renderQueue to {gridMaterial.renderQueue}");
        }

        // Update tiler's Y offset
        if (tiler != null)
        {
            tiler.yOffset = CalculateYPosition();

            // Force recreate all tiles at new Y position
            // This will trigger OnTileCreated which assigns materials with updated renderQueue
            tiler.ClearAllTiles();
            tiler.ForceUpdate();
        }

        UpdateShaderProperties();
    }

    /// <summary>
    /// Toggles grid visibility
    /// </summary>
    public void ToggleVisibility()
    {
        SetVisibility(!isVisible);
    }

    /// <summary>
    /// Sets grid visibility for all tiles
    /// </summary>
    public void SetVisibility(bool visible)
    {
        isVisible = visible;

        // Update visibility of all tiles managed by the tiler
        if (tiler != null && tiler.transform.childCount > 0)
        {
            // Get the tiles container
            Transform tilesContainer = tiler.transform.GetChild(0);
            if (tilesContainer != null)
            {
                // Update all tile renderers
                MeshRenderer[] tileRenderers = tilesContainer.GetComponentsInChildren<MeshRenderer>();
                foreach (MeshRenderer renderer in tileRenderers)
                {
                    renderer.enabled = visible;
                }
            }
        }
    }

    /// <summary>
    /// Increases the layer order (moves grid up)
    /// </summary>
    public void IncreaseLayer()
    {
        layerOrder += layerIncrement;
        UpdateLayerPosition();
    }

    /// <summary>
    /// Decreases the layer order (moves grid down)
    /// </summary>
    public void DecreaseLayer()
    {
        layerOrder -= layerIncrement;
        // Prevent going below 0
        if (layerOrder < 0) layerOrder = 0;
        UpdateLayerPosition();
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
