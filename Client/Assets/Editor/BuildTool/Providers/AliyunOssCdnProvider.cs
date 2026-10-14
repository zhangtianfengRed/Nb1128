#if ALIYUN_OSS
using System;
using System.IO;
using System.Security.Cryptography;

namespace BuildTool.Providers
{
    internal sealed class AliyunOssCdnProvider : ICdnProvider
    {
        private readonly object _client;
        private readonly string _bucket;
        private readonly bool _useMd5;
        private const string MetaMd5Key = "md5";

        internal static bool IsSdkPresent()
        {
            // 软依赖：即使定义了 ALIYUN_OSS，也可能还未导入 DLL（CI/本地环境常见误配）。
            // 这里用反射检测类型是否存在，避免“有宏无 DLL”直接编译失败。
            return GetOssClientType() != null && GetObjectMetadataType() != null;
        }

        internal AliyunOssCdnProvider(string endpoint, string bucket, bool useMd5)
        {
            var accessKeyId = Environment.GetEnvironmentVariable("ALIYUN_OSS_ACCESS_KEY_ID");
            var accessKeySecret = Environment.GetEnvironmentVariable("ALIYUN_OSS_ACCESS_KEY_SECRET");

            if (string.IsNullOrEmpty(accessKeyId) || string.IsNullOrEmpty(accessKeySecret))
                throw new InvalidOperationException("Missing ALIYUN_OSS_ACCESS_KEY_ID or ALIYUN_OSS_ACCESS_KEY_SECRET.");

            if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(bucket))
                throw new InvalidOperationException("Missing Aliyun endpoint or bucket. Please set aliyunEndpoint/aliyunBucket in BuildToolConfig.");

            if (!IsSdkPresent())
                throw new InvalidOperationException("Aliyun OSS SDK 未安装/未导入：请执行 Tools/BuildTool/阿里云 安装OSS SDK。");

            _client = CreateOssClient(endpoint, accessKeyId, accessKeySecret);
            _bucket = bucket;
            _useMd5 = useMd5;
        }

        public string Name => "Aliyun";

        public bool UploadFolder(string localFolder, string remotePrefix, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (!Directory.Exists(localFolder))
            {
                errorMessage = $"Local folder not found: {localFolder}";
                return false;
            }

            var files = Directory.GetFiles(localFolder, "*", SearchOption.AllDirectories);
            foreach (var file in files)
            {
                var relativePath = GetRelativePath(localFolder, file);
                var key = CombineKey(remotePrefix, relativePath);

                var md5Hex = _useMd5 ? ComputeMd5Hex(file) : string.Empty;
                if (_useMd5 && IsSameOnServer(md5Hex, key))
                    continue;

                using (var fs = File.OpenRead(file))
                {
                    var meta = CreateObjectMetadata();
                    if (_useMd5 && !string.IsNullOrEmpty(md5Hex))
                    {
                        // Note: ETag equals MD5 only for single-part uploads; store our own md5 for reliable "skip" checks.
                        SetUserMetadata(meta, MetaMd5Key, md5Hex);
                    }

                    PutObject(_client, _bucket, key, fs, meta);
                }
            }

            return true;
        }

        private bool IsSameOnServer(string localMd5Hex, string key)
        {
            try
            {
                var meta = GetObjectMetadata(_client, _bucket, key);

                if (TryGetUserMetadata(meta, MetaMd5Key, out var remoteMd5))
                    return string.Equals(localMd5Hex, remoteMd5 ?? string.Empty, StringComparison.OrdinalIgnoreCase);

                // Fallback: ETag (may mismatch for multipart uploads)
                var etag = (GetETag(meta) ?? string.Empty).Trim('\"');
                return string.Equals(localMd5Hex, etag, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (IsOssException(ex))
            {
                return false;
            }
            catch
            {
                return false;
            }
        }

        private static Type GetOssClientType()
        {
            // Aliyun.OSS.dll 的默认程序集名通常为 "Aliyun.OSS"
            return Type.GetType("Aliyun.OSS.OssClient, Aliyun.OSS");
        }

        private static Type GetObjectMetadataType()
        {
            return Type.GetType("Aliyun.OSS.ObjectMetadata, Aliyun.OSS");
        }

        private static Type GetOssExceptionType()
        {
            return Type.GetType("Aliyun.OSS.Common.OssException, Aliyun.OSS");
        }

        private static bool IsOssException(Exception ex)
        {
            if (ex == null) return false;
            var t = GetOssExceptionType();
            return t != null && t.IsInstanceOfType(ex);
        }

        private static object CreateOssClient(string endpoint, string accessKeyId, string accessKeySecret)
        {
            var t = GetOssClientType();
            if (t == null) throw new InvalidOperationException("Aliyun.OSS.OssClient 类型不存在（SDK 未导入）。");
            return Activator.CreateInstance(t, endpoint, accessKeyId, accessKeySecret);
        }

        private static object CreateObjectMetadata()
        {
            var t = GetObjectMetadataType();
            if (t == null) throw new InvalidOperationException("Aliyun.OSS.ObjectMetadata 类型不存在（SDK 未导入）。");
            return Activator.CreateInstance(t);
        }

        private static void PutObject(object client, string bucket, string key, Stream stream, object meta)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            var ct = client.GetType();
            var mt = meta?.GetType();
            var mi = ct.GetMethod("PutObject", new[] { typeof(string), typeof(string), typeof(Stream), mt });
            if (mi == null) throw new MissingMethodException(ct.FullName, "PutObject(bucket,key,Stream,ObjectMetadata)");
            mi.Invoke(client, new object[] { bucket, key, stream, meta });
        }

        private static object GetObjectMetadata(object client, string bucket, string key)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            var ct = client.GetType();
            var mi = ct.GetMethod("GetObjectMetadata", new[] { typeof(string), typeof(string) });
            if (mi == null) throw new MissingMethodException(ct.FullName, "GetObjectMetadata(bucket,key)");
            return mi.Invoke(client, new object[] { bucket, key });
        }

        private static string GetETag(object meta)
        {
            if (meta == null) return string.Empty;
            var p = meta.GetType().GetProperty("ETag");
            return p?.GetValue(meta) as string ?? string.Empty;
        }

        private static void SetUserMetadata(object meta, string key, string value)
        {
            if (meta == null) return;
            var p = meta.GetType().GetProperty("UserMetadata");
            var dict = p?.GetValue(meta);
            if (dict == null) return;

            // 兼容泛型/非泛型 IDictionary
            if (dict is System.Collections.IDictionary idict)
            {
                idict[key] = value;
                return;
            }

            // 尝试调用 Add(string,string)
            var add = dict.GetType().GetMethod("Add", new[] { typeof(string), typeof(string) });
            if (add != null)
            {
                add.Invoke(dict, new object[] { key, value });
                return;
            }

            // 尝试 indexer set_Item(string,string)
            var setItem = dict.GetType().GetMethod("set_Item", new[] { typeof(string), typeof(string) });
            setItem?.Invoke(dict, new object[] { key, value });
        }

        private static bool TryGetUserMetadata(object meta, string key, out string value)
        {
            value = string.Empty;
            if (meta == null) return false;
            var p = meta.GetType().GetProperty("UserMetadata");
            var dict = p?.GetValue(meta);
            if (dict == null) return false;

            if (dict is System.Collections.IDictionary idict)
            {
                if (!idict.Contains(key)) return false;
                value = idict[key] as string ?? string.Empty;
                return true;
            }

            // TryGetValue(string, out string)
            var mi = dict.GetType().GetMethod("TryGetValue");
            if (mi != null)
            {
                var ps = mi.GetParameters();
                if (ps.Length == 2 && ps[0].ParameterType == typeof(string) && ps[1].IsOut)
                {
                    object[] args = { key, null };
                    var ok = (bool)mi.Invoke(dict, args);
                    value = args[1] as string ?? string.Empty;
                    return ok;
                }
            }

            // ContainsKey + get_Item
            var containsKey = dict.GetType().GetMethod("ContainsKey", new[] { typeof(string) });
            if (containsKey != null && (bool)containsKey.Invoke(dict, new object[] { key }))
            {
                var getItem = dict.GetType().GetMethod("get_Item", new[] { typeof(string) });
                if (getItem != null)
                {
                    value = getItem.Invoke(dict, new object[] { key }) as string ?? string.Empty;
                    return true;
                }
            }

            return false;
        }

        private static string GetRelativePath(string root, string fullPath)
        {
            var rootNorm = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var fullNorm = Path.GetFullPath(fullPath);
            if (!fullNorm.StartsWith(rootNorm, StringComparison.OrdinalIgnoreCase))
                return Path.GetFileName(fullPath);

            var rel = fullNorm.Substring(rootNorm.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return rel.Replace('\\', '/');
        }

        private static string CombineKey(string prefix, string relativePath)
        {
            var p = (prefix ?? string.Empty).Trim().Trim('/');
            var r = (relativePath ?? string.Empty).Trim().TrimStart('/');
            return string.IsNullOrEmpty(p) ? r : $"{p}/{r}";
        }

        private static string ComputeMd5Hex(string filePath)
        {
            using (var md5 = MD5.Create())
            using (var stream = File.OpenRead(filePath))
            {
                var hash = md5.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
#else
// Stub to keep compilation when SDK isn't installed.
namespace BuildTool.Providers
{
    internal sealed class AliyunOssCdnProvider : ICdnProvider
    {
        internal static bool IsSdkPresent() => false;

        // Keep the same ctor signature as the real implementation so the factory can compile
        // even when ALIYUN_OSS (Aliyun OSS SDK) isn't installed.
        internal AliyunOssCdnProvider(string endpoint, string bucket, bool useMd5)
        {
        }

        public string Name => "Aliyun";
        public bool UploadFolder(string localFolder, string remotePrefix, out string errorMessage)
        {
            errorMessage = "Aliyun OSS SDK 未安装：请执行 Tools/BuildTool/阿里云 安装OSS SDK。";
            return false;
        }
    }
}
#endif

