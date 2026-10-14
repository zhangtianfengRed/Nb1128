using System;
using System.Collections.Generic;
using System.Text;
using CS;

namespace Game.Com.Network
{
    /// <summary>
    /// 网络消息捕获缓冲区（线程安全）。供编辑器消息查看器与运行时 WebSocket 层使用。
    /// </summary>
    public static class NetworkMessageLogger
    {
        public enum MessageDirection
        {
            Send,
            Receive,
            Push
        }

        public class MessageRecord
        {
            public int Id;
            public DateTime Timestamp;
            public MessageDirection Direction;
            public int Cmd;
            public string CmdName;
            public int ErrorCode;
            public string Json;
            public int JsonSize;
        }

        private static readonly object Lock = new object();
        private static readonly List<MessageRecord> RecordsInternal = new List<MessageRecord>();
        private static int _nextId;

        public static event Action<MessageRecord> OnRecordAdded;

        public static bool IsPaused { get; set; }

        public static int MaxRecords { get; set; } = 500;

        /// <summary>只读快照（复制），避免编辑器与接收线程并发修改列表。</summary>
        public static IReadOnlyList<MessageRecord> GetRecordsSnapshot()
        {
            lock (Lock)
            {
                var arr = new MessageRecord[RecordsInternal.Count];
                RecordsInternal.CopyTo(arr);
                return arr;
            }
        }

        public static int RecordCount
        {
            get
            {
                lock (Lock)
                {
                    return RecordsInternal.Count;
                }
            }
        }

        public static void LogSend(int cmd, string json)
        {
            if (IsPaused) return;
            var text = json ?? string.Empty;
            Append(new MessageRecord
            {
                Direction = MessageDirection.Send,
                Cmd = cmd,
                CmdName = TryGetCmdName(cmd),
                ErrorCode = 0,
                Json = text,
                JsonSize = Encoding.UTF8.GetByteCount(text)
            });
        }

        public static void LogReceive(int cmd, int errorCode, string json)
        {
            if (IsPaused) return;
            var text = json ?? string.Empty;
            Append(new MessageRecord
            {
                Direction = MessageDirection.Receive,
                Cmd = cmd,
                CmdName = TryGetCmdName(cmd),
                ErrorCode = errorCode,
                Json = text,
                JsonSize = Encoding.UTF8.GetByteCount(text)
            });
        }

        public static void LogPush(int cmd, int errorCode, string json)
        {
            if (IsPaused) return;
            var text = json ?? string.Empty;
            Append(new MessageRecord
            {
                Direction = MessageDirection.Push,
                Cmd = cmd,
                CmdName = TryGetCmdName(cmd),
                ErrorCode = errorCode,
                Json = text,
                JsonSize = Encoding.UTF8.GetByteCount(text)
            });
        }

        public static void Clear()
        {
            lock (Lock)
            {
                RecordsInternal.Clear();
                _nextId = 0;
            }
        }

        private static void Append(MessageRecord record)
        {
            record.Id = 0;
            record.Timestamp = DateTime.UtcNow;

            lock (Lock)
            {
                record.Id = ++_nextId;
                RecordsInternal.Add(record);
                TrimIfNeededLocked();
            }

            try
            {
                OnRecordAdded?.Invoke(record);
            }
            catch
            {
                // 避免监听器异常影响网络层
            }
        }

        private static void TrimIfNeededLocked()
        {
            var max = Math.Max(1, MaxRecords);
            while (RecordsInternal.Count > max)
            {
                RecordsInternal.RemoveAt(0);
            }
        }

        private static string TryGetCmdName(int cmd)
        {
            try
            {
                if (Enum.IsDefined(typeof(CMD), cmd))
                    return ((CMD)cmd).ToString();
            }
            catch
            {
                // ignored
            }

            return cmd.ToString();
        }
    }
}
