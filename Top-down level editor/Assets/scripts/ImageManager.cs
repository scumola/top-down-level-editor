using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages all placed images on the map
/// Handles selection, manipulation, layer ordering, and deletion
/// </summary>
public class ImageManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The main camera (for raycasting)")]
    public Camera mainCamera;

    [Tooltip("Reference to TextLabelManager (to check if dialog is open)")]
    public TextLabelManager textLabelManager;

    [Tooltip("Reference to SaveMapDialog (to check if dialog is open)")]
    public SaveMapDialog saveMapDialog;

    [Tooltip("Reference to LoadMapDialog (to check if dialog is open)")]
    public LoadMapDialog loadMapDialog;

    [Header("Test Image")]
    [Tooltip("Test texture to place on the map (for development)")]
    public Texture2D testTexture;

    [Tooltip("Key to place test image")]
    public KeyCode placeTestImageKey = KeyCode.Space;

    [Header("Manipulation Settings")]
    [Tooltip("Scale increment when using +/- keys")]
    public float scaleIncrement = 0.1f;

    [Tooltip("Rotation increment in degrees when using Q/E keys")]
    public float rotationIncrement = 15f;

    [Header("Current State")]
    [Tooltip("Currently selected image")]
    public PlacedImage selectedImage;

    [Tooltip("Whether in editor mode (vs player mode)")]
    public bool isEditorMode = true;

    // Track all placed images
    private List<PlacedImage> placedImages = new List<PlacedImage>();

    // Prefab for placed images (created at runtime)
    private GameObject placedImagePrefab;

    // Dragging state
    private bool isDragging = false;
    private Vector3 dragOffset;

    void Start()
    {
        // Get main camera if not assigned
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        CreatePlacedImagePrefab();
    }

    void Update()
    {
        if (!isEditorMode) return; // Only allow manipulation in editor mode

        // Don't process input if any dialog is open
        if (textLabelManager != null && textLabelManager.IsDialogOpen)
            return;

        if (saveMapDialog != null && saveMapDialog.IsDialogOpen)
            return;

        if (loadMapDialog != null && loadMapDialog.IsDialogOpen)
            return;

        HandleTestImagePlacement();
        HandleImageDragging(); // Must be before HandleImageSelection
        HandleImageSelection();
        HandleImageManipulation();
        HandleLayerOrdering();
        HandleImageDeletion();
        HandleImageDuplication();
    }

    /// <summary>
    /// Creates a prefab template for placed images at runtime
    /// </summary>
    void CreatePlacedImagePrefab()
    {
        placedImagePrefab = new GameObject("PlacedImagePrefab");
        placedImagePrefab.AddComponent<MeshFilter>();
        placedImagePrefab.AddComponent<MeshRenderer>();
        placedImagePrefab.AddComponent<BoxCollider>();
        placedImagePrefab.AddComponent<PlacedImage>();

        // Add frustum culler for performance optimization (with zoom-aware margin)
        FrustumCuller culler = placedImagePrefab.AddComponent<FrustumCuller>();
        culler.targetCamera = mainCamera;
        culler.checkInterval = 0.5f; // Check less frequently (was 0.1)
        culler.baseCullingMargin = 10f; // Larger margin to prevent aggressive culling (was 5)
        culler.referenceZoom = 10f; // Reference orthographic size
        culler.zoomAwareMargin = true; // Enable zoom-aware culling

        placedImagePrefab.SetActive(false); // Keep inactive, we'll clone it
    }

    /// <summary>
    /// Handle test image placement with spacebar (for development)
    /// </summary>
    void HandleTestImagePlacement()
    {
        if (Input.GetKeyDown(placeTestImageKey) && testTexture != null)
        {
            // Get mouse position in world space
            Vector3 worldPos = GetMouseWorldPosition();
            if (worldPos != Vector3.zero)
            {
                PlaceImage(testTexture, "Test Image", worldPos, 0);
            }
        }
    }

    /// <summary>
    /// Places an image on the map at the specified position
    /// </summary>
    public PlacedImage PlaceImage(Texture2D texture, string path, Vector3 position, int defaultLayer = 0, float defaultScale = 1.0f, bool randomVariation = false, bool usePositionSorting = false)
    {
        if (texture == null)
        {
            Debug.LogError("Cannot place null texture");
            return null;
        }

        // Fix defaultScale if it's invalid (0 or negative)
        if (defaultScale <= 0f)
        {
            Debug.LogWarning($"Invalid defaultScale {defaultScale}, using 1.0 instead");
            defaultScale = 1.0f;
        }

        // Create new game object for the image
        GameObject imageObj = Instantiate(placedImagePrefab);
        imageObj.name = "PlacedImage_" + System.IO.Path.GetFileNameWithoutExtension(path);
        imageObj.transform.position = position;

        // Apply rotation and scale based on randomVariation setting
        if (randomVariation)
        {
            // Apply random rotation for variety
            float randomRotation = Random.Range(0f, 360f);
            imageObj.transform.rotation = Quaternion.Euler(0, randomRotation, 0);

            // Apply default scale with ±10% random variation
            float scaleVariation = Random.Range(0.9f, 1.1f);
            float finalScale = defaultScale * scaleVariation;
            imageObj.transform.localScale = Vector3.one * finalScale;
            Debug.Log($"Placing image with random variation: scale={finalScale:F2} (base: {defaultScale}, variation: {scaleVariation:F2}), rotation={randomRotation:F0}°");
        }
        else
        {
            // No random variation - use exact defaultScale and no rotation
            imageObj.transform.rotation = Quaternion.identity;
            imageObj.transform.localScale = Vector3.one * defaultScale;
            Debug.Log($"Placing image without variation: scale={defaultScale:F2}, rotation=0°");
        }

        imageObj.SetActive(true);

        // Initialize the PlacedImage component
        PlacedImage placedImage = imageObj.GetComponent<PlacedImage>();

        if (placedImage == null)
        {
            Debug.LogError($"[ImageManager] PlacedImage component not found on prefab! GameObject: {imageObj.name}");
            return null;
        }

        Debug.Log($"[ImageManager] About to initialize PlacedImage - Texture: {texture.name} ({texture.width}x{texture.height}), Path: {path}");

        placedImage.Initialize(texture, path, defaultLayer, usePositionSorting);

        Debug.Log($"[ImageManager] PlacedImage initialized successfully");

        // Add to tracking list
        placedImages.Add(placedImage);

        // Don't auto-select - let images appear with normal colors
        // User can click to select if needed

        return placedImage;
    }

    /// <summary>
    /// Handle dragging images with the mouse (auto-selects on click)
    /// </summary>
    void HandleImageDragging()
    {
        // Start dragging
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

            // Get topmost non-transparent image at click point
            PlacedImage clickedImage = GetTopmostImageAtPoint(ray);

            // If we clicked on an image (non-transparent pixel), select it and start dragging immediately
            if (clickedImage != null)
            {
                SelectImage(clickedImage);
                isDragging = true;
                Vector3 mouseWorldPos = GetMouseWorldPosition();
                dragOffset = clickedImage.transform.position - mouseWorldPos;
            }
        }

        // Continue dragging
        if (isDragging && Input.GetMouseButton(0))
        {
            Vector3 mouseWorldPos = GetMouseWorldPosition();
            if (mouseWorldPos != Vector3.zero && selectedImage != null)
            {
                Vector3 newPos = mouseWorldPos + dragOffset;
                newPos.y = selectedImage.transform.position.y; // Keep Y position
                selectedImage.transform.position = newPos;
            }
        }

        // Stop dragging
        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;

            // Update layer order to recalculate render queue based on new position
            // (important for position-sorted images that moved to a new Z coordinate)
            if (selectedImage != null)
            {
                selectedImage.UpdateLayerOrder();
            }
        }
    }

    /// <summary>
    /// Handle mouse clicks for image selection
    /// </summary>
    void HandleImageSelection()
    {
        // Don't select while dragging
        if (isDragging) return;

        // Left click to select
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

            // Get topmost non-transparent image at click point
            PlacedImage clickedImage = GetTopmostImageAtPoint(ray);

            if (clickedImage != null)
            {
                SelectImage(clickedImage);
            }
            else
            {
                // Clicked on transparent pixel or empty space, deselect
                DeselectAll();
            }
        }
    }

    /// <summary>
    /// Selects an image
    /// </summary>
    void SelectImage(PlacedImage image)
    {
        // Deselect previous
        DeselectAll();

        // Select new
        selectedImage = image;
        if (selectedImage != null)
        {
            selectedImage.SetSelected(true);
        }
    }

    /// <summary>
    /// Deselects all images
    /// </summary>
    public void DeselectAll()
    {
        if (selectedImage != null)
        {
            selectedImage.SetSelected(false);
            selectedImage = null;
        }
    }

    /// <summary>
    /// Handle image manipulation (scale and rotation)
    /// </summary>
    void HandleImageManipulation()
    {
        if (selectedImage == null) return;

        // Scale controls: + to increase, - to decrease
        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
        {
            selectedImage.transform.localScale += Vector3.one * scaleIncrement;
        }
        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
        {
            Vector3 newScale = selectedImage.transform.localScale - Vector3.one * scaleIncrement;
            // Prevent negative scale
            if (newScale.x > 0.1f && newScale.y > 0.1f && newScale.z > 0.1f)
            {
                selectedImage.transform.localScale = newScale;
            }
        }

        // Rotation controls: Q to rotate counter-clockwise, E to rotate clockwise
        if (Input.GetKeyDown(KeyCode.Q))
        {
            selectedImage.transform.Rotate(0, -rotationIncrement, 0);
        }
        if (Input.GetKeyDown(KeyCode.E))
        {
            selectedImage.transform.Rotate(0, rotationIncrement, 0);
        }
    }

    /// <summary>
    /// Handle layer ordering with PageUp/PageDown
    /// </summary>
    void HandleLayerOrdering()
    {
        if (selectedImage == null)
        {
            // Debug: Check if keys are being detected
            if (Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.PageDown))
            {
                Debug.LogWarning("Page Up/Down pressed but no image selected!");
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.PageUp))
        {
            selectedImage.IncreaseLayer();
            Debug.Log($"Layer increased to {selectedImage.layerOrder}");
        }
        if (Input.GetKeyDown(KeyCode.PageDown))
        {
            selectedImage.DecreaseLayer();
            Debug.Log($"Layer decreased to {selectedImage.layerOrder}");
        }
    }

    /// <summary>
    /// Handle image deletion with Delete key
    /// </summary>
    void HandleImageDeletion()
    {
        if (selectedImage == null) return;

        if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace))
        {
            DeleteImage(selectedImage);
        }
    }

    /// <summary>
    /// Handle image duplication with C key (C for Clone)
    /// </summary>
    void HandleImageDuplication()
    {
        if (selectedImage == null) return;

        if (Input.GetKeyDown(KeyCode.C))
        {
            DuplicateImage(selectedImage);
        }
    }

    /// <summary>
    /// Duplicates an image on the map with random rotation and scale variation
    /// </summary>
    public void DuplicateImage(PlacedImage image)
    {
        if (image == null || image.imageTexture == null) return;

        // Create duplicate slightly offset from original
        Vector3 offset = new Vector3(0.5f, 0, 0.5f);
        Vector3 newPosition = image.transform.position + offset;

        // Get the original's exact scale and rotation
        float originalScale = image.transform.localScale.x; // Assuming uniform scale
        float originalRotation = image.transform.rotation.eulerAngles.y;

        // Create exact duplicate (no random variation)
        PlacedImage duplicate = PlaceImage(
            image.imageTexture,
            image.imagePath,
            newPosition,
            image.defaultLayer,
            originalScale,
            false, // No random variation - create exact duplicate
            image.usePositionSorting
        );

        if (duplicate != null)
        {
            // Copy exact rotation and layer from original
            duplicate.transform.rotation = Quaternion.Euler(0, originalRotation, 0);
            duplicate.layerOrder = image.layerOrder;
            duplicate.UpdateLayerOrder();
        }
    }

    /// <summary>
    /// Deletes an image from the map
    /// </summary>
    public void DeleteImage(PlacedImage image)
    {
        if (image == null) return;

        // Remove from tracking list
        placedImages.Remove(image);

        // Deselect if it was selected
        if (selectedImage == image)
        {
            selectedImage = null;
        }

        // Destroy the game object
        Destroy(image.gameObject);
    }

    /// <summary>
    /// Gets the mouse position in world space on the ground plane (Y=0)
    /// </summary>
    Vector3 GetMouseWorldPosition()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
        float distance;

        if (groundPlane.Raycast(ray, out distance))
        {
            return ray.GetPoint(distance);
        }

        return Vector3.zero;
    }

    /// <summary>
    /// Gets the topmost image at the click point, ignoring transparent pixels
    /// </summary>
    PlacedImage GetTopmostImageAtPoint(Ray ray)
    {
        // Get all hits at this point
        RaycastHit[] hits = Physics.RaycastAll(ray, 1000f);

        if (hits.Length == 0)
        {
            return null;
        }

        // Sort by layer order (highest first = topmost)
        System.Array.Sort(hits, (a, b) =>
        {
            PlacedImage imgA = a.collider.GetComponent<PlacedImage>();
            PlacedImage imgB = b.collider.GetComponent<PlacedImage>();

            if (imgA == null || imgB == null)
            {
                return 0;
            }

            // Higher layer = topmost = should be first
            return imgB.layerOrder.CompareTo(imgA.layerOrder);
        });

        // Check each hit from top to bottom
        foreach (RaycastHit hit in hits)
        {
            PlacedImage image = hit.collider.GetComponent<PlacedImage>();

            if (image == null || image.imageTexture == null)
            {
                continue;
            }

            // Check if the clicked pixel is transparent
            if (IsPixelTransparent(image, hit.point))
            {
                // Pixel is transparent, try next image
                continue;
            }

            // Found non-transparent pixel on topmost image!
            return image;
        }

        // All pixels were transparent or no valid images
        return null;
    }

    /// <summary>
    /// Checks if the clicked pixel on the image is transparent
    /// </summary>
    bool IsPixelTransparent(PlacedImage image, Vector3 worldHitPoint)
    {
        Texture2D texture = image.imageTexture;

        // Check if texture is readable
        try
        {
            // Convert world hit point to local space
            Vector3 localHit = image.transform.InverseTransformPoint(worldHitPoint);

            // Calculate the actual mesh size (matches CreateImagePlane())
            float width = texture.width / 100f;
            float height = texture.height / 100f;
            float halfWidth = width / 2f;
            float halfHeight = height / 2f;

            // Map from [-halfWidth, halfWidth] to [0, 1] UV coordinates
            float u = (localHit.x + halfWidth) / width;
            float v = (localHit.z + halfHeight) / height;

            // Clamp to texture bounds
            u = Mathf.Clamp01(u);
            v = Mathf.Clamp01(v);

            // Convert UV to pixel coordinates
            int pixelX = Mathf.FloorToInt(u * texture.width);
            int pixelY = Mathf.FloorToInt(v * texture.height);

            // Clamp to texture size
            pixelX = Mathf.Clamp(pixelX, 0, texture.width - 1);
            pixelY = Mathf.Clamp(pixelY, 0, texture.height - 1);

            // Get pixel color
            Color pixelColor = texture.GetPixel(pixelX, pixelY);

            // Consider pixel transparent if alpha < 0.01 (very low threshold for better selection of semi-transparent images)
            return pixelColor.a < 0.01f;
        }
        catch (UnityException)
        {
            // Texture not readable - assume non-transparent (select it)
            Debug.LogWarning($"Texture {texture.name} is not readable - cannot do pixel-perfect selection");
            return false;
        }
    }

    /// <summary>
    /// Get all placed images
    /// </summary>
    public List<PlacedImage> GetPlacedImages()
    {
        return new List<PlacedImage>(placedImages);
    }

    /// <summary>
    /// Checks if an image is currently selected
    /// Used by StatusBar to determine context
    /// </summary>
    public bool HasSelection()
    {
        return selectedImage != null;
    }

    /// <summary>
    /// Clear all placed images
    /// </summary>
    public void ClearAllImages()
    {
        foreach (var image in placedImages)
        {
            if (image != null)
            {
                Destroy(image.gameObject);
            }
        }

        placedImages.Clear();
        selectedImage = null;
    }

    // ========== Public API for StatusBar buttons (tablet support) ==========

    /// <summary>
    /// Gets the currently selected image
    /// </summary>
    public PlacedImage GetSelectedImage()
    {
        return selectedImage;
    }

    /// <summary>
    /// Rotates the selected image by the specified angle
    /// </summary>
    public void RotateSelected(float angle)
    {
        if (selectedImage != null)
        {
            selectedImage.transform.Rotate(0, angle, 0);
        }
    }

    /// <summary>
    /// Scales the selected image by the specified factor
    /// </summary>
    public void ScaleSelected(float factor)
    {
        if (selectedImage != null)
        {
            Vector3 newScale = selectedImage.transform.localScale * factor;
            // Prevent negative or too small scale
            if (newScale.x > 0.1f && newScale.y > 0.1f && newScale.z > 0.1f)
            {
                selectedImage.transform.localScale = newScale;
            }
        }
    }

    /// <summary>
    /// Changes the layer of the selected image by the specified delta
    /// </summary>
    public void ChangeLayerSelected(int delta)
    {
        if (selectedImage != null)
        {
            if (delta > 0)
            {
                selectedImage.IncreaseLayer();
            }
            else if (delta < 0)
            {
                selectedImage.DecreaseLayer();
            }
        }
    }
}
