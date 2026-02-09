using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages map IDs (editor and player) for server integration
/// Handles display dialog (Ctrl+I), storage, and URL parameter loading
/// </summary>
public class MapIdManager : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Key to display map IDs dialog")]
    public KeyCode displayIdsKey = KeyCode.I;

    [Header("UI")]
    [Tooltip("Canvas for ID display dialog")]
    public Canvas dialogCanvas;

    [Header("Current Map IDs")]
    public string editorId = "";
    public string playerId = "";

    [Header("Server Configuration")]
    [Tooltip("Base URL for your server (e.g., http://yoursite.com)")]
    public string serverBaseUrl = "http://localhost:8000";

    private GameObject dialogPanel;
    private GameObject warningPanel;
    private bool dialogVisible = false;

    void Start()
    {
        // Create dialog panel (hidden by default)
        CreateDialogPanel();

        // Check for URL parameter (WebGL only)
        #if UNITY_WEBGL && !UNITY_EDITOR
        // URL parameter will be passed via JavaScript (see WebGL template)
        #endif
    }

    void Update()
    {
        // Ctrl+I to show/hide dialog
        if ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && Input.GetKeyDown(displayIdsKey))
        {
            ToggleDialog();
        }

        // ESC to close dialog
        if (dialogVisible && Input.GetKeyDown(KeyCode.Escape))
        {
            HideDialog();
        }
    }

    /// <summary>
    /// Sets both IDs (called when creating new map or loading existing)
    /// </summary>
    public void SetMapIds(string newEditorId, string newPlayerId)
    {
        editorId = newEditorId;
        playerId = newPlayerId;

        Debug.Log($"Map IDs set - Editor: {editorId}, Player: {playerId}");
    }

    /// <summary>
    /// Loads a map from a given ID (called by URL parameter or manual input)
    /// </summary>
    public void LoadMapFromId(string mapId)
    {
        Debug.Log($"Loading map from ID: {mapId}");
        // TODO: Implement server communication to load map
        // This will call load.php?id={mapId}
        // Server will return mode (editor/player) and map data
    }

    /// <summary>
    /// Clears IDs (for new map)
    /// </summary>
    public void ClearIds()
    {
        editorId = "";
        playerId = "";
        Debug.Log("Map IDs cleared");
    }

    /// <summary>
    /// Toggles the ID display dialog
    /// </summary>
    void ToggleDialog()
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

    /// <summary>
    /// Shows the ID display dialog
    /// </summary>
    void ShowDialog()
    {
        ShowDialog(false);
    }

    /// <summary>
    /// Shows the ID display dialog with optional warning
    /// </summary>
    public void ShowDialog(bool showWarning)
    {
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(true);
            dialogVisible = true;
            UpdateDialogContent();

            // Show/hide warning panel
            if (warningPanel != null)
            {
                warningPanel.SetActive(showWarning);
            }
        }
    }

    /// <summary>
    /// Shows the dialog with a prominent warning (called after first save)
    /// </summary>
    public void ShowDialogWithWarning()
    {
        ShowDialog(true);
    }

    /// <summary>
    /// Hides the ID display dialog
    /// </summary>
    void HideDialog()
    {
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(false);
            dialogVisible = false;
        }
    }

    /// <summary>
    /// Creates the dialog panel UI
    /// </summary>
    void CreateDialogPanel()
    {
        // Find or create canvas
        if (dialogCanvas == null)
        {
            dialogCanvas = FindObjectOfType<Canvas>();
        }

        if (dialogCanvas == null)
        {
            Debug.LogError("MapIdManager: No Canvas found! Please assign a Canvas in the Inspector.");
            return;
        }

        // Create dialog panel
        dialogPanel = new GameObject("MapIdDialog");
        dialogPanel.transform.SetParent(dialogCanvas.transform, false);

        // Panel background
        Image panelImage = dialogPanel.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f); // Dark semi-transparent

        RectTransform panelRect = dialogPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(600, 400); // Adjusted height for warning panel

        // Title
        CreateText(dialogPanel, "Map Access IDs", new Vector2(0, 150), 24, TextAnchor.UpperCenter);

        // Help text
        CreateText(dialogPanel, "Use Ctrl+C to copy. Save the Editor ID to access this map later.",
            new Vector2(0, 110), 14, TextAnchor.UpperCenter);

        // Editor ID section
        CreateText(dialogPanel, "Editor ID (DM Only - Keep this safe!):", new Vector2(0, 50), 14, TextAnchor.MiddleCenter);
        CreateInputField(dialogPanel, "EditorIdField", new Vector2(0, 10), new Vector2(560, 35));

        // Player ID section
        CreateText(dialogPanel, "Player ID (Share with players):", new Vector2(0, -50), 14, TextAnchor.MiddleCenter);
        CreateInputField(dialogPanel, "PlayerIdField", new Vector2(0, -90), new Vector2(560, 35));

        // Close button
        CreateButton(dialogPanel, "Close", new Vector2(0, -145), new Vector2(120, 30), HideDialog);

        // Create warning panel (shown only after first save)
        CreateWarningPanel(dialogPanel);

        // Start hidden
        dialogPanel.SetActive(false);
    }

    /// <summary>
    /// Creates the warning panel for first-time saves
    /// </summary>
    void CreateWarningPanel(GameObject parent)
    {
        // Warning panel container
        warningPanel = new GameObject("WarningPanel");
        warningPanel.transform.SetParent(parent.transform, false);

        RectTransform warningRect = warningPanel.AddComponent<RectTransform>();
        warningRect.anchorMin = new Vector2(0.5f, 0.5f);
        warningRect.anchorMax = new Vector2(0.5f, 0.5f);
        warningRect.pivot = new Vector2(0.5f, 0.5f);
        warningRect.anchoredPosition = new Vector2(0, -190); // Moved up from -250
        warningRect.sizeDelta = new Vector2(560, 80);

        // Background for warning
        Image warningBg = warningPanel.AddComponent<Image>();
        warningBg.color = new Color(0.8f, 0.3f, 0.1f, 0.9f); // Orange/red background

        // Warning text
        GameObject warningTextObj = new GameObject("WarningText");
        warningTextObj.transform.SetParent(warningPanel.transform, false);

        RectTransform textRect = warningTextObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(15, 10);
        textRect.offsetMax = new Vector2(-15, -10);

        Text warningText = warningTextObj.AddComponent<Text>();
        warningText.text = "⚠ WARNING ⚠\nSAVE YOUR EDITOR ID NOW!\nThis is the ONLY way to access your map again!";
        warningText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        warningText.fontSize = 16;
        warningText.fontStyle = FontStyle.Bold;
        warningText.color = Color.yellow;
        warningText.alignment = TextAnchor.MiddleCenter;

        // Start hidden (only shown when ShowDialogWithWarning is called)
        warningPanel.SetActive(false);
    }

    /// <summary>
    /// Creates a text label
    /// </summary>
    GameObject CreateText(GameObject parent, string content, Vector2 position, int fontSize, TextAnchor alignment)
    {
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(parent.transform, false);

        RectTransform rect = textObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(560, 30);

        Text text = textObj.AddComponent<Text>();
        text.text = content;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;

        return textObj;
    }

    /// <summary>
    /// Creates an input field (read-only, for copying)
    /// </summary>
    GameObject CreateInputField(GameObject parent, string fieldName, Vector2 position, Vector2 size)
    {
        GameObject fieldObj = new GameObject(fieldName);
        fieldObj.transform.SetParent(parent.transform, false);

        RectTransform rect = fieldObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image bg = fieldObj.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.2f, 0.2f, 1f);

        InputField inputField = fieldObj.AddComponent<InputField>();
        inputField.readOnly = true;

        // Text component for InputField
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(fieldObj.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10, 0);
        textRect.offsetMax = new Vector2(-10, 0);

        Text text = textObj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 12;
        text.color = Color.white;
        text.supportRichText = false;

        inputField.textComponent = text;

        return fieldObj;
    }

    /// <summary>
    /// Creates a button
    /// </summary>
    GameObject CreateButton(GameObject parent, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObj = new GameObject("Button_" + label);
        buttonObj.transform.SetParent(parent.transform, false);

        RectTransform rect = buttonObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image bg = buttonObj.AddComponent<Image>();
        bg.color = new Color(0.3f, 0.3f, 0.3f, 1f);

        Button button = buttonObj.AddComponent<Button>();
        button.onClick.AddListener(onClick);

        // Button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text text = textObj.AddComponent<Text>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 14;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;

        return buttonObj;
    }

    /// <summary>
    /// Updates dialog content with current IDs
    /// </summary>
    void UpdateDialogContent()
    {
        if (dialogPanel == null) return;

        // Update input fields with current values
        UpdateInputField("EditorIdField", editorId);
        UpdateInputField("PlayerIdField", playerId);
    }

    /// <summary>
    /// Updates an input field's text
    /// </summary>
    void UpdateInputField(string fieldName, string value)
    {
        Transform fieldTransform = dialogPanel.transform.Find(fieldName);
        if (fieldTransform != null)
        {
            InputField field = fieldTransform.GetComponent<InputField>();
            if (field != null)
            {
                field.text = string.IsNullOrEmpty(value) ? "(No map loaded)" : value;
            }
        }
    }
}
