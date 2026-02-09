using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Handles loading textures for image libraries
/// Supports loading from URLs and local file paths
/// </summary>
public class ImageLibraryLoader : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to the ImageBrowserUI_New")]
    public ImageBrowserUI_New imageBrowserUI;

    [Tooltip("Reference to LibraryManager")]
    public LibraryManager libraryManager;

    [Header("Test Settings")]
    [Tooltip("Test library JSON file to load on start")]
    public TextAsset testLibraryJson;

    [Tooltip("Local texture files for testing (assigns to test library)")]
    public List<Texture2D> testTextures = new List<Texture2D>();

    void Start()
    {
        // Find LibraryManager if not assigned
        if (libraryManager == null)
        {
            libraryManager = LibraryManager.Instance;
        }

        // LibraryManager now handles auto-loading default library
        // No need for manual loading here

        // Load test library if provided (for development only)
        if (testLibraryJson != null)
        {
            Debug.Log("Loading test library from JSON file (development mode)");
            LoadLibraryFromJson(testLibraryJson.text, "file://testlibrary.json");
        }

        // Create a simple test library with manual textures if available
        if (testTextures.Count > 0)
        {
            CreateTestLibraryFromTextures();
        }
    }

    // U key functionality removed - libraries are auto-loaded by LibraryManager
    // and managed through StartupDialog UI

    /// <summary>
    /// Load a library from JSON and register with LibraryManager
    /// NOTE: This is now a legacy method for testing. Use LibraryManager.LoadLibraryManifest() instead.
    /// </summary>
    public void LoadLibraryFromJson(string json, string url)
    {
        ImageLibrary library = ImageLibrary.FromJson(json);
        if (library == null)
        {
            Debug.LogError("Failed to load library from JSON");
            return;
        }

        // Validate and fix defaultScale for all images, and propagate library-level settings
        foreach (LibraryImage image in library.images)
        {
            if (image.defaultScale <= 0f)
            {
                Debug.LogWarning($"Image '{image.name}' has invalid defaultScale {image.defaultScale}, setting to 1.0");
                image.defaultScale = 1.0f;
            }

            // Copy library's usePositionSorting to each image if not already set
            // (allows per-image override in JSON, but defaults to library setting)
            image.usePositionSorting = library.usePositionSorting;
        }

        // Add to legacy browser UI (for backward compatibility)
        if (imageBrowserUI != null)
        {
            imageBrowserUI.AddLibrary(library);
            Debug.Log($"Library '{library.title}' loaded (legacy mode) with {library.images.Count} images");
        }
    }

    /// <summary>
    /// Load a library from a URL
    /// NOTE: This is now a legacy method. Use LibraryManager for new code.
    /// </summary>
    public void LoadLibraryFromUrl(string url, Action<bool, string> onComplete = null)
    {
        if (libraryManager != null)
        {
            Debug.Log($"Loading library from URL via LibraryManager (force reload): {url}");
            StartCoroutine(libraryManager.LoadLibraryManifest(url, forceReload: true, onComplete));
        }
        else
        {
            Debug.LogWarning("LibraryManager not found, using legacy loading");
            StartCoroutine(LoadLibraryFromUrlCoroutine(url, onComplete));
        }
    }

    /// <summary>
    /// Coroutine to load library JSON from URL (legacy)
    /// </summary>
    IEnumerator LoadLibraryFromUrlCoroutine(string url, Action<bool, string> onComplete = null)
    {
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                LoadLibraryFromJson(request.downloadHandler.text, url);
                onComplete?.Invoke(true, "Library loaded successfully");
            }
            else
            {
                Debug.LogError("Failed to load library from URL: " + request.error);
                onComplete?.Invoke(false, $"Failed to load library: {request.error}");
            }
        }
    }

    /// <summary>
    /// Load a single texture from URL or file path (using TextureCache)
    /// </summary>
    IEnumerator LoadTexture(LibraryImage image)
    {
        string url = image.url;

        // Check if it's a web URL or local file
        if (url.StartsWith("http://") || url.StartsWith("https://"))
        {
            // Use TextureCache to prevent duplicate downloads
            bool textureLoaded = false;
            Texture2D loadedTexture = null;

            TextureCache.Instance.GetTexture(url, (texture) =>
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
            }
            else
            {
                Debug.LogError($"Failed to download {image.name} from {url}");
            }
        }
        else
        {
            // Try to load from Resources folder
            // Note: In WebGL, local file access is restricted
            // Files must be in Resources folder or loaded differently
            Debug.LogWarning($"Local file loading not fully implemented for WebGL: {url}");

            // For now, you can manually assign textures via Inspector
            // or use Resources.Load if files are in Resources folder

            // Example: if file is in Resources/Images/tree.png
            // string resourcePath = url.Replace(".png", "").Replace(".jpg", "");
            // image.texture = Resources.Load<Texture2D>(resourcePath);
        }
    }

    /// <summary>
    /// Creates a test library from manually assigned textures
    /// This is useful for testing without network access
    /// </summary>
    void CreateTestLibraryFromTextures()
    {
        ImageLibrary testLib = new ImageLibrary(
            "Manual Test Library",
            "Developer",
            "Images manually assigned in Inspector"
        );

        for (int i = 0; i < testTextures.Count; i++)
        {
            if (testTextures[i] != null)
            {
                LibraryImage libImage = new LibraryImage(
                    testTextures[i].name,
                    "local://" + testTextures[i].name,
                    0
                );
                libImage.texture = testTextures[i];
                testLib.images.Add(libImage);
            }
        }

        if (testLib.images.Count > 0 && imageBrowserUI != null)
        {
            imageBrowserUI.AddLibrary(testLib);
            Debug.Log($"Created test library with {testLib.images.Count} images");
        }
    }

    /// <summary>
    /// Helper method to create and load a library from code
    /// Example usage for testing
    /// </summary>
    public void CreateExampleLibrary()
    {
        string exampleJson = @"{
            ""title"": ""Example Library"",
            ""author"": ""Example Author"",
            ""description"": ""An example library"",
            ""images"": [
                {
                    ""name"": ""Tree"",
                    ""url"": ""https://example.com/tree.png"",
                    ""defaultLayer"": 5
                },
                {
                    ""name"": ""Road"",
                    ""url"": ""https://example.com/road.png"",
                    ""defaultLayer"": 0
                }
            ]
        }";

        LoadLibraryFromJson(exampleJson, "example://library.json");
    }
}
