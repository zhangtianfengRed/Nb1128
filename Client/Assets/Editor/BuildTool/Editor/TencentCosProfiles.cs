using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Editor
{
    internal static class TencentCosProfiles
    {
        internal const string EnvSecretId = "TENCENT_COS_SECRET_ID";
        internal const string EnvSecretKey = "TENCENT_COS_SECRET_KEY";

        internal const string EditorPrefsActiveProfileKey = "BuildTool.TencentCos.ActiveProfile";

        private const string StorageDir = "UserSettings/BuildTool";
        private const string StorageFile = "tencent_cos_profiles.json";

        [Serializable]
        internal sealed class Profile
        {
            public string name = "default";
            public string secretId = "";
            public string secretKey = "";
        }

        [Serializable]
        internal sealed class Store
        {
            public List<Profile> profiles = new List<Profile>();
        }

        internal static Store LoadOrCreate()
        {
            var store = new Store();
            var path = GetStoragePath();
            if (File.Exists(path))
            {
                try
                {
                    var json = File.ReadAllText(path);
                    var loaded = JsonUtility.FromJson<Store>(json);
                    if (loaded != null && loaded.profiles != null)
                        store = loaded;
                }
                catch
                {
                    store = new Store();
                }
            }

            if (store.profiles == null)
                store.profiles = new List<Profile>();
            if (store.profiles.Count == 0)
                store.profiles.Add(new Profile { name = "default" });

            return store;
        }

        internal static void Save(Store store)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GetStoragePath()) ?? StorageDir);
            var json = JsonUtility.ToJson(store, true);
            File.WriteAllText(GetStoragePath(), json);
        }

        internal static string GetStoragePath()
        {
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            return Path.Combine(projectRoot, StorageDir, StorageFile);
        }

        internal static string GetActiveProfileName()
        {
            return EditorPrefs.GetString(EditorPrefsActiveProfileKey, "default");
        }

        internal static void SetActiveProfileName(string name)
        {
            EditorPrefs.SetString(EditorPrefsActiveProfileKey, name ?? string.Empty);
        }

        internal static bool HasProcessCredentials()
        {
            var id = Environment.GetEnvironmentVariable(EnvSecretId) ?? string.Empty;
            var key = Environment.GetEnvironmentVariable(EnvSecretKey) ?? string.Empty;
            return !string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(key);
        }

        internal static void ApplyToProcess(Profile p)
        {
            Environment.SetEnvironmentVariable(EnvSecretId, p?.secretId ?? string.Empty, EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable(EnvSecretKey, p?.secretKey ?? string.Empty, EnvironmentVariableTarget.Process);
        }
    }
}

