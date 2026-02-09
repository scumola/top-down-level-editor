using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Help dialog triggered by "?" key
/// Shows key bindings and usage tips
/// </summary>
public class HelpDialog : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Key to toggle help dialog")]
    public KeyCode helpKey = KeyCode.Question; // ? key (Shift+/)

    [Tooltip("Width of dialog in pixels")]
    public float dialogWidth = 1100f;

    [Tooltip("Height of dialog in pixels")]
    public float dialogHeight = 900f;

    // UI components
    private GameObject dialogPanel;
    private ScrollRect scrollRect;
    private bool dialogVisible = false;

    // Cached sprite for UI elements
    private Sprite whiteSprite;

    void Start()
    {
        CreateDialog();
    }

    void Update()
    {
        // Toggle with ? key (requires Shift+/)
        // Unity detects this as KeyCode.Question when both are pressed
        if (Input.GetKeyDown(KeyCode.Slash) && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
        {
            ToggleDialog();
        }

        // Also close with Escape
        if (dialogVisible && Input.GetKeyDown(KeyCode.Escape))
        {
            HideDialog();
        }
    }

    /// <summary>
    /// Creates the help dialog UI
    /// </summary>
    void CreateDialog()
    {
        // Find or create canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[HelpDialog] No canvas found");
            return;
        }

        // Create dialog panel
        dialogPanel = new GameObject("HelpDialog");
        dialogPanel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = dialogPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(dialogWidth, dialogHeight);

        Image panelImage = dialogPanel.AddComponent<Image>();
        panelImage.sprite = CreateWhiteSprite();
        panelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);

        // Create header
        CreateHeader();

        // Create scrollable content
        CreateScrollArea();

        // Create close button
        CreateButton("Close", new Vector2(0, -dialogHeight / 2 + 25), new Vector2(100, 30), dialogPanel.transform, HideDialog);

        dialogPanel.SetActive(false);
    }

    /// <summary>
    /// Creates the header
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
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.sizeDelta = Vector2.zero;

        Text titleText = titleObj.AddComponent<Text>();
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 28;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;
        titleText.text = "D&D Map Editor - Help";
        titleText.maskable = false;
    }

    /// <summary>
    /// Creates the scrollable content area
    /// </summary>
    void CreateScrollArea()
    {
        GameObject scrollAreaObj = new GameObject("ScrollArea");
        scrollAreaObj.transform.SetParent(dialogPanel.transform, false);

        RectTransform scrollAreaRect = scrollAreaObj.AddComponent<RectTransform>();
        scrollAreaRect.anchorMin = new Vector2(0, 0);
        scrollAreaRect.anchorMax = new Vector2(1, 1);
        scrollAreaRect.pivot = new Vector2(0.5f, 0.5f);
        scrollAreaRect.anchoredPosition = new Vector2(0, -25);
        scrollAreaRect.sizeDelta = new Vector2(-40, -90); // Left/Right = -40, Top = 42, Bottom = 48
        // Adjust to prevent overlap: Top offset from header, Bottom offset from close button
        scrollAreaRect.offsetMin = new Vector2(20, 48); // Left, Bottom
        scrollAreaRect.offsetMax = new Vector2(-20, -42); // Right, Top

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

        // Use RectMask2D for better compatibility with UI Text
        viewport.AddComponent<RectMask2D>();

        // Create content container
        GameObject content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);

        RectTransform contentRect = content.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0, 0);

        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 5;
        layout.padding = new RectOffset(20, 20, 20, 20);
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = true;
        layout.childControlWidth = true;

        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewportRect;
        scroll.content = contentRect;

        this.scrollRect = scroll;

        // Populate help content
        PopulateHelpContent(content.transform);
    }

    /// <summary>
    /// Populates the help content
    /// </summary>
    void PopulateHelpContent(Transform parent)
    {
        Debug.Log("[HelpDialog] Populating help content...");
        AddHelpSection(parent, "Camera Controls", new string[]
        {
            "WASD - Pan camera (up/left/down/right)",
            "Mouse Wheel - Zoom in/out",
            "Middle Mouse + Drag - Pan camera"
        });

        AddHelpSection(parent, "Map Management", new string[]
        {
            "Ctrl+Alt+S - Save map to server",
            "Ctrl+Alt+L - Load map from server",
            "Ctrl+I - Display map IDs"
        });

        AddHelpSection(parent, "Image Browser", new string[]
        {
            "B - Toggle image browser panel",
            "Click thumbnail - Select image for placement",
            "Left Click on map - Place selected image",
            "Right Click / Esc - Cancel placement"
        });

        AddHelpSection(parent, "Image Manipulation", new string[]
        {
            "Left Click - Select image (pixel-perfect, ignores transparent pixels)",
            "Left Click + Drag - Move selected image",
            "+/= - Increase image scale",
            "-/_ - Decrease image scale",
            "Q - Rotate left (counterclockwise)",
            "E - Rotate right (clockwise)",
            "Page Up - Move layer up (in front)",
            "Page Down - Move layer down (behind)",
            "C - Clone/duplicate selected image",
            "Delete/Backspace - Delete selected image"
        });

        AddHelpSection(parent, "Grid Overlay", new string[]
        {
            "G - Toggle grid visibility",
            "[ - Move grid layer down (behind objects)",
            "] - Move grid layer up (in front of objects)"
        });

        AddHelpSection(parent, "Text Labels", new string[]
        {
            "T - Place text label at mouse position"
        });

        AddHelpSection(parent, "Tips", new string[]
        {
            "• Images placed with random rotation (0-360°) and ±10% scale variation",
            "• Clicking transparent pixels passes through to image behind",
            "• When overlapping, topmost (highest layer) image is selected",
            "• Use layers strategically: Floor (0-5), Props (5-10), Characters (10-20)",
            "• Clone (C) for efficiency - creates copy with random variation",
            "• Mouse coordinates shown in status bar (top-right) for portal planning"
        });
    }

    /// <summary>
    /// Adds a help section with title and items
    /// </summary>
    void AddHelpSection(Transform parent, string title, string[] items)
    {
        // Section title
        GameObject titleObj = new GameObject($"Section_{title}");
        titleObj.transform.SetParent(parent, false);

        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.sizeDelta = new Vector2(0, 25);

        Text titleText = titleObj.AddComponent<Text>();
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 20;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleLeft;
        titleText.color = new Color(0.4f, 0.7f, 1f);
        titleText.text = title;
        titleText.maskable = true; // Must be true to respect scroll view mask

        // Section items
        foreach (string item in items)
        {
            GameObject itemObj = new GameObject($"Item");
            itemObj.transform.SetParent(parent, false);

            RectTransform itemRect = itemObj.AddComponent<RectTransform>();
            itemRect.sizeDelta = new Vector2(0, 24);

            Text itemText = itemObj.AddComponent<Text>();
            itemText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            itemText.fontSize = 16;
            itemText.alignment = TextAnchor.MiddleLeft;
            itemText.color = new Color(0.9f, 0.9f, 0.9f);
            itemText.text = "  " + item; // Indent
            itemText.maskable = true; // Must be true to respect scroll view mask
        }

        // Spacer
        GameObject spacer = new GameObject("Spacer");
        spacer.transform.SetParent(parent, false);
        RectTransform spacerRect = spacer.AddComponent<RectTransform>();
        spacerRect.sizeDelta = new Vector2(0, 10);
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
        buttonImage.sprite = CreateWhiteSprite();
        buttonImage.color = new Color(0.3f, 0.5f, 0.7f, 1f);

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
        text.fontSize = 16;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = label;
        text.maskable = false;

        return buttonObj;
    }

    /// <summary>
    /// Shows the dialog
    /// </summary>
    public void ShowDialog()
    {
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(true);
            dialogPanel.transform.SetAsLastSibling(); // Bring to front
            dialogVisible = true;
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
    /// Toggles the dialog
    /// </summary>
    public void ToggleDialog()
    {
        if (dialogVisible)
        {
            HideDialog();
        }
        else
        {
            ShowDialog();
        }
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
