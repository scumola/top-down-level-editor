using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>
/// Manages the image browser UI panel
/// Displays available images from libraries in a bottom panel
/// </summary>
public class ImageBrowserUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to the ImageManager")]
    public ImageManager imageManager;

    [Header("UI Settings")]
    [Tooltip("Key to toggle the browser panel")]
    public KeyCode toggleKey = KeyCode.B;

    [Tooltip("Height of the browser panel in pixels")]
    public float panelHeight = 250f;

    [Tooltip("Thumbnail size in pixels (max dimension)")]
    public float thumbnailSize = 150f;

    [Tooltip("Spacing between thumbnails")]
    public float thumbnailSpacing = 15f;

    [Header("Current State")]
    [Tooltip("Currently loaded libraries")]
    public List<ImageLibrary> libraries = new List<ImageLibrary>();

    [Tooltip("Currently selected image from browser")]
    public LibraryImage selectedLibraryImage;

    // UI Components
    private GameObject panelObject;
    private GameObject contentObject;
    private ScrollRect scrollRect;
    private bool isPanelVisible = false;

    // Preview/placement state
    private bool isPlacingImage = false;
    private GameObject previewObject;

    void Awake()
    {
        // Create panel in Awake to ensure it's ready before any Start() calls
        CreateBrowserPanel();
        // Don't hide initially - need panel visible to create thumbnails
    }

    void Start()
    {
        // Create a test library for development
        CreateTestLibrary();

        // Hide panel after thumbnails are created
        HidePanel();
    }

    void Update()
    {
        // Only allow browser in editor mode
        bool isEditorMode = imageManager != null && imageManager.isEditorMode;

        // Toggle panel visibility (only in editor mode)
        if (Input.GetKeyDown(toggleKey) && isEditorMode)
        {
            TogglePanel();
        }

        // Handle image placement preview (only in editor mode)
        if (isPlacingImage && isEditorMode)
        {
            UpdateImagePreview();

            // Place image on left click
            if (Input.GetMouseButtonDown(0))
            {
                PlaceSelectedImage();
            }

            // Cancel with right click or Escape
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                CancelImagePlacement();
            }
        }
        else if (isPlacingImage && !isEditorMode)
        {
            // Cancel placement if mode switched while placing
            CancelImagePlacement();
        }
    }

    /// <summary>
    /// Creates the browser panel UI
    /// </summary>
    void CreateBrowserPanel()
    {
        // Create panel
        panelObject = new GameObject("ImageBrowserPanel");
        panelObject.transform.SetParent(transform, false);

        RectTransform panelRect = panelObject.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0, 0);
        panelRect.anchorMax = new Vector2(1, 0);
        panelRect.pivot = new Vector2(0.5f, 0);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(0, panelHeight);

        // Add background image
        Image panelImage = panelObject.AddComponent<Image>();
        panelImage.color = new Color(0.2f, 0.2f, 0.2f, 0.95f);

        // Create scroll view
        GameObject scrollViewObject = new GameObject("ScrollView");
        scrollViewObject.transform.SetParent(panelObject.transform, false);

        RectTransform scrollViewRect = scrollViewObject.AddComponent<RectTransform>();
        scrollViewRect.anchorMin = Vector2.zero;
        scrollViewRect.anchorMax = Vector2.one;
        scrollViewRect.sizeDelta = Vector2.zero;

        scrollRect = scrollViewObject.AddComponent<ScrollRect>();
        scrollRect.horizontal = true;
        scrollRect.vertical = false;

        // Create viewport
        GameObject viewportObject = new GameObject("Viewport");
        viewportObject.transform.SetParent(scrollViewObject.transform, false);

        RectTransform viewportRect = viewportObject.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.sizeDelta = Vector2.zero;

        Image viewportImage = viewportObject.AddComponent<Image>();
        viewportImage.color = Color.clear;

        Mask viewportMask = viewportObject.AddComponent<Mask>();
        viewportMask.showMaskGraphic = false;

        scrollRect.viewport = viewportRect;

        // Create content container
        contentObject = new GameObject("Content");
        contentObject.transform.SetParent(viewportObject.transform, false);

        RectTransform contentRect = contentObject.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 0);
        contentRect.anchorMax = new Vector2(0, 1);
        contentRect.pivot = new Vector2(0, 0.5f);
        contentRect.anchoredPosition = Vector2.zero;

        HorizontalLayoutGroup layoutGroup = contentObject.AddComponent<HorizontalLayoutGroup>();
        layoutGroup.spacing = thumbnailSpacing;
        layoutGroup.childAlignment = TextAnchor.MiddleCenter;
        layoutGroup.childControlWidth = false;
        layoutGroup.childControlHeight = false;
        layoutGroup.childForceExpandWidth = false;
        layoutGroup.childForceExpandHeight = false;
        layoutGroup.padding = new RectOffset(15, 15, 15, 15);

        ContentSizeFitter sizeFitter = contentObject.AddComponent<ContentSizeFitter>();
        sizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        sizeFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        scrollRect.content = contentRect;
    }

    /// <summary>
    /// Refreshes the thumbnail display
    /// </summary>
    void RefreshThumbnails()
    {
        // Clear existing thumbnails
        foreach (Transform child in contentObject.transform)
        {
            Destroy(child.gameObject);
        }

        // Create thumbnails for all images in all libraries
        int thumbnailCount = 0;
        foreach (ImageLibrary library in libraries)
        {
            foreach (LibraryImage image in library.images)
            {
                CreateThumbnail(image);
                thumbnailCount++;
            }
        }

        // Manually calculate content width from thumbnails
        if (contentObject != null && thumbnailCount > 0)
        {
            RectTransform contentRect = contentObject.GetComponent<RectTransform>();
            HorizontalLayoutGroup layoutGroup = contentObject.GetComponent<HorizontalLayoutGroup>();

            float totalWidth = layoutGroup.padding.left + layoutGroup.padding.right;

            // Sum up all thumbnail widths
            foreach (Transform child in contentObject.transform)
            {
                LayoutElement le = child.GetComponent<LayoutElement>();
                if (le != null)
                {
                    totalWidth += le.preferredWidth + layoutGroup.spacing;
                }
            }

            // Remove one extra spacing
            if (contentObject.transform.childCount > 0)
            {
                totalWidth -= layoutGroup.spacing;
            }

            // Set content width manually
            contentRect.sizeDelta = new Vector2(totalWidth, 0);

            // Force rebuild
            Canvas.ForceUpdateCanvases();

            // Reset scroll to beginning
            if (scrollRect != null)
            {
                scrollRect.horizontalNormalizedPosition = 0f;
            }
        }
    }

    /// <summary>
    /// Creates a thumbnail button for an image
    /// </summary>
    void CreateThumbnail(LibraryImage libraryImage)
    {
        // Container for thumbnail (maintains aspect ratio)
        GameObject thumbnailContainer = new GameObject("Thumbnail_" + libraryImage.name);
        thumbnailContainer.transform.SetParent(contentObject.transform, false);

        RectTransform containerRect = thumbnailContainer.AddComponent<RectTransform>();

        // Calculate aspect ratio
        float width = thumbnailSize;
        float height = thumbnailSize;

        if (libraryImage.texture != null)
        {
            float aspect = (float)libraryImage.texture.width / libraryImage.texture.height;
            if (aspect > 1f)
            {
                // Wider than tall
                height = thumbnailSize / aspect;
            }
            else
            {
                // Taller than wide
                width = thumbnailSize * aspect;
            }
        }

        containerRect.sizeDelta = new Vector2(width, height + 20); // +20 for label

        // Add LayoutElement to tell the layout system our size
        LayoutElement layoutElement = thumbnailContainer.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = width;
        layoutElement.preferredHeight = height + 20;
        layoutElement.minWidth = width;
        layoutElement.minHeight = height + 20;

        // Create image object
        GameObject imageObject = new GameObject("Image");
        imageObject.transform.SetParent(thumbnailContainer.transform, false);

        RectTransform imageRect = imageObject.AddComponent<RectTransform>();
        imageRect.anchorMin = new Vector2(0.5f, 1f);
        imageRect.anchorMax = new Vector2(0.5f, 1f);
        imageRect.pivot = new Vector2(0.5f, 1f);
        imageRect.anchoredPosition = Vector2.zero;
        imageRect.sizeDelta = new Vector2(width, height);

        Image buttonImage = imageObject.AddComponent<Image>();
        buttonImage.type = Image.Type.Simple;
        buttonImage.preserveAspect = true;
        buttonImage.maskable = false; // Disable masking so images are visible

        // Set thumbnail image if texture is loaded
        if (libraryImage.texture != null)
        {
            Sprite sprite = Sprite.Create(
                libraryImage.texture,
                new Rect(0, 0, libraryImage.texture.width, libraryImage.texture.height),
                new Vector2(0.5f, 0.5f),
                100f // pixels per unit
            );
            buttonImage.sprite = sprite;
        }
        else
        {
            // Placeholder color
            buttonImage.color = new Color(0.5f, 0.5f, 0.5f, 1f);
        }

        // Add button component and click handler
        Button button = imageObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(() => OnThumbnailClicked(libraryImage));

        // Add label
        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(thumbnailContainer.transform, false);

        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0);
        labelRect.anchorMax = new Vector2(1, 0);
        labelRect.pivot = new Vector2(0.5f, 0);
        labelRect.sizeDelta = new Vector2(0, 20);
        labelRect.anchoredPosition = Vector2.zero;

        // Add semi-transparent background first (before adding Text)
        Image labelBg = labelObject.AddComponent<Image>();
        labelBg.color = new Color(0, 0, 0, 0.7f);
        labelBg.maskable = false; // Disable masking

        // Create text object as child of label background
        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(labelObject.transform, false);

        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        Text labelText = textObject.AddComponent<Text>();
        labelText.text = libraryImage.name;
        labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelText.fontSize = 12;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.color = Color.white;
        labelText.maskable = false; // Disable masking so text is visible
    }

    /// <summary>
    /// Called when a thumbnail is clicked
    /// </summary>
    void OnThumbnailClicked(LibraryImage libraryImage)
    {
        selectedLibraryImage = libraryImage;
        StartImagePlacement();
        // Keep panel visible so user can drag multiple images
    }

    /// <summary>
    /// Starts the image placement mode with preview
    /// </summary>
    void StartImagePlacement()
    {
        if (selectedLibraryImage == null || selectedLibraryImage.texture == null)
        {
            Debug.LogWarning("Cannot place image: texture not loaded");
            return;
        }

        isPlacingImage = true;

        // Create preview object
        previewObject = new GameObject("ImagePreview");
        previewObject.AddComponent<MeshFilter>();
        previewObject.AddComponent<MeshRenderer>();

        PlacedImage previewComponent = previewObject.AddComponent<PlacedImage>();
        previewComponent.Initialize(
            selectedLibraryImage.texture,
            selectedLibraryImage.url,
            selectedLibraryImage.defaultLayer
        );

        // Apply default scale to preview
        previewObject.transform.localScale = Vector3.one * selectedLibraryImage.defaultScale;

        // Make it semi-transparent for preview
        Material mat = previewObject.GetComponent<MeshRenderer>().material;
        Color color = mat.color;
        color.a = 0.5f;
        mat.color = color;
    }

    /// <summary>
    /// Updates the preview image position to follow the cursor
    /// </summary>
    void UpdateImagePreview()
    {
        if (previewObject == null || imageManager == null) return;

        Ray ray = imageManager.mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
        float distance;

        if (groundPlane.Raycast(ray, out distance))
        {
            Vector3 worldPos = ray.GetPoint(distance);
            worldPos.y = 0.5f + (selectedLibraryImage.defaultLayer * 0.001f);
            previewObject.transform.position = worldPos;
        }
    }

    /// <summary>
    /// Places the selected image at the preview location
    /// </summary>
    void PlaceSelectedImage()
    {
        if (previewObject == null || selectedLibraryImage == null || imageManager == null) return;

        // Place the actual image
        Vector3 position = previewObject.transform.position;
        imageManager.PlaceImage(
            selectedLibraryImage.texture,
            selectedLibraryImage.url,
            position,
            selectedLibraryImage.defaultLayer,
            selectedLibraryImage.defaultScale,
            selectedLibraryImage.randomVariation,
            selectedLibraryImage.usePositionSorting
        );

        // Keep preview active so user can place multiple copies
        // Preview will continue following the mouse for next placement
    }

    /// <summary>
    /// Cancels image placement
    /// </summary>
    void CancelImagePlacement()
    {
        if (previewObject != null)
        {
            Destroy(previewObject);
        }

        isPlacingImage = false;
        selectedLibraryImage = null;

        // Only show panel again if in editor mode
        bool isEditorMode = imageManager != null && imageManager.isEditorMode;
        if (isEditorMode)
        {
            ShowPanel();
        }
    }

    /// <summary>
    /// Toggles panel visibility
    /// </summary>
    void TogglePanel()
    {
        if (isPanelVisible)
        {
            HidePanel();
        }
        else
        {
            ShowPanel();
        }
    }

    /// <summary>
    /// Shows the browser panel
    /// </summary>
    public void ShowPanel()
    {
        if (panelObject != null)
        {
            panelObject.SetActive(true);
            isPanelVisible = true;
        }
    }

    /// <summary>
    /// Hides the browser panel
    /// </summary>
    public void HidePanel()
    {
        if (panelObject != null)
        {
            panelObject.SetActive(false);
            isPanelVisible = false;
        }
    }

    /// <summary>
    /// Adds a library to the browser
    /// </summary>
    public void AddLibrary(ImageLibrary library)
    {
        if (library != null)
        {
            // Check if library with same title already exists
            bool alreadyExists = false;
            foreach (ImageLibrary existing in libraries)
            {
                if (existing.title == library.title)
                {
                    alreadyExists = true;
                    Debug.LogWarning($"Library '{library.title}' already loaded. Skipping duplicate.");
                    break;
                }
            }

            if (!alreadyExists)
            {
                libraries.Add(library);
                RefreshThumbnails();
            }
        }
    }

    /// <summary>
    /// Creates a test library for development
    /// </summary>
    void CreateTestLibrary()
    {
        ImageLibrary testLib = new ImageLibrary("Test Library", "Developer", "Test images for development");

        // Note: In a real scenario, you would load textures from URLs or local files
        // For now, this creates placeholder entries
        // You can manually assign textures in the Unity Inspector or load them at runtime

        libraries.Add(testLib);
        RefreshThumbnails();
    }

    /// <summary>
    /// Load a library from JSON string
    /// </summary>
    public void LoadLibraryFromJson(string json)
    {
        ImageLibrary library = ImageLibrary.FromJson(json);
        if (library != null)
        {
            AddLibrary(library);
        }
    }
}
