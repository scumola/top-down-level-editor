using UnityEngine;

/// <summary>
/// Represents a single image placed on the map
/// Handles visual feedback for selection and stores image metadata
/// Uses standard alpha blending for proper PNG transparency
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))]
public class PlacedImage : MonoBehaviour
{
    [Header("Image Properties")]
    [Tooltip("The texture/image being displayed")]
    public Texture2D imageTexture;

    [Tooltip("Original file path or URL of the image")]
    public string imagePath;

    [Tooltip("Layer order (higher values render on top)")]
    public int layerOrder = 0;

    [Tooltip("Default layer for this image type")]
    public int defaultLayer = 0;

    [Tooltip("Use Z-position for depth sorting (for isometric/angled artwork)")]
    public bool usePositionSorting = false;

    [Header("Selection Visual")]
    [Tooltip("Color tint when selected (alpha should be 1.0 for full opacity)")]
    public Color selectedTint = new Color(1f, 1f, 0.8f, 1f); // Slight yellow tint

    [Tooltip("Color tint when not selected (alpha should be 1.0 for full opacity)")]
    public Color normalTint = new Color(1f, 1f, 1f, 1f); // Pure white = no tint

    [Tooltip("Whether this image is currently selected")]
    public bool isSelected = false;

    private MeshRenderer meshRenderer;
    private Material imageMaterial;
    private BoxCollider boxCollider;

    void Awake()
    {
        EnsureComponents();

        // Force reset tint colors to ensure full opacity
        // (In case old values were serialized in Unity)
        normalTint = new Color(1f, 1f, 1f, 1f); // Pure white = no tint
        selectedTint = new Color(1f, 1f, 0.8f, 1f); // Slight yellow tint
    }

    /// <summary>
    /// Ensures all required components are cached
    /// </summary>
    void EnsureComponents()
    {
        if (meshRenderer == null)
        {
            meshRenderer = GetComponent<MeshRenderer>();
        }
        if (boxCollider == null)
        {
            boxCollider = GetComponent<BoxCollider>();
        }
    }

    void Start()
    {
        UpdateSelectionVisual();
    }

    /// <summary>
    /// Initialize the placed image with a texture
    /// </summary>
    public void Initialize(Texture2D texture, string path, int layer = 0, bool positionSorting = false)
    {
        // Ensure components are cached (in case Awake hasn't run yet)
        EnsureComponents();

        if (texture == null)
        {
            Debug.LogError($"[PlacedImage] Initialize called with null texture for {path}!");
            return;
        }

        Debug.Log($"[PlacedImage] Initializing: {path} - Texture: {texture.width}x{texture.height}, Layer: {layer}, PositionSorting: {positionSorting}");

        imageTexture = texture;
        imagePath = path;
        layerOrder = layer;
        defaultLayer = layer;
        usePositionSorting = positionSorting;

        CreateImagePlane();
        CreateImageMaterial();
        SetupCollider();
        UpdateLayerOrder();

        Debug.Log($"[PlacedImage] Initialization complete for {path}");
    }

    /// <summary>
    /// Creates a plane mesh sized to match the image aspect ratio
    /// </summary>
    void CreateImagePlane()
    {
        if (imageTexture == null)
        {
            Debug.LogError("CreateImagePlane: imageTexture is null!");
            return;
        }

        MeshFilter meshFilter = GetComponent<MeshFilter>();
        Mesh mesh = new Mesh();
        mesh.name = "ImagePlane";

        // Calculate size based on texture aspect ratio
        float width = imageTexture.width / 100f; // Scale down to reasonable world units
        float height = imageTexture.height / 100f;

        float halfWidth = width / 2f;
        float halfHeight = height / 2f;

        // Create quad vertices (placed above the grid)
        Vector3[] vertices = new Vector3[]
        {
            new Vector3(-halfWidth, 0.5f, -halfHeight), // Above grid plane
            new Vector3(halfWidth, 0.5f, -halfHeight),
            new Vector3(halfWidth, 0.5f, halfHeight),
            new Vector3(-halfWidth, 0.5f, halfHeight)
        };

        // UVs for texture mapping
        Vector2[] uvs = new Vector2[]
        {
            new Vector2(0, 0),
            new Vector2(1, 0),
            new Vector2(1, 1),
            new Vector2(0, 1)
        };

        // Triangles
        int[] triangles = new int[]
        {
            0, 2, 1,
            0, 3, 2
        };

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        meshFilter.mesh = mesh;
    }

    /// <summary>
    /// Creates the material with the image texture
    /// </summary>
    void CreateImageMaterial()
    {
        if (imageTexture == null)
        {
            Debug.LogError("CreateImageMaterial: imageTexture is null!");
            return;
        }

        Debug.Log($"[PlacedImage] Creating material for {imagePath} - Texture: {imageTexture.width}x{imageTexture.height}");

        // Use Unlit/Transparent with proper blend mode settings
        Shader shader = Shader.Find("Unlit/Transparent");

        if (shader == null)
        {
            Debug.LogWarning("[PlacedImage] Unlit/Transparent shader not found, trying Sprites/Default");
            shader = Shader.Find("Sprites/Default");
        }
        if (shader == null)
        {
            Debug.LogWarning("[PlacedImage] Sprites/Default shader not found, trying UI/Default");
            shader = Shader.Find("UI/Default");
        }
        if (shader == null)
        {
            Debug.LogWarning("[PlacedImage] UI/Default shader not found, trying Legacy shader");
            shader = Shader.Find("Legacy Shaders/Transparent/Diffuse");
        }

        if (shader == null)
        {
            Debug.LogError("Could not find any suitable shader for placed image!");
            return;
        }

        Debug.Log($"[PlacedImage] Using shader: {shader.name}");

        imageMaterial = new Material(shader);
        imageMaterial.mainTexture = imageTexture;

        if (imageMaterial.mainTexture == null)
        {
            Debug.LogError("[PlacedImage] Failed to assign texture to material!");
        }

        // CRITICAL: Set color to pure white with alpha = 1.0
        // This ensures RGB values are NOT multiplied/reduced
        imageMaterial.color = new Color(1f, 1f, 1f, 1f);

        // Set render queue for transparency and layer ordering
        imageMaterial.renderQueue = 3000;

        // Explicitly set standard alpha blending (not premultiplied)
        // SrcAlpha = use texture's alpha for source
        // OneMinusSrcAlpha = blend with background based on alpha
        imageMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        imageMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        imageMaterial.SetInt("_ZWrite", 0);
        imageMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        imageMaterial.SetOverrideTag("RenderType", "Transparent");

        meshRenderer.material = imageMaterial;
    }

    /// <summary>
    /// Sets up the box collider for mouse interaction
    /// </summary>
    void SetupCollider()
    {
        if (imageTexture == null) return;

        float width = imageTexture.width / 100f;
        float height = imageTexture.height / 100f;

        // Center at Y=0.5 to match the plane position
        boxCollider.center = new Vector3(0, 0.5f, 0);
        boxCollider.size = new Vector3(width, 0.1f, height);

        Debug.Log($"[PlacedImage] Collider setup - Size: {width:F2}x{height:F2}, Center: (0, 0.5, 0)");
    }

    /// <summary>
    /// Updates the visual appearance based on selection state
    /// </summary>
    public void UpdateSelectionVisual()
    {
        if (imageMaterial != null)
        {
            Color tint = isSelected ? selectedTint : normalTint;

            // IMPORTANT: Always ensure alpha is 1.0 for full opacity
            // PNG transparency should come from the texture itself, not the material color
            tint.a = 1f;

            imageMaterial.color = tint;
        }
    }

    /// <summary>
    /// Sets the selection state
    /// </summary>
    public void SetSelected(bool selected)
    {
        isSelected = selected;
        UpdateSelectionVisual();
    }

    /// <summary>
    /// Updates the Y position and render queue based on layer order and position sorting mode
    /// Higher layers are rendered on top (higher Y value)
    /// If usePositionSorting is true, Z-position affects render order for isometric depth sorting
    /// </summary>
    public void UpdateLayerOrder()
    {
        Vector3 pos = transform.position;
        pos.y = 0.5f + (layerOrder * 0.001f); // Each layer is 0.001 units higher
        transform.position = pos;

        // Update render queue for proper transparency sorting
        if (imageMaterial != null)
        {
            if (usePositionSorting)
            {
                // Isometric mode: combine layer (major sort) and Z-position (minor sort)
                // Objects with lower Z (closer to viewer) render on top (higher queue number)
                // Scale Z position to integer: multiply by 10, negate (allows -10 to +10 Z range)
                int zOffset = -(int)(transform.position.z * 10);

                // Layer provides major sorting (×100 to allow ~10 layers)
                // Z-position provides minor sorting within layer (±100 range)
                // Total range: 3000-4000 (safe for transparent rendering)
                imageMaterial.renderQueue = 3000 + (layerOrder * 100) + zOffset;

                Debug.Log($"[PlacedImage] Position sorting - Layer: {layerOrder}, Z: {transform.position.z:F2}, Queue: {imageMaterial.renderQueue}");
            }
            else
            {
                // Traditional top-down mode: layer-based only
                imageMaterial.renderQueue = 3000 + layerOrder;
            }
        }
    }

    /// <summary>
    /// Increase layer order (bring forward)
    /// </summary>
    public void IncreaseLayer()
    {
        layerOrder++;
        UpdateLayerOrder();
    }

    /// <summary>
    /// Decrease layer order (send backward)
    /// </summary>
    public void DecreaseLayer()
    {
        layerOrder--;
        UpdateLayerOrder();
    }

    void OnDestroy()
    {
        // Clean up material
        if (imageMaterial != null)
        {
            Destroy(imageMaterial);
        }
    }
}
