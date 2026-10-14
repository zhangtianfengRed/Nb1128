using System;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Core
{
    internal static class BuildLog
    {
        internal static void Info(string message) => Debug.Log(Format(message));
        internal static void Warn(string message) => Debug.LogWarning(Format(message));
        internal static void Error(string message) => Debug.LogError(Format(message));

        internal static string Format(string message) => $"[BuildTool] {message}";

        internal static void StepStart(string stepName) => Info($"=== Start {stepName} ===");
        internal static void StepEnd(string stepName) => Info($"=== End {stepName} ===");

        internal static void ResultSucceeded(string message) => Debug.Log($"[BuildTool][SUCCESS] {message}");
        internal static void ResultFailed(string message) => Debug.LogError($"[BuildTool][FAILED] {message}");

        internal static void Fatal(string message, Exception ex = null)
        {
            if (ex == null)
            {
                Error($"FATAL: {message}");
                return;
            }

            Error($"FATAL: {message}\n{ex}");
        }

        internal static void NotifyGuiOnly(string title, string message)
        {
            if (Application.isBatchMode)
            {
                Info($"{title}: {message}");
                return;
            }

            EditorUtility.DisplayDialog(title, message, "OK");
        }
    }
}

