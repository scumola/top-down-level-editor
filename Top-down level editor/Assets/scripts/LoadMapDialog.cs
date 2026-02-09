using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;
using System;
using System.Collections.Generic;

/// <summary>
/// Dialog for loading maps from server
/// Prompts for editor ID and shows version list
/// </summary>
public class LoadMapDialog : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Canvas for dialog")]
    public Canvas dialogCanvas;

    [Tooltip("Reference to ServerManager")]
    public ServerManager serverManager;

    [Tooltip("Reference to MapIdManager")]
    public MapIdManager mapIdManager;

    private GameObject dialogPanel;
    private InputField editorIdInputField;
    private GameObject versionListContainer;
    private Text statusText;
    private bool dialogVisible = false;
    private List<VersionInfo> versions = new List<VersionInfo>();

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

        // Enter to fetch versions
        if (dialogVisible && Input.GetKeyDown(KeyCode.Return))
        {
            OnFetchVersionsButtonClick();
        }
    }

    /// <summary>
    /// Shows the load dialog
    /// </summary>
    public void ShowDialog()
    {
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(true);
            dialogVisible = true;

            // Clear previous versions
            ClearVersionList();

            // Pre-fill with current editor ID if available
            if (mapIdManager != null && editorIdInputField != null)
            {
                editorIdInputField.text = mapIdManager.editorId;

                // If editor ID exists, auto-fetch versions
                if (!string.IsNullOrEmpty(mapIdManager.editorId))
                {
                    StartCoroutine(FetchVersions(mapIdManager.editorId));
                }
                else
                {
                    editorIdInputField.ActivateInputField();
                    editorIdInputField.Select();
                    UpdateStatus("Enter editor ID and click 'Fetch Versions'");
                }
            }
        }
    }

    /// <summary>
    /// Hides the load dialog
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
    /// Called when Fetch Versions button is clicked
    /// </summary>
    void OnFetchVersionsButtonClick()
    {
        if (editorIdInputField == null)
        {
            Debug.LogError("LoadMapDialog: Missing editor ID input field!");
            return;
        }

        string editorId = editorIdInputField.text.Trim();

        if (string.IsNullOrEmpty(editorId))
        {
            UpdateStatus("Please enter an editor ID");
            return;
        }

        // Fetch versions from server
        StartCoroutine(FetchVersions(editorId));
    }

    /// <summary>
    /// Fetches version list from server
    /// </summary>
    IEnumerator FetchVersions(string editorId)
    {
        UpdateStatus("Fetching versions...");
        ClearVersionList();

        string url = $"{serverManager.serverUrl}/versions.php?id={UnityWebRequest.EscapeURL(editorId)}";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                UpdateStatus($"Error: {request.error}");
                Debug.LogError($"Fetch versions failed: {request.error}");
                yield break;
            }

            // Parse response
            string json = request.downloadHandler.text;
            VersionsResponse response = JsonUtility.FromJson<VersionsResponse>(json);

            if (response.success && response.versions != null && response.versions.Length > 0)
            {
                UpdateStatus($"Found {response.versions.Length} version(s)");

                // Store versions
                versions.Clear();
                foreach (var v in response.versions)
                {
                    versions.Add(v);
                }

                // Display versions
                DisplayVersionList();
            }
            else
            {
                UpdateStatus("No versions found for this map");
            }
        }
    }

    /// <summary>
    /// Displays the version list in the UI
    /// </summary>
    void DisplayVersionList()
    {
        if (versionListContainer == null) return;

        float yPos = -10f;

        for (int i = 0; i < versions.Count; i++)
        {
            VersionInfo ver = versions[i];
            string label = $"Version {ver.version} - {ver.created_at}";

            if (i == 0)
            {
                label += " (Latest)";
            }

            int versionNumber = ver.version; // Capture for lambda
            CreateVersionButton(versionListContainer, label, new Vector2(0, yPos), new Vector2(420, 30), () => OnLoadVersionClick(versionNumber));

            yPos -= 35f;
        }
    }

    /// <summary>
    /// Called when a version button is clicked
    /// </summary>
    void OnLoadVersionClick(int versionNumber)
    {
        if (editorIdInputField == null || serverManager == null)
        {
            Debug.LogError("LoadMapDialog: Missing references!");
            return;
        }

        string mapId = editorIdInputField.text.Trim();

        if (string.IsNullOrEmpty(mapId))
        {
            UpdateStatus("Please enter a map ID");
            return;
        }

        // Hide dialog
        HideDialog();

        // Check if this is the latest version (first in list)
        bool isLatestVersion = (versions.Count > 0 && versions[0].version == versionNumber);

        if (isLatestVersion)
        {
            // Load latest version without version parameter (works for both editor and player IDs)
            Debug.Log($"Loading map {mapId} (latest version {versionNumber})");
            serverManager.LoadMap(mapId);
        }
        else
        {
            // Load specific older version (only works with editor ID)
            Debug.Log($"Loading map {mapId}, version {versionNumber}");
            serverManager.LoadMap(mapId, versionNumber);
        }
    }

    /// <summary>
    /// Called when Cancel button is clicked
    /// </summary>
    void OnCancelButtonClick()
    {
        HideDialog();
    }

    /// <summary>
    /// Updates the status text
    /// </summary>
    void UpdateStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    /// <summary>
    /// Clears the version list
    /// </summary>
    void ClearVersionList()
    {
        if (versionListContainer != null)
        {
            foreach (Transform child in versionListContainer.transform)
            {
                Destroy(child.gameObject);
            }
        }
    }

    /// <summary>
    /// Creates the dialog panel UI
    /// </summary>
    void CreateDialogPanel()
    {
        if (dialogCanvas == null)
        {
            Debug.LogError("LoadMapDialog: No Canvas found!");
            return;
        }

        // Create dialog panel
        dialogPanel = new GameObject("LoadMapDialog");
        dialogPanel.transform.SetParent(dialogCanvas.transform, false);

        // Panel background
        Image panelImage = dialogPanel.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);

        RectTransform panelRect = dialogPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(500, 450);

        // Title
        CreateText(dialogPanel, "Load Map from Server", new Vector2(0, 200), 24, TextAnchor.UpperCenter);

        // Editor ID Label
        CreateText(dialogPanel, "Editor ID:", new Vector2(0, 150), 14, TextAnchor.MiddleLeft);

        // Editor ID input field
        editorIdInputField = CreateEditableInputField(dialogPanel, "EditorIdInput", new Vector2(0, 120), new Vector2(450, 35));

        // Fetch Versions button
        CreateButton(dialogPanel, "Fetch Versions", new Vector2(0, 75), new Vector2(150, 30), OnFetchVersionsButtonClick);

        // Status text
        statusText = CreateText(dialogPanel, "Enter editor ID above", new Vector2(0, 40), 12, TextAnchor.MiddleCenter).GetComponent<Text>();

        // Version list container (scrollable area)
        versionListContainer = CreateVersionListContainer(dialogPanel, new Vector2(0, -50), new Vector2(450, 200));

        // Cancel button
        CreateButton(dialogPanel, "Cancel", new Vector2(0, -190), new Vector2(100, 30), OnCancelButtonClick);

        // Start hidden
        dialogPanel.SetActive(false);
    }

    /// <summary>
    /// Creates a scrollable container for version list
    /// </summary>
    GameObject CreateVersionListContainer(GameObject parent, Vector2 position, Vector2 size)
    {
        // Container with scroll rect
        GameObject container = new GameObject("VersionListContainer");
        container.transform.SetParent(parent.transform, false);

        RectTransform rect = container.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image bg = container.AddComponent<Image>();
        bg.color = new Color(0.15f, 0.15f, 0.15f, 1f);

        // Content area
        GameObject content = new GameObject("Content");
        content.transform.SetParent(container.transform, false);

        RectTransform contentRect = content.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.sizeDelta = new Vector2(0, 0);
        contentRect.anchoredPosition = Vector2.zero;

        return content;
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
    /// Creates a version button in the list
    /// </summary>
    void CreateVersionButton(GameObject parent, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObj = new GameObject("VersionButton");
        buttonObj.transform.SetParent(parent.transform, false);

        RectTransform rect = buttonObj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image bg = buttonObj.AddComponent<Image>();
        bg.color = new Color(0.25f, 0.25f, 0.25f, 1f);

        Button button = buttonObj.AddComponent<Button>();
        button.onClick.AddListener(onClick);

        // Button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(10, 0);
        textRect.offsetMax = new Vector2(-10, 0);

        Text text = textObj.AddComponent<Text>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 12;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleLeft;
    }

    /// <summary>
    /// Returns whether dialog is currently visible
    /// </summary>
    public bool IsDialogOpen
    {
        get { return dialogVisible; }
    }
}

// ========== Data Classes ==========

[Serializable]
public class VersionInfo
{
    public int version;
    public string created_at;
}

[Serializable]
public class VersionsResponse
{
    public bool success;
    public VersionInfo[] versions;
    public string error;
}
