using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System;

/// <summary>
/// Manages all server communication for map storage and retrieval
/// Handles create, save, load, and versions endpoints
/// </summary>
public class ServerManager : MonoBehaviour
{
    [Header("Server Configuration")]
    [Tooltip("Base URL of the PHP server")]
    public string serverUrl = "http://localhost:8000";

    [Header("References")]
    [Tooltip("Reference to MapManager for loading/saving")]
    public MapManager mapManager;

    [Tooltip("Reference to MapIdManager for storing IDs")]
    public MapIdManager mapIdManager;

    [Tooltip("Reference to SaveMapDialog")]
    public SaveMapDialog saveMapDialog;

    [Tooltip("Reference to LoadMapDialog")]
    public LoadMapDialog loadMapDialog;

    [Header("Hotkeys")]
    [Tooltip("Save map to server (Ctrl+Alt+S)")]
    public KeyCode saveMapKey = KeyCode.S;

    [Tooltip("Load map from server (Ctrl+Alt+L)")]
    public KeyCode loadMapKey = KeyCode.L;

    [Tooltip("Use Alt instead of Shift (to avoid Firefox Ctrl+Shift+S conflict)")]
    public bool useAltModifier = true;

    // Callbacks for async operations
    public Action<string, string> OnMapCreated; // (editorId, playerId)
    public Action<int> OnMapSaved; // (version)
    public Action<MapData, string> OnMapLoaded; // (mapData, mode)
    public Action<string> OnError; // (errorMessage)

    private EditorModeManager editorModeManager;
    private bool isFirstSave = false; // Track if this is a first-time save

    void Start()
    {
        // Find references if not assigned
        if (mapManager == null)
        {
            mapManager = FindObjectOfType<MapManager>();
        }

        if (mapIdManager == null)
        {
            mapIdManager = FindObjectOfType<MapIdManager>();
        }

        if (saveMapDialog == null)
        {
            saveMapDialog = FindObjectOfType<SaveMapDialog>();
        }

        if (loadMapDialog == null)
        {
            loadMapDialog = FindObjectOfType<LoadMapDialog>();
        }

        editorModeManager = FindObjectOfType<EditorModeManager>();
    }

    void Update()
    {
        // Only allow server operations in Editor mode
        if (editorModeManager != null && !editorModeManager.isEditorMode)
        {
            return;
        }

        bool ctrlPressed = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        bool altPressed = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);

        // Ctrl+Alt+S: Show save dialog
        if (ctrlPressed && Input.GetKeyDown(saveMapKey))
        {
            if (!useAltModifier || altPressed)
            {
                if (saveMapDialog != null)
                {
                    Debug.Log("Hotkey: Opening save dialog...");
                    saveMapDialog.ShowDialog();
                }
                else
                {
                    Debug.LogWarning("SaveMapDialog not found!");
                }
            }
        }

        // Ctrl+Alt+L: Show load dialog
        if (ctrlPressed && Input.GetKeyDown(loadMapKey))
        {
            if (!useAltModifier || altPressed)
            {
                if (loadMapDialog != null)
                {
                    // Only show dialog if it's not already open
                    if (!loadMapDialog.IsDialogOpen)
                    {
                        Debug.Log("Hotkey: Opening load dialog...");
                        loadMapDialog.ShowDialog();
                    }
                }
                else
                {
                    Debug.LogWarning("LoadMapDialog not found!");
                }
            }
        }
    }

    /// <summary>
    /// Creates a new map on the server
    /// </summary>
    public void CreateNewMap()
    {
        StartCoroutine(CreateMapCoroutine());
    }

    /// <summary>
    /// Saves the current map to the server
    /// </summary>
    public void SaveCurrentMap()
    {
        if (mapIdManager == null)
        {
            Debug.LogError("MapIdManager not found!");
            OnError?.Invoke("MapIdManager not found");
            return;
        }

        string editorId = mapIdManager.editorId;
        string playerId = mapIdManager.playerId;

        if (string.IsNullOrEmpty(editorId) || string.IsNullOrEmpty(playerId))
        {
            Debug.Log("No map IDs set - creating new map first, then saving...");

            // Mark this as a first save
            isFirstSave = true;

            // Subscribe to OnMapCreated to trigger save after IDs are created
            System.Action<string, string> saveAfterCreate = null;
            saveAfterCreate = (newEditorId, newPlayerId) =>
            {
                // Unsubscribe immediately
                OnMapCreated -= saveAfterCreate;

                // Now save with the new IDs
                Debug.Log("IDs created, now saving map...");
                SaveCurrentMap();
            };

            OnMapCreated += saveAfterCreate;
            CreateNewMap();
            return;
        }

        // Get current map data from MapManager
        if (mapManager == null)
        {
            Debug.LogError("MapManager not found!");
            OnError?.Invoke("MapManager not found");
            return;
        }

        MapData mapData = mapManager.GetMapData();
        StartCoroutine(SaveMapCoroutine(editorId, playerId, mapData));
    }

    /// <summary>
    /// Loads a map from the server using the given ID (latest version)
    /// </summary>
    public void LoadMap(string mapId)
    {
        StartCoroutine(LoadMapCoroutine(mapId, -1));
    }

    /// <summary>
    /// Loads a specific version of a map from the server
    /// </summary>
    public void LoadMap(string mapId, int version)
    {
        StartCoroutine(LoadMapCoroutine(mapId, version));
    }

    /// <summary>
    /// Soft-deletes a map from the server
    /// Requires both editor_id and player_id for security
    /// </summary>
    public void DeleteMap(string editorId, string playerId, Action<bool> onComplete = null)
    {
        StartCoroutine(DeleteMapCoroutine(editorId, playerId, onComplete));
    }

    /// <summary>
    /// Gets list of versions for a map
    /// </summary>
    public void GetVersions(string mapId)
    {
        StartCoroutine(GetVersionsCoroutine(mapId));
    }

    // ========== Coroutines ==========

    IEnumerator CreateMapCoroutine()
    {
        string url = $"{serverUrl}/create.php";

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(url, ""))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Create map failed: {request.error}");
                OnError?.Invoke(request.error);
                yield break;
            }

            // Parse response
            string json = request.downloadHandler.text;
            CreateMapResponse response = JsonUtility.FromJson<CreateMapResponse>(json);

            if (response.success)
            {
                Debug.Log($"Map created! Editor ID: {response.editor_id}, Player ID: {response.player_id}");

                // Show toast notification
                ToastNotification.Show("New map created successfully");

                // Store IDs in MapIdManager
                if (mapIdManager != null)
                {
                    mapIdManager.SetMapIds(response.editor_id, response.player_id);
                }

                // Unlock mode toggle (creating new map gives Editor access)
                if (editorModeManager != null)
                {
                    editorModeManager.UnlockMode();
                }

                OnMapCreated?.Invoke(response.editor_id, response.player_id);
            }
            else
            {
                Debug.LogError($"Create map failed: {response.error}");
                OnError?.Invoke(response.error);
            }
        }
    }

    IEnumerator SaveMapCoroutine(string editorId, string playerId, MapData mapData)
    {
        string url = $"{serverUrl}/save.php";

        // Create request payload
        SaveMapRequest saveRequest = new SaveMapRequest
        {
            editor_id = editorId,
            player_id = playerId,
            map_data = mapData
        };

        string json = JsonUtility.ToJson(saveRequest);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Save map failed: {request.error}");
                OnError?.Invoke(request.error);
                yield break;
            }

            // Parse response
            string responseJson = request.downloadHandler.text;
            SaveMapResponse response = JsonUtility.FromJson<SaveMapResponse>(responseJson);

            if (response.success)
            {
                Debug.Log($"Map saved successfully! Version: {response.version}");
                OnMapSaved?.Invoke(response.version);

                // Show toast notification
                ToastNotification.Show($"Map saved successfully (v{response.version})");

                // Add or update map in ProjectTracker
                ProjectTracker.Instance.AddOrUpdateMap(editorId, playerId, mapData.mapName);
                Debug.Log($"[ServerManager] Added/updated map in ProjectTracker: {mapData.mapName}");

                // Reset first save flag (warning dialog removed - users can access IDs via Ctrl+I or Project Manager)
                if (isFirstSave)
                {
                    isFirstSave = false;
                    Debug.Log("First save complete - IDs stored and available via Ctrl+I");
                }
            }
            else
            {
                Debug.LogError($"Save map failed: {response.error}");
                OnError?.Invoke(response.error);
            }
        }
    }

    IEnumerator LoadMapCoroutine(string mapId, int version = -1)
    {
        string url = $"{serverUrl}/load.php?id={UnityWebRequest.EscapeURL(mapId)}";

        // Add version parameter if specified
        if (version > 0)
        {
            url += $"&version={version}";
        }

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Load map failed: {request.error}");
                OnError?.Invoke(request.error);
                yield break;
            }

            // Parse response
            string json = request.downloadHandler.text;
            LoadMapResponse response = JsonUtility.FromJson<LoadMapResponse>(json);

            if (response.success)
            {
                Debug.Log($"Map loaded! Mode: {response.mode}, Version: {response.version}");

                // Show toast notification
                string versionText = version > 0 ? $" (v{version})" : "";
                ToastNotification.Show($"Map loaded successfully{versionText}");

                // If editor mode, store IDs and unlock mode toggle
                if (response.mode == "editor" && mapIdManager != null)
                {
                    mapIdManager.SetMapIds(response.editor_id, response.player_id);

                    // Add or update map in ProjectTracker
                    ProjectTracker.Instance.AddOrUpdateMap(response.editor_id, response.player_id, response.map_data.mapName);
                    Debug.Log($"[ServerManager] Added/updated map in ProjectTracker (editor mode): {response.map_data.mapName}");

                    // Unlock mode toggle (allow Tab to switch modes)
                    if (editorModeManager != null)
                    {
                        editorModeManager.UnlockMode();
                    }
                }

                // If player mode, lock to read-only (prevent Tab from switching to Editor)
                if (response.mode == "player")
                {
                    // Update map title in ProjectTracker even in player mode
                    // We need to find the map by player ID and update its title
                    List<MapMetadata> allMaps = ProjectTracker.Instance.GetAllMaps();
                    MapMetadata foundMap = allMaps.Find(m => m.playerId == mapId);
                    if (foundMap != null)
                    {
                        ProjectTracker.Instance.AddOrUpdateMap(foundMap.editorId, foundMap.playerId, response.map_data.mapName);
                        Debug.Log($"[ServerManager] Updated map title in ProjectTracker (player mode): {response.map_data.mapName}");
                    }

                    if (editorModeManager != null)
                    {
                        Debug.Log("Player ID detected - locking to read-only Player Mode");
                        editorModeManager.LockToPlayerMode();
                        Debug.Log($"After lock: isModeLocked={editorModeManager.isModeLocked}, isEditorMode={editorModeManager.isEditorMode}");
                    }
                    else
                    {
                        Debug.LogError("EditorModeManager is NULL! Cannot lock mode!");
                    }
                }

                // Load map into MapManager
                if (mapManager != null)
                {
                    mapManager.LoadMapData(response.map_data);
                }

                OnMapLoaded?.Invoke(response.map_data, response.mode);
            }
            else
            {
                Debug.LogError($"Load map failed: {response.error}");
                OnError?.Invoke(response.error);
            }
        }
    }

    IEnumerator GetVersionsCoroutine(string mapId)
    {
        string url = $"{serverUrl}/versions.php?id={UnityWebRequest.EscapeURL(mapId)}";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Get versions failed: {request.error}");
                OnError?.Invoke(request.error);
                yield break;
            }

            // Parse response
            string json = request.downloadHandler.text;
            Debug.Log($"Versions: {json}");
            // TODO: Handle versions list if needed
        }
    }

    IEnumerator DeleteMapCoroutine(string editorId, string playerId, Action<bool> onComplete)
    {
        string url = $"{serverUrl}/delete.php";

        // Create request payload
        DeleteMapRequest deleteRequest = new DeleteMapRequest
        {
            editor_id = editorId,
            player_id = playerId
        };

        string json = JsonUtility.ToJson(deleteRequest);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Delete map failed: {request.error}");
                OnError?.Invoke(request.error);
                onComplete?.Invoke(false);
                yield break;
            }

            // Parse response
            string responseJson = request.downloadHandler.text;
            DeleteMapResponse response = JsonUtility.FromJson<DeleteMapResponse>(responseJson);

            if (response.success)
            {
                Debug.Log($"Map deleted successfully! Editor ID: {editorId}");
                ToastNotification.Show("Map deleted successfully");
                onComplete?.Invoke(true);
            }
            else
            {
                Debug.LogError($"Delete map failed: {response.error}");
                OnError?.Invoke(response.error);
                onComplete?.Invoke(false);
            }
        }
    }
}

// ========== Data Classes ==========

[Serializable]
public class CreateMapResponse
{
    public bool success;
    public string editor_id;
    public string player_id;
    public string editor_url;
    public string player_url;
    public string error;
}

[Serializable]
public class SaveMapRequest
{
    public string editor_id;
    public string player_id;
    public MapData map_data;
}

[Serializable]
public class SaveMapResponse
{
    public bool success;
    public int version;
    public string message;
    public string error;
}

[Serializable]
public class LoadMapResponse
{
    public bool success;
    public string mode;
    public int version;
    public MapData map_data;
    public string editor_id;
    public string player_id;
    public string error;
}

[Serializable]
public class DeleteMapRequest
{
    public string editor_id;
    public string player_id;
}

[Serializable]
public class DeleteMapResponse
{
    public bool success;
    public string message;
    public string error;
}
