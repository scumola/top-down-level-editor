using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Represents a text label in the map for serialization
/// </summary>
[Serializable]
public class TextLabelData
{
    public string text;
    public float positionX;
    public float positionY;
    public float positionZ;
    public int fontSize;
    public int layerOrder;

    public TextLabelData()
    {
    }

    public TextLabelData(TextLabel label)
    {
        text = label.text;

        Vector3 pos = label.transform.position;
        positionX = pos.x;
        positionY = pos.y;
        positionZ = pos.z;

        fontSize = label.fontSize;
        layerOrder = label.layerOrder;
    }
}

/// <summary>
/// Represents a single placed image in the map for serialization
/// </summary>
[Serializable]
public class PlacedImageData
{
    public string imagePath;        // URL or path to the image
    public float positionX;
    public float positionY;
    public float positionZ;
    public float rotationY;         // Y-axis rotation (around vertical axis)
    public float scaleX;
    public float scaleY;
    public float scaleZ;
    public int layerOrder;
    public int defaultLayer;
    public bool usePositionSorting = false; // Use Z-position for depth sorting (isometric mode)

    public PlacedImageData()
    {
    }

    public PlacedImageData(PlacedImage placedImage)
    {
        imagePath = placedImage.imagePath;

        Vector3 pos = placedImage.transform.position;
        positionX = pos.x;
        positionY = pos.y;
        positionZ = pos.z;

        rotationY = placedImage.transform.rotation.eulerAngles.y;

        Vector3 scale = placedImage.transform.localScale;
        scaleX = scale.x;
        scaleY = scale.y;
        scaleZ = scale.z;

        layerOrder = placedImage.layerOrder;
        defaultLayer = placedImage.defaultLayer;
        usePositionSorting = placedImage.usePositionSorting;
    }
}

/// <summary>
/// Represents the entire map for serialization
/// </summary>
[Serializable]
public class MapData
{
    public string mapName;
    public string mapAuthor;
    public string createdDate;
    public string modifiedDate;
    public List<PlacedImageData> placedImages;
    public List<TextLabelData> textLabels;

    public MapData()
    {
        placedImages = new List<PlacedImageData>();
        textLabels = new List<TextLabelData>();
        createdDate = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        modifiedDate = createdDate;
    }

    public MapData(string name, string author)
    {
        mapName = name;
        mapAuthor = author;
        placedImages = new List<PlacedImageData>();
        textLabels = new List<TextLabelData>();
        createdDate = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        modifiedDate = createdDate;
    }

    /// <summary>
    /// Create MapData from a list of placed images and text labels
    /// </summary>
    public static MapData FromPlacedImages(List<PlacedImage> images, string name, string author, List<TextLabel> labels = null)
    {
        MapData mapData = new MapData(name, author);

        foreach (PlacedImage img in images)
        {
            if (img != null)
            {
                mapData.placedImages.Add(new PlacedImageData(img));
            }
        }

        if (labels != null)
        {
            foreach (TextLabel label in labels)
            {
                if (label != null)
                {
                    mapData.textLabels.Add(new TextLabelData(label));
                }
            }
        }

        return mapData;
    }

    /// <summary>
    /// Convert to JSON string
    /// </summary>
    public string ToJson()
    {
        modifiedDate = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        return JsonUtility.ToJson(this, true);
    }

    /// <summary>
    /// Create MapData from JSON string
    /// </summary>
    public static MapData FromJson(string json)
    {
        try
        {
            return JsonUtility.FromJson<MapData>(json);
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to parse map JSON: " + e.Message);
            return null;
        }
    }
}
