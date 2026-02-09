using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages dynamic tiling of grid planes for unlimited map size
/// Creates/destroys tiles based on camera position and zoom level
/// Works like Google Maps - tiles appear as you pan and zoom
/// </summary>
public class DynamicGridTiler : MonoBehaviour
{
    [Header("Tile Settings")]
    [Tooltip("Size of each tile in world units")]
    public float tileSize = 100f;

    [Tooltip("How many tiles to render in each direction from camera (radius)")]
    public int tileRadius = 3;

    [Tooltip("Y position offset for tiles")]
    public float yOffset = 0f;

    [Header("Update Settings")]
    [Tooltip("How often to check for tile updates (in seconds)")]
    public float updateInterval = 0.5f;

    [Tooltip("The camera to track")]
    public Camera targetCamera;

    [Header("Tile Generation")]
    [Tooltip("Delegate for creating tile content (material, mesh, etc)")]
    public System.Action<GameObject, Vector2Int> onTileCreated;

    // Tracking
    private Dictionary<Vector2Int, GameObject> activeTiles = new Dictionary<Vector2Int, GameObject>();
    private Vector2Int lastCameraTilePos = Vector2Int.zero;
    private float nextUpdateTime = 0f;
    private Transform tilesContainer;

    void Start()
    {
        // Find camera if not assigned
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        // Create container for all tiles
        tilesContainer = new GameObject("GridTiles").transform;
        tilesContainer.SetParent(transform);
        tilesContainer.localPosition = Vector3.zero;

        // Initial tile generation
        UpdateTiles();
    }

    void Update()
    {
        // Check for updates at intervals
        if (Time.time >= nextUpdateTime)
        {
            nextUpdateTime = Time.time + updateInterval;
            UpdateTiles();
        }
    }

    /// <summary>
    /// Updates tiles based on current camera position
    /// </summary>
    void UpdateTiles()
    {
        if (targetCamera == null) return;

        // Get camera position in tile coordinates
        Vector3 camPos = targetCamera.transform.position;
        Vector2Int currentTilePos = new Vector2Int(
            Mathf.FloorToInt(camPos.x / tileSize),
            Mathf.FloorToInt(camPos.z / tileSize)
        );

        // Only update if camera moved to a different tile
        if (currentTilePos == lastCameraTilePos && activeTiles.Count > 0)
            return;

        lastCameraTilePos = currentTilePos;

        // Calculate which tiles should exist
        HashSet<Vector2Int> requiredTiles = new HashSet<Vector2Int>();
        for (int x = -tileRadius; x <= tileRadius; x++)
        {
            for (int z = -tileRadius; z <= tileRadius; z++)
            {
                Vector2Int tileCoord = new Vector2Int(
                    currentTilePos.x + x,
                    currentTilePos.y + z
                );
                requiredTiles.Add(tileCoord);
            }
        }

        // Remove tiles that are too far away
        List<Vector2Int> tilesToRemove = new List<Vector2Int>();
        foreach (var kvp in activeTiles)
        {
            if (!requiredTiles.Contains(kvp.Key))
            {
                tilesToRemove.Add(kvp.Key);
            }
        }

        foreach (var tileCoord in tilesToRemove)
        {
            if (activeTiles.TryGetValue(tileCoord, out GameObject tile))
            {
                Destroy(tile);
                activeTiles.Remove(tileCoord);
            }
        }

        // Create new tiles that don't exist yet
        foreach (var tileCoord in requiredTiles)
        {
            if (!activeTiles.ContainsKey(tileCoord))
            {
                CreateTile(tileCoord);
            }
        }
    }

    /// <summary>
    /// Creates a single tile at the given tile coordinates
    /// </summary>
    void CreateTile(Vector2Int tileCoord)
    {
        // Calculate world position for this tile
        Vector3 worldPos = new Vector3(
            tileCoord.x * tileSize + tileSize / 2f,
            yOffset,
            tileCoord.y * tileSize + tileSize / 2f
        );

        // Create tile GameObject
        GameObject tile = new GameObject($"Tile_{tileCoord.x}_{tileCoord.y}");
        tile.transform.SetParent(tilesContainer);
        tile.transform.position = worldPos;
        tile.transform.rotation = Quaternion.identity;
        tile.transform.localScale = Vector3.one;

        // Add required components
        tile.AddComponent<MeshFilter>();
        tile.AddComponent<MeshRenderer>();

        // Create the tile mesh (a simple quad)
        CreateTileMesh(tile);

        // Call delegate to let the parent configure the tile (material, etc)
        if (onTileCreated != null)
        {
            onTileCreated(tile, tileCoord);
        }

        // Add to active tiles
        activeTiles[tileCoord] = tile;
    }

    /// <summary>
    /// Creates a quad mesh for a tile
    /// </summary>
    void CreateTileMesh(GameObject tile)
    {
        MeshFilter meshFilter = tile.GetComponent<MeshFilter>();
        if (meshFilter == null) return;

        Mesh mesh = new Mesh();
        mesh.name = "TileMesh";

        float halfSize = tileSize / 2f;

        // Vertices (local to tile, centered at origin)
        Vector3[] vertices = new Vector3[]
        {
            new Vector3(-halfSize, 0, -halfSize),
            new Vector3(halfSize, 0, -halfSize),
            new Vector3(halfSize, 0, halfSize),
            new Vector3(-halfSize, 0, halfSize)
        };

        // UVs (for texture mapping)
        Vector2[] uvs = new Vector2[]
        {
            new Vector2(0, 0),
            new Vector2(tileSize, 0),
            new Vector2(tileSize, tileSize),
            new Vector2(0, tileSize)
        };

        // Triangles (two triangles for quad, double-sided)
        int[] triangles = new int[]
        {
            0, 2, 1,
            0, 3, 2,
            // Back face
            0, 1, 2,
            0, 2, 3
        };

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        meshFilter.mesh = mesh;
    }

    /// <summary>
    /// Forces an immediate update of tiles (useful after teleporting camera)
    /// </summary>
    public void ForceUpdate()
    {
        lastCameraTilePos = new Vector2Int(int.MaxValue, int.MaxValue); // Force update
        UpdateTiles();
    }

    /// <summary>
    /// Clears all tiles
    /// </summary>
    public void ClearAllTiles()
    {
        foreach (var kvp in activeTiles)
        {
            if (kvp.Value != null)
            {
                Destroy(kvp.Value);
            }
        }
        activeTiles.Clear();
    }

    void OnDestroy()
    {
        ClearAllTiles();
    }
}
