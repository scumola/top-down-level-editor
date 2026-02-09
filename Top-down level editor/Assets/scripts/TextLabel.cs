using UnityEngine;
using TMPro;

/// <summary>
/// Represents a text label placed on the map
/// Can be moved, resized, and rotated globally with all other labels
/// Uses TextMeshPro for high-quality anti-aliased rendering
/// </summary>
public class TextLabel : MonoBehaviour
{
    [Header("Label Properties")]
    [Tooltip("The text content of this label")]
    public string text = "Label";

    [Tooltip("Font size")]
    public int fontSize = 9;

    [Tooltip("Text color")]
    public Color textColor = Color.red;

    [Tooltip("Layer order (higher values render on top)")]
    public int layerOrder = 10000; // Much higher than images to always render on top

    [Header("Selection Visual")]
    [Tooltip("Whether this label is currently selected")]
    public bool isSelected = false;

    [Tooltip("Border color when selected")]
    public Color selectedBorderColor = Color.yellow;

    private GameObject textObject;
    private TextMeshPro textMeshPro;
    private MeshRenderer textRenderer;
    private BoxCollider boxCollider;

    // Global rotation (controlled by TextLabelManager)
    [HideInInspector]
    public int globalRotation = 0; // 0, 90, 180, 270

    void Awake()
    {
        boxCollider = gameObject.AddComponent<BoxCollider>();
    }

    /// <summary>
    /// Initialize the text label
    /// </summary>
    public void Initialize(string labelText, Vector3 position, int layer = 10000)
    {
        text = labelText;
        layerOrder = layer;
        transform.position = position;

        CreateTextMesh();
        UpdateLayerOrder();
        UpdateCollider();
    }

    /// <summary>
    /// Creates the TextMeshPro component for high-quality rendering
    /// </summary>
    void CreateTextMesh()
    {
        // Create text object
        textObject = new GameObject("Text");
        textObject.transform.SetParent(transform);
        textObject.transform.localPosition = new Vector3(0, 0.1f, 0); // Slightly above parent
        textObject.transform.localRotation = Quaternion.Euler(90, 0, 0); // Rotate 90 degrees on X to face camera
        textObject.transform.localScale = Vector3.one;

        // Add TextMeshPro component
        textMeshPro = textObject.AddComponent<TextMeshPro>();
        textMeshPro.text = text;
        textMeshPro.fontSize = fontSize;
        textMeshPro.color = textColor;
        textMeshPro.alignment = TextAlignmentOptions.Center;

        // Disable text wrapping (keep text on one line)
        textMeshPro.enableWordWrapping = false;

        // Disable auto-sizing
        textMeshPro.enableAutoSizing = false;

        // Set overflow mode to visible (no clipping)
        textMeshPro.overflowMode = TextOverflowModes.Overflow;

        // Set font asset (TMP will use default if none specified)
        // Unity's default TMP font has good quality

        textRenderer = textObject.GetComponent<MeshRenderer>();

        // Set render queue to be on top of everything
        if (textRenderer != null && textRenderer.material != null)
        {
            textRenderer.material.renderQueue = 5000; // Very high render queue to be on top of everything
        }
    }


    /// <summary>
    /// Updates the text content
    /// </summary>
    public void SetText(string newText)
    {
        text = newText;
        if (textMeshPro != null)
        {
            textMeshPro.text = newText;
            UpdateCollider();
        }
    }

    /// <summary>
    /// Updates the collider for mouse interaction
    /// </summary>
    void UpdateCollider()
    {
        if (boxCollider == null) return;

        // Use same smaller scale as background
        float width = text.Length * 0.3f;
        float height = 0.5f;

        boxCollider.center = Vector3.zero;
        boxCollider.size = new Vector3(width, 0.1f, height);
    }

    /// <summary>
    /// Updates font size
    /// </summary>
    public void SetFontSize(int size)
    {
        fontSize = Mathf.Clamp(size, 12, 72);
        if (textMeshPro != null)
        {
            textMeshPro.fontSize = fontSize;
            UpdateCollider();
        }
    }

    /// <summary>
    /// Updates layer order (Y position and render queue)
    /// Text labels always render on top of everything else via render queue
    /// </summary>
    public void UpdateLayerOrder()
    {
        Vector3 pos = transform.position;
        // Keep Y position reasonable (below camera at Y=20)
        // Render queue determines drawing order, not Y position
        pos.y = 0.5f + (layerOrder * 0.001f);
        transform.position = pos;

        if (textRenderer != null && textRenderer.material != null)
        {
            // Very high render queue to be on top of all images
            textRenderer.material.renderQueue = 5000;
        }
    }

    /// <summary>
    /// Sets selection state
    /// </summary>
    public void SetSelected(bool selected)
    {
        isSelected = selected;
        UpdateSelectionVisual();
    }

    /// <summary>
    /// Updates visual appearance based on selection
    /// </summary>
    void UpdateSelectionVisual()
    {
        if (textRenderer != null && textRenderer.material != null)
        {
            if (isSelected)
            {
                // Change to yellow when selected
                textRenderer.material.color = Color.yellow;
            }
            else
            {
                // Back to red when not selected
                textRenderer.material.color = textColor;
            }
        }
    }

    /// <summary>
    /// Apply global rotation (0, 90, 180, 270 degrees)
    /// Always keeps X rotation at 90 to face camera
    /// </summary>
    public void ApplyGlobalRotation(int rotation)
    {
        globalRotation = rotation % 360;
        if (textObject != null)
        {
            // IMPORTANT: Keep X at 90 to face camera, rotate Y for player orientation
            textObject.transform.localRotation = Quaternion.Euler(90, globalRotation, 0);
        }
    }

    /// <summary>
    /// Increase layer order
    /// </summary>
    public void IncreaseLayer()
    {
        layerOrder++;
        UpdateLayerOrder();
    }

    /// <summary>
    /// Decrease layer order
    /// </summary>
    public void DecreaseLayer()
    {
        layerOrder--;
        UpdateLayerOrder();
    }

}
