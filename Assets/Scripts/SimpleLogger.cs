using UnityEngine;
using System;

public enum LogLevel
{
    DEBUG,
    INFO,
    WARNING,
    ERROR
}

public static class SimpleLogger
{
    public static LogLevel MinLevel = LogLevel.INFO;

    public static void Debug(string message)
    {
        if (MinLevel <= LogLevel.DEBUG)
            UnityEngine.Debug.Log($"[DEBUG] {DateTime.Now:HH:mm:ss.fff} {message}");
    }

    public static void Info(string message)
    {
        if (MinLevel <= LogLevel.INFO)
            UnityEngine.Debug.Log($"[INFO] {DateTime.Now:HH:mm:ss.fff} {message}");
    }

    public static void Warning(string message)
    {
        if (MinLevel <= LogLevel.WARNING)
            UnityEngine.Debug.LogWarning($"[WARNING] {DateTime.Now:HH:mm:ss.fff} {message}");
    }

    public static void Error(string message)
    {
        if (MinLevel <= LogLevel.ERROR)
            UnityEngine.Debug.LogError($"[ERROR] {DateTime.Now:HH:mm:ss.fff} {message}");
    }
}

