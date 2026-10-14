#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Game.Com.Network.Editor
{
    /// <summary>
    /// 协议处理器代码生成器
    /// 菜单路径：Tools/NumberBattle/Network/
    ///
    /// 解析 client.proto 文件，自动生成
    ///   DefaultProtocolCmdMapper / DefaultProtocolEndpointResolver /
    ///   DefaultProtocolRequestWrapper / DefaultProtocolResponseExtractor /
    ///   DefaultProtocolHandler
    /// 输出至 Assets/Src/Game/Com/Network/Generated/Protocol/
    /// </summary>
    public static class ProtocolHandlerGenerator
    {
        private const string MenuRoot           = "Tools/NumberBattle/Network/";
        private const string PrefKeyProtoRoot   = "NumberBattle.ChessProto.ProtoRoot";
        private const string ClientProtoName    = "client.proto";
        private const string RelativeOutputBase = "Assets/Src/Game/Com/Network/Generated/Protocol";

        [MenuItem(MenuRoot + "Generate Protocol Handlers from client.proto")]
        public static void GenerateFromClientProto()
        {
            var projectPath = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var protoRoot   = ResolveProtoRoot(projectPath);
            if (string.IsNullOrEmpty(protoRoot)) return;

            var protoFile = Path.Combine(protoRoot, ClientProtoName);
            if (!File.Exists(protoFile))
            {
                EditorUtility.DisplayDialog("Protocol Generator", $"未找到 {ClientProtoName}:\n{protoFile}", "OK");
                return;
            }

            var outputDir = Path.GetFullPath(Path.Combine(projectPath, RelativeOutputBase));
            if (!Directory.Exists(outputDir))
                Directory.CreateDirectory(outputDir);

            var info = ParseProtoFile(File.ReadAllText(protoFile));
            GenerateCmdMapper(info, outputDir);
            GenerateEndpointResolver(info, outputDir);
            GenerateRequestWrapper(info, outputDir);
            GenerateResponseExtractor(info, outputDir);
            GenerateProtocolHandler(outputDir);

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Protocol Generator",
                $"协议处理器代码已生成:\n{outputDir}", "OK");
        }

        // ─── 解析 ──────────────────────────────────────────

        private class ProtoInfo
        {
            public Dictionary<string, int>    CmdMap          = new Dictionary<string, int>();
            public List<string>               RequestMessages = new List<string>();
            public List<string>               ResponseMessages= new List<string>();
            public Dictionary<string, string> RequestToCmd    = new Dictionary<string, string>();
            public Dictionary<string, string> RequestToField  = new Dictionary<string, string>();
            public Dictionary<string, string> ResponseToField = new Dictionary<string, string>();
        }

        private static ProtoInfo ParseProtoFile(string content)
        {
            var info = new ProtoInfo();

            // CMD 枚举
            var cmdBlock = Regex.Match(content, @"enum\s+CMD\s*\{([^}]+)\}", RegexOptions.Singleline);
            if (cmdBlock.Success)
            {
                foreach (Match m in Regex.Matches(cmdBlock.Groups[1].Value,
                    @"(CMD_\w+)\s*=\s*(\d+);"))
                {
                    info.CmdMap[m.Groups[1].Value] = int.Parse(m.Groups[2].Value);
                }
            }

            // MsgReqXxx / MsgRspXxx 消息名
            foreach (Match m in Regex.Matches(content, @"message\s+(MsgReq\w+)\s*\{"))
                info.RequestMessages.Add(m.Groups[1].Value);

            foreach (Match m in Regex.Matches(content, @"message\s+(MsgRsp\w+|Msg\w+Rsp\w*|MsgGame\w+)\s*\{"))
                info.ResponseMessages.Add(m.Groups[1].Value);

            BuildRequestMapping(content, info);
            BuildResponseMapping(content, info);
            return info;
        }

        private static void BuildRequestMapping(string content, ProtoInfo info)
        {
            // 先从 MsgReq oneof 字段推断
            var msgReqBlock = Regex.Match(content,
                @"message\s+MsgReq\s*\{([^{}]*(?:\{[^{}]*\}[^{}]*)*)\}", RegexOptions.Singleline);

            if (msgReqBlock.Success)
            {
                foreach (Match m in Regex.Matches(msgReqBlock.Groups[1].Value,
                    @"(\w+)\s+(\w+)\s*=\s*\d+;"))
                {
                    var typeName  = m.Groups[1].Value;
                    var fieldName = m.Groups[2].Value;
                    if (!info.RequestMessages.Contains(typeName)) continue;

                    info.RequestToField[typeName] = ToPascalCase(fieldName);

                    var cmdName = InferCmdFromFieldName(fieldName, info);
                    if (!string.IsNullOrEmpty(cmdName))
                        info.RequestToCmd[typeName] = cmdName;
                }
            }

            // 对尚未映射的消息，按命名规则推断
            foreach (var req in info.RequestMessages)
            {
                if (info.RequestToCmd.ContainsKey(req)) continue;
                var cmdName = InferCmdFromMessageName(req, info);
                if (!string.IsNullOrEmpty(cmdName))
                    info.RequestToCmd[req] = cmdName;
            }
        }

        private static void BuildResponseMapping(string content, ProtoInfo info)
        {
            var msgRspBlock = Regex.Match(content,
                @"message\s+MsgRsp\s*\{([^{}]*(?:\{[^{}]*\}[^{}]*)*)\}", RegexOptions.Singleline);

            if (!msgRspBlock.Success) return;

            foreach (Match m in Regex.Matches(msgRspBlock.Groups[1].Value,
                @"(\w+)\s+(\w+)\s*=\s*\d+;"))
            {
                var typeName  = m.Groups[1].Value;
                var fieldName = m.Groups[2].Value;
                if (info.ResponseMessages.Contains(typeName))
                    info.ResponseToField[typeName] = ToPascalCase(fieldName);
            }
        }

        // ─── 推断规则 ──────────────────────────────────────

        private static string InferCmdFromFieldName(string fieldName, ProtoInfo info)
        {
            if (!fieldName.StartsWith("stMsgReq", StringComparison.OrdinalIgnoreCase))
                return null;

            var base_ = fieldName.Substring(8); // 去掉 "stMsgReq"
            if (base_.Equals("LogIn", StringComparison.OrdinalIgnoreCase))
                base_ = "Login";

            var snake = ToSnakeCase(base_);
            // 依次尝试 CMD_LOBBY_XXX, CMD_XXX
            foreach (var prefix in new[] { "CMD_LOBBY_", "CMD_GAME_", "CMD_" })
            {
                var key = prefix + snake;
                if (info.CmdMap.ContainsKey(key)) return key;
            }
            return null;
        }

        private static string InferCmdFromMessageName(string name, ProtoInfo info)
        {
            if (!name.StartsWith("MsgReq")) return null;
            var base_ = name.Substring(6);
            if (base_.Equals("LogIn", StringComparison.OrdinalIgnoreCase)) base_ = "Login";
            var snake = ToSnakeCase(base_);

            foreach (var prefix in new[] { "CMD_LOBBY_", "CMD_GAME_", "CMD_" })
            {
                var key = prefix + snake;
                if (info.CmdMap.ContainsKey(key)) return key;
            }
            return null;
        }

        // ─── 代码生成 ──────────────────────────────────────

        private static void GenerateCmdMapper(ProtoInfo info, string outputDir)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using CS;");
            sb.AppendLine("using Game.Com.Network.Protocol;");
            sb.AppendLine();
            sb.AppendLine("namespace Game.Com.Network.Generated.Protocol");
            sb.AppendLine("{");
            sb.AppendLine("    /// <summary>默认协议 CMD 映射器（自动生成）</summary>");
            sb.AppendLine("    public class DefaultProtocolCmdMapper : IProtocolCmdMapper");
            sb.AppendLine("    {");
            sb.AppendLine("        public CMD GetCmdFromRequestType<TRequest>()");
            sb.AppendLine("        {");
            sb.AppendLine("            var t = typeof(TRequest);");
            sb.AppendLine();
            foreach (var kv in info.RequestToCmd.OrderBy(x => x.Key))
            {
                // 将 proto snake_case CMD 名（CMD_LOBBY_LOGIN）转换为 protobuf 生成的 PascalCase 枚举值（LobbyLogin）
                var enumVal = SnakeToPascal(kv.Value.StartsWith("CMD_") ? kv.Value.Substring(4) : kv.Value);
                sb.AppendLine($"            if (t == typeof({kv.Key})) return CMD.{enumVal};");
            }
            sb.AppendLine();
            sb.AppendLine("            return CMD.Invalid;");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            WriteFile(outputDir, "DefaultProtocolCmdMapper.cs", sb.ToString());
        }

        private static void GenerateEndpointResolver(ProtoInfo info, string outputDir)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using CS;");
            sb.AppendLine("using Game.Com.Network.Protocol;");
            sb.AppendLine();
            sb.AppendLine("namespace Game.Com.Network.Generated.Protocol");
            sb.AppendLine("{");
            sb.AppendLine("    /// <summary>默认协议端点解析器（自动生成）</summary>");
            sb.AppendLine("    public class DefaultProtocolEndpointResolver : IProtocolEndpointResolver");
            sb.AppendLine("    {");
            sb.AppendLine("        public string GetEndpoint(CMD cmd) => \"/message\";");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            WriteFile(outputDir, "DefaultProtocolEndpointResolver.cs", sb.ToString());
        }

        private static void GenerateRequestWrapper(ProtoInfo info, string outputDir)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using CS;");
            sb.AppendLine("using Game.Com.Network.Protocol;");
            sb.AppendLine("using UnityEngine;");
            sb.AppendLine();
            sb.AppendLine("namespace Game.Com.Network.Generated.Protocol");
            sb.AppendLine("{");
            sb.AppendLine("    /// <summary>默认协议请求包装器（自动生成）</summary>");
            sb.AppendLine("    public class DefaultProtocolRequestWrapper : IProtocolRequestWrapper");
            sb.AppendLine("    {");
            sb.AppendLine("        public MsgReq WrapRequest<TRequest>(TRequest request, string openId, CMD cmd)");
            sb.AppendLine("        {");
            sb.AppendLine("            if (request == null) { Debug.LogError(\"[DefaultProtocolRequestWrapper] 请求为 null\"); return null; }");
            sb.AppendLine("            var msgReq = new MsgReq { StMsgHead = new MsgHead { ICmd = (int)cmd, SzOpenId = openId ?? string.Empty } };");
            sb.AppendLine("            var t = typeof(TRequest);");
            sb.AppendLine();
            foreach (var kv in info.RequestToField.OrderBy(x => x.Key))
            {
                sb.AppendLine($"            if (t == typeof({kv.Key})) {{ msgReq.{kv.Value} = request as {kv.Key}; return msgReq; }}");
            }
            sb.AppendLine();
            sb.AppendLine("            Debug.LogWarning($\"[DefaultProtocolRequestWrapper] 不支持的请求类型: {t.Name}\");");
            sb.AppendLine("            return msgReq;");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            WriteFile(outputDir, "DefaultProtocolRequestWrapper.cs", sb.ToString());
        }

        private static void GenerateResponseExtractor(ProtoInfo info, string outputDir)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using System;");
            sb.AppendLine("using CS;");
            sb.AppendLine("using Game.Com.Network.Protocol;");
            sb.AppendLine("using UnityEngine;");
            sb.AppendLine();
            sb.AppendLine("namespace Game.Com.Network.Generated.Protocol");
            sb.AppendLine("{");
            sb.AppendLine("    /// <summary>默认协议响应提取器（自动生成）</summary>");
            sb.AppendLine("    public class DefaultProtocolResponseExtractor : IProtocolResponseExtractor");
            sb.AppendLine("    {");
            sb.AppendLine("        public TResponse ExtractResponse<TResponse>(MsgRsp msgRsp)");
            sb.AppendLine("        {");
            sb.AppendLine("            if (msgRsp == null) { Debug.LogError(\"[DefaultProtocolResponseExtractor] MsgRsp 为 null\"); return default; }");
            sb.AppendLine("            if (msgRsp.IError != 0) throw new Exception($\"服务器返回错误码: {(ERR_CODE)msgRsp.IError}\");");
            sb.AppendLine("            var responseType = typeof(TResponse);");
            sb.AppendLine();
            foreach (var kv in info.ResponseToField.OrderBy(x => x.Key))
            {
                sb.AppendLine($"            if (responseType == typeof({kv.Key})) return (TResponse)(object)(msgRsp.{kv.Value} ?? new {kv.Key}());");
            }
            sb.AppendLine();
            sb.AppendLine("            Debug.LogWarning($\"[DefaultProtocolResponseExtractor] 不支持的响应类型: {responseType.Name}\");");
            sb.AppendLine("            return default;");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            WriteFile(outputDir, "DefaultProtocolResponseExtractor.cs", sb.ToString());
        }

        private static void GenerateProtocolHandler(string outputDir)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using Game.Com.Network.Protocol;");
            sb.AppendLine();
            sb.AppendLine("namespace Game.Com.Network.Generated.Protocol");
            sb.AppendLine("{");
            sb.AppendLine("    /// <summary>默认协议处理器（自动生成）</summary>");
            sb.AppendLine("    [System.Serializable]");
            sb.AppendLine("    public class DefaultProtocolHandler : IProtocolHandler");
            sb.AppendLine("    {");
            sb.AppendLine("        private IProtocolCmdMapper         _cmd  = new DefaultProtocolCmdMapper();");
            sb.AppendLine("        private IProtocolEndpointResolver  _ep   = new DefaultProtocolEndpointResolver();");
            sb.AppendLine("        private IProtocolRequestWrapper    _req  = new DefaultProtocolRequestWrapper();");
            sb.AppendLine("        private IProtocolResponseExtractor _rsp  = new DefaultProtocolResponseExtractor();");
            sb.AppendLine();
            sb.AppendLine("        public IProtocolCmdMapper         CmdMapper         => _cmd  ??= new DefaultProtocolCmdMapper();");
            sb.AppendLine("        public IProtocolEndpointResolver  EndpointResolver  => _ep   ??= new DefaultProtocolEndpointResolver();");
            sb.AppendLine("        public IProtocolRequestWrapper    RequestWrapper    => _req  ??= new DefaultProtocolRequestWrapper();");
            sb.AppendLine("        public IProtocolResponseExtractor ResponseExtractor => _rsp  ??= new DefaultProtocolResponseExtractor();");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            WriteFile(outputDir, "DefaultProtocolHandler.cs", sb.ToString());
        }

        private static void WriteFile(string dir, string fileName, string content)
        {
            var path = Path.Combine(dir, fileName);
            File.WriteAllText(path, content, Encoding.UTF8);
            Debug.Log($"[ProtocolHandlerGenerator] 已生成: {path}");
        }

        // ─── 命名转换 ──────────────────────────────────────

        private static string ToPascalCase(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            if (char.IsUpper(s[0])) return s;
            return char.ToUpper(s[0]) + s.Substring(1);
        }

        private static string ToSnakeCase(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && char.IsUpper(s[i])) sb.Append('_');
                sb.Append(char.ToUpper(s[i]));
            }
            return sb.ToString();
        }

        private static string SnakeToPascal(string snake)
        {
            if (string.IsNullOrEmpty(snake)) return snake;
            var parts = snake.Split('_');
            var sb = new StringBuilder();
            foreach (var p in parts)
                if (!string.IsNullOrEmpty(p))
                    sb.Append(char.ToUpper(p[0]) + p.Substring(1).ToLower());
            return sb.ToString();
        }

        // ─── 路径解析 ──────────────────────────────────────

        private static string ResolveProtoRoot(string projectPath)
        {
            var saved = EditorPrefs.GetString(PrefKeyProtoRoot, "");
            if (IsValidProtoRoot(saved)) return saved;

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

            EditorUtility.DisplayDialog("Protocol Generator",
                "未找到 ChessProtocol 目录。\n请先执行 Tools/NumberBattle/Proto/Set Chess Proto Folder。", "OK");
            return null;
        }

        private static bool IsValidProtoRoot(string dir) =>
            !string.IsNullOrEmpty(dir) && Directory.Exists(dir) &&
            File.Exists(Path.Combine(dir, "client.proto"));
    }
}
#endif
