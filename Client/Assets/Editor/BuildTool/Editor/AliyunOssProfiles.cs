using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Editor
{
    internal static class AliyunOssProfiles
    {
        internal const string EnvKeyId = "ALIYUN_OSS_ACCESS_KEY_ID";
        internal const string EnvKeySecret = "ALIYUN_OSS_ACCESS_KEY_SECRET";

        internal const string EditorPrefsActiveProfileKey = "BuildTool.AliyunOss.ActiveProfile";

        private const string StorageDir = "UserSettings/BuildTool";
        private const string StorageFile = "aliyun_oss_profiles.json";

        [Serializable]
        internal sealed class Profile
        {
            public string name = "default";
            public string accessKeyId = "";
            public string accessKeySecret = "";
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
            var id = Environment.GetEnvironmentVariable(EnvKeyId) ?? string.Empty;
            var secret = Environment.GetEnvironmentVariable(EnvKeySecret) ?? string.Empty;
            return !string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(secret);
        }

        internal static void ApplyToProcess(Profile p)
        {
            Environment.SetEnvironmentVariable(EnvKeyId, p?.accessKeyId ?? string.Empty, EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable(EnvKeySecret, p?.accessKeySecret ?? string.Empty, EnvironmentVariableTarget.Process);
        }
    }
}

