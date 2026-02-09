using UnityEngine;
using System.IO;
using System;

/// <summary>
/// Logs debug messages to both Unity Console and a file
/// </summary>
public class DebugLogger : MonoBehaviour
{
    private static string logFilePath;
    private static StreamWriter logWriter;
    private static bool isInitialized = false;

    void Awake()
    {
        InitializeLogger();
    }

    public static void InitializeLogger()
    {
        if (isInitialized) return;

        // Create log file in persistent data path
        string logDirectory = Application.persistentDataPath;
        logFilePath = Path.Combine(logDirectory, "debug_log.txt");

        try
        {
            // Clear old log and create new one
            logWriter = new StreamWriter(logFilePath, false);
            logWriter.AutoFlush = true;

            string startMessage = $"=== Debug Log Started: {DateTime.Now} ===";
            logWriter.WriteLine(startMessage);
            logWriter.WriteLine($"Platform: {Application.platform}");
            logWriter.WriteLine($"Unity Version: {Application.unityVersion}");
            logWriter.WriteLine($"Log file path: {logFilePath}");
            logWriter.WriteLine("==========================================\n");

            Debug.Log($"Debug logging initialized. Log file: {logFilePath}");

            isInitialized = true;

            // Subscribe to Unity's log messages
            Application.logMessageReceived += HandleLog;
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to initialize debug logger: {e.Message}");
        }
    }

    private static void HandleLog(string logString, string stackTrace, LogType type)
    {
        if (logWriter == null) return;

        try
        {
            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            string typeStr = type.ToString().ToUpper();
            logWriter.WriteLine($"[{timestamp}] [{typeStr}] {logString}");

            if (type == LogType.Error || type == LogType.Exception)
            {
                logWriter.WriteLine($"  Stack trace: {stackTrace}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to write to debug log: {e.Message}");
        }
    }

    void OnDestroy()
    {
        CloseLogger();
    }

    void OnApplicationQuit()
    {
        CloseLogger();
    }

    public static void CloseLogger()
    {
        if (logWriter != null)
        {
            try
            {
                logWriter.WriteLine($"\n=== Debug Log Ended: {DateTime.Now} ===");
                logWriter.Close();
                logWriter = null;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to close debug logger: {e.Message}");
            }
        }

        Application.logMessageReceived -= HandleLog;
        isInitialized = false;
    }

    public static string GetLogFilePath()
    {
        return logFilePath;
    }
}
