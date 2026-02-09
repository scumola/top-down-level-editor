using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Manages text labels on the map
/// Handles placement, selection, global rotation, and manipulation
/// </summary>
public class TextLabelManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The main camera (for raycasting)")]
    public Camera mainCamera;

    [Tooltip("Reference to EditorModeManager for mode checking")]
    public EditorModeManager editorModeManager;

    [Tooltip("Reference to SaveMapDialog (to check if dialog is open)")]
    public SaveMapDialog saveMapDialog;

    [Tooltip("Reference to LoadMapDialog (to check if dialog is open)")]
    public LoadMapDialog loadMapDialog;

    [Header("Controls")]
    [Tooltip("Key to place new text label")]
    public KeyCode placeTextKey = KeyCode.T;

    [Tooltip("Key to rotate all labels 90 degrees")]
    public KeyCode rotateAllKey = KeyCode.R;

    [Header("Manipulation Settings")]
    [Tooltip("Font size increment when using +/- keys")]
    public int fontSizeIncrement = 2;

    [Header("Current State")]
    [Tooltip("Currently selected label")]
    public TextLabel selectedLabel;

    [Tooltip("Global rotation for all labels (0, 90, 180, 270)")]
    public int globalRotation = 0;

    /// <summary>
    /// Public property to check if text input dialog is open
    /// Other managers should check this before processing keyboard input
    /// </summary>
    public bool IsDialogOpen { get { return waitingForTextInput; } }

    // Track all placed labels
    private List<TextLabel> placedLabels = new List<TextLabel>();

    // Dragging state
    private bool isDragging = false;
    private Vector3 dragOffset;

    // Text input dialog
    private GameObject inputDialog;
    private InputField inputField;
    private Button confirmButton;
    private Button cancelButton;
    private bool waitingForTextInput = false;
    private Vector3 pendingLabelPosition;

    void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        CreateTextInputDialog();
    }

    void Update()
    {
        // Only allow in editor mode
        bool isEditorMode = editorModeManager != null && editorModeManager.isEditorMode;
        if (!isEditorMode) return;

        // Handle text input mode
        if (waitingForTextInput)
        {
            // Don't process other inputs while dialog is open
            return;
        }

        // Don't process input if Save/Load dialogs are open
        if (saveMapDialog != null && saveMapDialog.IsDialogOpen)
            return;

        if (loadMapDialog != null && loadMapDialog.IsDialogOpen)
            return;

        // Place new text label
        if (Input.GetKeyDown(placeTextKey))
        {
            StartTextLabelPlacement();
        }

        // Rotate all labels
        if (Input.GetKeyDown(rotateAllKey))
        {
            RotateAllLabels();
        }

        HandleLabelDragging();
        HandleLabelSelection();
        HandleLabelManipulation();
        HandleLayerOrdering();
        HandleLabelDeletion();
    }

    /// <summary>
    /// Creates the text input dialog UI
    /// </summary>
    void CreateTextInputDialog()
    {
        // Create dialog panel
        inputDialog = new GameObject("TextInputDialog");
        inputDialog.transform.SetParent(transform, false);

        RectTransform dialogRect = inputDialog.AddComponent<RectTransform>();
        dialogRect.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRect.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRect.pivot = new Vector2(0.5f, 0.5f);
        dialogRect.anchoredPosition = Vector2.zero;
        dialogRect.sizeDelta = new Vector2(400, 150);

        Image dialogBg = inputDialog.AddComponent<Image>();
        dialogBg.color = new Color(0.15f, 0.15f, 0.15f, 0.95f);

        // Title
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(inputDialog.transform, false);

        RectTransform titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 1);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.pivot = new Vector2(0.5f, 1);
        titleRect.anchoredPosition = new Vector2(0, -10);
        titleRect.sizeDelta = new Vector2(-20, 30);

        Text titleText = titleObj.AddComponent<Text>();
        titleText.text = "Enter Label Text";
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 18;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;

        // Input field
        GameObject inputObj = new GameObject("InputField");
        inputObj.transform.SetParent(inputDialog.transform, false);

        RectTransform inputRect = inputObj.AddComponent<RectTransform>();
        inputRect.anchorMin = new Vector2(0, 0.5f);
        inputRect.anchorMax = new Vector2(1, 0.5f);
        inputRect.pivot = new Vector2(0.5f, 0.5f);
        inputRect.anchoredPosition = Vector2.zero;
        inputRect.sizeDelta = new Vector2(-20, 30);

        Image inputBg = inputObj.AddComponent<Image>();
        inputBg.color = new Color(0.25f, 0.25f, 0.25f, 1f);

        inputField = inputObj.AddComponent<InputField>();
        inputField.textComponent = CreateInputText(inputObj);

        // Confirm button
        GameObject confirmObj = new GameObject("ConfirmButton");
        confirmObj.transform.SetParent(inputDialog.transform, false);

        RectTransform confirmRect = confirmObj.AddComponent<RectTransform>();
        confirmRect.anchorMin = new Vector2(0.3f, 0);
        confirmRect.anchorMax = new Vector2(0.3f, 0);
        confirmRect.pivot = new Vector2(0.5f, 0);
        confirmRect.anchoredPosition = new Vector2(0, 10);
        confirmRect.sizeDelta = new Vector2(100, 30);

        Image confirmBg = confirmObj.AddComponent<Image>();
        confirmBg.color = new Color(0.2f, 0.6f, 0.2f, 1f);

        confirmButton = confirmObj.AddComponent<Button>();
        confirmButton.targetGraphic = confirmBg;
        confirmButton.onClick.AddListener(OnConfirmText);

        CreateButtonText(confirmObj, "OK");

        // Cancel button
        GameObject cancelObj = new GameObject("CancelButton");
        cancelObj.transform.SetParent(inputDialog.transform, false);

        RectTransform cancelRect = cancelObj.AddComponent<RectTransform>();
        cancelRect.anchorMin = new Vector2(0.7f, 0);
        cancelRect.anchorMax = new Vector2(0.7f, 0);
        cancelRect.pivot = new Vector2(0.5f, 0);
        cancelRect.anchoredPosition = new Vector2(0, 10);
        cancelRect.sizeDelta = new Vector2(100, 30);

        Image cancelBg = cancelObj.AddComponent<Image>();
        cancelBg.color = new Color(0.6f, 0.2f, 0.2f, 1f);

        cancelButton = cancelObj.AddComponent<Button>();
        cancelButton.targetGraphic = cancelBg;
        cancelButton.onClick.AddListener(OnCancelText);

        CreateButtonText(cancelObj, "Cancel");

        // Hide dialog initially
        inputDialog.SetActive(false);
    }

    Text CreateInputText(GameObject parent)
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

    void CreateButtonText(GameObject parent, string buttonText)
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
    }

    /// <summary>
    /// Starts text label placement mode
    /// </summary>
    void StartTextLabelPlacement()
    {
        // Get mouse world position
        Vector3 worldPos = GetMouseWorldPosition();
        if (worldPos == Vector3.zero) return;

        // Store position and show input dialog
        pendingLabelPosition = worldPos;
        ShowTextInputDialog();
    }

    /// <summary>
    /// Shows the text input dialog
    /// </summary>
    public void ShowTextInputDialog()
    {
        if (inputDialog != null)
        {
            inputDialog.SetActive(true);
            inputField.text = "";
            inputField.ActivateInputField();
            waitingForTextInput = true;
        }
    }

    /// <summary>
    /// Hides the text input dialog
    /// </summary>
    void HideTextInputDialog()
    {
        if (inputDialog != null)
        {
            inputDialog.SetActive(false);
            waitingForTextInput = false;
        }
    }

    /// <summary>
    /// Called when confirm button clicked
    /// </summary>
    void OnConfirmText()
    {
        string text = inputField.text.Trim();
        if (!string.IsNullOrEmpty(text))
        {
            PlaceTextLabel(text, pendingLabelPosition);
        }
        HideTextInputDialog();
    }

    /// <summary>
    /// Called when cancel button clicked
    /// </summary>
    void OnCancelText()
    {
        HideTextInputDialog();
    }

    /// <summary>
    /// Places a text label on the map
    /// </summary>
    public TextLabel PlaceTextLabel(string text, Vector3 position, int layer = 10000)
    {
        GameObject labelObj = new GameObject("TextLabel_" + text);
        labelObj.transform.position = position;

        TextLabel label = labelObj.AddComponent<TextLabel>();
        label.Initialize(text, position, layer);

        // Apply current global rotation
        label.ApplyGlobalRotation(globalRotation);

        placedLabels.Add(label);

        // Auto-select the new label
        SelectLabel(label);

        return label;
    }

    /// <summary>
    /// Rotates all labels by 90 degrees
    /// </summary>
    void RotateAllLabels()
    {
        globalRotation = (globalRotation + 90) % 360;

        foreach (TextLabel label in placedLabels)
        {
            if (label != null)
            {
                label.ApplyGlobalRotation(globalRotation);
            }
        }

        Debug.Log($"Rotated all labels to {globalRotation} degrees");
    }

    /// <summary>
    /// Handle dragging labels with the mouse
    /// </summary>
    void HandleLabelDragging()
    {
        // Start dragging
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                TextLabel clickedLabel = hit.collider.GetComponent<TextLabel>();

                if (clickedLabel != null)
                {
                    SelectLabel(clickedLabel);
                    isDragging = true;
                    Vector3 mouseWorldPos = GetMouseWorldPosition();
                    dragOffset = clickedLabel.transform.position - mouseWorldPos;
                }
            }
        }

        // Continue dragging
        if (isDragging && Input.GetMouseButton(0))
        {
            Vector3 mouseWorldPos = GetMouseWorldPosition();
            if (mouseWorldPos != Vector3.zero && selectedLabel != null)
            {
                Vector3 newPos = mouseWorldPos + dragOffset;
                newPos.y = selectedLabel.transform.position.y; // Keep Y position
                selectedLabel.transform.position = newPos;
            }
        }

        // Stop dragging
        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }
    }

    /// <summary>
    /// Handle mouse clicks for label selection
    /// </summary>
    void HandleLabelSelection()
    {
        if (isDragging) return;

        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                TextLabel clickedLabel = hit.collider.GetComponent<TextLabel>();

                if (clickedLabel != null)
                {
                    SelectLabel(clickedLabel);
                }
                else
                {
                    DeselectAll();
                }
            }
            else
            {
                DeselectAll();
            }
        }
    }

    /// <summary>
    /// Selects a label
    /// </summary>
    void SelectLabel(TextLabel label)
    {
        DeselectAll();
        selectedLabel = label;
        if (selectedLabel != null)
        {
            selectedLabel.SetSelected(true);
        }
    }

    /// <summary>
    /// Deselects all labels
    /// </summary>
    public void DeselectAll()
    {
        if (selectedLabel != null)
        {
            selectedLabel.SetSelected(false);
            selectedLabel = null;
        }
    }

    /// <summary>
    /// Handle label manipulation (font size)
    /// </summary>
    void HandleLabelManipulation()
    {
        if (selectedLabel == null) return;

        // Font size controls: + to increase, - to decrease
        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
        {
            selectedLabel.SetFontSize(selectedLabel.fontSize + fontSizeIncrement);
        }
        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
        {
            selectedLabel.SetFontSize(selectedLabel.fontSize - fontSizeIncrement);
        }
    }

    /// <summary>
    /// Handle layer ordering with PageUp/PageDown
    /// </summary>
    void HandleLayerOrdering()
    {
        if (selectedLabel == null) return;

        if (Input.GetKeyDown(KeyCode.PageUp))
        {
            selectedLabel.IncreaseLayer();
        }
        if (Input.GetKeyDown(KeyCode.PageDown))
        {
            selectedLabel.DecreaseLayer();
        }
    }

    /// <summary>
    /// Handle label deletion with Delete key
    /// </summary>
    void HandleLabelDeletion()
    {
        if (selectedLabel == null) return;

        if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace))
        {
            DeleteLabel(selectedLabel);
        }
    }

    /// <summary>
    /// Deletes a label from the map
    /// </summary>
    public void DeleteLabel(TextLabel label)
    {
        if (label == null) return;

        placedLabels.Remove(label);

        if (selectedLabel == label)
        {
            selectedLabel = null;
        }

        Destroy(label.gameObject);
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
    /// Get all placed labels
    /// </summary>
    public List<TextLabel> GetPlacedLabels()
    {
        return new List<TextLabel>(placedLabels);
    }

    /// <summary>
    /// Clear all labels
    /// </summary>
    public void ClearAllLabels()
    {
        foreach (var label in placedLabels)
        {
            if (label != null)
            {
                Destroy(label.gameObject);
            }
        }

        placedLabels.Clear();
        selectedLabel = null;
    }
}
