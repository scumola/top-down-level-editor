using UnityEngine;
using UnityEngine.UI;
using System;

/// <summary>
/// Simple reusable input dialog
/// Shows title, message, input field, and OK/Cancel buttons
/// Calls callback with input text (or null if cancelled)
/// </summary>
public class InputDialog : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Width of dialog in pixels")]
    public float dialogWidth = 450f;

    [Tooltip("Height of dialog in pixels")]
    public float dialogHeight = 220f;

    // UI components
    private GameObject dialogPanel;
    private Text titleText;
    private Text messageText;
    private InputField inputField;
    private Button okButton;
    private Button cancelButton;
    private bool isVisible = false;

    // Callback for result
    private Action<string> onResult;

    void Start()
    {
        CreateDialog();
    }

    /// <summary>
    /// Creates the input dialog UI
    /// </summary>
    void CreateDialog()
    {
        // Find or create canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[InputDialog] No canvas found");
            return;
        }

        // Create dialog panel
        dialogPanel = new GameObject("InputDialog");
        dialogPanel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = dialogPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(dialogWidth, dialogHeight);

        Image panelImage = dialogPanel.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);

        // Create semi-transparent backdrop
        GameObject backdrop = new GameObject("Backdrop");
        backdrop.transform.SetParent(dialogPanel.transform, false);
        backdrop.transform.SetAsFirstSibling();

        RectTransform backdropRect = backdrop.AddComponent<RectTransform>();
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.sizeDelta = new Vector2(10000, 10000);

        Image backdropImage = backdrop.AddComponent<Image>();
        backdropImage.color = new Color(0, 0, 0, 0.5f);

        // Create title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(dialogPanel.transform, false);

        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 1);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.pivot = new Vector2(0.5f, 1);
        titleRect.anchoredPosition = new Vector2(0, -10);
        titleRect.sizeDelta = new Vector2(-20, 30);

        titleText = titleObj.AddComponent<Text>();
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 18;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.UpperCenter;
        titleText.color = Color.white;
        titleText.text = "Input";

        // Create message
        GameObject messageObj = new GameObject("Message");
        messageObj.transform.SetParent(dialogPanel.transform, false);

        RectTransform messageRect = messageObj.AddComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(0, 1);
        messageRect.anchorMax = new Vector2(1, 1);
        messageRect.pivot = new Vector2(0.5f, 1);
        messageRect.anchoredPosition = new Vector2(0, -50);
        messageRect.sizeDelta = new Vector2(-40, 40);

        messageText = messageObj.AddComponent<Text>();
        messageText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        messageText.fontSize = 13;
        messageText.alignment = TextAnchor.UpperLeft;
        messageText.color = new Color(0.9f, 0.9f, 0.9f);
        messageText.text = "Please enter a value:";

        // Create input field
        GameObject inputObj = new GameObject("InputField");
        inputObj.transform.SetParent(dialogPanel.transform, false);

        RectTransform inputRect = inputObj.AddComponent<RectTransform>();
        inputRect.anchorMin = new Vector2(0, 0.5f);
        inputRect.anchorMax = new Vector2(1, 0.5f);
        inputRect.pivot = new Vector2(0.5f, 0.5f);
        inputRect.anchoredPosition = new Vector2(0, 5);
        inputRect.sizeDelta = new Vector2(-40, 35);

        Image inputBg = inputObj.AddComponent<Image>();
        inputBg.color = new Color(0.2f, 0.2f, 0.2f, 1f);

        inputField = inputObj.AddComponent<InputField>();

        // Input text
        GameObject inputTextObj = new GameObject("Text");
        inputTextObj.transform.SetParent(inputObj.transform, false);

        RectTransform inputTextRect = inputTextObj.AddComponent<RectTransform>();
        inputTextRect.anchorMin = new Vector2(0, 0);
        inputTextRect.anchorMax = new Vector2(1, 1);
        inputTextRect.offsetMin = new Vector2(10, 5);
        inputTextRect.offsetMax = new Vector2(-10, -5);

        Text inputText = inputTextObj.AddComponent<Text>();
        inputText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        inputText.fontSize = 14;
        inputText.alignment = TextAnchor.MiddleLeft;
        inputText.color = Color.white;
        inputText.supportRichText = false;

        inputField.textComponent = inputText;
        inputField.targetGraphic = inputBg;

        // Placeholder
        GameObject placeholderObj = new GameObject("Placeholder");
        placeholderObj.transform.SetParent(inputObj.transform, false);

        RectTransform placeholderRect = placeholderObj.AddComponent<RectTransform>();
        placeholderRect.anchorMin = new Vector2(0, 0);
        placeholderRect.anchorMax = new Vector2(1, 1);
        placeholderRect.offsetMin = new Vector2(10, 5);
        placeholderRect.offsetMax = new Vector2(-10, -5);

        Text placeholderText = placeholderObj.AddComponent<Text>();
        placeholderText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        placeholderText.fontSize = 14;
        placeholderText.alignment = TextAnchor.MiddleLeft;
        placeholderText.color = new Color(0.5f, 0.5f, 0.5f, 1f);
        placeholderText.text = "Enter text...";
        placeholderText.supportRichText = false;

        inputField.placeholder = placeholderText;

        // Create buttons container
        GameObject buttonsObj = new GameObject("Buttons");
        buttonsObj.transform.SetParent(dialogPanel.transform, false);

        RectTransform buttonsRect = buttonsObj.AddComponent<RectTransform>();
        buttonsRect.anchorMin = new Vector2(0, 0);
        buttonsRect.anchorMax = new Vector2(1, 0);
        buttonsRect.pivot = new Vector2(0.5f, 0);
        buttonsRect.anchoredPosition = new Vector2(0, 15);
        buttonsRect.sizeDelta = new Vector2(0, 40);

        HorizontalLayoutGroup buttonsLayout = buttonsObj.AddComponent<HorizontalLayoutGroup>();
        buttonsLayout.spacing = 20;
        buttonsLayout.childAlignment = TextAnchor.MiddleCenter;
        buttonsLayout.childControlWidth = false;
        buttonsLayout.childControlHeight = false;
        buttonsLayout.childForceExpandWidth = false;
        buttonsLayout.childForceExpandHeight = false;

        // Create Cancel button
        cancelButton = CreateButton("Cancel", buttonsObj.transform, () => OnCancelClicked());

        // Create OK button
        okButton = CreateButton("OK", buttonsObj.transform, () => OnOkClicked());

        dialogPanel.SetActive(false);
    }

    /// <summary>
    /// Creates a button
    /// </summary>
    Button CreateButton(string label, Transform parent, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObj = new GameObject($"Button_{label}");
        buttonObj.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObj.AddComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(100, 35);

        LayoutElement layoutElement = buttonObj.AddComponent<LayoutElement>();
        layoutElement.preferredWidth = 100;
        layoutElement.preferredHeight = 35;

        Image buttonImage = buttonObj.AddComponent<Image>();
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
        text.fontSize = 14;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = label;

        return button;
    }

    /// <summary>
    /// Shows the input dialog
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Dialog message</param>
    /// <param name="placeholder">Input field placeholder text</param>
    /// <param name="defaultValue">Default input value</param>
    /// <param name="callback">Callback with result (string = input text, null = cancelled)</param>
    public void Show(string title, string message, string placeholder, string defaultValue, Action<string> callback)
    {
        if (dialogPanel == null)
        {
            Debug.LogError("[InputDialog] Dialog not initialized");
            return;
        }

        titleText.text = title;
        messageText.text = message;
        ((Text)inputField.placeholder).text = placeholder;
        inputField.text = defaultValue;
        onResult = callback;

        dialogPanel.SetActive(true);
        dialogPanel.transform.SetAsLastSibling(); // Bring to front
        isVisible = true;

        // Focus input field
        inputField.ActivateInputField();
        inputField.Select();
    }

    /// <summary>
    /// Hides the dialog
    /// </summary>
    void Hide()
    {
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(false);
        }
        isVisible = false;
        onResult = null;
    }

    /// <summary>
    /// Called when OK button clicked
    /// </summary>
    void OnOkClicked()
    {
        string value = inputField.text.Trim();
        onResult?.Invoke(value);
        Hide();
    }

    /// <summary>
    /// Called when Cancel button clicked
    /// </summary>
    void OnCancelClicked()
    {
        onResult?.Invoke(null);
        Hide();
    }

    /// <summary>
    /// Handle Escape key to cancel, Enter key to submit
    /// </summary>
    void Update()
    {
        if (isVisible)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                OnCancelClicked();
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                OnOkClicked();
            }
        }
    }

    /// <summary>
    /// Checks if dialog is currently visible
    /// </summary>
    public bool IsVisible
    {
        get { return isVisible; }
    }
}
