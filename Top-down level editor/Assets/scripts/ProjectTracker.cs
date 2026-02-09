using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Manages project metadata (maps and libraries) stored in PlayerPrefs
/// Singleton pattern for global access
/// </summary>
public class ProjectTracker : MonoBehaviour
{
    private static ProjectTracker instance;
    public static ProjectTracker Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<ProjectTracker>();
                if (instance == null)
                {
                    GameObject go = new GameObject("ProjectTracker");
                    instance = go.AddComponent<ProjectTracker>();
                    DontDestroyOnLoad(go);
                }
            }
            return instance;
        }
    }

    [Header("Settings")]
    [Tooltip("Default library URL to auto-load on startup (leave empty to skip auto-load)")]
    public string defaultLibraryUrl = "";

    private const string PREFS_KEY = "DndMapEditor_ProjectData";

    private ProjectData projectData;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        LoadProjectData();
    }

    /// <summary>
    /// Loads project data from PlayerPrefs or creates default
    /// </summary>
    void LoadProjectData()
    {
        string json = PlayerPrefs.GetString(PREFS_KEY, "");

        if (string.IsNullOrEmpty(json))
        {
            // First time - create default project data
            projectData = new ProjectData();
            projectData.defaultLibraryUrl = defaultLibraryUrl;
            SaveProjectData();
            Debug.Log("[ProjectTracker] Created new project data");
        }
        else
        {
            try
            {
                projectData = JsonUtility.FromJson<ProjectData>(json);
                Debug.Log($"[ProjectTracker] Loaded project data: {projectData.maps.Count} maps, {projectData.libraries.Count} libraries");
            }
            catch (Exception e)
            {
                Debug.LogError($"[ProjectTracker] Failed to parse project data: {e.Message}. Creating new.");
                projectData = new ProjectData();
                projectData.defaultLibraryUrl = defaultLibraryUrl;
            }
        }
    }

    /// <summary>
    /// Saves project data to PlayerPrefs
    /// </summary>
    void SaveProjectData()
    {
        string json = JsonUtility.ToJson(projectData, true);
        PlayerPrefs.SetString(PREFS_KEY, json);
        PlayerPrefs.Save();
        Debug.Log("[ProjectTracker] Project data saved");
    }

    /// <summary>
    /// Adds or updates a map in the tracker
    /// </summary>
    public void AddOrUpdateMap(string editorId, string playerId, string title)
    {
        if (string.IsNullOrEmpty(editorId))
        {
            Debug.LogError("[ProjectTracker] Cannot add map with empty editorId");
            return;
        }

        // Check if map already exists
        MapMetadata existing = projectData.maps.Find(m => m.editorId == editorId);

        if (existing != null)
        {
            // Update existing
            existing.playerId = playerId;
            existing.title = !string.IsNullOrEmpty(title) ? title : "Untitled Map";
            existing.lastModified = DateTime.UtcNow.ToString("o");
            Debug.Log($"[ProjectTracker] Updated map: {existing.title}");
        }
        else
        {
            // Add new
            MapMetadata newMap = new MapMetadata
            {
                editorId = editorId,
                playerId = playerId,
                title = !string.IsNullOrEmpty(title) ? title : "Untitled Map",
                lastModified = DateTime.UtcNow.ToString("o")
            };
            projectData.maps.Add(newMap);
            Debug.Log($"[ProjectTracker] Added new map: {newMap.title}");
        }

        SaveProjectData();
    }

    /// <summary>
    /// Updates the title of a map
    /// </summary>
    public bool UpdateMapTitle(string editorId, string newTitle)
    {
        MapMetadata map = projectData.maps.Find(m => m.editorId == editorId);

        if (map != null)
        {
            map.title = newTitle;
            map.lastModified = DateTime.UtcNow.ToString("o");
            SaveProjectData();
            Debug.Log($"[ProjectTracker] Updated map title: {newTitle}");
            return true;
        }

        Debug.LogWarning($"[ProjectTracker] Map not found with editorId: {editorId}");
        return false;
    }

    /// <summary>
    /// Gets the title of a map
    /// </summary>
    public string GetMapTitle(string editorId)
    {
        MapMetadata map = projectData.maps.Find(m => m.editorId == editorId);
        return map != null ? map.title : "";
    }

    /// <summary>
    /// Removes a map from the tracker (local only)
    /// </summary>
    public bool RemoveMap(string editorId)
    {
        int removed = projectData.maps.RemoveAll(m => m.editorId == editorId);

        if (removed > 0)
        {
            SaveProjectData();
            Debug.Log($"[ProjectTracker] Removed {removed} map(s)");
            return true;
        }

        Debug.LogWarning($"[ProjectTracker] Map not found with editorId: {editorId}");
        return false;
    }

    /// <summary>
    /// Gets all maps in the tracker
    /// </summary>
    public List<MapMetadata> GetAllMaps()
    {
        // Sort by last modified (newest first)
        projectData.maps.Sort((a, b) =>
        {
            DateTime dateA = DateTime.Parse(a.lastModified);
            DateTime dateB = DateTime.Parse(b.lastModified);
            return dateB.CompareTo(dateA);
        });

        return projectData.maps;
    }

    /// <summary>
    /// Gets a specific map by editor ID
    /// </summary>
    public MapMetadata GetMap(string editorId)
    {
        return projectData.maps.Find(m => m.editorId == editorId);
    }

    /// <summary>
    /// Adds a library to the tracker
    /// </summary>
    public void AddLibrary(string url, string title)
    {
        if (string.IsNullOrEmpty(url))
        {
            Debug.LogError("[ProjectTracker] Cannot add library with empty URL");
            return;
        }

        // Check if library already exists
        LibraryMetadata existing = projectData.libraries.Find(l => l.url == url);

        if (existing != null)
        {
            // Update last used time
            existing.lastUsed = DateTime.UtcNow.ToString("o");
            if (!string.IsNullOrEmpty(title))
            {
                existing.title = title;
            }
            Debug.Log($"[ProjectTracker] Updated library: {existing.title}");
        }
        else
        {
            // Add new
            LibraryMetadata newLibrary = new LibraryMetadata
            {
                url = url,
                title = !string.IsNullOrEmpty(title) ? title : url,
                lastUsed = DateTime.UtcNow.ToString("o")
            };
            projectData.libraries.Add(newLibrary);
            Debug.Log($"[ProjectTracker] Added new library: {newLibrary.title}");
        }

        SaveProjectData();
    }

    /// <summary>
    /// Removes a library from the tracker
    /// </summary>
    public bool RemoveLibrary(string url)
    {
        int removed = projectData.libraries.RemoveAll(l => l.url == url);

        if (removed > 0)
        {
            SaveProjectData();
            Debug.Log($"[ProjectTracker] Removed {removed} library(s)");
            return true;
        }

        Debug.LogWarning($"[ProjectTracker] Library not found with URL: {url}");
        return false;
    }

    /// <summary>
    /// Gets all libraries in the tracker
    /// </summary>
    public List<LibraryMetadata> GetAllLibraries()
    {
        // Sort by last used (most recent first)
        projectData.libraries.Sort((a, b) =>
        {
            DateTime dateA = DateTime.Parse(a.lastUsed);
            DateTime dateB = DateTime.Parse(b.lastUsed);
            return dateB.CompareTo(dateA);
        });

        return projectData.libraries;
    }

    /// <summary>
    /// Gets the default library URL
    /// </summary>
    public string GetDefaultLibraryUrl()
    {
        // Use stored value if available, otherwise use Inspector value
        if (!string.IsNullOrEmpty(projectData.defaultLibraryUrl))
        {
            return projectData.defaultLibraryUrl;
        }
        return defaultLibraryUrl;
    }

    /// <summary>
    /// Exports project data as JSON string
    /// </summary>
    public string ExportSettings()
    {
        string json = JsonUtility.ToJson(projectData, true);
        Debug.Log("[ProjectTracker] Exported project settings");
        return json;
    }

    /// <summary>
    /// Imports project data from JSON string
    /// </summary>
    public bool ImportSettings(string json)
    {
        try
        {
            ProjectData imported = JsonUtility.FromJson<ProjectData>(json);

            if (imported != null)
            {
                projectData = imported;
                SaveProjectData();
                Debug.Log($"[ProjectTracker] Imported project data: {projectData.maps.Count} maps, {projectData.libraries.Count} libraries");
                return true;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[ProjectTracker] Failed to import settings: {e.Message}");
        }

        return false;
    }

    /// <summary>
    /// Clears all project data (for debugging/reset)
    /// </summary>
    public void ClearAllData()
    {
        projectData = new ProjectData();
        projectData.defaultLibraryUrl = defaultLibraryUrl;
        SaveProjectData();
        Debug.Log("[ProjectTracker] Cleared all project data");
    }
}

/// <summary>
/// Project data structure stored in PlayerPrefs
/// </summary>
[Serializable]
public class ProjectData
{
    public List<MapMetadata> maps = new List<MapMetadata>();
    public List<LibraryMetadata> libraries = new List<LibraryMetadata>();
    public string defaultLibraryUrl = "";
}

/// <summary>
/// Metadata for a single map
/// </summary>
[Serializable]
public class MapMetadata
{
    public string editorId;
    public string playerId;
    public string title;
    public string lastModified; // ISO 8601 format
}

/// <summary>
/// Metadata for an image library
/// </summary>
[Serializable]
public class LibraryMetadata
{
    public string url;
    public string title;
    public string lastUsed; // ISO 8601 format
}
