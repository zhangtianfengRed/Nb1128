using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Editor
{
    /// <summary>
    /// 多项目 Profile 管理器：每个 Unity 项目把配置写到 UserSettings（默认不进版本库），互不干扰。
    /// </summary>
    public sealed class TencentCosEnvVarWindow : EditorWindow
    {
        private const string KeySecretId = "TENCENT_COS_SECRET_ID";
        private const string KeySecretKey = "TENCENT_COS_SECRET_KEY";

        private const string EditorPrefsActiveProfileKey = "BuildTool.TencentCos.ActiveProfile";

        private const string StorageDir = "UserSettings/BuildTool";
        private const string StorageFile = "tencent_cos_profiles.json";

        [Serializable]
        private sealed class Profile
        {
            public string name = "default";
            public string secretId = "";
            public string secretKey = "";
        }

        [Serializable]
        private sealed class ProfileStore
        {
            public List<Profile> profiles = new List<Profile>();
        }

        private ProfileStore _store;
        private int _selectedIndex;
        private bool _applyToWindowsUser;

        [MenuItem("Tools/BuildTool/腾讯云 环境变量")]
        public static void Open()
        {
            var win = GetWindow<TencentCosEnvVarWindow>("Tencent COS Profiles");
            win.minSize = new Vector2(640, 360);
            win.LoadStore();
            win.Show();
        }

        private void OnEnable()
        {
            LoadStore();
        }

        private void OnGUI()
        {
            DrawHeader();

            if (_store == null)
                LoadStore();

            if (_store.profiles.Count == 0)
            {
                EditorGUILayout.HelpBox("当前项目没有任何 Profile。请点击“新建Profile”。", MessageType.Info);
                if (GUILayout.Button("新建Profile", GUILayout.Height(28)))
                {
                    AddProfile("default");
                }
                return;
            }

            DrawProfileSelector();
            EditorGUILayout.Space(8);
            DrawProfileEditor();
            EditorGUILayout.Space(10);
            DrawActions();
        }

        private void DrawHeader()
        {
            EditorGUILayout.HelpBox(
                "用法：选/新建 Profile → 填 SecretId/SecretKey → 点“应用到Unity进程（立刻生效）”。\n" +
                "说明：Region/Bucket 在主构建配置里填；本工具只管理 SecretId/SecretKey。",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("重新加载", EditorStyles.toolbarButton, GUILayout.Width(70)))
                    LoadStore();

                if (GUILayout.Button("打开存储文件", EditorStyles.toolbarButton, GUILayout.Width(90)))
                    RevealStorageFile();

                GUILayout.FlexibleSpace();
                _applyToWindowsUser = GUILayout.Toggle(_applyToWindowsUser, "同步到Windows用户环境变量", EditorStyles.toolbarButton);
            }
        }

        private void DrawProfileSelector()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var names = new string[_store.profiles.Count];
                for (var i = 0; i < _store.profiles.Count; i++)
                    names[i] = _store.profiles[i].name;

                var next = EditorGUILayout.Popup("当前Profile", _selectedIndex, names);
                if (next != _selectedIndex)
                {
                    _selectedIndex = next;
                    SaveActiveProfileName();
                }

                if (GUILayout.Button("新建Profile", GUILayout.Width(90)))
                    AddProfile("new-profile");

                if (GUILayout.Button("复制", GUILayout.Width(60)))
                    DuplicateSelected();

                using (new EditorGUI.DisabledScope(_store.profiles.Count <= 1))
                {
                    if (GUILayout.Button("删除", GUILayout.Width(60)))
                        DeleteSelected();
                }
            }
        }

        private void DrawProfileEditor()
        {
            var p = _store.profiles[_selectedIndex];
            using (new EditorGUILayout.VerticalScope("box"))
            {
                p.name = EditorGUILayout.TextField("Profile 名称", p.name);
                EditorGUILayout.Space(6);
                p.secretId = EditorGUILayout.TextField(KeySecretId, p.secretId);
                p.secretKey = EditorGUILayout.PasswordField(KeySecretKey, p.secretKey);
            }
        }

        private void DrawActions()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("从当前环境变量读取到Profile", GUILayout.Height(30)))
                {
                    ReadEnvIntoSelectedProfile();
                    SaveStore();
                }

                if (GUILayout.Button("保存Profile", GUILayout.Height(30), GUILayout.Width(120)))
                {
                    SaveStore();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("应用到Unity进程（立刻生效）", GUILayout.Height(32)))
                {
                    ApplySelectedToEnvironment(process: true, user: _applyToWindowsUser);
                }

                if (GUILayout.Button("清空Unity进程环境变量", GUILayout.Height(32), GUILayout.Width(180)))
                {
                    ClearEnvironment(process: true, user: false);
                }
            }
        }

        private void LoadStore()
        {
            _store = new ProfileStore();
            var path = GetStoragePath();
            if (File.Exists(path))
            {
                try
                {
                    var json = File.ReadAllText(path);
                    var loaded = JsonUtility.FromJson<ProfileStore>(json);
                    if (loaded != null && loaded.profiles != null)
                        _store = loaded;
                }
                catch
                {
                    _store = new ProfileStore();
                }
            }

            if (_store.profiles == null)
                _store.profiles = new List<Profile>();

            if (_store.profiles.Count == 0)
                _store.profiles.Add(new Profile { name = "default" });

            RestoreActiveProfileSelection();
        }

        private void SaveStore()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(GetStoragePath()) ?? StorageDir);
                var json = JsonUtility.ToJson(_store, true);
                File.WriteAllText(GetStoragePath(), json);
                SaveActiveProfileName();
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog("BuildTool", $"保存失败：{ex.Message}", "OK");
            }
        }

        private void AddProfile(string baseName)
        {
            var name = MakeUniqueName(string.IsNullOrWhiteSpace(baseName) ? "profile" : baseName.Trim());
            _store.profiles.Add(new Profile { name = name });
            _selectedIndex = _store.profiles.Count - 1;
            SaveStore();
        }

        private void DuplicateSelected()
        {
            var src = _store.profiles[_selectedIndex];
            var copy = new Profile
            {
                name = MakeUniqueName($"{src.name}-copy"),
                secretId = src.secretId,
                secretKey = src.secretKey
            };
            _store.profiles.Add(copy);
            _selectedIndex = _store.profiles.Count - 1;
            SaveStore();
        }

        private void DeleteSelected()
        {
            if (_store.profiles.Count <= 1) return;
            _store.profiles.RemoveAt(_selectedIndex);
            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, _store.profiles.Count - 1);
            SaveStore();
        }

        private void ReadEnvIntoSelectedProfile()
        {
            var p = _store.profiles[_selectedIndex];
            p.secretId = Environment.GetEnvironmentVariable(KeySecretId) ?? string.Empty;
            p.secretKey = Environment.GetEnvironmentVariable(KeySecretKey) ?? string.Empty;
        }

        private void ApplySelectedToEnvironment(bool process, bool user)
        {
            var p = _store.profiles[_selectedIndex];
            try
            {
                if (process)
                {
                    Environment.SetEnvironmentVariable(KeySecretId, p.secretId, EnvironmentVariableTarget.Process);
                    Environment.SetEnvironmentVariable(KeySecretKey, p.secretKey, EnvironmentVariableTarget.Process);
                }

                if (user)
                {
                    Environment.SetEnvironmentVariable(KeySecretId, p.secretId, EnvironmentVariableTarget.User);
                    Environment.SetEnvironmentVariable(KeySecretKey, p.secretKey, EnvironmentVariableTarget.User);
                }

                EditorUtility.DisplayDialog(
                    "BuildTool",
                    user ? "已应用到：Unity进程 + Windows用户环境变量。" : "已应用到：Unity进程（立刻生效）。",
                    "OK");
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog("BuildTool", $"应用失败：{ex.Message}", "OK");
            }
        }

        private static void ClearEnvironment(bool process, bool user)
        {
            if (process)
            {
                Environment.SetEnvironmentVariable(KeySecretId, null, EnvironmentVariableTarget.Process);
                Environment.SetEnvironmentVariable(KeySecretKey, null, EnvironmentVariableTarget.Process);
            }

            if (user)
            {
                Environment.SetEnvironmentVariable(KeySecretId, null, EnvironmentVariableTarget.User);
                Environment.SetEnvironmentVariable(KeySecretKey, null, EnvironmentVariableTarget.User);
            }
        }

        private static string GetStoragePath()
        {
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            return Path.Combine(projectRoot, StorageDir, StorageFile);
        }

        private void RevealStorageFile()
        {
            var path = GetStoragePath();
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? StorageDir);
            if (!File.Exists(path))
                File.WriteAllText(path, JsonUtility.ToJson(new ProfileStore(), true));
            EditorUtility.RevealInFinder(path);
        }

        private void RestoreActiveProfileSelection()
        {
            var activeName = EditorPrefs.GetString(EditorPrefsActiveProfileKey, string.Empty);
            if (string.IsNullOrEmpty(activeName))
            {
                _selectedIndex = 0;
                SaveActiveProfileName();
                return;
            }

            for (var i = 0; i < _store.profiles.Count; i++)
            {
                if (string.Equals(_store.profiles[i].name, activeName, StringComparison.OrdinalIgnoreCase))
                {
                    _selectedIndex = i;
                    return;
                }
            }

            _selectedIndex = 0;
            SaveActiveProfileName();
        }

        private void SaveActiveProfileName()
        {
            if (_store == null || _store.profiles == null || _store.profiles.Count == 0) return;
            EditorPrefs.SetString(EditorPrefsActiveProfileKey, _store.profiles[_selectedIndex].name ?? string.Empty);
        }

        private string MakeUniqueName(string desired)
        {
            var name = desired;
            var i = 1;
            while (ContainsProfileName(name))
            {
                name = $"{desired}-{i}";
                i++;
            }
            return name;
        }

        private bool ContainsProfileName(string name)
        {
            foreach (var p in _store.profiles)
            {
                if (string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}

