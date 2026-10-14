using System;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Editor
{
    public sealed class DouyinTmgCredentialsWindow : EditorWindow
    {
        private string _email;
        private string _password;
        private bool _applyToWindowsUser;

        [MenuItem("Tools/BuildTool/抖音 账号密码(IDE CLI)")]
        public static void Open()
        {
            var win = GetWindow<DouyinTmgCredentialsWindow>("Douyin tmg Login");
            win.minSize = new Vector2(640, 240);
            win.LoadFromEnv();
            win.Show();
        }

        private void OnEnable()
        {
            LoadFromEnv();
        }

        private void LoadFromEnv()
        {
            _email = Environment.GetEnvironmentVariable(DouyinTmgCredentials.EnvEmail) ?? string.Empty;
            _password = Environment.GetEnvironmentVariable(DouyinTmgCredentials.EnvPassword) ?? string.Empty;
        }

        private void OnGUI()
        {
            var isWin = Environment.OSVersion.Platform == PlatformID.Win32NT;
            var isMac = Application.platform == RuntimePlatform.OSXEditor;

            var help =
                "用于抖音 IDE CLI（tt-minigame-ide-cli / tmg）的登录凭证。\n" +
                "本工具只写入环境变量（默认写入当前 Unity 进程），不会落盘，避免误提交。\n";

            if (isWin)
                help += "Windows：可选同步到 Windows 用户环境变量。\n";
            else if (isMac)
                help += "macOS：不建议/不自动写入用户环境变量（shell 配置差异较大）。推荐复制 export 命令到终端/CI。\n";
            else
                help += "其他平台：仅支持写入当前 Unity 进程环境变量。\n";

            help += "CI/无头模式请由 CI 注入环境变量：DOUYIN_TMG_EMAIL / DOUYIN_TMG_PASSWORD（可选 DOUYIN_TMG_PROXY）。";

            EditorGUILayout.HelpBox(help, MessageType.Info);

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("重新加载", EditorStyles.toolbarButton, GUILayout.Width(70)))
                    LoadFromEnv();
                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(!isWin))
                {
                    _applyToWindowsUser = GUILayout.Toggle(_applyToWindowsUser, "同步到Windows用户环境变量", EditorStyles.toolbarButton);
                }
            }

            EditorGUILayout.Space(8);

            _email = EditorGUILayout.TextField("Email", _email ?? string.Empty);
            _password = EditorGUILayout.PasswordField("Password", _password ?? string.Empty);

            EditorGUILayout.Space(10);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("应用到Unity进程（立刻生效）", GUILayout.Height(28)))
                {
                    DouyinTmgCredentials.ApplyToProcess(_email, _password);
                    if (_applyToWindowsUser)
                        DouyinTmgCredentials.ApplyToWindowsUser(_email, _password);

                    EditorUtility.DisplayDialog("BuildTool", _applyToWindowsUser
                        ? "已应用到 Unity 进程，并同步到 Windows 用户环境变量。"
                        : "已应用到当前 Unity 进程环境变量。", "OK");
                }
            }

            if (isMac)
            {
                EditorGUILayout.Space(6);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("复制 export 命令（用于终端/CI）", GUILayout.Height(26)))
                    {
                        // Do NOT include quotes that might break shells; keep it simple.
                        var cmd =
                            $"export {DouyinTmgCredentials.EnvEmail}=\"{EscapeForShell(_email)}\"\n" +
                            $"export {DouyinTmgCredentials.EnvPassword}=\"{EscapeForShell(_password)}\"\n";
                        EditorGUIUtility.systemCopyBuffer = cmd;
                        EditorUtility.DisplayDialog("BuildTool", "已复制到剪贴板。请粘贴到终端或 CI 脚本中。", "OK");
                    }
                }
            }

            EditorGUILayout.Space(8);
            var has = DouyinTmgCredentials.HasProcessCredentials();
            EditorGUILayout.HelpBox(
                has ? "当前 Unity 进程：tmg 登录凭证已就绪。" : "当前 Unity 进程：未设置 tmg 登录凭证。",
                has ? MessageType.Info : MessageType.Warning);
        }

        private static string EscapeForShell(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            // Minimal escaping for double-quoted strings.
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}

