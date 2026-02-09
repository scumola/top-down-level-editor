using UnityEngine;
using UnityEngine.UI;
using System;

/// <summary>
/// Simple reusable confirmation dialog
/// Shows title, message, and Yes/No buttons
/// Calls callback with true (Yes) or false (No/Cancel)
/// </summary>
public class ConfirmationDialog : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Width of dialog in pixels")]
    public float dialogWidth = 400f;

    [Tooltip("Height of dialog in pixels")]
    public float dialogHeight = 200f;

    // UI components
    private GameObject dialogPanel;
    private Text titleText;
    private Text messageText;
    private Button yesButton;
    private Button noButton;
    private bool isVisible = false;

    // Callback for result
    private Action<bool> onResult;

    void Start()
    {
        CreateDialog();
    }

    /// <summary>
    /// Creates the confirmation dialog UI
    /// </summary>
    void CreateDialog()
    {
        // Find or create canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[ConfirmationDialog] No canvas found");
            return;
        }

        // Create dialog panel
        dialogPanel = new GameObject("ConfirmationDialog");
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
        titleText.text = "Confirm";

        // Create message
        GameObject messageObj = new GameObject("Message");
        messageObj.transform.SetParent(dialogPanel.transform, false);

        RectTransform messageRect = messageObj.AddComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(0, 0.5f);
        messageRect.anchorMax = new Vector2(1, 0.5f);
        messageRect.pivot = new Vector2(0.5f, 0.5f);
        messageRect.anchoredPosition = new Vector2(0, 10);
        messageRect.sizeDelta = new Vector2(-40, 80);

        messageText = messageObj.AddComponent<Text>();
        messageText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        messageText.fontSize = 14;
        messageText.alignment = TextAnchor.MiddleCenter;
        messageText.color = new Color(0.9f, 0.9f, 0.9f);
        messageText.text = "Are you sure?";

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

        // Create No button
        noButton = CreateButton("No", buttonsObj.transform, () => OnNoClicked());

        // Create Yes button
        yesButton = CreateButton("Yes", buttonsObj.transform, () => OnYesClicked());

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
    /// Shows the confirmation dialog
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Dialog message</param>
    /// <param name="callback">Callback with result (true = Yes, false = No)</param>
    public void Show(string title, string message, Action<bool> callback)
    {
        if (dialogPanel == null)
        {
            Debug.LogError("[ConfirmationDialog] Dialog not initialized");
            return;
        }

        titleText.text = title;
        messageText.text = message;
        onResult = callback;

        dialogPanel.SetActive(true);
        dialogPanel.transform.SetAsLastSibling(); // Bring to front above all other UI
        isVisible = true;

        Debug.Log($"[ConfirmationDialog] Showing: {title}");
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
    /// Called when Yes button clicked
    /// </summary>
    void OnYesClicked()
    {
        onResult?.Invoke(true);
        Hide();
    }

    /// <summary>
    /// Called when No button clicked
    /// </summary>
    void OnNoClicked()
    {
        onResult?.Invoke(false);
        Hide();
    }

    /// <summary>
    /// Handle Escape key to cancel
    /// </summary>
    void Update()
    {
        if (isVisible && Input.GetKeyDown(KeyCode.Escape))
        {
            OnNoClicked();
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
