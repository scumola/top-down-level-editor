using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Global texture cache to prevent duplicate downloads
/// Ensures each URL is only downloaded once
/// </summary>
public class TextureCache : MonoBehaviour
{
    // Singleton instance
    private static TextureCache instance;
    public static TextureCache Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("TextureCache");
                instance = go.AddComponent<TextureCache>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    [Header("Cache Statistics")]
    [Tooltip("Number of textures currently cached")]
    public int cachedTextureCount = 0;

    [Tooltip("Number of download requests made")]
    public int totalDownloadRequests = 0;

    [Tooltip("Number of cache hits (avoided downloads)")]
    public int cacheHits = 0;

    // Cache storage
    private Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

    // Track ongoing downloads to prevent duplicate requests
    private Dictionary<string, List<System.Action<Texture2D>>> pendingCallbacks = new Dictionary<string, List<System.Action<Texture2D>>>();

    void Awake()
    {
        // Ensure singleton
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// Get a texture from cache or download it if not cached
    /// </summary>
    /// <param name="url">URL of the texture</param>
    /// <param name="callback">Callback when texture is ready (either from cache or download)</param>
    public void GetTexture(string url, System.Action<Texture2D> callback)
    {
        totalDownloadRequests++;

        // Check if already in cache
        if (cache.ContainsKey(url))
        {
            cacheHits++;
            Debug.Log($"[TextureCache] Cache HIT: {url} (total hits: {cacheHits})");
            callback(cache[url]);
            return;
        }

        // Check if download is already in progress
        if (pendingCallbacks.ContainsKey(url))
        {
            cacheHits++; // Count as cache hit since we're avoiding duplicate download
            Debug.Log($"[TextureCache] Download already in progress: {url}");
            pendingCallbacks[url].Add(callback);
            return;
        }

        // Start new download
        Debug.Log($"[TextureCache] Downloading: {url}");
        pendingCallbacks[url] = new List<System.Action<Texture2D>> { callback };
        StartCoroutine(DownloadTexture(url));
    }

    /// <summary>
    /// Check if a texture is already cached
    /// </summary>
    public bool HasTexture(string url)
    {
        return cache.ContainsKey(url);
    }

    /// <summary>
    /// Get texture from cache (returns null if not cached)
    /// </summary>
    public Texture2D GetCachedTexture(string url)
    {
        return cache.ContainsKey(url) ? cache[url] : null;
    }

    /// <summary>
    /// Manually add a texture to cache
    /// </summary>
    public void CacheTexture(string url, Texture2D texture)
    {
        if (!cache.ContainsKey(url))
        {
            cache[url] = texture;
            cachedTextureCount = cache.Count;
            Debug.Log($"[TextureCache] Manually cached: {url}");
        }
    }

    /// <summary>
    /// Download a texture from URL
    /// </summary>
    IEnumerator DownloadTexture(string url)
    {
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
        {
            yield return request.SendWebRequest();

            Texture2D texture = null;

            if (request.result == UnityWebRequest.Result.Success)
            {
                texture = DownloadHandlerTexture.GetContent(request);

                // Ensure texture is readable (needed for pixel-perfect selection)
                texture = EnsureTextureReadable(texture);

                // Add to cache
                cache[url] = texture;
                cachedTextureCount = cache.Count;
                Debug.Log($"[TextureCache] Downloaded and cached: {url} (cache size: {cachedTextureCount})");
            }
            else
            {
                Debug.LogError($"[TextureCache] Failed to download {url}: {request.error}");
            }

            // Notify all waiting callbacks
            if (pendingCallbacks.ContainsKey(url))
            {
                foreach (var callback in pendingCallbacks[url])
                {
                    callback(texture);
                }
                pendingCallbacks.Remove(url);
            }
        }
    }

    /// <summary>
    /// Clear all cached textures
    /// </summary>
    public void ClearCache()
    {
        cache.Clear();
        cachedTextureCount = 0;
        Debug.Log("[TextureCache] Cache cleared");
    }

    /// <summary>
    /// Get cache statistics
    /// </summary>
    public string GetStats()
    {
        float hitRate = totalDownloadRequests > 0 ? (float)cacheHits / totalDownloadRequests * 100f : 0f;
        return $"Cache: {cachedTextureCount} textures, {totalDownloadRequests} requests, {cacheHits} hits ({hitRate:F1}% hit rate)";
    }

    /// <summary>
    /// Ensures texture is readable by creating a readable copy if needed
    /// Required for pixel-perfect selection (GetPixel calls)
    /// </summary>
    Texture2D EnsureTextureReadable(Texture2D original)
    {
        if (original == null)
        {
            return null;
        }

        // Try to read a pixel to test if readable
        try
        {
            original.GetPixel(0, 0);
            // Success - texture is already readable
            return original;
        }
        catch (UnityException)
        {
            // Texture is not readable - create a readable copy
            Debug.Log($"[TextureCache] Creating readable copy of texture: {original.name}");

            RenderTexture tmp = RenderTexture.GetTemporary(
                original.width,
                original.height,
                0,
                RenderTextureFormat.Default,
                RenderTextureReadWrite.Linear
            );

            Graphics.Blit(original, tmp);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = tmp;

            Texture2D readable = new Texture2D(original.width, original.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, tmp.width, tmp.height), 0, 0);
            readable.Apply();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(tmp);

            return readable;
        }
    }
}
