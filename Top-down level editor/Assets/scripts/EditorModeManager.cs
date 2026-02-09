using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages switching between Editor and Player modes
/// Editor mode: Full editing capabilities
/// Player mode: Read-only viewing
/// </summary>
public class EditorModeManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to ImageManager")]
    public ImageManager imageManager;

    [Tooltip("Reference to ImageBrowserUI_New")]
    public ImageBrowserUI_New imageBrowserUI;

    [Header("Mode Settings")]
    [Tooltip("Start in editor mode")]
    public bool startInEditorMode = true;

    [Tooltip("Key to toggle between modes")]
    public KeyCode toggleModeKey = KeyCode.Tab;

    [Header("Current State")]
    [Tooltip("Current mode")]
    public bool isEditorMode = true;

    [Tooltip("Is mode locked (Player ID only, cannot switch to Editor)")]
    public bool isModeLocked = false;

    // UI components
    private GameObject modeIndicatorPanel;
    private Text modeIndicatorText;

    void Start()
    {
        isEditorMode = startInEditorMode;
        // Mode indicator disabled - not needed anymore
        // CreateModeIndicator();
        UpdateMode();
    }

    void Update()
    {
        // Tab toggle disabled - mode is determined by which ID you use to load
        // Editor ID = Editor mode, Player ID = Player mode (read-only)
        // No need for manual toggle anymore
    }

    /// <summary>
    /// Toggles between editor and player mode
    /// </summary>
    public void ToggleMode()
    {
        isEditorMode = !isEditorMode;
        UpdateMode();
    }

    /// <summary>
    /// Sets the mode explicitly
    /// </summary>
    public void SetMode(bool editorMode)
    {
        isEditorMode = editorMode;
        UpdateMode();
    }

    /// <summary>
    /// Locks to Player Mode (read-only, loaded with Player ID)
    /// Prevents Tab from switching to Editor mode
    /// </summary>
    public void LockToPlayerMode()
    {
        isModeLocked = true;
        isEditorMode = false;
        UpdateMode();
        Debug.Log("Mode locked to PLAYER (read-only) - Tab toggle disabled");
    }

    /// <summary>
    /// Unlocks mode (allows Tab toggle again)
    /// Called when loading with Editor ID or creating new map
    /// </summary>
    public void UnlockMode()
    {
        isModeLocked = false;
        Debug.Log("Mode unlocked - Tab toggle enabled");
    }

    /// <summary>
    /// Updates all components based on current mode
    /// </summary>
    void UpdateMode()
    {
        // Update ImageManager
        if (imageManager != null)
        {
            imageManager.isEditorMode = isEditorMode;
        }

        // In player mode, hide browser and deselect any selected image
        if (!isEditorMode)
        {
            if (imageBrowserUI != null)
            {
                imageBrowserUI.HidePanel();
            }

            if (imageManager != null)
            {
                imageManager.DeselectAll();
            }
        }

        // Mode indicator disabled - not needed anymore
        // UpdateModeIndicator();

        Debug.Log($"Mode switched to: {(isEditorMode ? "EDITOR" : "PLAYER")}");
    }

    /// <summary>
    /// Creates the mode indicator UI
    /// </summary>
    void CreateModeIndicator()
    {
        // Find or create canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("No canvas found for mode indicator");
            return;
        }

        // Create panel
        modeIndicatorPanel = new GameObject("ModeIndicator");
        modeIndicatorPanel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = modeIndicatorPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1, 1);
        panelRect.anchorMax = new Vector2(1, 1);
        panelRect.pivot = new Vector2(1, 1);
        panelRect.anchoredPosition = new Vector2(-10, -10);
        panelRect.sizeDelta = new Vector2(180, 60); // Increased size for two-line text

        Image panelImage = modeIndicatorPanel.AddComponent<Image>();
        panelImage.color = new Color(0, 0, 0, 0.7f);

        // Create text
        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(modeIndicatorPanel.transform, false);

        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        modeIndicatorText = textObject.AddComponent<Text>();
        modeIndicatorText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        modeIndicatorText.fontSize = 14; // Reduced from 18 to ensure two-line text fits
        modeIndicatorText.alignment = TextAnchor.MiddleCenter;
        modeIndicatorText.color = Color.white;
        modeIndicatorText.horizontalOverflow = HorizontalWrapMode.Overflow;
        modeIndicatorText.verticalOverflow = VerticalWrapMode.Overflow;
    }

    /// <summary>
    /// Updates the mode indicator text and color
    /// </summary>
    void UpdateModeIndicator()
    {
        if (modeIndicatorText == null) return;

        Debug.Log($"UpdateModeIndicator called: isEditorMode={isEditorMode}, isModeLocked={isModeLocked}");

        if (isEditorMode)
        {
            modeIndicatorText.text = "EDITOR MODE";
            modeIndicatorText.color = new Color(0.3f, 1f, 0.3f); // Green
            Debug.Log("Mode indicator set to: EDITOR MODE (green)");
        }
        else
        {
            // Show "READ-ONLY" when mode is locked
            if (isModeLocked)
            {
                modeIndicatorText.text = "PLAYER (READ-ONLY)";
                modeIndicatorText.color = new Color(1f, 0.5f, 0f); // Orange for locked
                Debug.Log("Mode indicator set to: PLAYER (READ-ONLY) (orange)");
            }
            else
            {
                modeIndicatorText.text = "PLAYER MODE";
                modeIndicatorText.color = new Color(0.3f, 0.6f, 1f); // Blue
                Debug.Log("Mode indicator set to: PLAYER MODE (blue)");
            }
        }
    }
}
