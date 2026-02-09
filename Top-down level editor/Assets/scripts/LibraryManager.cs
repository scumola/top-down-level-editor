using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

/// <summary>
/// Manages image libraries with lazy loading support
/// Coordinates between ProjectTracker (persistence) and ImageLibraryLoader (loading)
/// </summary>
public class LibraryManager : MonoBehaviour
{
    private static LibraryManager instance;
    public static LibraryManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<LibraryManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("LibraryManager");
                    instance = go.AddComponent<LibraryManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return instance;
        }
    }

    [Header("References")]
    [Tooltip("Reference to ImageBrowserUI")]
    public ImageBrowserUI_New imageBrowserUI;

    // Loaded libraries (manifest loaded, textures lazy-loaded)
    private List<LoadedLibrary> loadedLibraries = new List<LoadedLibrary>();

    // Track loading progress
    private Dictionary<string, LibraryLoadProgress> loadingProgress = new Dictionary<string, LibraryLoadProgress>();

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        // Find ImageBrowserUI if not assigned
        if (imageBrowserUI == null)
        {
            imageBrowserUI = FindObjectOfType<ImageBrowserUI_New>();
        }

        // Auto-load libraries on startup
        StartCoroutine(AutoLoadLibraries());
    }

    /// <summary>
    /// Auto-loads library manifests from ProjectTracker on startup
    /// </summary>
    IEnumerator AutoLoadLibraries()
    {
        // Wait one frame for ProjectTracker to initialize
        yield return null;

        // Load default library first
        string defaultUrl = ProjectTracker.Instance.GetDefaultLibraryUrl();
        if (!string.IsNullOrEmpty(defaultUrl))
        {
            Debug.Log($"[LibraryManager] Auto-loading default library: {defaultUrl}");
            yield return StartCoroutine(LoadLibraryManifest(defaultUrl));
        }

        // Load other remembered libraries
        List<LibraryMetadata> libraries = ProjectTracker.Instance.GetAllLibraries();
        foreach (LibraryMetadata libMeta in libraries)
        {
            // Skip if already loaded (default library)
            if (IsLibraryLoaded(libMeta.url))
            {
                continue;
            }

            Debug.Log($"[LibraryManager] Auto-loading library: {libMeta.title} ({libMeta.url})");
            yield return StartCoroutine(LoadLibraryManifest(libMeta.url));
        }

        Debug.Log($"[LibraryManager] Auto-load complete: {loadedLibraries.Count} libraries loaded");
    }

    /// <summary>
    /// Loads a library manifest (JSON) without loading textures
    /// </summary>
    /// <param name="url">URL of the library manifest JSON</param>
    /// <param name="forceReload">If true, removes existing library and reloads fresh from URL</param>
    /// <param name="onComplete">Optional callback (success, message)</param>
    public IEnumerator LoadLibraryManifest(string url, bool forceReload = false, Action<bool, string> onComplete = null)
    {
        if (string.IsNullOrEmpty(url))
        {
            Debug.LogError("[LibraryManager] Cannot load library with empty URL");
            onComplete?.Invoke(false, "URL is empty");
            yield break;
        }

        // If force reload, remove existing library first
        if (forceReload && IsLibraryLoaded(url))
        {
            Debug.Log($"[LibraryManager] Force reloading library, removing cached version: {url}");
            RemoveLibrary(url);
        }

        // Check if already loaded (after potential force removal)
        if (IsLibraryLoaded(url))
        {
            Debug.LogWarning($"[LibraryManager] Library already loaded: {url}");
            onComplete?.Invoke(true, "Library already loaded");
            yield break;
        }

        Debug.Log($"[LibraryManager] Loading library manifest: {url}");
        Debug.Log($"[LibraryManager] FULL URL: '{url}' (length: {url.Length})");

        // Download and parse manifest
        ImageLibrary library = null;
        bool success = false;

        using (UnityEngine.Networking.UnityWebRequest request = UnityEngine.Networking.UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                try
                {
                    string json = request.downloadHandler.text;
                    library = JsonUtility.FromJson<ImageLibrary>(json);

                    if (library != null && library.images != null)
                    {
                        // Validate and fix image data, propagate library-level settings
                        foreach (LibraryImage image in library.images)
                        {
                            if (image.defaultScale <= 0f)
                            {
                                Debug.LogWarning($"[LibraryManager] Image '{image.name}' has invalid defaultScale, setting to 1.0");
                                image.defaultScale = 1.0f;
                            }

                            // Copy library's usePositionSorting to each image
                            image.usePositionSorting = library.usePositionSorting;
                        }

                        success = true;
                        Debug.Log($"[LibraryManager] Loaded library: {library.title} ({library.images.Count} images) - Position sorting: {library.usePositionSorting}");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[LibraryManager] Failed to parse library JSON: {e.Message}");
                }
            }
            else
            {
                Debug.LogError($"[LibraryManager] Failed to download library manifest: {request.error}");
                Debug.LogError($"[LibraryManager] Request URL was: {request.url}");
                Debug.LogError($"[LibraryManager] Response Code: {request.responseCode}");
            }
        }

        if (success && library != null)
        {
            // Create LoadedLibrary (textures not loaded yet)
            LoadedLibrary loaded = new LoadedLibrary
            {
                url = url,
                library = library,
                texturesLoaded = false
            };

            loadedLibraries.Add(loaded);

            // Add to ProjectTracker for persistence
            ProjectTracker.Instance.AddLibrary(url, library.title);

            // Initialize loading progress
            loadingProgress[url] = new LibraryLoadProgress
            {
                totalImages = library.images.Count,
                loadedImages = 0,
                isLoading = false
            };

            // Notify success
            onComplete?.Invoke(true, $"Library '{library.title}' loaded successfully");
        }
        else
        {
            // Notify failure
            onComplete?.Invoke(false, "Failed to load library");
        }
    }

    /// <summary>
    /// Loads textures for a specific library (called when folder expanded)
    /// </summary>
    public void LoadLibraryTextures(string url, Action<int, int> progressCallback = null)
    {
        LoadedLibrary loaded = GetLoadedLibrary(url);

        if (loaded == null)
        {
            Debug.LogError($"[LibraryManager] Library not found: {url}");
            return;
        }

        if (loaded.texturesLoaded)
        {
            Debug.Log($"[LibraryManager] Textures already loaded for: {loaded.library.title}");
            return;
        }

        if (loadingProgress.ContainsKey(url) && loadingProgress[url].isLoading)
        {
            Debug.LogWarning($"[LibraryManager] Textures already loading for: {loaded.library.title}");
            return;
        }

        Debug.Log($"[LibraryManager] Loading textures for: {loaded.library.title}");
        StartCoroutine(LoadTexturesCoroutine(loaded, progressCallback));
    }

    /// <summary>
    /// Coroutine to load all textures for a library
    /// </summary>
    IEnumerator LoadTexturesCoroutine(LoadedLibrary loaded, Action<int, int> progressCallback)
    {
        loadingProgress[loaded.url].isLoading = true;

        int total = loaded.library.images.Count;
        int loadedCount = 0;

        foreach (LibraryImage image in loaded.library.images)
        {
            // Use TextureCache to download texture
            bool textureLoaded = false;
            Texture2D loadedTexture = null;

            TextureCache.Instance.GetTexture(image.url, (texture) =>
            {
                loadedTexture = texture;
                textureLoaded = true;
            });

            // Wait for texture to load
            while (!textureLoaded)
            {
                yield return null;
            }

            if (loadedTexture != null)
            {
                image.texture = loadedTexture;
                loadedCount++;

                // Update progress
                loadingProgress[loaded.url].loadedImages = loadedCount;
                progressCallback?.Invoke(loadedCount, total);

                Debug.Log($"[LibraryManager] Loaded texture {loadedCount}/{total}: {image.name}");
            }
            else
            {
                Debug.LogError($"[LibraryManager] Failed to load texture: {image.name} from {image.url}");
            }
        }

        loaded.texturesLoaded = true;
        loadingProgress[loaded.url].isLoading = false;

        Debug.Log($"[LibraryManager] Finished loading textures for: {loaded.library.title} ({loadedCount}/{total} successful)");
    }

    /// <summary>
    /// Gets loading progress for a library
    /// </summary>
    public LibraryLoadProgress GetLoadProgress(string url)
    {
        if (loadingProgress.ContainsKey(url))
        {
            return loadingProgress[url];
        }

        return null;
    }

    /// <summary>
    /// Checks if a library is loaded
    /// </summary>
    public bool IsLibraryLoaded(string url)
    {
        return loadedLibraries.Exists(l => l.url == url);
    }

    /// <summary>
    /// Gets a loaded library by URL
    /// </summary>
    public LoadedLibrary GetLoadedLibrary(string url)
    {
        return loadedLibraries.Find(l => l.url == url);
    }

    /// <summary>
    /// Gets all loaded libraries
    /// </summary>
    public List<LoadedLibrary> GetAllLibraries()
    {
        return new List<LoadedLibrary>(loadedLibraries);
    }

    /// <summary>
    /// Removes a library (from memory and ProjectTracker)
    /// </summary>
    public bool RemoveLibrary(string url)
    {
        LoadedLibrary loaded = GetLoadedLibrary(url);

        if (loaded != null)
        {
            loadedLibraries.Remove(loaded);
            loadingProgress.Remove(url);
            ProjectTracker.Instance.RemoveLibrary(url);

            Debug.Log($"[LibraryManager] Removed library: {loaded.library.title}");
            return true;
        }

        return false;
    }

    /// <summary>
    /// Clears all loaded libraries (for debugging)
    /// </summary>
    public void ClearAllLibraries()
    {
        loadedLibraries.Clear();
        loadingProgress.Clear();
        Debug.Log("[LibraryManager] Cleared all libraries");
    }
}

/// <summary>
/// Represents a loaded library (manifest loaded, textures may or may not be loaded)
/// </summary>
[Serializable]
public class LoadedLibrary
{
    public string url;
    public ImageLibrary library;
    public bool texturesLoaded;
}

/// <summary>
/// Tracks loading progress for a library's textures
/// </summary>
public class LibraryLoadProgress
{
    public int totalImages;
    public int loadedImages;
    public bool isLoading;

    public float GetProgress()
    {
        if (totalImages == 0) return 1f;
        return (float)loadedImages / totalImages;
    }

    public string GetProgressString()
    {
        if (isLoading)
        {
            return $"Loading... {loadedImages}/{totalImages}";
        }
        else if (loadedImages == totalImages)
        {
            return $"{totalImages} items";
        }
        else
        {
            return $"{loadedImages}/{totalImages} loaded";
        }
    }
}
