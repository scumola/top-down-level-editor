using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Represents a single image in a library
/// </summary>
[Serializable]
public class LibraryImage
{
    public string name;
    public string url;
    public string category = ""; // Optional category/folder name
    public int defaultLayer;
    public float defaultScale = 1.0f; // Default scale multiplier
    public bool randomVariation = false; // Apply random rotation and ±10% scale variation when placed
    public bool usePositionSorting = false; // Use Z-position based rendering (inherited from library)

    [NonSerialized]
    public Texture2D texture; // Loaded at runtime

    public LibraryImage(string name, string url, int defaultLayer = 0, float defaultScale = 1.0f, string category = "", bool randomVariation = false, bool usePositionSorting = false)
    {
        this.name = name;
        this.url = url;
        this.defaultLayer = defaultLayer;
        this.defaultScale = defaultScale;
        this.category = category;
        this.randomVariation = randomVariation;
        this.usePositionSorting = usePositionSorting;
    }
}

/// <summary>
/// Represents a library of images with metadata
/// Can be loaded from JSON manifest
/// </summary>
[Serializable]
public class ImageLibrary
{
    public string title;
    public string author;
    public string description;
    public bool usePositionSorting = false; // Enable Z-position based rendering for isometric/angled art
    public List<LibraryImage> images;

    public ImageLibrary()
    {
        images = new List<LibraryImage>();
    }

    public ImageLibrary(string title, string author, string description = "", bool usePositionSorting = false)
    {
        this.title = title;
        this.author = author;
        this.description = description;
        this.usePositionSorting = usePositionSorting;
        images = new List<LibraryImage>();
    }

    /// <summary>
    /// Add an image to the library
    /// </summary>
    public void AddImage(string name, string url, int defaultLayer = 0, float defaultScale = 1.0f, string category = "", bool randomVariation = false, bool usePositionSorting = false)
    {
        images.Add(new LibraryImage(name, url, defaultLayer, defaultScale, category, randomVariation, usePositionSorting));
    }

    /// <summary>
    /// Get all unique categories in this library
    /// </summary>
    public List<string> GetCategories()
    {
        HashSet<string> categorySet = new HashSet<string>();
        foreach (LibraryImage image in images)
        {
            if (!string.IsNullOrEmpty(image.category))
            {
                categorySet.Add(image.category);
            }
        }
        List<string> categories = new List<string>(categorySet);
        categories.Sort();
        return categories;
    }

    /// <summary>
    /// Get images in a specific category
    /// </summary>
    public List<LibraryImage> GetImagesByCategory(string category)
    {
        List<LibraryImage> result = new List<LibraryImage>();
        foreach (LibraryImage image in images)
        {
            if (image.category == category)
            {
                result.Add(image);
            }
        }
        return result;
    }

    /// <summary>
    /// Get images with no category (uncategorized)
    /// </summary>
    public List<LibraryImage> GetUncategorizedImages()
    {
        List<LibraryImage> result = new List<LibraryImage>();
        foreach (LibraryImage image in images)
        {
            if (string.IsNullOrEmpty(image.category))
            {
                result.Add(image);
            }
        }
        return result;
    }

    /// <summary>
    /// Check if this library has categories
    /// </summary>
    public bool HasCategories()
    {
        return GetCategories().Count > 0;
    }

    /// <summary>
    /// Create a library from JSON string
    /// </summary>
    public static ImageLibrary FromJson(string json)
    {
        try
        {
            return JsonUtility.FromJson<ImageLibrary>(json);
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to parse library JSON: " + e.Message);
            return null;
        }
    }

    /// <summary>
    /// Convert library to JSON string
    /// </summary>
    public string ToJson()
    {
        return JsonUtility.ToJson(this, true);
    }
}

/// <summary>
/// Example JSON structure for a library manifest:
/// {
///     "title": "Fantasy Library",
///     "author": "John Doe",
///     "description": "A collection of fantasy map assets",
///     "usePositionSorting": false,
///     "images": [
///         {
///             "name": "Oak Tree",
///             "url": "https://example.com/tree.png",
///             "category": "Trees",
///             "defaultLayer": 5,
///             "defaultScale": 1.2,
///             "randomVariation": true
///         },
///         {
///             "name": "Stone Road",
///             "url": "https://example.com/road.png",
///             "category": "Roads",
///             "defaultLayer": 0,
///             "defaultScale": 1.0
///         },
///         {
///             "name": "House",
///             "url": "https://example.com/house.png",
///             "category": "Buildings",
///             "defaultLayer": 3,
///             "defaultScale": 2.0,
///             "randomVariation": true
///         }
///     ]
/// }
///
/// Notes:
/// - usePositionSorting (library-level, optional, default: false): When true, all images from this
///   library will use Z-position based rendering for proper depth sorting. Use for isometric or
///   angled artwork where objects further back (higher Z) should render behind objects in front
///   (lower Z). Leave false for pure top-down flat artwork.
/// - randomVariation (per-image, optional, default: false): When true, applies random rotation (0-360°)
///   and random scale variation (±10%) when placing the image. When false (default), places
///   the image with exact defaultScale and no rotation. Set to true for natural objects (trees,
///   rocks) that benefit from variation. Leave false or omit for precise placement (roads, walls).
/// - Note: Cloning (C key) always applies random variation regardless of this setting.
/// </summary>
