using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// Manages saving and loading of maps
/// Handles JSON serialization and file I/O
/// </summary>
public class MapManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Reference to ImageManager")]
    public ImageManager imageManager;

    [Tooltip("Reference to TextLabelManager")]
    public TextLabelManager textLabelManager;

    [Tooltip("Reference to ImageLibraryLoader for texture lookup")]
    public ImageLibraryLoader libraryLoader;

    [Header("Map Settings")]
    [Tooltip("Name of the current map")]
    public string mapName = "Untitled Map";

    [Tooltip("Author of the current map")]
    public string mapAuthor = "Anonymous";

    [Header("Controls")]
    [Tooltip("Key to save map")]
    public KeyCode saveKey = KeyCode.S;

    [Tooltip("Key to load map")]
    public KeyCode loadKey = KeyCode.L;

    [Tooltip("Use Ctrl modifier for save/load")]
    public bool requireCtrlModifier = true;

    // Track texture cache for loading
    private Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();

    void Update()
    {
        // Skip save/load hotkeys in Unity Editor Play mode to avoid conflicts
        #if UNITY_EDITOR
        // In editor, save/load will only work in built game, not in Play mode
        // This avoids Ctrl+S conflict with Unity's "Save Scene" command
        return;
        #endif

        // Check for save/load hotkeys (only active in built game)
        bool modifierPressed = !requireCtrlModifier || (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));

        if (modifierPressed && Input.GetKeyDown(saveKey))
        {
            SaveMap();
        }

        if (modifierPressed && Input.GetKeyDown(loadKey))
        {
            LoadMap();
        }
    }

    /// <summary>
    /// Saves the current map to a JSON file
    /// </summary>
    public void SaveMap()
    {
        if (imageManager == null)
        {
            Debug.LogError("ImageManager reference is not set");
            return;
        }

        List<PlacedImage> placedImages = imageManager.GetPlacedImages();
        List<TextLabel> textLabels = textLabelManager != null ? textLabelManager.GetPlacedLabels() : new List<TextLabel>();

        if (placedImages.Count == 0 && textLabels.Count == 0)
        {
            Debug.LogWarning("No images or labels to save");
            return;
        }

        MapData mapData = MapData.FromPlacedImages(placedImages, mapName, mapAuthor, textLabels);
        string json = mapData.ToJson();

        // Save to file
        string path = Path.Combine(Application.persistentDataPath, mapName + ".json");

        try
        {
            File.WriteAllText(path, json);
            Debug.Log($"Map saved to: {path}");
            Debug.Log($"Saved {placedImages.Count} images and {textLabels.Count} text labels");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save map: {e.Message}");
        }
    }

    /// <summary>
    /// Loads a map from a JSON file
    /// </summary>
    public void LoadMap()
    {
        string path = Path.Combine(Application.persistentDataPath, mapName + ".json");

        if (!File.Exists(path))
        {
            Debug.LogError($"Map file not found: {path}");
            return;
        }

        try
        {
            string json = File.ReadAllText(path);
            LoadMapFromJson(json);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to load map: {e.Message}");
        }
    }

    /// <summary>
    /// Loads a map from JSON string
    /// </summary>
    public void LoadMapFromJson(string json)
    {
        MapData mapData = MapData.FromJson(json);

        if (mapData == null)
        {
            Debug.LogError("Failed to parse map data");
            return;
        }

        // Clear existing map
        if (imageManager != null)
        {
            imageManager.ClearAllImages();
        }

        if (textLabelManager != null)
        {
            textLabelManager.ClearAllLabels();
        }

        // Build texture cache from loaded libraries
        BuildTextureCache();

        // Load placed images and text labels
        StartCoroutine(LoadPlacedImages(mapData));
    }

    /// <summary>
    /// Coroutine to load all placed images from map data
    /// </summary>
    IEnumerator LoadPlacedImages(MapData mapData)
    {
        int loadedCount = 0;
        int failedCount = 0;

        foreach (PlacedImageData imageData in mapData.placedImages)
        {
            Texture2D texture = null;

            // Try to get texture from cache
            if (textureCache.ContainsKey(imageData.imagePath))
            {
                texture = textureCache[imageData.imagePath];
            }
            else
            {
                // Try to load from URL if not in cache
                if (imageData.imagePath.StartsWith("http://") || imageData.imagePath.StartsWith("https://"))
                {
                    yield return StartCoroutine(LoadTextureFromUrl(imageData.imagePath, result => texture = result));
                }
                else
                {
                    Debug.LogWarning($"Texture not found in cache: {imageData.imagePath}");
                    failedCount++;
                    continue;
                }
            }

            if (texture != null)
            {
                // Place the image
                Vector3 position = new Vector3(imageData.positionX, imageData.positionY, imageData.positionZ);

                // When loading, use exact saved values (no random variation)
                PlacedImage placedImage = imageManager.PlaceImage(
                    texture,
                    imageData.imagePath,
                    position,
                    imageData.defaultLayer,
                    imageData.scaleX, // Use saved scale
                    false, // No random variation when loading
                    imageData.usePositionSorting // Restore position sorting mode
                );

                if (placedImage != null)
                {
                    // Restore transform
                    placedImage.transform.rotation = Quaternion.Euler(0, imageData.rotationY, 0);
                    placedImage.transform.localScale = new Vector3(imageData.scaleX, imageData.scaleY, imageData.scaleZ);
                    placedImage.layerOrder = imageData.layerOrder;
                    placedImage.UpdateLayerOrder();

                    loadedCount++;
                }
            }
            else
            {
                failedCount++;
            }
        }

        // Load text labels
        int labelCount = 0;
        if (mapData.textLabels != null && textLabelManager != null)
        {
            foreach (TextLabelData labelData in mapData.textLabels)
            {
                Vector3 position = new Vector3(labelData.positionX, labelData.positionY, labelData.positionZ);
                TextLabel label = textLabelManager.PlaceTextLabel(labelData.text, position, labelData.layerOrder);

                if (label != null)
                {
                    label.SetFontSize(labelData.fontSize);
                    labelCount++;
                }
            }
        }

        Debug.Log($"Map '{mapData.mapName}' loaded: {loadedCount} images, {labelCount} labels loaded, {failedCount} failed");
    }

    /// <summary>
    /// Builds a cache of textures from loaded libraries
    /// </summary>
    void BuildTextureCache()
    {
        textureCache.Clear();

        if (libraryLoader == null)
        {
            return;
        }

        // Try to get ImageBrowserUI_New from libraryLoader
        ImageBrowserUI_New browserUI = libraryLoader.imageBrowserUI;

        if (browserUI == null)
        {
            Debug.LogWarning("MapManager: ImageBrowserUI_New not found");
            return;
        }

        foreach (ImageLibrary library in browserUI.libraries)
        {
            foreach (LibraryImage image in library.images)
            {
                if (image.texture != null && !textureCache.ContainsKey(image.url))
                {
                    textureCache[image.url] = image.texture;
                }
            }
        }

        Debug.Log($"Texture cache built with {textureCache.Count} textures");
    }

    /// <summary>
    /// Load a texture from URL (using global TextureCache)
    /// </summary>
    IEnumerator LoadTextureFromUrl(string url, System.Action<Texture2D> callback)
    {
        bool textureLoaded = false;
        Texture2D loadedTexture = null;

        // Use global TextureCache instead of local cache
        TextureCache.Instance.GetTexture(url, (texture) =>
        {
            if (texture != null)
            {
                textureCache[url] = texture; // Also store in local cache for compatibility
            }
            loadedTexture = texture;
            textureLoaded = true;
        });

        // Wait for texture to load
        while (!textureLoaded)
        {
            yield return null;
        }

        callback(loadedTexture);
    }

    /// <summary>
    /// Get the save file path
    /// </summary>
    public string GetSaveFilePath()
    {
        return Path.Combine(Application.persistentDataPath, mapName + ".json");
    }

    // ========== Server Integration Methods ==========

    /// <summary>
    /// Gets current map data for server upload
    /// </summary>
    public MapData GetMapData()
    {
        if (imageManager == null)
        {
            Debug.LogError("ImageManager reference is not set");
            return null;
        }

        List<PlacedImage> placedImages = imageManager.GetPlacedImages();
        List<TextLabel> textLabels = textLabelManager != null ? textLabelManager.GetPlacedLabels() : new List<TextLabel>();

        return MapData.FromPlacedImages(placedImages, mapName, mapAuthor, textLabels);
    }

    /// <summary>
    /// Loads map data from server response
    /// </summary>
    public void LoadMapData(MapData mapData)
    {
        if (mapData == null)
        {
            Debug.LogError("MapData is null");
            return;
        }

        // Update map name and author
        mapName = mapData.mapName;
        mapAuthor = mapData.mapAuthor;

        // Clear existing map
        if (imageManager != null)
        {
            imageManager.ClearAllImages();
        }

        if (textLabelManager != null)
        {
            textLabelManager.ClearAllLabels();
        }

        // Build texture cache from loaded libraries
        BuildTextureCache();

        // Load placed images and text labels
        StartCoroutine(LoadPlacedImages(mapData));

        Debug.Log($"Loading map '{mapName}' from server data");
    }
}
