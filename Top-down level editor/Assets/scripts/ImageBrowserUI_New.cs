using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>
/// Manages the hierarchical image browser UI panel
/// Supports navigation: Libraries → Categories → Images
/// </summary>
public class ImageBrowserUI_New : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to the ImageManager")]
    public ImageManager imageManager;

    [Tooltip("Reference to TextLabelManager (to check if dialog is open)")]
    public TextLabelManager textLabelManager;

    [Tooltip("Reference to SaveMapDialog (to check if dialog is open)")]
    public SaveMapDialog saveMapDialog;

    [Tooltip("Reference to LoadMapDialog (to check if dialog is open)")]
    public LoadMapDialog loadMapDialog;

    [Tooltip("Reference to LibraryManager (for lazy loading)")]
    public LibraryManager libraryManager;

    [Header("UI Settings")]
    [Tooltip("Key to toggle the browser panel")]
    public KeyCode toggleKey = KeyCode.B;

    [Tooltip("Height of the browser panel in pixels")]
    public float panelHeight = 250f;

    [Tooltip("Thumbnail size in pixels (max dimension)")]
    public float thumbnailSize = 150f;

    [Tooltip("Spacing between thumbnails")]
    public float thumbnailSpacing = 15f;

    [Header("Folder Settings")]
    [Tooltip("Color for folder icons")]
    public Color folderColor = new Color(1f, 0.8f, 0.3f, 1f); // Gold

    [Header("Current State")]
    [Tooltip("Currently loaded libraries")]
    public List<ImageLibrary> libraries = new List<ImageLibrary>();

    // Navigation state
    private enum ViewMode { Libraries, Categories, Images }
    private ViewMode currentViewMode = ViewMode.Libraries;
    private ImageLibrary currentLibrary = null;
    private string currentCategory = "";
    private Stack<ViewState> navigationHistory = new Stack<ViewState>();

    // Currently selected image for placement
    [Tooltip("Currently selected image from browser")]
    public LibraryImage selectedLibraryImage;

    // UI Components
    private GameObject panelObject;
    private GameObject headerObject;
    private GameObject contentObject;
    private ScrollRect scrollRect;
    private Text headerText;
    private Button backButton;
    private bool isPanelVisible = false;

    // Preview/placement state
    private bool isPlacingImage = false;
    private GameObject previewObject;

    /// <summary>
    /// Navigation state for history tracking
    /// </summary>
    private class ViewState
    {
        public ViewMode mode;
        public ImageLibrary library;
        public string category;

        public ViewState(ViewMode mode, ImageLibrary library, string category)
        {
            this.mode = mode;
            this.library = library;
            this.category = category;
        }
    }

    void Awake()
    {
        CreateBrowserPanel();
    }

    void Start()
    {
        // Find references if not assigned
        if (libraryManager == null)
        {
            libraryManager = LibraryManager.Instance;
        }

        if (saveMapDialog == null)
        {
            saveMapDialog = FindObjectOfType<SaveMapDialog>();
        }

        if (loadMapDialog == null)
        {
            loadMapDialog = FindObjectOfType<LoadMapDialog>();
        }

        // Test library creation removed - using real libraries from server now

        // Start at root view
        NavigateToRoot();

        // Hide panel initially
        HidePanel();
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

        // Create header with back button and breadcrumb
        CreateHeader();

        // Create scroll view
        GameObject scrollViewObject = new GameObject("ScrollView");
        scrollViewObject.transform.SetParent(panelObject.transform, false);

        RectTransform scrollViewRect = scrollViewObject.AddComponent<RectTransform>();
        scrollViewRect.anchorMin = new Vector2(0, 0);
        scrollViewRect.anchorMax = new Vector2(1, 1);
        scrollViewRect.offsetMin = new Vector2(0, 0);
        scrollViewRect.offsetMax = new Vector2(0, -40); // Leave space for header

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
    /// Creates the header with back button and breadcrumb text
    /// </summary>
    void CreateHeader()
    {
        headerObject = new GameObject("Header");
        headerObject.transform.SetParent(panelObject.transform, false);

        RectTransform headerRect = headerObject.AddComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0, 1);
        headerRect.anchorMax = new Vector2(1, 1);
        headerRect.pivot = new Vector2(0.5f, 1);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0, 40);

        Image headerBg = headerObject.AddComponent<Image>();
        headerBg.color = new Color(0.15f, 0.15f, 0.15f, 1f);

        // Back button
        GameObject backBtnObj = new GameObject("BackButton");
        backBtnObj.transform.SetParent(headerObject.transform, false);

        RectTransform backBtnRect = backBtnObj.AddComponent<RectTransform>();
        backBtnRect.anchorMin = new Vector2(0, 0.5f);
        backBtnRect.anchorMax = new Vector2(0, 0.5f);
        backBtnRect.pivot = new Vector2(0, 0.5f);
        backBtnRect.anchoredPosition = new Vector2(10, 0);
        backBtnRect.sizeDelta = new Vector2(120, 40);

        Image backBtnBg = backBtnObj.AddComponent<Image>();
        backBtnBg.color = new Color(0.4f, 0.4f, 0.4f, 1f);

        backButton = backBtnObj.AddComponent<Button>();
        backButton.targetGraphic = backBtnBg;
        backButton.onClick.AddListener(OnBackButtonClicked);

        // Back button text
        GameObject backTextObj = new GameObject("Text");
        backTextObj.transform.SetParent(backBtnObj.transform, false);

        RectTransform backTextRect = backTextObj.AddComponent<RectTransform>();
        backTextRect.anchorMin = Vector2.zero;
        backTextRect.anchorMax = Vector2.one;
        backTextRect.sizeDelta = Vector2.zero;

        Text backText = backTextObj.AddComponent<Text>();
        backText.text = "← Back";
        backText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        backText.fontSize = 24;
        backText.fontStyle = FontStyle.Bold;
        backText.alignment = TextAnchor.MiddleCenter;
        backText.color = Color.white;

        // Breadcrumb text
        GameObject breadcrumbObj = new GameObject("Breadcrumb");
        breadcrumbObj.transform.SetParent(headerObject.transform, false);

        RectTransform breadcrumbRect = breadcrumbObj.AddComponent<RectTransform>();
        breadcrumbRect.anchorMin = new Vector2(0, 0.5f);
        breadcrumbRect.anchorMax = new Vector2(1, 0.5f);
        breadcrumbRect.pivot = new Vector2(0.5f, 0.5f);
        breadcrumbRect.anchoredPosition = Vector2.zero;
        breadcrumbRect.sizeDelta = new Vector2(-140, 40);

        headerText = breadcrumbObj.AddComponent<Text>();
        headerText.text = "Libraries";
        headerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        headerText.fontSize = 20;
        headerText.fontStyle = FontStyle.Bold;
        headerText.alignment = TextAnchor.MiddleCenter;
        headerText.color = Color.white;
    }

    /// <summary>
    /// Refreshes the current view without changing navigation state
    /// </summary>
    void RefreshCurrentView()
    {
        UpdateHeader();
        RefreshContent();
    }

    /// <summary>
    /// Navigate to root (show all libraries)
    /// </summary>
    public void NavigateToRoot()
    {
        currentViewMode = ViewMode.Libraries;
        currentLibrary = null;
        currentCategory = "";
        navigationHistory.Clear();

        UpdateHeader();
        RefreshContent();
    }

    /// <summary>
    /// Navigate to a library (show categories or images)
    /// Triggers lazy loading of textures if not already loaded
    /// </summary>
    public void NavigateToLibrary(ImageLibrary library, string libraryUrl = "")
    {
        // Save current state to history
        navigationHistory.Push(new ViewState(currentViewMode, currentLibrary, currentCategory));

        currentLibrary = library;

        // Trigger lazy loading if URL provided and textures not loaded
        if (!string.IsNullOrEmpty(libraryUrl) && libraryManager != null)
        {
            LoadedLibrary loadedLib = libraryManager.GetLoadedLibrary(libraryUrl);
            if (loadedLib != null && !loadedLib.texturesLoaded)
            {
                LibraryLoadProgress progress = libraryManager.GetLoadProgress(libraryUrl);
                if (progress != null && !progress.isLoading)
                {
                    Debug.Log($"Lazy loading textures for library: {library.title}");
                    StartCoroutine(LoadLibraryTexturesWithProgress(libraryUrl));
                }
            }
        }

        // If library has categories, show them. Otherwise show all images.
        if (library.HasCategories())
        {
            currentViewMode = ViewMode.Categories;
            currentCategory = "";
        }
        else
        {
            currentViewMode = ViewMode.Images;
            currentCategory = "";
        }

        UpdateHeader();
        RefreshContent();
    }

    /// <summary>
    /// Navigate to a category (show images in category)
    /// </summary>
    public void NavigateToCategory(string category)
    {
        // Save current state to history
        navigationHistory.Push(new ViewState(currentViewMode, currentLibrary, currentCategory));

        currentViewMode = ViewMode.Images;
        currentCategory = category;

        UpdateHeader();
        RefreshContent();
    }

    /// <summary>
    /// Go back to previous view
    /// </summary>
    void OnBackButtonClicked()
    {
        if (navigationHistory.Count > 0)
        {
            ViewState previousState = navigationHistory.Pop();
            currentViewMode = previousState.mode;
            currentLibrary = previousState.library;
            currentCategory = previousState.category;

            UpdateHeader();
            RefreshContent();
        }
        else
        {
            // Already at root, just refresh
            NavigateToRoot();
        }
    }

    /// <summary>
    /// Updates the header text and back button visibility
    /// </summary>
    void UpdateHeader()
    {
        if (headerText == null || backButton == null) return;

        // Update breadcrumb text
        string breadcrumb = "";
        switch (currentViewMode)
        {
            case ViewMode.Libraries:
                breadcrumb = "Libraries";
                break;
            case ViewMode.Categories:
                breadcrumb = $"{currentLibrary.title} / Categories";
                break;
            case ViewMode.Images:
                if (string.IsNullOrEmpty(currentCategory))
                {
                    breadcrumb = $"{currentLibrary.title} / All Images";
                }
                else
                {
                    breadcrumb = $"{currentLibrary.title} / {currentCategory}";
                }
                break;
        }
        headerText.text = breadcrumb;

        // Show/hide back button
        backButton.gameObject.SetActive(currentViewMode != ViewMode.Libraries || navigationHistory.Count > 0);
    }

    /// <summary>
    /// Refreshes the content area based on current view mode
    /// </summary>
    void RefreshContent()
    {
        // Clear existing content
        foreach (Transform child in contentObject.transform)
        {
            Destroy(child.gameObject);
        }

        switch (currentViewMode)
        {
            case ViewMode.Libraries:
                ShowLibraries();
                break;
            case ViewMode.Categories:
                ShowCategories();
                break;
            case ViewMode.Images:
                ShowImages();
                break;
        }

        // Update content width
        UpdateContentWidth();

        // Reset scroll position
        if (scrollRect != null)
        {
            scrollRect.horizontalNormalizedPosition = 0f;
        }
    }

    /// <summary>
    /// Shows all libraries as folders
    /// </summary>
    void ShowLibraries()
    {
        if (libraryManager == null) return;

        List<LoadedLibrary> loadedLibraries = libraryManager.GetAllLibraries();

        foreach (LoadedLibrary loadedLib in loadedLibraries)
        {
            // Get loading progress
            LibraryLoadProgress progress = libraryManager.GetLoadProgress(loadedLib.url);
            string progressText = progress != null ? progress.GetProgressString() : "";

            CreateLibraryFolderButton(
                loadedLib.library.title,
                progressText,
                loadedLib.url,
                () => NavigateToLibrary(loadedLib.library, loadedLib.url),
                () => OnRemoveLibrary(loadedLib.url, loadedLib.library.title)
            );
        }

        // Also show legacy libraries from local list (for backward compatibility)
        foreach (ImageLibrary library in libraries)
        {
            // Check if this library is already shown from LibraryManager
            bool alreadyShown = false;
            foreach (LoadedLibrary loadedLib in loadedLibraries)
            {
                if (loadedLib.library.title == library.title)
                {
                    alreadyShown = true;
                    break;
                }
            }

            if (!alreadyShown)
            {
                CreateFolderButton(library.title, () => NavigateToLibrary(library, ""));
            }
        }
    }

    /// <summary>
    /// Shows categories in current library as folders
    /// </summary>
    void ShowCategories()
    {
        if (currentLibrary == null) return;

        List<string> categories = currentLibrary.GetCategories();

        foreach (string category in categories)
        {
            CreateFolderButton(category, () => NavigateToCategory(category));
        }

        // If there are uncategorized images, show them too
        List<LibraryImage> uncategorized = currentLibrary.GetUncategorizedImages();
        if (uncategorized.Count > 0)
        {
            CreateFolderButton("Uncategorized", () => NavigateToCategory(""));
        }
    }

    /// <summary>
    /// Shows images in current library/category
    /// </summary>
    void ShowImages()
    {
        if (currentLibrary == null) return;

        List<LibraryImage> imagesToShow;

        if (string.IsNullOrEmpty(currentCategory))
        {
            // Show all images (or uncategorized if we came from categories view)
            if (currentLibrary.HasCategories())
            {
                imagesToShow = currentLibrary.GetUncategorizedImages();
            }
            else
            {
                imagesToShow = currentLibrary.images;
            }
        }
        else
        {
            // Show images in specific category
            imagesToShow = currentLibrary.GetImagesByCategory(currentCategory);
        }

        foreach (LibraryImage image in imagesToShow)
        {
            CreateImageThumbnail(image);
        }
    }

    /// <summary>
    /// Creates a folder button
    /// </summary>
    void CreateFolderButton(string folderName, System.Action onClick)
    {
        GameObject folderObj = new GameObject("Folder_" + folderName);
        folderObj.transform.SetParent(contentObject.transform, false);

        RectTransform folderRect = folderObj.AddComponent<RectTransform>();
        folderRect.sizeDelta = new Vector2(thumbnailSize, thumbnailSize + 40);

        LayoutElement layoutElement = folderObj.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = thumbnailSize;
        layoutElement.preferredHeight = thumbnailSize + 40;

        // Folder icon (colored square with folder symbol)
        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(folderObj.transform, false);

        RectTransform iconRect = iconObj.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 1f);
        iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(0.5f, 1f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(thumbnailSize, thumbnailSize);

        Image iconImage = iconObj.AddComponent<Image>();
        iconImage.color = folderColor;
        iconImage.maskable = false;

        Button folderButton = iconObj.AddComponent<Button>();
        folderButton.targetGraphic = iconImage;
        folderButton.onClick.AddListener(() => onClick());

        // Folder symbol (📁)
        GameObject symbolObj = new GameObject("Symbol");
        symbolObj.transform.SetParent(iconObj.transform, false);

        RectTransform symbolRect = symbolObj.AddComponent<RectTransform>();
        symbolRect.anchorMin = Vector2.zero;
        symbolRect.anchorMax = Vector2.one;
        symbolRect.sizeDelta = Vector2.zero;

        Text symbolText = symbolObj.AddComponent<Text>();
        symbolText.text = "📁";
        symbolText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        symbolText.fontSize = 80;
        symbolText.alignment = TextAnchor.MiddleCenter;
        symbolText.color = new Color(0.3f, 0.2f, 0.1f, 1f);

        // Label
        GameObject labelObj = new GameObject("Label");
        labelObj.transform.SetParent(folderObj.transform, false);

        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0);
        labelRect.anchorMax = new Vector2(1, 0);
        labelRect.pivot = new Vector2(0.5f, 0);
        labelRect.sizeDelta = new Vector2(0, 30);
        labelRect.anchoredPosition = Vector2.zero;

        Image labelBg = labelObj.AddComponent<Image>();
        labelBg.color = new Color(0, 0, 0, 0.7f);
        labelBg.maskable = false;

        GameObject labelTextObj = new GameObject("Text");
        labelTextObj.transform.SetParent(labelObj.transform, false);

        RectTransform labelTextRect = labelTextObj.AddComponent<RectTransform>();
        labelTextRect.anchorMin = Vector2.zero;
        labelTextRect.anchorMax = Vector2.one;
        labelTextRect.sizeDelta = Vector2.zero;

        Text labelText = labelTextObj.AddComponent<Text>();
        labelText.text = folderName;
        labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelText.fontSize = 24;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.color = Color.white;
        labelText.maskable = false;
    }

    /// <summary>
    /// Creates a library folder button with remove button and progress display
    /// </summary>
    void CreateLibraryFolderButton(string folderName, string progressText, string libraryUrl, System.Action onClick, System.Action onRemove)
    {
        GameObject folderObj = new GameObject("LibFolder_" + folderName);
        folderObj.transform.SetParent(contentObject.transform, false);

        RectTransform folderRect = folderObj.AddComponent<RectTransform>();
        folderRect.sizeDelta = new Vector2(thumbnailSize, thumbnailSize + 60); // Extra space for label + progress

        LayoutElement layoutElement = folderObj.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = thumbnailSize;
        layoutElement.preferredHeight = thumbnailSize + 60;

        // Folder icon (colored square with folder symbol)
        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(folderObj.transform, false);

        RectTransform iconRect = iconObj.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 1f);
        iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(0.5f, 1f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(thumbnailSize, thumbnailSize);

        Image iconImage = iconObj.AddComponent<Image>();
        iconImage.color = folderColor;
        iconImage.maskable = false;

        Button folderButton = iconObj.AddComponent<Button>();
        folderButton.targetGraphic = iconImage;
        folderButton.onClick.AddListener(() => onClick());

        // Folder symbol (📁)
        GameObject symbolObj = new GameObject("Symbol");
        symbolObj.transform.SetParent(iconObj.transform, false);

        RectTransform symbolRect = symbolObj.AddComponent<RectTransform>();
        symbolRect.anchorMin = Vector2.zero;
        symbolRect.anchorMax = Vector2.one;
        symbolRect.sizeDelta = Vector2.zero;

        Text symbolText = symbolObj.AddComponent<Text>();
        symbolText.text = "📁";
        symbolText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        symbolText.fontSize = 80;
        symbolText.alignment = TextAnchor.MiddleCenter;
        symbolText.color = new Color(0.3f, 0.2f, 0.1f, 1f);

        // Remove button (top-right corner)
        GameObject removeObj = new GameObject("RemoveButton");
        removeObj.transform.SetParent(iconObj.transform, false);

        RectTransform removeRect = removeObj.AddComponent<RectTransform>();
        removeRect.anchorMin = new Vector2(1f, 1f);
        removeRect.anchorMax = new Vector2(1f, 1f);
        removeRect.pivot = new Vector2(1f, 1f);
        removeRect.anchoredPosition = new Vector2(-5, -5);
        removeRect.sizeDelta = new Vector2(30, 30);

        Image removeBg = removeObj.AddComponent<Image>();
        removeBg.color = new Color(0.9f, 0.1f, 0.1f, 1.0f); // Solid red background
        removeBg.maskable = false;

        Button removeButton = removeObj.AddComponent<Button>();
        removeButton.targetGraphic = removeBg;
        removeButton.onClick.AddListener(() => onRemove());

        // Remove button text (X)
        GameObject removeTextObj = new GameObject("Text");
        removeTextObj.transform.SetParent(removeObj.transform, false);

        RectTransform removeTextRect = removeTextObj.AddComponent<RectTransform>();
        removeTextRect.anchorMin = Vector2.zero;
        removeTextRect.anchorMax = Vector2.one;
        removeTextRect.sizeDelta = Vector2.zero;

        Text removeTextText = removeTextObj.AddComponent<Text>();
        removeTextText.text = "X"; // Simple X character
        removeTextText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        removeTextText.fontSize = 24;
        removeTextText.fontStyle = FontStyle.Bold;
        removeTextText.alignment = TextAnchor.MiddleCenter;
        removeTextText.color = Color.white;
        removeTextText.horizontalOverflow = HorizontalWrapMode.Overflow;
        removeTextText.verticalOverflow = VerticalWrapMode.Overflow;
        removeTextText.maskable = false; // Critical for text rendering

        // Label (title)
        GameObject labelObj = new GameObject("Label");
        labelObj.transform.SetParent(folderObj.transform, false);

        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0);
        labelRect.anchorMax = new Vector2(1, 0);
        labelRect.pivot = new Vector2(0.5f, 0);
        labelRect.sizeDelta = new Vector2(0, 30);
        labelRect.anchoredPosition = new Vector2(0, 30); // Above progress text

        Image labelBg = labelObj.AddComponent<Image>();
        labelBg.color = new Color(0, 0, 0, 0.7f);
        labelBg.maskable = false;

        GameObject labelTextObj = new GameObject("Text");
        labelTextObj.transform.SetParent(labelObj.transform, false);

        RectTransform labelTextRect = labelTextObj.AddComponent<RectTransform>();
        labelTextRect.anchorMin = Vector2.zero;
        labelTextRect.anchorMax = Vector2.one;
        labelTextRect.sizeDelta = Vector2.zero;

        Text labelText = labelTextObj.AddComponent<Text>();
        labelText.text = folderName;
        labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelText.fontSize = 24;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.color = Color.white;
        labelText.maskable = false;

        // Progress text
        GameObject progressObj = new GameObject("Progress");
        progressObj.transform.SetParent(folderObj.transform, false);

        RectTransform progressRect = progressObj.AddComponent<RectTransform>();
        progressRect.anchorMin = new Vector2(0, 0);
        progressRect.anchorMax = new Vector2(1, 0);
        progressRect.pivot = new Vector2(0.5f, 0);
        progressRect.sizeDelta = new Vector2(0, 30);
        progressRect.anchoredPosition = Vector2.zero;

        Image progressBg = progressObj.AddComponent<Image>();
        progressBg.color = new Color(0, 0, 0, 0.7f);
        progressBg.maskable = false;

        GameObject progressTextObj = new GameObject("Text");
        progressTextObj.transform.SetParent(progressObj.transform, false);

        RectTransform progressTextRect = progressTextObj.AddComponent<RectTransform>();
        progressTextRect.anchorMin = Vector2.zero;
        progressTextRect.anchorMax = Vector2.one;
        progressTextRect.sizeDelta = Vector2.zero;

        Text progressTextText = progressTextObj.AddComponent<Text>();
        progressTextText.text = progressText;
        progressTextText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        progressTextText.fontSize = 20;
        progressTextText.alignment = TextAnchor.MiddleCenter;
        progressTextText.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        progressTextText.maskable = false;
    }

    /// <summary>
    /// Handles remove library button click
    /// </summary>
    void OnRemoveLibrary(string libraryUrl, string libraryTitle)
    {
        if (libraryManager == null) return;

        Debug.Log($"Removing library: {libraryTitle} ({libraryUrl})");

        // Remove from LibraryManager
        bool removed = libraryManager.RemoveLibrary(libraryUrl);

        if (removed)
        {
            // Refresh view if we're at root
            if (currentViewMode == ViewMode.Libraries)
            {
                RefreshContent();
            }

            Debug.Log($"Library '{libraryTitle}' removed successfully");
        }
        else
        {
            Debug.LogWarning($"Failed to remove library: {libraryTitle}");
        }
    }

    /// <summary>
    /// Coroutine to load library textures with progress updates
    /// </summary>
    System.Collections.IEnumerator LoadLibraryTexturesWithProgress(string libraryUrl)
    {
        if (libraryManager == null) yield break;

        // Start loading
        libraryManager.LoadLibraryTextures(libraryUrl, (loaded, total) =>
        {
            // Progress callback - refresh view to update progress display
            if (currentViewMode == ViewMode.Libraries)
            {
                RefreshContent();
            }
        });

        // Wait for loading to complete
        LibraryLoadProgress progress = libraryManager.GetLoadProgress(libraryUrl);
        while (progress != null && progress.isLoading)
        {
            yield return new WaitForSeconds(0.5f);
            progress = libraryManager.GetLoadProgress(libraryUrl);
        }

        // Final refresh after loading completes
        if (currentViewMode == ViewMode.Libraries)
        {
            RefreshContent();
        }

        Debug.Log($"Library textures loaded for: {libraryUrl}");
    }

    /// <summary>
    /// Creates an image thumbnail
    /// </summary>
    void CreateImageThumbnail(LibraryImage libraryImage)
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
                height = thumbnailSize / aspect;
            }
            else
            {
                width = thumbnailSize * aspect;
            }
        }

        containerRect.sizeDelta = new Vector2(width, height + 20);

        LayoutElement layoutElement = thumbnailContainer.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = width;
        layoutElement.preferredHeight = height + 20;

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
        buttonImage.maskable = false;

        if (libraryImage.texture != null)
        {
            Sprite sprite = Sprite.Create(
                libraryImage.texture,
                new Rect(0, 0, libraryImage.texture.width, libraryImage.texture.height),
                new Vector2(0.5f, 0.5f),
                100f
            );
            buttonImage.sprite = sprite;
        }
        else
        {
            buttonImage.color = new Color(0.5f, 0.5f, 0.5f, 1f);
        }

        Button button = imageObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(() => OnThumbnailClicked(libraryImage));

        // Label
        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(thumbnailContainer.transform, false);

        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0);
        labelRect.anchorMax = new Vector2(1, 0);
        labelRect.pivot = new Vector2(0.5f, 0);
        labelRect.sizeDelta = new Vector2(0, 20);
        labelRect.anchoredPosition = Vector2.zero;

        Image labelBg = labelObject.AddComponent<Image>();
        labelBg.color = new Color(0, 0, 0, 0.7f);
        labelBg.maskable = false;

        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(labelObject.transform, false);

        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        Text labelText = textObject.AddComponent<Text>();
        labelText.text = libraryImage.name;
        labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelText.fontSize = 16;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.color = Color.white;
        labelText.maskable = false;
    }

    /// <summary>
    /// Updates content width for scrolling
    /// </summary>
    void UpdateContentWidth()
    {
        if (contentObject == null) return;

        RectTransform contentRect = contentObject.GetComponent<RectTransform>();
        HorizontalLayoutGroup layoutGroup = contentObject.GetComponent<HorizontalLayoutGroup>();

        float totalWidth = layoutGroup.padding.left + layoutGroup.padding.right;

        foreach (Transform child in contentObject.transform)
        {
            LayoutElement le = child.GetComponent<LayoutElement>();
            if (le != null)
            {
                totalWidth += le.preferredWidth + layoutGroup.spacing;
            }
        }

        if (contentObject.transform.childCount > 0)
        {
            totalWidth -= layoutGroup.spacing;
        }

        contentRect.sizeDelta = new Vector2(totalWidth, 0);
        Canvas.ForceUpdateCanvases();
    }

    /// <summary>
    /// Called when an image thumbnail is clicked
    /// </summary>
    void OnThumbnailClicked(LibraryImage libraryImage)
    {
        selectedLibraryImage = libraryImage;
        StartImagePlacement();
        // Keep panel visible for multiple placements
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

        // Make it semi-transparent for preview and always render on top
        Material mat = previewObject.GetComponent<MeshRenderer>().material;
        Color color = mat.color;
        color.a = 0.5f;
        mat.color = color;

        // Set very high render queue so preview always appears on top of placed images
        mat.renderQueue = 5000;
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

        // Keep preview active for multiple placements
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
    }

    /// <summary>
    /// Toggles panel visibility
    /// </summary>
    public void TogglePanel()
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

            // Refresh the current view to show any newly loaded libraries
            RefreshCurrentView();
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
    /// Checks if currently in placement mode (image selected for placement)
    /// Used by StatusBar to determine context
    /// </summary>
    public bool IsPlacementMode()
    {
        return isPlacingImage;
    }

    /// <summary>
    /// Triggers image placement at current preview location
    /// Used by StatusBar "Place" button for tablet support
    /// </summary>
    public void TriggerPlacement()
    {
        if (isPlacingImage)
        {
            PlaceSelectedImage();
        }
    }

    /// <summary>
    /// Cancels current image placement
    /// Used by StatusBar "Cancel" button for tablet support
    /// </summary>
    public void CancelPlacement()
    {
        CancelImagePlacement();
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
                Debug.Log($"Added library: {library.title}");

                // If we're at root view, refresh to show new library
                if (currentViewMode == ViewMode.Libraries)
                {
                    RefreshContent();
                }
            }
        }
    }

    /// <summary>
    /// Creates a test library for development
    /// </summary>
    void CreateTestLibrary()
    {
        ImageLibrary testLib = new ImageLibrary("Test Library", "Developer", "Test images for development");
        libraries.Add(testLib);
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
