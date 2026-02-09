using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Displays contextual key hints (as clickable buttons) and mouse coordinates at the top of the screen
/// Updates based on current state (image selected, placement mode, etc.)
/// Buttons are clickable for tablet/touch support
/// </summary>
public class StatusBar : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to ImageManager")]
    public ImageManager imageManager;

    [Tooltip("Reference to ImageBrowserUI")]
    public ImageBrowserUI_New imageBrowserUI;

    [Tooltip("Reference to Main Camera")]
    public Camera mainCamera;

    [Tooltip("Reference to PlayerGrid")]
    public PlayerGrid playerGrid;

    [Tooltip("Reference to TextLabelManager")]
    public TextLabelManager textLabelManager;

    [Tooltip("Reference to HelpDialog")]
    public HelpDialog helpDialog;

    [Tooltip("Reference to MapManager")]
    public MapManager mapManager;

    [Tooltip("Reference to ServerManager")]
    public ServerManager serverManager;

    [Header("Settings")]
    [Tooltip("Height of status bar in pixels")]
    public float barHeight = 50f;

    [Tooltip("Font size for status text")]
    public int fontSize = 14;

    [Tooltip("Update interval for mouse coordinates (seconds")]
    public float updateInterval = 0.1f;

    // UI components
    private GameObject statusBarPanel;
    private GameObject buttonContainer;
    private Text coordsText;

    private float lastUpdateTime;
    private List<GameObject> hintButtons = new List<GameObject>();

    // Cached white sprite for UI
    private Sprite whiteSprite;

    // Track state to only update hints when state changes
    private bool lastInPlacementMode = false;
    private bool lastImageSelected = false;

    void Start()
    {
        // Find references if not assigned
        if (imageManager == null)
        {
            imageManager = FindObjectOfType<ImageManager>();
        }

        if (imageBrowserUI == null)
        {
            imageBrowserUI = FindObjectOfType<ImageBrowserUI_New>();
        }

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (playerGrid == null)
        {
            playerGrid = FindObjectOfType<PlayerGrid>();
        }

        if (textLabelManager == null)
        {
            textLabelManager = FindObjectOfType<TextLabelManager>();
        }

        if (helpDialog == null)
        {
            helpDialog = FindObjectOfType<HelpDialog>();
        }

        if (mapManager == null)
        {
            mapManager = FindObjectOfType<MapManager>();
        }

        if (serverManager == null)
        {
            serverManager = FindObjectOfType<ServerManager>();
        }

        CreateStatusBar();
        lastUpdateTime = Time.time;

        // Create initial buttons
        UpdateHints();
    }

    void Update()
    {
        // Check current state
        bool inPlacementMode = imageBrowserUI != null && imageBrowserUI.IsPlacementMode();
        bool imageSelected = imageManager != null && imageManager.HasSelection();

        // Only update hints when state changes (not every frame!)
        if (inPlacementMode != lastInPlacementMode || imageSelected != lastImageSelected)
        {
            UpdateHints();
            lastInPlacementMode = inPlacementMode;
            lastImageSelected = imageSelected;
        }

        // Update coordinates periodically (not every frame for performance)
        if (Time.time - lastUpdateTime >= updateInterval)
        {
            UpdateCoordinates();
            lastUpdateTime = Time.time;
        }
    }

    /// <summary>
    /// Creates the status bar UI
    /// </summary>
    void CreateStatusBar()
    {
        // Find or create canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[StatusBar] No canvas found");
            return;
        }

        // Create panel
        statusBarPanel = new GameObject("StatusBar");
        statusBarPanel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = statusBarPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0, 1);
        panelRect.anchorMax = new Vector2(1, 1);
        panelRect.pivot = new Vector2(0.5f, 1);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(0, barHeight);

        Image panelImage = statusBarPanel.AddComponent<Image>();
        panelImage.sprite = CreateWhiteSprite();
        panelImage.color = new Color(0, 0, 0, 0.8f); // Dark background

        // Create button container (left side)
        buttonContainer = new GameObject("ButtonContainer");
        buttonContainer.transform.SetParent(statusBarPanel.transform, false);

        RectTransform containerRect = buttonContainer.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0, 0);
        containerRect.anchorMax = new Vector2(0.75f, 1);
        containerRect.pivot = new Vector2(0, 0.5f);
        containerRect.anchoredPosition = new Vector2(5, 0);
        containerRect.sizeDelta = Vector2.zero;

        HorizontalLayoutGroup layout = buttonContainer.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 5;
        layout.padding = new RectOffset(5, 5, 5, 5);
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = false;
        layout.childControlHeight = true;
        layout.childControlWidth = true;

        // Create coordinates text (right side)
        GameObject coordsTextObj = new GameObject("CoordsText");
        coordsTextObj.transform.SetParent(statusBarPanel.transform, false);

        RectTransform coordsRect = coordsTextObj.AddComponent<RectTransform>();
        coordsRect.anchorMin = new Vector2(0.75f, 0);
        coordsRect.anchorMax = new Vector2(1, 1);
        coordsRect.pivot = new Vector2(1, 0.5f);
        coordsRect.anchoredPosition = new Vector2(-10, 0);
        coordsRect.sizeDelta = Vector2.zero;

        coordsText = coordsTextObj.AddComponent<Text>();
        coordsText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        coordsText.fontSize = fontSize;
        coordsText.alignment = TextAnchor.MiddleRight;
        coordsText.color = new Color(0.7f, 0.7f, 1f); // Light blue for coords
        coordsText.text = "X: 0.0, Z: 0.0";

        Debug.Log("[StatusBar] Status bar created");
    }

    /// <summary>
    /// Updates the hints buttons based on current state
    /// </summary>
    void UpdateHints()
    {
        if (buttonContainer == null) return;

        // Check if in placement mode (browser has an image selected for placement)
        bool inPlacementMode = imageBrowserUI != null && imageBrowserUI.IsPlacementMode();

        // Check if an image is selected
        bool imageSelected = imageManager != null && imageManager.HasSelection();

        // Clear existing buttons
        foreach (GameObject btn in hintButtons)
        {
            Destroy(btn);
        }
        hintButtons.Clear();

        if (inPlacementMode)
        {
            // Placement mode buttons
            CreateHintButton("Place", "Click: Place", OnPlaceImage);
            CreateHintButton("Cancel", "Right/Esc: Cancel", OnCancelPlacement);
            CreateHintButton("Help", "?: Help", OnShowHelp);
        }
        else if (imageSelected)
        {
            // Image selected mode buttons
            CreateHintButton("Q: Rotate L", "Q: Rotate Left", OnRotateLeft);
            CreateHintButton("E: Rotate R", "E: Rotate Right", OnRotateRight);
            CreateHintButton("+: Scale Up", "+: Scale Up", OnScaleUp);
            CreateHintButton("-: Scale Dn", "-: Scale Down", OnScaleDown);
            CreateHintButton("PgUp: Layer+", "PgUp: Layer Up", OnLayerUp);
            CreateHintButton("PgDn: Layer-", "PgDn: Layer Down", OnLayerDown);
            CreateHintButton("C: Clone", "C: Clone", OnClone);
            CreateHintButton("Del: Delete", "Del: Delete", OnDelete);
            CreateHintButton("Esc: Desel", "Esc: Deselect", OnDeselect);
            CreateHintButton("Help", "?: Help", OnShowHelp);
        }
        else
        {
            // Default mode buttons
            CreateHintButton("B: Browser", "B: Browser", OnToggleBrowser);
            CreateHintButton("G: Grid", "G: Grid", OnToggleGrid);
            CreateHintButton("T: Text", "T: Text", OnAddText);
            CreateHintButton("Ctrl+Alt+S", "Ctrl+Alt+S: Save", OnSaveMap);
            CreateHintButton("Ctrl+Alt+L", "Ctrl+Alt+L: Load", OnLoadMap);
            CreateHintButton("Help", "?: Help", OnShowHelp);
        }
    }

    /// <summary>
    /// Creates a hint button
    /// </summary>
    void CreateHintButton(string label, string tooltip, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObj = new GameObject($"HintBtn_{label}");
        buttonObj.transform.SetParent(buttonContainer.transform, false);

        // Set fixed width for consistent button size
        LayoutElement layoutElement = buttonObj.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = label.Length * 8 + 20; // Approximate width based on text length
        layoutElement.preferredHeight = 35;

        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.sprite = CreateWhiteSprite();
        buttonImage.color = new Color(0.2f, 0.4f, 0.6f, 0.9f); // Blue button
        buttonImage.raycastTarget = true; // Ensure button receives clicks

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(onClick);

        // Add tooltip component (basic, shows on hover - won't work on touch but helps on desktop)
        // TODO: Could add touch-friendly tooltip later

        // Button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        Text text = textObj.AddComponent<Text>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = fontSize;

        hintButtons.Add(buttonObj);
    }

    /// <summary>
    /// Updates the coordinates display with current mouse position
    /// </summary>
    void UpdateCoordinates()
    {
        if (coordsText == null || mainCamera == null) return;

        Vector3 worldPos = GetMouseWorldPosition();
        coordsText.text = $"X: {worldPos.x:F1}, Z: {worldPos.z:F1}";
    }

    /// <summary>
    /// Gets the mouse position in world space on the ground plane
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
    /// Sets the visibility of the status bar
    /// </summary>
    public void SetVisible(bool visible)
    {
        if (statusBarPanel != null)
        {
            statusBarPanel.SetActive(visible);
        }
    }

    /// <summary>
    /// Creates or retrieves a white sprite for UI elements
    /// </summary>
    Sprite CreateWhiteSprite()
    {
        if (whiteSprite == null)
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            whiteSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        }
        return whiteSprite;
    }

    // ========== Button Action Handlers ==========

    void OnPlaceImage()
    {
        // Simulate left mouse click to place image
        if (imageBrowserUI != null && imageBrowserUI.IsPlacementMode())
        {
            // ImageBrowserUI handles placement on click, just trigger it
            imageBrowserUI.TriggerPlacement();
        }
    }

    void OnCancelPlacement()
    {
        if (imageBrowserUI != null)
        {
            imageBrowserUI.CancelPlacement();
        }
    }

    void OnRotateLeft()
    {
        if (imageManager != null && imageManager.HasSelection())
        {
            imageManager.RotateSelected(-15f);
        }
    }

    void OnRotateRight()
    {
        if (imageManager != null && imageManager.HasSelection())
        {
            imageManager.RotateSelected(15f);
        }
    }

    void OnScaleUp()
    {
        if (imageManager != null && imageManager.HasSelection())
        {
            imageManager.ScaleSelected(1.1f);
        }
    }

    void OnScaleDown()
    {
        if (imageManager != null && imageManager.HasSelection())
        {
            imageManager.ScaleSelected(0.9f);
        }
    }

    void OnLayerUp()
    {
        if (imageManager != null && imageManager.HasSelection())
        {
            imageManager.ChangeLayerSelected(1);
        }
    }

    void OnLayerDown()
    {
        if (imageManager != null && imageManager.HasSelection())
        {
            imageManager.ChangeLayerSelected(-1);
        }
    }

    void OnClone()
    {
        if (imageManager != null && imageManager.HasSelection())
        {
            PlacedImage selected = imageManager.GetSelectedImage();
            if (selected != null)
            {
                imageManager.DuplicateImage(selected);
            }
        }
    }

    void OnDelete()
    {
        if (imageManager != null && imageManager.HasSelection())
        {
            PlacedImage selected = imageManager.GetSelectedImage();
            if (selected != null)
            {
                imageManager.DeleteImage(selected);
            }
        }
    }

    void OnDeselect()
    {
        if (imageManager != null)
        {
            imageManager.DeselectAll();
        }
    }

    void OnToggleBrowser()
    {
        if (imageBrowserUI != null)
        {
            imageBrowserUI.TogglePanel();
        }
    }

    void OnToggleGrid()
    {
        if (playerGrid != null)
        {
            playerGrid.ToggleVisibility();
        }
    }

    void OnAddText()
    {
        if (textLabelManager != null)
        {
            textLabelManager.ShowTextInputDialog();
        }
    }

    void OnSaveMap()
    {
        if (serverManager != null)
        {
            // Trigger save dialog
            SaveMapDialog saveDialog = FindObjectOfType<SaveMapDialog>();
            if (saveDialog != null)
            {
                saveDialog.ShowDialog();
            }
        }
    }

    void OnLoadMap()
    {
        if (serverManager != null)
        {
            // Trigger load dialog
            LoadMapDialog loadDialog = FindObjectOfType<LoadMapDialog>();
            if (loadDialog != null)
            {
                loadDialog.ShowDialog();
            }
        }
    }

    void OnShowHelp()
    {
        if (helpDialog != null)
        {
            helpDialog.ShowDialog();
        }
    }
}
