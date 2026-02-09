using UnityEngine;
using System.Runtime.InteropServices;

/// <summary>
/// WebGL file operations wrapper
/// Provides easy access to browser file upload/download functionality
/// Only works in WebGL builds - uses stubs for Editor and other platforms
/// </summary>
public static class FileOperationsWebGL
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void DownloadTextFile(string filename, string content);

    [DllImport("__Internal")]
    private static extern void UploadTextFile(string gameObjectName, string callbackMethodName, string acceptTypes);

    [DllImport("__Internal")]
    private static extern void UploadImageFile(string gameObjectName, string callbackMethodName);

    [DllImport("__Internal")]
    private static extern void CopyToClipboard(string text);
#endif

    /// <summary>
    /// Downloads a text file with the given filename and content
    /// In WebGL: Triggers browser download
    /// In Editor: Logs to console (not supported)
    /// </summary>
    public static void Download(string filename, string content)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        DownloadTextFile(filename, content);
#else
        Debug.LogWarning($"[FileOperationsWebGL] Download not supported in editor. Would download: {filename} ({content.Length} bytes)");
        Debug.Log($"Content preview: {content.Substring(0, Mathf.Min(200, content.Length))}...");
#endif
    }

    /// <summary>
    /// Opens a file picker and reads the selected text file
    /// Calls the specified method on the specified GameObject with the file content
    /// In WebGL: Opens browser file picker
    /// In Editor: Logs to console (not supported)
    /// </summary>
    /// <param name="gameObjectName">Name of GameObject to receive callback</param>
    /// <param name="callbackMethodName">Name of method to call with file content (must accept string parameter)</param>
    /// <param name="acceptTypes">Accepted file types (e.g., ".json" or ".json,.txt")</param>
    public static void Upload(string gameObjectName, string callbackMethodName, string acceptTypes = ".json")
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        UploadTextFile(gameObjectName, callbackMethodName, acceptTypes);
#else
        Debug.LogWarning($"[FileOperationsWebGL] Upload not supported in editor. Would call {gameObjectName}.{callbackMethodName}()");
        // For testing in editor, you could simulate a file upload here
#endif
    }

    /// <summary>
    /// Opens a file picker for image files and returns the selected file as a data URL
    /// Calls the specified method on the specified GameObject with the image data URL
    /// In WebGL: Opens browser file picker
    /// In Editor: Logs to console (not supported)
    /// </summary>
    /// <param name="gameObjectName">Name of GameObject to receive callback</param>
    /// <param name="callbackMethodName">Name of method to call with image data URL (must accept string parameter)</param>
    public static void UploadImage(string gameObjectName, string callbackMethodName)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        UploadImageFile(gameObjectName, callbackMethodName);
#else
        Debug.LogWarning($"[FileOperationsWebGL] UploadImage not supported in editor. Would call {gameObjectName}.{callbackMethodName}()");
#endif
    }

    /// <summary>
    /// Copies text to the system clipboard
    /// In WebGL: Uses browser clipboard API
    /// In Editor: Uses Unity's GUIUtility.systemCopyBuffer
    /// </summary>
    public static void Copy(string text)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        CopyToClipboard(text);
#else
        GUIUtility.systemCopyBuffer = text;
        Debug.Log($"[FileOperationsWebGL] Copied to clipboard (Editor mode): {text.Substring(0, Mathf.Min(50, text.Length))}...");
#endif
    }
}
