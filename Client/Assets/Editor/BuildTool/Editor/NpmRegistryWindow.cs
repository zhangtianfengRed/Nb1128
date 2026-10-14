using System;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Editor
{
    /// <summary>
    /// Helper window to set npm registry for BuildTool installers (WeChat CI, etc).
    /// It sets both BUILDTOOL_NPM_REGISTRY (preferred by BuildTool) and NPM_CONFIG_REGISTRY (npm native).
    /// Targets: Unity process (immediate effect). Optionally Windows user env.
    /// </summary>
    public sealed class NpmRegistryWindow : EditorWindow
    {
        private const string KeyBuildToolRegistry = "BUILDTOOL_NPM_REGISTRY";
        private const string KeyNpmRegistry = "NPM_CONFIG_REGISTRY";

        private const string DefaultNpmJs = "https://registry.npmjs.org";
        private const string DefaultNpmMirror = "https://registry.npmmirror.com";

        private string _registry;
        private bool _applyToWindowsUser;

        [MenuItem("Tools/BuildTool/NPM Registry")]
        public static void Open()
        {
            var win = GetWindow<NpmRegistryWindow>("NPM Registry");
            win.minSize = new Vector2(640, 220);
            win.LoadFromEnv();
            win.Show();
        }

        private void OnEnable()
        {
            LoadFromEnv();
        }

        private void LoadFromEnv()
        {
            _registry = (Environment.GetEnvironmentVariable(KeyBuildToolRegistry) ??
                         Environment.GetEnvironmentVariable(KeyNpmRegistry) ??
                         string.Empty).Trim();
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "用途：解决 BuildTool 安装 miniprogram-ci / @babel/parser 等 npm 依赖时卡住的问题。\n" +
                "建议国内网络优先使用 npmmirror。点击“应用到Unity进程”后无需重启 Unity。",
                MessageType.Info);

            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField("当前 Registry（将写入到 Unity 进程环境变量）", EditorStyles.boldLabel);
                _registry = EditorGUILayout.TextField("Registry URL", _registry);

                EditorGUILayout.Space(6);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("使用 npmjs（默认）", GUILayout.Height(28), GUILayout.Width(150)))
                        _registry = DefaultNpmJs;

                    if (GUILayout.Button("使用 npmmirror（推荐）", GUILayout.Height(28), GUILayout.Width(180)))
                        _registry = DefaultNpmMirror;

                    GUILayout.FlexibleSpace();
                    _applyToWindowsUser = GUILayout.Toggle(_applyToWindowsUser, "同步到 Windows 用户环境变量", GUILayout.Width(220));
                }
            }

            EditorGUILayout.Space(8);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("应用到 Unity 进程（立刻生效）", GUILayout.Height(34)))
                {
                    Apply(process: true, user: _applyToWindowsUser);
                }

                if (GUILayout.Button("清空 Unity 进程 registry", GUILayout.Height(34), GUILayout.Width(180)))
                {
                    Clear(process: true, user: false);
                }
            }

            EditorGUILayout.Space(8);
            DrawCurrentEnvSnapshot();
        }

        private void DrawCurrentEnvSnapshot()
        {
            var a = (Environment.GetEnvironmentVariable(KeyBuildToolRegistry, EnvironmentVariableTarget.Process) ?? string.Empty).Trim();
            var b = (Environment.GetEnvironmentVariable(KeyNpmRegistry, EnvironmentVariableTarget.Process) ?? string.Empty).Trim();

            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField("当前 Unity 进程环境变量（只读）", EditorStyles.boldLabel);
                EditorGUILayout.SelectableLabel($"{KeyBuildToolRegistry} = {a}", GUILayout.Height(16));
                EditorGUILayout.SelectableLabel($"{KeyNpmRegistry} = {b}", GUILayout.Height(16));
            }
        }

        private void Apply(bool process, bool user)
        {
            var r = (_registry ?? string.Empty).Trim().TrimEnd('/');
            if (string.IsNullOrEmpty(r))
            {
                EditorUtility.DisplayDialog("BuildTool", "Registry 不能为空。", "OK");
                return;
            }

            try
            {
                if (process)
                {
                    Environment.SetEnvironmentVariable(KeyBuildToolRegistry, r, EnvironmentVariableTarget.Process);
                    Environment.SetEnvironmentVariable(KeyNpmRegistry, r, EnvironmentVariableTarget.Process);
                }

                if (user)
                {
                    Environment.SetEnvironmentVariable(KeyBuildToolRegistry, r, EnvironmentVariableTarget.User);
                    Environment.SetEnvironmentVariable(KeyNpmRegistry, r, EnvironmentVariableTarget.User);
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

        private static void Clear(bool process, bool user)
        {
            if (process)
            {
                Environment.SetEnvironmentVariable(KeyBuildToolRegistry, null, EnvironmentVariableTarget.Process);
                Environment.SetEnvironmentVariable(KeyNpmRegistry, null, EnvironmentVariableTarget.Process);
            }

            if (user)
            {
                Environment.SetEnvironmentVariable(KeyBuildToolRegistry, null, EnvironmentVariableTarget.User);
                Environment.SetEnvironmentVariable(KeyNpmRegistry, null, EnvironmentVariableTarget.User);
            }
        }
    }
}

