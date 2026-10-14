#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Game.Com.Network.Editor
{
    /// <summary>
    /// Chess Proto 代码生成器
    /// 菜单路径：Tools/NumberBattle/Proto/
    ///
    /// 调用 Client/Tools/protoc/bin/protoc.exe 将 ChessProtocol/*.proto
    /// 编译为 C# 类，输出至 Assets/Src/Game/Com/Network/Generated/Proto/
    ///
    /// 三个 proto 文件均需编译：
    ///   - aext.proto  → Aext.cs（自定义 options 扩展，依赖方引用 AextReflection.Descriptor）
    ///   - comm.proto  → Comm.cs（公共数据结构）
    ///   - client.proto → Client.cs（CS 协议定义）
    /// </summary>
    public static class ChessProtoGenerator
    {
        private const string MenuRoot               = "Tools/NumberBattle/Proto/";
        private const string PrefKeyProtoRoot       = "NumberBattle.ChessProto.ProtoRoot";
        private const string RelativeOutputRoot     = "Assets/Src/Game/Com/Network/Generated/Proto";
        private const string RelativeProtocBinRoot  = "Tools/protoc/bin";
        private const string RelativeProtocIncRoot  = "Tools/protoc/include";

        [MenuItem(MenuRoot + "Generate Chess Protocol C#")]
        public static void GenerateChessProto()
        {
            var projectPath = GetProjectPath();
            var protocPath  = GetProtocPath(projectPath);
            var includePath = Path.Combine(projectPath, RelativeProtocIncRoot);
            var protoRoot   = ResolveProtoRoot(projectPath, allowPrompt: true);
            var outputDir   = Path.Combine(projectPath, RelativeOutputRoot);

            if (string.IsNullOrEmpty(protoRoot)) return;

            if (!Directory.Exists(protoRoot))
            {
                EditorUtility.DisplayDialog("Proto Generator", $"Proto 目录不存在:\n{protoRoot}", "OK");
                return;
            }
            if (!File.Exists(protocPath))
            {
                EditorUtility.DisplayDialog("Proto Generator", $"protoc.exe 未找到:\n{protocPath}", "OK");
                return;
            }
            if (!Directory.Exists(outputDir))
                Directory.CreateDirectory(outputDir);

            string[] protoFiles = Directory.GetFiles(protoRoot, "*.proto", SearchOption.AllDirectories);
            if (protoFiles.Length == 0)
            {
                EditorUtility.DisplayDialog("Proto Generator", $"未找到 .proto 文件:\n{protoRoot}", "OK");
                return;
            }

            int successCount = 0, failCount = 0;

            foreach (var protoFile in protoFiles)
            {
                var fileName = Path.GetFileName(protoFile);

                try
                {
                    var relativePath = Path.GetRelativePath(protoRoot, protoFile).Replace("\\", "/");
                    var args = $"\"--proto_path={protoRoot}\" \"--proto_path={includePath}\" \"--csharp_out={outputDir}\" \"{relativePath}\"";

                    var psi = new ProcessStartInfo
                    {
                        FileName               = protocPath,
                        Arguments              = args,
                        UseShellExecute        = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError  = true,
                        CreateNoWindow         = true,
                        WorkingDirectory       = protoRoot,
                    };

                    using var proc = Process.Start(psi);
                    if (proc == null) { failCount++; continue; }

                    var stdout = proc.StandardOutput.ReadToEnd();
                    var stderr = proc.StandardError.ReadToEnd();
                    proc.WaitForExit();

                    if (proc.ExitCode == 0)
                    {
                        successCount++;
                        if (!string.IsNullOrEmpty(stdout))
                            Debug.Log($"[ChessProtoGenerator] {fileName}: {stdout}");
                    }
                    else
                    {
                        failCount++;
                        Debug.LogError($"[ChessProtoGenerator] 编译失败 {fileName}:\n{stderr}");
                    }
                }
                catch (Exception ex)
                {
                    failCount++;
                    Debug.LogError($"[ChessProtoGenerator] 异常 {protoFile}: {ex.Message}");
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog(
                "Proto Generator",
                $"编译完成\n成功: {successCount}\n失败: {failCount}\n输出目录: {outputDir}",
                "OK");
        }

        [MenuItem(MenuRoot + "Set Chess Proto Folder")]
        public static void SetChessProtoFolder()
        {
            var projectPath = GetProjectPath();
            var selected = EditorUtility.OpenFolderPanel(
                "选择 ChessProtocol 目录（包含 .proto 文件）",
                Path.GetFullPath(Path.Combine(projectPath, "..")),
                string.Empty);

            if (string.IsNullOrEmpty(selected)) return;

            if (!IsValidProtoRoot(selected))
            {
                EditorUtility.DisplayDialog("Proto Generator", $"所选目录中未找到 .proto 文件:\n{selected}", "OK");
                return;
            }

            EditorPrefs.SetString(PrefKeyProtoRoot, selected);
            Debug.Log($"[ChessProtoGenerator] Proto 根目录已设置: {selected}");
        }

        [MenuItem(MenuRoot + "Open Chess Proto Folder")]
        public static void OpenChessProtoFolder()
        {
            var root = ResolveProtoRoot(GetProjectPath(), allowPrompt: false);
            if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
                EditorUtility.RevealInFinder(root);
            else
                EditorUtility.DisplayDialog("Proto Generator", "未找到 Chess Proto 目录，请先执行 Set Chess Proto Folder。", "OK");
        }

        [MenuItem(MenuRoot + "Reset Chess Proto Folder")]
        public static void ResetChessProtoFolder()
        {
            EditorPrefs.DeleteKey(PrefKeyProtoRoot);
            EditorUtility.DisplayDialog("Proto Generator", "已重置 Chess Proto 目录。", "OK");
        }

        // ─── 内部工具 ──────────────────────────────────────

        private static string GetProjectPath() =>
            Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        private static string GetProtocPath(string projectPath)
        {
            var exe = Application.platform == RuntimePlatform.WindowsEditor ? "protoc.exe" : "protoc";
            return Path.Combine(projectPath, RelativeProtocBinRoot, exe);
        }

        private static bool IsValidProtoRoot(string dir) =>
            !string.IsNullOrEmpty(dir) && Directory.Exists(dir) &&
            Directory.GetFiles(dir, "*.proto", SearchOption.AllDirectories).Length > 0;

        private static string ResolveProtoRoot(string projectPath, bool allowPrompt)
        {
            // 1. EditorPrefs 持久化路径
            var saved = EditorPrefs.GetString(PrefKeyProtoRoot, "");
            if (IsValidProtoRoot(saved)) return saved;

            // 2. 候选路径自动探测
            string[] candidates =
            {
                Path.GetFullPath(Path.Combine(projectPath, "..", "ChessProtocol")),
                Path.GetFullPath(Path.Combine(projectPath, "..", "..", "ChessProtocol")),
                Path.GetFullPath(Path.Combine(projectPath, "ChessProtocol")),
            };

            foreach (var c in candidates)
            {
                if (!IsValidProtoRoot(c)) continue;
                EditorPrefs.SetString(PrefKeyProtoRoot, c);
                return c;
            }

            if (!allowPrompt) return null;

            // 3. 弹窗让用户手动选择
            var selected = EditorUtility.OpenFolderPanel(
                "选择 ChessProtocol 目录（包含 .proto 文件）",
                Path.GetFullPath(Path.Combine(projectPath, "..")),
                string.Empty);

            if (string.IsNullOrEmpty(selected)) return null;

            if (!IsValidProtoRoot(selected))
            {
                EditorUtility.DisplayDialog("Proto Generator", $"所选目录中未找到 .proto 文件:\n{selected}", "OK");
                return null;
            }

            EditorPrefs.SetString(PrefKeyProtoRoot, selected);
            return selected;
        }
    }
}
#endif
