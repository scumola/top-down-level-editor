using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;
using System.IO;
using System.Runtime.InteropServices;

/// <summary>
/// Project Manager hub - shown on startup
/// Displays recent maps and provides project management actions
/// </summary>
public class StartupDialog : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to ServerManager")]
    public ServerManager serverManager;

    [Tooltip("Reference to MapIdManager")]
    public MapIdManager mapIdManager;

    [Tooltip("Reference to MapManager")]
    public MapManager mapManager;

    [Tooltip("Reference to ImageManager")]
    public ImageManager imageManager;

    [Tooltip("Reference to TextLabelManager")]
    public TextLabelManager textLabelManager;

    [Tooltip("Reference to EditorModeManager")]
    public EditorModeManager editorModeManager;

    [Tooltip("Reference to HelpDialog")]
    public HelpDialog helpDialog;

    [Tooltip("Reference to ConfirmationDialog")]
    public ConfirmationDialog confirmationDialog;

    [Tooltip("Reference to InputDialog")]
    public InputDialog inputDialog;

    [Tooltip("Reference to SplashScreen (optional)")]
    public SplashScreen splashScreen;

    [Header("Settings")]
    [Tooltip("Width of dialog in pixels")]
    public float dialogWidth = 900f;

    [Tooltip("Height of dialog in pixels")]
    public float dialogHeight = 650f;

    [Tooltip("Demo map Editor ID (leave empty for now, fill in later)")]
    public string demoMapEditorId = "";

    // UI components
    private GameObject dialogPanel;
    private GameObject contentContainer;
    private ScrollRect scrollRect;
    private bool dialogVisible = false;

    // Map entry UI elements cache
    private List<GameObject> mapEntries = new List<GameObject>();

    // Cached white sprite for UI elements
    private Sprite whiteSprite;

    // File upload callback for import
    [DllImport("__Internal")]
    private static extern void UploadFile(string gameObjectName, string methodName, string filter);

    void Start()
    {
        // Find references if not assigned
        if (serverManager == null)
        {
            serverManager = FindObjectOfType<ServerManager>();
        }

        if (mapIdManager == null)
        {
            mapIdManager = FindObjectOfType<MapIdManager>();
        }

        if (mapManager == null)
        {
            mapManager = FindObjectOfType<MapManager>();
        }

        if (imageManager == null)
        {
            imageManager = FindObjectOfType<ImageManager>();
        }

        if (textLabelManager == null)
        {
            textLabelManager = FindObjectOfType<TextLabelManager>();
        }

        if (editorModeManager == null)
        {
            editorModeManager = FindObjectOfType<EditorModeManager>();
        }

        if (helpDialog == null)
        {
            helpDialog = FindObjectOfType<HelpDialog>();
        }

        if (confirmationDialog == null)
        {
            confirmationDialog = FindObjectOfType<ConfirmationDialog>();
        }

        if (inputDialog == null)
        {
            inputDialog = FindObjectOfType<InputDialog>();
        }

        if (splashScreen == null)
        {
            splashScreen = FindObjectOfType<SplashScreen>();
        }

        CreateDialog();

        // Wait for splash screen to complete before showing dialog
        if (splashScreen != null)
        {
            Debug.Log("[StartupDialog] Waiting for splash screen to complete");
            splashScreen.OnSplashComplete += OnSplashScreenComplete;
        }
        else
        {
            // No splash screen, show dialog immediately
            ShowDialog();
        }
    }

    /// <summary>
    /// Called when splash screen completes
    /// </summary>
    void OnSplashScreenComplete()
    {
        Debug.Log("[StartupDialog] Splash screen complete, showing Project Manager");
        ShowDialog();
    }

    void Update()
    {
        // Allow Escape to close dialog
        if (dialogVisible && Input.GetKeyDown(KeyCode.Escape))
        {
            HideDialog();
        }
    }

    /// <summary>
    /// Creates the startup dialog UI
    /// </summary>
    void CreateDialog()
    {
        Debug.Log("[StartupDialog] CreateDialog called");

        // Find or create canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[StartupDialog] No canvas found");
            return;
        }

        Debug.Log("[StartupDialog] Canvas found, creating dialog panel");

        // Create dialog panel
        dialogPanel = new GameObject("StartupDialog");
        dialogPanel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = dialogPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(dialogWidth, dialogHeight);

        Image panelImage = dialogPanel.AddComponent<Image>();
        panelImage.sprite = CreateWhiteSprite();
        panelImage.color = new Color(0.2f, 0.2f, 0.2f, 0.95f);

        // Create header
        CreateHeader();

        // Create scrollable content area
        CreateScrollArea();

        // Create action buttons
        CreateActionButtons();

        dialogPanel.SetActive(false);

        Debug.Log("[StartupDialog] Dialog created successfully");
    }

    /// <summary>
    /// Creates the header with title and help button
    /// </summary>
    void CreateHeader()
    {
        GameObject header = new GameObject("Header");
        header.transform.SetParent(dialogPanel.transform, false);

        RectTransform headerRect = header.AddComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0, 1);
        headerRect.anchorMax = new Vector2(1, 1);
        headerRect.pivot = new Vector2(0.5f, 1);
        headerRect.anchoredPosition = new Vector2(0, 0);
        headerRect.sizeDelta = new Vector2(0, 40);

        // Title text
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(header.transform, false);

        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 0);
        titleRect.anchorMax = new Vector2(0.9f, 1);
        titleRect.sizeDelta = Vector2.zero;

        Text titleText = titleObj.AddComponent<Text>();
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 36; // Larger title for visibility
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;
        titleText.text = "D&D Map Editor - Project Manager";
        titleText.maskable = false;

        // Help button (properly anchored to top-right)
        GameObject helpBtn = new GameObject("HelpButton");
        helpBtn.transform.SetParent(header.transform, false);

        RectTransform helpRect = helpBtn.AddComponent<RectTransform>();
        helpRect.anchorMin = new Vector2(1, 0.5f);
        helpRect.anchorMax = new Vector2(1, 0.5f);
        helpRect.pivot = new Vector2(1, 0.5f);
        helpRect.anchoredPosition = new Vector2(-5, 0);
        helpRect.sizeDelta = new Vector2(30, 30);

        Image helpImage = helpBtn.AddComponent<Image>();
        helpImage.sprite = CreateWhiteSprite();
        helpImage.color = new Color(0.3f, 0.5f, 0.7f, 1f);

        Button helpButton = helpBtn.AddComponent<Button>();
        helpButton.targetGraphic = helpImage;
        helpButton.onClick.AddListener(OnHelpClick);

        GameObject helpText = new GameObject("Text");
        helpText.transform.SetParent(helpBtn.transform, false);

        RectTransform helpTextRect = helpText.AddComponent<RectTransform>();
        helpTextRect.anchorMin = Vector2.zero;
        helpTextRect.anchorMax = Vector2.one;
        helpTextRect.sizeDelta = Vector2.zero;

        Text helpTextComponent = helpText.AddComponent<Text>();
        helpTextComponent.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        helpTextComponent.text = "?";
        helpTextComponent.fontSize = 22;
        helpTextComponent.fontStyle = FontStyle.Bold;
        helpTextComponent.alignment = TextAnchor.MiddleCenter;
        helpTextComponent.color = Color.white;
        helpTextComponent.maskable = false;
    }

    /// <summary>
    /// Creates the scrollable content area for map list
    /// </summary>
    void CreateScrollArea()
    {
        GameObject scrollAreaObj = new GameObject("ScrollArea");
        scrollAreaObj.transform.SetParent(dialogPanel.transform, false);

        RectTransform scrollRect = scrollAreaObj.AddComponent<RectTransform>();
        scrollRect.anchorMin = new Vector2(0, 0);
        scrollRect.anchorMax = new Vector2(1, 1);
        scrollRect.pivot = new Vector2(0.5f, 0.5f);
        scrollRect.anchoredPosition = Vector2.zero;
        scrollRect.sizeDelta = Vector2.zero;
        // Set precise margins: Left, Bottom, Right, Top
        scrollRect.offsetMin = new Vector2(10, 142); // Left, Bottom
        scrollRect.offsetMax = new Vector2(-10, -43); // Right, Top (negative because it's from top edge)

        // Add ScrollRect component
        ScrollRect scroll = scrollAreaObj.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;

        // Create viewport
        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollAreaObj.transform, false);

        RectTransform viewportRect = viewport.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.sizeDelta = Vector2.zero;

        // Use RectMask2D for better compatibility and proper clipping
        viewport.AddComponent<RectMask2D>();

        // Create content container
        contentContainer = new GameObject("Content");
        contentContainer.transform.SetParent(viewport.transform, false);

        RectTransform contentRect = contentContainer.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0, 0);

        VerticalLayoutGroup layout = contentContainer.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 15; // Increased spacing between map entries
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = false; // Don't control height - let LayoutElement determine it
        layout.childControlWidth = true;

        ContentSizeFitter fitter = contentContainer.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewportRect;
        scroll.content = contentRect;

        this.scrollRect = scroll;
    }

    /// <summary>
    /// Creates the action buttons at the bottom
    /// </summary>
    void CreateActionButtons()
    {
        GameObject buttonContainer = new GameObject("ButtonContainer");
        buttonContainer.transform.SetParent(dialogPanel.transform, false);

        RectTransform containerRect = buttonContainer.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0, 0);
        containerRect.anchorMax = new Vector2(1, 0.2f);
        containerRect.pivot = new Vector2(0.5f, 0);
        containerRect.anchoredPosition = Vector2.zero;
        containerRect.sizeDelta = Vector2.zero;

        HorizontalLayoutGroup layout = buttonContainer.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 10;
        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.childForceExpandHeight = true; // Must be true for buttons to display at proper height
        layout.childForceExpandWidth = true;
        layout.childControlHeight = true;
        layout.childControlWidth = true;

        // Create buttons
        CreateButton("+ New Map", Vector2.zero, new Vector2(100, 30), buttonContainer.transform, OnCreateNewMap);
        CreateButton("+ Sample Map", Vector2.zero, new Vector2(100, 30), buttonContainer.transform, OnLoadSampleMap);
        CreateButton("+ Add by ID", Vector2.zero, new Vector2(100, 30), buttonContainer.transform, OnAddMapById);
        CreateButton("Export Data", Vector2.zero, new Vector2(100, 30), buttonContainer.transform, OnExportData);
        CreateButton("Import Data", Vector2.zero, new Vector2(100, 30), buttonContainer.transform, OnImportData);
        CreateButton("Close", Vector2.zero, new Vector2(100, 30), buttonContainer.transform, HideDialog);
    }

    /// <summary>
    /// Shows the dialog and refreshes map list
    /// </summary>
    public void ShowDialog()
    {
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(true);
            dialogVisible = true;
            RefreshMapList();
        }
    }

    /// <summary>
    /// Hides the dialog
    /// </summary>
    public void HideDialog()
    {
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(false);
            dialogVisible = false;
        }
    }

    /// <summary>
    /// Refreshes the map list from ProjectTracker
    /// </summary>
    void RefreshMapList()
    {
        Debug.Log("[StartupDialog] RefreshMapList called");

        // Clear existing map entries
        foreach (GameObject entry in mapEntries)
        {
            Destroy(entry);
        }
        mapEntries.Clear();

        // Get maps from ProjectTracker
        List<MapMetadata> maps = ProjectTracker.Instance.GetAllMaps();
        Debug.Log($"[StartupDialog] Found {maps.Count} maps");

        if (maps.Count == 0)
        {
            // Show "no maps" message
            CreateNoMapsMessage();
        }
        else
        {
            // Create entry for each map
            foreach (MapMetadata map in maps)
            {
                CreateMapEntry(map);
            }
        }
    }

    /// <summary>
    /// Creates a "no maps found" message
    /// </summary>
    void CreateNoMapsMessage()
    {
        Debug.Log("[StartupDialog] Creating 'no maps' message");

        GameObject messageObj = new GameObject("NoMapsMessage");
        messageObj.transform.SetParent(contentContainer.transform, false);

        RectTransform messageRect = messageObj.AddComponent<RectTransform>();
        messageRect.sizeDelta = new Vector2(0, 50);

        Text messageText = messageObj.AddComponent<Text>();
        messageText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        messageText.fontSize = 24; // Larger for visibility
        messageText.alignment = TextAnchor.MiddleCenter;
        messageText.color = new Color(0.7f, 0.7f, 0.7f);
        messageText.text = "No recent maps. Create a new map or load a sample map to get started!";
        messageText.maskable = false;

        mapEntries.Add(messageObj);
    }

    /// <summary>
    /// Creates a map entry UI element
    /// </summary>
    void CreateMapEntry(MapMetadata map)
    {
        GameObject entry = new GameObject($"MapEntry_{map.editorId}");
        entry.transform.SetParent(contentContainer.transform, false);

        RectTransform entryRect = entry.AddComponent<RectTransform>();
        entryRect.sizeDelta = new Vector2(0, 200); // Increased height for much larger text

        // Add LayoutElement to ensure proper spacing between entries
        LayoutElement layoutElement = entry.AddComponent<LayoutElement>();
        layoutElement.minHeight = 200;
        layoutElement.preferredHeight = 200;

        // Background
        Image entryBg = entry.AddComponent<Image>();
        entryBg.sprite = CreateWhiteSprite();
        entryBg.color = new Color(0.3f, 0.3f, 0.3f, 1f);

        // Title - MUCH larger font
        CreateMapEntryText(map.title, 36, FontStyle.Bold, new Vector2(10, -10), entry.transform);

        // Editor ID - larger font
        CreateMapEntryText($"Editor ID: {map.editorId}", 22, FontStyle.Normal, new Vector2(10, -55), entry.transform);

        // Player ID - larger font
        CreateMapEntryText($"Player ID: {map.playerId}", 22, FontStyle.Normal, new Vector2(10, -90), entry.transform);

        // Last modified - larger font
        DateTime lastMod = DateTime.Parse(map.lastModified);
        string lastModStr = lastMod.ToLocalTime().ToString("MMM dd, yyyy HH:mm");
        CreateMapEntryText($"Last edited: {lastModStr}", 22, FontStyle.Italic, new Vector2(10, -125), entry.transform);

        // Title input field for editing
        GameObject titleInputObj = new GameObject("TitleInput");
        titleInputObj.transform.SetParent(entry.transform, false);

        RectTransform titleInputRect = titleInputObj.AddComponent<RectTransform>();
        titleInputRect.anchorMin = new Vector2(0, 0);
        titleInputRect.anchorMax = new Vector2(0.5f, 0);
        titleInputRect.pivot = new Vector2(0, 0);
        titleInputRect.anchoredPosition = new Vector2(10, 35);
        titleInputRect.sizeDelta = new Vector2(-20, 25);

        Image inputBg = titleInputObj.AddComponent<Image>();
        inputBg.sprite = CreateWhiteSprite();
        inputBg.color = new Color(0.15f, 0.15f, 0.15f, 1f);

        InputField titleInput = titleInputObj.AddComponent<InputField>();
        titleInput.textComponent = CreateInputFieldText(titleInputObj.transform);
        titleInput.text = map.title;

        // Hide title input by default - only shown when editing
        titleInputObj.SetActive(false);

        // Buttons - much larger for visibility
        float buttonY = 10;
        float buttonX = 10;
        float buttonWidth = 110;
        float buttonHeight = 35;
        float spacing = 8;

        CreateMapActionButton("Load (Edit)", new Vector2(buttonX, buttonY), new Vector2(buttonWidth, buttonHeight),
            entry.transform, () => OnLoadMapEdit(map.editorId));

        buttonX += buttonWidth + spacing;
        CreateMapActionButton("Load (View)", new Vector2(buttonX, buttonY), new Vector2(buttonWidth, buttonHeight),
            entry.transform, () => OnLoadMapView(map.playerId));

        buttonX += buttonWidth + spacing;
        CreateMapActionButton("Update Title", new Vector2(buttonX, buttonY), new Vector2(buttonWidth, buttonHeight),
            entry.transform, () => OnUpdateTitle(map.editorId, titleInput));

        buttonX += buttonWidth + spacing;
        CreateMapActionButton("Copy IDs", new Vector2(buttonX, buttonY), new Vector2(buttonWidth, buttonHeight),
            entry.transform, () => OnCopyIds(map.editorId, map.playerId));

        buttonX += buttonWidth + spacing;
        CreateMapActionButton("Delete", new Vector2(buttonX, buttonY), new Vector2(buttonWidth, buttonHeight),
            entry.transform, () => OnDeleteMap(map.editorId, map.playerId));

        mapEntries.Add(entry);
    }

    /// <summary>
    /// Creates a text element for map entry
    /// </summary>
    Text CreateMapEntryText(string content, int fontSize, FontStyle style, Vector2 position, Transform parent)
    {
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(parent, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0, 1);
        textRect.anchorMax = new Vector2(1, 1);
        textRect.pivot = new Vector2(0, 1);
        textRect.anchoredPosition = position;
        // Height must be larger than font size to prevent clipping
        float textHeight = fontSize + 10; // Add padding
        textRect.sizeDelta = new Vector2(-20, textHeight);

        Text text = textObj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = Color.white;
        text.text = content;
        text.maskable = false;

        return text;
    }

    /// <summary>
    /// Creates input field text component
    /// </summary>
    Text CreateInputFieldText(Transform parent)
    {
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(parent, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = new Vector2(-10, 0);

        Text text = textObj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 20; // Increased from 16 for better readability
        text.alignment = TextAnchor.MiddleLeft;
        text.color = Color.white;
        text.supportRichText = false;
        text.maskable = false;

        return text;
    }

    /// <summary>
    /// Creates an action button for map entry
    /// </summary>
    void CreateMapActionButton(string label, Vector2 position, Vector2 size, Transform parent, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObj = new GameObject($"Button_{label}");
        buttonObj.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObj.AddComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0, 0);
        buttonRect.anchorMax = new Vector2(0, 0);
        buttonRect.pivot = new Vector2(0, 0);
        buttonRect.anchoredPosition = position;
        buttonRect.sizeDelta = size;

        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.sprite = CreateWhiteSprite();
        buttonImage.color = new Color(0.3f, 0.5f, 0.7f, 1f); // Brighter blue for visibility

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(onClick);

        // Button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        Text text = textObj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 18; // Larger font for visibility
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = label;
        text.maskable = false;
    }

    /// <summary>
    /// Creates a button
    /// </summary>
    GameObject CreateButton(string label, Vector2 anchoredPosition, Vector2 size, Transform parent, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObj = new GameObject($"Button_{label}");
        buttonObj.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObj.AddComponent<RectTransform>();
        buttonRect.anchoredPosition = anchoredPosition;
        buttonRect.sizeDelta = size;

        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.sprite = CreateWhiteSprite(); // Need a sprite for the image to render
        buttonImage.color = new Color(0.3f, 0.5f, 0.7f, 1f);
        buttonImage.raycastTarget = true; // Ensure it can receive clicks

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(onClick);

        Debug.Log($"[StartupDialog] Created button: {label}");

        // Button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        Text text = textObj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 16;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = label;
        text.maskable = false;

        return buttonObj;
    }

    // ========== Action Handlers ==========

    void OnHelpClick()
    {
        // Open help dialog
        HelpDialog helpDialog = FindObjectOfType<HelpDialog>();
        if (helpDialog != null)
        {
            helpDialog.ShowDialog();
        }
        else
        {
            Debug.LogWarning("[StartupDialog] HelpDialog not found");
        }
    }

    void OnCreateNewMap()
    {
        Debug.Log("[StartupDialog] OnCreateNewMap clicked - clearing current map");

        // Clear all placed images
        if (imageManager != null)
        {
            imageManager.ClearAllImages();
            Debug.Log("[StartupDialog] Cleared all images");
        }

        // Clear all text labels
        if (textLabelManager != null)
        {
            textLabelManager.ClearAllLabels();
            Debug.Log("[StartupDialog] Cleared all text labels");
        }

        // Reset MapManager
        if (mapManager != null)
        {
            mapManager.mapName = "Untitled Map";
            mapManager.mapAuthor = "Anonymous";
            Debug.Log("[StartupDialog] Reset MapManager");
        }

        // Clear MapIdManager (no IDs for new map until first save)
        if (mapIdManager != null)
        {
            mapIdManager.ClearIds();
            Debug.Log("[StartupDialog] Cleared map IDs");
        }

        // Unlock editor mode
        if (editorModeManager != null)
        {
            editorModeManager.UnlockMode();
            Debug.Log("[StartupDialog] Unlocked editor mode");
        }

        HideDialog();
        Debug.Log("[StartupDialog] Starting with blank map - ready to create!");
    }

    void OnLoadSampleMap()
    {
        if (string.IsNullOrEmpty(demoMapEditorId))
        {
            Debug.LogWarning("[StartupDialog] Demo map ID not set yet. Create a demo map and fill in the ID.");
            return;
        }

        HideDialog();

        if (serverManager != null)
        {
            // Load demo map (will be cloned on first save)
            serverManager.LoadMap(demoMapEditorId);
            Debug.Log("[StartupDialog] Loading sample map");
        }
    }

    void OnAddMapById()
    {
        // Show input dialog for Editor ID
        ShowAddMapDialog();
    }

    void OnLoadMapEdit(string editorId)
    {
        HideDialog();

        if (serverManager != null)
        {
            serverManager.LoadMap(editorId);
            Debug.Log($"[StartupDialog] Loading map in Edit mode: {editorId}");
        }
    }

    void OnLoadMapView(string playerId)
    {
        HideDialog();

        if (serverManager != null)
        {
            serverManager.LoadMap(playerId);
            Debug.Log($"[StartupDialog] Loading map in View mode: {playerId}");
        }
    }

    void OnUpdateTitle(string editorId, InputField titleInput)
    {
        if (inputDialog == null)
        {
            Debug.LogWarning("[StartupDialog] InputDialog not assigned");
            return;
        }

        // Get current title from ProjectTracker
        string currentTitle = ProjectTracker.Instance.GetMapTitle(editorId);

        // Show dialog asking for new title
        inputDialog.Show(
            "Update Map Title",
            "Enter new title for this map:",
            "Map Title",
            currentTitle,
            (newTitle) =>
            {
                if (string.IsNullOrEmpty(newTitle))
                {
                    Debug.LogWarning("[StartupDialog] Title cannot be empty");
                    return;
                }

                bool success = ProjectTracker.Instance.UpdateMapTitle(editorId, newTitle);

                if (success)
                {
                    Debug.Log($"[StartupDialog] Updated map title to: {newTitle}");

                    // Refresh the map list to show the updated title
                    RefreshMapList();

                    // If this is the currently loaded map, update MapManager and save to server
                    if (mapIdManager != null && mapIdManager.editorId == editorId)
                    {
                        MapManager mapManager = FindObjectOfType<MapManager>();
                        if (mapManager != null)
                        {
                            mapManager.mapName = newTitle;
                            Debug.Log($"[StartupDialog] Updated MapManager.mapName to: {newTitle}");
                        }

                        // Save to server with new title
                        if (serverManager != null)
                        {
                            Debug.Log($"[StartupDialog] Saving map to server with new title: {newTitle}");
                            serverManager.SaveCurrentMap();
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"[StartupDialog] Failed to update title for map: {editorId}");
                }
            }
        );
    }

    void OnCopyIds(string editorId, string playerId)
    {
        string ids = $"Editor ID: {editorId}\nPlayer ID: {playerId}";
        GUIUtility.systemCopyBuffer = ids;
        Debug.Log($"[StartupDialog] Copied IDs to clipboard");
    }

    void OnDeleteMap(string editorId, string playerId)
    {
        // Show confirmation dialog
        ShowDeleteConfirmation(editorId, playerId);
    }

    void OnExportData()
    {
        string json = ProjectTracker.Instance.ExportSettings();
        string filename = $"DndMapEditor_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.json";

        // Download file (WebGL uses browser download)
        DownloadFile(filename, json);

        Debug.Log($"[StartupDialog] Exported project data: {filename}");
    }

    void OnImportData()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // WebGL: Use file upload
        UploadFile(gameObject.name, "OnFileUploaded", ".json");
#else
        // Standalone: Use file dialog (requires additional plugin or implementation)
        Debug.LogWarning("[StartupDialog] Import not implemented for standalone builds yet");
#endif
    }

    /// <summary>
    /// Callback for file upload (WebGL)
    /// </summary>
    public void OnFileUploaded(string jsonData)
    {
        bool success = ProjectTracker.Instance.ImportSettings(jsonData);

        if (success)
        {
            Debug.Log("[StartupDialog] Imported project data successfully");
            RefreshMapList();
        }
        else
        {
            Debug.LogError("[StartupDialog] Failed to import project data");
        }
    }

    /// <summary>
    /// Downloads a file in WebGL
    /// </summary>
    void DownloadFile(string filename, string content)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        DownloadFileJS(filename, content);
#else
        // Standalone: Save to file
        string path = Path.Combine(Application.persistentDataPath, filename);
        File.WriteAllText(path, content);
        Debug.Log($"[StartupDialog] Saved to: {path}");
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void DownloadFileJS(string filename, string content);
#endif

    /// <summary>
    /// Shows dialog to add map by Editor ID
    /// </summary>
    void ShowAddMapDialog()
    {
        if (inputDialog == null)
        {
            Debug.LogWarning("[StartupDialog] InputDialog not assigned");
            return;
        }

        inputDialog.Show(
            "Add Map by ID",
            "Enter the Editor ID of the map you want to add to your project:",
            "e.g., abc123def456",
            "",
            (editorId) =>
            {
                if (string.IsNullOrEmpty(editorId))
                {
                    Debug.Log("[StartupDialog] Add map cancelled");
                    return;
                }

                Debug.Log($"[StartupDialog] Adding map with Editor ID: {editorId}");

                // Fetch map from server to get Player ID and verify it exists
                if (serverManager != null)
                {
                    // Load map to verify it exists and get Player ID
                    serverManager.OnMapLoaded += OnMapLoadedForAdd;
                    serverManager.OnError += OnMapLoadError;
                    serverManager.LoadMap(editorId);
                }
                else
                {
                    Debug.LogError("[StartupDialog] ServerManager not assigned");
                }
            }
        );
    }

    /// <summary>
    /// Called when map is loaded for adding to project
    /// </summary>
    void OnMapLoadedForAdd(MapData mapData, string mode)
    {
        // Unsubscribe
        serverManager.OnMapLoaded -= OnMapLoadedForAdd;
        serverManager.OnError -= OnMapLoadError;

        // Get IDs from MapIdManager (which was set by LoadMap)
        if (mapIdManager != null)
        {
            string editorId = mapIdManager.editorId;
            string playerId = mapIdManager.playerId;

            if (!string.IsNullOrEmpty(editorId) && !string.IsNullOrEmpty(playerId))
            {
                // ServerManager already updated ProjectTracker with the correct title
                // We just need to refresh the display
                Debug.Log($"[StartupDialog] Map loaded via Add by ID - refreshing list");

                // Refresh map list to show the title that ServerManager already set
                RefreshMapList();
            }
            else
            {
                Debug.LogError("[StartupDialog] Failed to get map IDs after loading");
            }
        }
        else
        {
            Debug.LogError("[StartupDialog] MapIdManager not assigned");
        }
    }

    /// <summary>
    /// Called when map load fails
    /// </summary>
    void OnMapLoadError(string error)
    {
        // Unsubscribe
        serverManager.OnMapLoaded -= OnMapLoadedForAdd;
        serverManager.OnError -= OnMapLoadError;

        Debug.LogError($"[StartupDialog] Failed to add map: {error}");
        // TODO: Show error message to user
    }

    /// <summary>
    /// Shows delete confirmation dialog
    /// </summary>
    void ShowDeleteConfirmation(string editorId, string playerId)
    {
        if (confirmationDialog == null)
        {
            Debug.LogWarning("[StartupDialog] ConfirmationDialog not assigned");
            return;
        }

        confirmationDialog.Show(
            "Delete Map",
            $"Are you sure you want to delete this map?\n\nEditor ID: {editorId}\n\nThis will mark the map as deleted on the server and remove it from your project list.",
            (confirmed) =>
            {
                if (confirmed)
                {
                    Debug.Log($"[StartupDialog] Deleting map: {editorId}");

                    // Delete from server (soft delete)
                    if (serverManager != null)
                    {
                        serverManager.DeleteMap(editorId, playerId, (success) =>
                        {
                            if (success)
                            {
                                // Remove from ProjectTracker
                                ProjectTracker.Instance.RemoveMap(editorId);

                                Debug.Log($"[StartupDialog] Map deleted successfully: {editorId}");

                                // Refresh map list
                                RefreshMapList();
                            }
                            else
                            {
                                Debug.LogError($"[StartupDialog] Failed to delete map: {editorId}");
                                // TODO: Show error message to user
                            }
                        });
                    }
                    else
                    {
                        Debug.LogError("[StartupDialog] ServerManager not assigned");
                    }
                }
                else
                {
                    Debug.Log("[StartupDialog] Delete cancelled");
                }
            }
        );
    }

    public bool IsDialogOpen
    {
        get { return dialogVisible; }
    }

    /// <summary>
    /// Creates or retrieves a white sprite for UI elements
    /// </summary>
    Sprite CreateWhiteSprite()
    {
        if (whiteSprite == null)
        {
            // Create a 1x1 white texture
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();

            // Create sprite from texture
            whiteSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        }

        return whiteSprite;
    }
}
