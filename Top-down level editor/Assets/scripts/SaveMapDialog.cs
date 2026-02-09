using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dialog for saving maps to server
/// Prompts user for map title before saving
/// </summary>
public class SaveMapDialog : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Canvas for dialog")]
    public Canvas dialogCanvas;

    [Tooltip("Reference to ServerManager")]
    public ServerManager serverManager;

    [Tooltip("Reference to MapManager")]
    public MapManager mapManager;

    [Tooltip("Reference to MapIdManager")]
    public MapIdManager mapIdManager;

    private GameObject dialogPanel;
    private InputField titleInputField;
    private bool dialogVisible = false;

    void Start()
    {
        // Find references if not assigned
        if (dialogCanvas == null)
        {
            dialogCanvas = FindObjectOfType<Canvas>();
        }

        if (serverManager == null)
        {
            serverManager = FindObjectOfType<ServerManager>();
        }

        if (mapManager == null)
        {
            mapManager = FindObjectOfType<MapManager>();
        }

        if (mapIdManager == null)
        {
            mapIdManager = FindObjectOfType<MapIdManager>();
        }

        // Create dialog panel
        CreateDialogPanel();
    }

    void Update()
    {
        // ESC to close dialog
        if (dialogVisible && Input.GetKeyDown(KeyCode.Escape))
        {
            HideDialog();
        }

        // Enter to save
        if (dialogVisible && Input.GetKeyDown(KeyCode.Return))
        {
            OnSaveButtonClick();
        }
    }

    /// <summary>
    /// Shows the save dialog (or saves directly if map has been saved before)
    /// </summary>
    public void ShowDialog()
    {
        // If map has been saved before (has editor ID), save directly without showing dialog
        bool hasBeenSaved = mapIdManager != null && !string.IsNullOrEmpty(mapIdManager.editorId);

        if (hasBeenSaved && mapManager != null && !string.IsNullOrEmpty(mapManager.mapName))
        {
            Debug.Log($"Map already saved before, saving directly with name '{mapManager.mapName}'");
            if (serverManager != null)
            {
                serverManager.SaveCurrentMap();
            }
            return;
        }

        // Otherwise, show dialog to get map name (first save)
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(true);
            dialogVisible = true;

            // Pre-fill with current map name (if any)
            if (mapManager != null && titleInputField != null)
            {
                titleInputField.text = mapManager.mapName;
                titleInputField.ActivateInputField();
                titleInputField.Select();
            }
        }
    }

    /// <summary>
    /// Hides the save dialog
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
    /// Called when Save button is clicked
    /// </summary>
    void OnSaveButtonClick()
    {
        if (titleInputField == null || serverManager == null || mapManager == null)
        {
            Debug.LogError("SaveMapDialog: Missing references!");
            return;
        }

        string mapTitle = titleInputField.text.Trim();

        if (string.IsNullOrEmpty(mapTitle))
        {
            Debug.LogWarning("Map title cannot be empty");
            return;
        }

        // Update map name in MapManager
        mapManager.mapName = mapTitle;

        // Hide dialog
        HideDialog();

        // Call ServerManager to save
        Debug.Log($"Saving map with title: {mapTitle}");
        serverManager.SaveCurrentMap();
    }

    /// <summary>
    /// Called when Cancel button is clicked
    /// </summary>
    void OnCancelButtonClick()
    {
        HideDialog();
    }

    /// <summary>
    /// Creates the dialog panel UI
    /// </summary>
    void CreateDialogPanel()
    {
        if (dialogCanvas == null)
        {
            Debug.LogError("SaveMapDialog: No Canvas found!");
            return;
        }

        // Create dialog panel
        dialogPanel = new GameObject("SaveMapDialog");
        dialogPanel.transform.SetParent(dialogCanvas.transform, false);

        // Panel background
        Image panelImage = dialogPanel.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);

        RectTransform panelRect = dialogPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(500, 250);

        // Title
        CreateText(dialogPanel, "Save Map to Server", new Vector2(0, 80), 24, TextAnchor.UpperCenter);

        // Label
        CreateText(dialogPanel, "Map Title:", new Vector2(0, 30), 14, TextAnchor.MiddleLeft);

        // Title input field
        titleInputField = CreateEditableInputField(dialogPanel, "TitleInput", new Vector2(0, 0), new Vector2(450, 35));

        // Buttons
        CreateButton(dialogPanel, "Save", new Vector2(-60, -70), new Vector2(100, 35), OnSaveButtonClick);
        CreateButton(dialogPanel, "Cancel", new Vector2(60, -70), new Vector2(100, 35), OnCancelButtonClick);

        // Start hidden
        dialogPanel.SetActive(false);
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
        rect.sizeDelta = new Vector2(450, 30);

        Text text = textObj.AddComponent<Text>();
        text.text = content;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;

        return textObj;
    }

    /// <summary>
    /// Creates an editable input field
    /// </summary>
    InputField CreateEditableInputField(GameObject parent, string fieldName, Vector2 position, Vector2 size)
    {
        GameObject fieldObj = new GameObject(fieldName);
        fieldObj.transform.SetParent(parent.transform, false);

        RectTransform rect = fieldObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image bg = fieldObj.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.2f, 0.2f, 1f);

        InputField inputField = fieldObj.AddComponent<InputField>();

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
        text.fontSize = 14;
        text.color = Color.white;
        text.supportRichText = false;

        inputField.textComponent = text;

        return inputField;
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
    /// Returns whether dialog is currently visible
    /// </summary>
    public bool IsDialogOpen
    {
        get { return dialogVisible; }
    }
}
