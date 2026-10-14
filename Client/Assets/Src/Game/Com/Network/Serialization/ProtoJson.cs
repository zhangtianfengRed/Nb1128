using Google.Protobuf;

namespace Game.Com.Network.Serialization
{
    /// <summary>
    /// Proto 消息的 JSON 序列化工具
    /// 使用 Google.Protobuf.JsonFormatter，保留 proto 原始字段名（snake_case）
    /// </summary>
    public static class ProtoJson
    {
        private static readonly JsonFormatter Formatter = new JsonFormatter(
            JsonFormatter.Settings.Default.WithPreserveProtoFieldNames(true));

        private static readonly JsonParser Parser = new JsonParser(
            JsonParser.Settings.Default.WithIgnoreUnknownFields(true));

        public static string Serialize(IMessage message)
        {
            if (message == null)
                return "{}";
            return Formatter.Format(message);
        }

        public static bool TryDeserialize<T>(string json, out T message)
            where T : class, IMessage<T>, new()
        {
            message = null;
            if (string.IsNullOrWhiteSpace(json))
                return false;
            try
            {
                message = Parser.Parse<T>(json);
                return message != null;
            }
            catch
            {
                return false;
            }
        }
    }
}
