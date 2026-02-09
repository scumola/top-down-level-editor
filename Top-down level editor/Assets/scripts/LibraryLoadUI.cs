using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI for loading image libraries from URLs
/// Provides a button and URL input field
/// </summary>
public class LibraryLoadUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to ImageLibraryLoader")]
    public ImageLibraryLoader libraryLoader;

    [Tooltip("Reference to TextLabelManager (to check if dialog is open)")]
    public TextLabelManager textLabelManager;

    [Tooltip("Reference to SaveMapDialog (to check if dialog is open)")]
    public SaveMapDialog saveMapDialog;

    [Tooltip("Reference to LoadMapDialog (to check if dialog is open)")]
    public LoadMapDialog loadMapDialog;

    [Header("Settings")]
    [Tooltip("Default library URL")]
    public string defaultLibraryUrl = "";

    [Tooltip("Key to toggle load panel")]
    public KeyCode toggleKey = KeyCode.L;

    [Tooltip("Require Ctrl modifier for toggle key")]
    public bool requireCtrlModifier = false;

    // UI Components
    private GameObject panelObject;
    private InputField urlInputField;
    private Button loadButton;
    private Button closeButton;
    private Text statusText;
    private bool isPanelVisible = false;

    void Awake()
    {
        CreateLoadPanel();
    }

    void Start()
    {
        // Find dialog references if not assigned
        if (saveMapDialog == null)
        {
            saveMapDialog = FindObjectOfType<SaveMapDialog>();
        }

        if (loadMapDialog == null)
        {
            loadMapDialog = FindObjectOfType<LoadMapDialog>();
        }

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

        // Toggle panel with L key (but NOT Ctrl+L to avoid conflict with MapManager)
        bool ctrlPressed = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

        if (requireCtrlModifier)
        {
            // If modifier required, only trigger WITH Ctrl
            if (Input.GetKeyDown(toggleKey) && ctrlPressed)
            {
                TogglePanel();
            }
        }
        else
        {
            // If modifier not required, only trigger WITHOUT Ctrl (to avoid MapManager conflict)
            if (Input.GetKeyDown(toggleKey) && !ctrlPressed)
            {
                TogglePanel();
            }
        }
    }

    /// <summary>
    /// Creates the load library panel UI
    /// </summary>
    void CreateLoadPanel()
    {
        // Create panel container
        panelObject = new GameObject("LibraryLoadPanel");
        panelObject.transform.SetParent(transform, false);

        RectTransform panelRect = panelObject.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(500, 200);

        // Add background
        Image panelBg = panelObject.AddComponent<Image>();
        panelBg.color = new Color(0.15f, 0.15f, 0.15f, 0.95f);

        // Add title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(panelObject.transform, false);

        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 1);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.pivot = new Vector2(0.5f, 1);
        titleRect.anchoredPosition = new Vector2(0, -10);
        titleRect.sizeDelta = new Vector2(-20, 30);

        Text titleText = titleObj.AddComponent<Text>();
        titleText.text = "Load Image Library";
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 18;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;

        // Add URL label
        GameObject labelObj = new GameObject("URLLabel");
        labelObj.transform.SetParent(panelObject.transform, false);

        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 1);
        labelRect.anchorMax = new Vector2(0, 1);
        labelRect.pivot = new Vector2(0, 1);
        labelRect.anchoredPosition = new Vector2(10, -50);
        labelRect.sizeDelta = new Vector2(100, 25);

        Text labelText = labelObj.AddComponent<Text>();
        labelText.text = "Library URL:";
        labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelText.fontSize = 14;
        labelText.alignment = TextAnchor.MiddleLeft;
        labelText.color = Color.white;

        // Add URL input field
        GameObject inputObj = new GameObject("URLInput");
        inputObj.transform.SetParent(panelObject.transform, false);

        RectTransform inputRect = inputObj.AddComponent<RectTransform>();
        inputRect.anchorMin = new Vector2(0, 1);
        inputRect.anchorMax = new Vector2(1, 1);
        inputRect.pivot = new Vector2(0.5f, 1);
        inputRect.anchoredPosition = new Vector2(0, -80);
        inputRect.sizeDelta = new Vector2(-20, 30);

        Image inputBg = inputObj.AddComponent<Image>();
        inputBg.color = new Color(0.25f, 0.25f, 0.25f, 1f);

        urlInputField = inputObj.AddComponent<InputField>();
        urlInputField.textComponent = CreateInputFieldText(inputObj);
        urlInputField.text = defaultLibraryUrl;

        // Add Load button
        GameObject loadBtnObj = new GameObject("LoadButton");
        loadBtnObj.transform.SetParent(panelObject.transform, false);

        RectTransform loadBtnRect = loadBtnObj.AddComponent<RectTransform>();
        loadBtnRect.anchorMin = new Vector2(0.3f, 0);
        loadBtnRect.anchorMax = new Vector2(0.3f, 0);
        loadBtnRect.pivot = new Vector2(0.5f, 0);
        loadBtnRect.anchoredPosition = new Vector2(0, 20);
        loadBtnRect.sizeDelta = new Vector2(120, 35);

        Image loadBtnBg = loadBtnObj.AddComponent<Image>();
        loadBtnBg.color = new Color(0.2f, 0.6f, 0.2f, 1f);

        loadButton = loadBtnObj.AddComponent<Button>();
        loadButton.targetGraphic = loadBtnBg;
        loadButton.onClick.AddListener(OnLoadButtonClicked);

        Text loadBtnText = CreateButtonText(loadBtnObj, "Load Library");

        // Add Close button
        GameObject closeBtnObj = new GameObject("CloseButton");
        closeBtnObj.transform.SetParent(panelObject.transform, false);

        RectTransform closeBtnRect = closeBtnObj.AddComponent<RectTransform>();
        closeBtnRect.anchorMin = new Vector2(0.7f, 0);
        closeBtnRect.anchorMax = new Vector2(0.7f, 0);
        closeBtnRect.pivot = new Vector2(0.5f, 0);
        closeBtnRect.anchoredPosition = new Vector2(0, 20);
        closeBtnRect.sizeDelta = new Vector2(120, 35);

        Image closeBtnBg = closeBtnObj.AddComponent<Image>();
        closeBtnBg.color = new Color(0.6f, 0.2f, 0.2f, 1f);

        closeButton = closeBtnObj.AddComponent<Button>();
        closeButton.targetGraphic = closeBtnBg;
        closeButton.onClick.AddListener(OnCloseButtonClicked);

        Text closeBtnText = CreateButtonText(closeBtnObj, "Close");

        // Add status text
        GameObject statusObj = new GameObject("StatusText");
        statusObj.transform.SetParent(panelObject.transform, false);

        RectTransform statusRect = statusObj.AddComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0, 0);
        statusRect.anchorMax = new Vector2(1, 0);
        statusRect.pivot = new Vector2(0.5f, 0);
        statusRect.anchoredPosition = new Vector2(0, 65);
        statusRect.sizeDelta = new Vector2(-20, 25);

        statusText = statusObj.AddComponent<Text>();
        statusText.text = "";
        statusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        statusText.fontSize = 12;
        statusText.alignment = TextAnchor.MiddleCenter;
        statusText.color = Color.yellow;
    }

    /// <summary>
    /// Helper to create text for input field
    /// </summary>
    Text CreateInputFieldText(GameObject parent)
    {
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(parent.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        textRect.offsetMin = new Vector2(5, 2);
        textRect.offsetMax = new Vector2(-5, -2);

        Text text = textObj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 14;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = Color.white;
        text.supportRichText = false;

        return text;
    }

    /// <summary>
    /// Helper to create text for button
    /// </summary>
    Text CreateButtonText(GameObject parent, string buttonText)
    {
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(parent.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        Text text = textObj.AddComponent<Text>();
        text.text = buttonText;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 16;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;

        return text;
    }

    /// <summary>
    /// Called when Load button is clicked
    /// </summary>
    void OnLoadButtonClicked()
    {
        string url = urlInputField.text.Trim();

        if (string.IsNullOrEmpty(url))
        {
            SetStatus("Please enter a library URL", Color.red);
            return;
        }

        if (libraryLoader == null)
        {
            SetStatus("Error: LibraryLoader not assigned", Color.red);
            Debug.LogError("LibraryLoadUI: libraryLoader reference is null!");
            return;
        }

        SetStatus("Loading library...", Color.yellow);
        libraryLoader.LoadLibraryFromUrl(url, OnLibraryLoadComplete);
    }

    /// <summary>
    /// Called when library load completes (success or failure)
    /// </summary>
    void OnLibraryLoadComplete(bool success, string message)
    {
        if (success)
        {
            Debug.Log($"[LibraryLoadUI] Library loaded: {message}");
            ToastNotification.Show(message);

            // Auto-close dialog on success
            HidePanel();
        }
        else
        {
            Debug.LogError($"[LibraryLoadUI] Library load failed: {message}");
            SetStatus(message, Color.red);
        }
    }

    /// <summary>
    /// Called when Close button is clicked
    /// </summary>
    void OnCloseButtonClicked()
    {
        HidePanel();
    }

    /// <summary>
    /// Sets the status text
    /// </summary>
    public void SetStatus(string message, Color color)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = color;
        }
    }

    /// <summary>
    /// Clears the status text
    /// </summary>
    public void ClearStatus()
    {
        if (statusText != null)
        {
            statusText.text = "";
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
    /// Shows the load panel
    /// </summary>
    public void ShowPanel()
    {
        if (panelObject != null)
        {
            panelObject.SetActive(true);
            isPanelVisible = true;
            ClearStatus();
        }
    }

    /// <summary>
    /// Hides the load panel
    /// </summary>
    public void HidePanel()
    {
        if (panelObject != null)
        {
            panelObject.SetActive(false);
            isPanelVisible = false;
        }
    }
}
