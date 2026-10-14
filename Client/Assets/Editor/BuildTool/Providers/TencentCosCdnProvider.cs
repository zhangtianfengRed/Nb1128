#if TENCENT_COS
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using COSXML;
using COSXML.Auth;
using COSXML.Model.Object;

namespace BuildTool.Providers
{
    internal sealed class TencentCosCdnProvider : ICdnProvider
    {
        private const string MetaMd5Header = "x-cos-meta-md5";

        private readonly CosXmlServer _cos;
        private readonly string _bucket;
        private readonly string _region;
        private readonly bool _useMd5;

        internal static bool IsSdkPresent() => true;

        internal TencentCosCdnProvider(
            string region,
            string bucket,
            bool useMd5,
            string appId,
            bool isHttps,
            string endpointSuffix,
            string host)
        {
            var secretId = Environment.GetEnvironmentVariable("TENCENT_COS_SECRET_ID");
            var secretKey = Environment.GetEnvironmentVariable("TENCENT_COS_SECRET_KEY");

            if (string.IsNullOrEmpty(secretId) || string.IsNullOrEmpty(secretKey))
                throw new InvalidOperationException("Missing TENCENT_COS_SECRET_ID or TENCENT_COS_SECRET_KEY.");

            if (string.IsNullOrEmpty(region) || string.IsNullOrEmpty(bucket))
                throw new InvalidOperationException("Missing Tencent COS region or bucket. Please set tencentCosRegion/tencentCosBucket in BuildToolConfig.");

            var builder = new CosXmlConfig.Builder()
                .SetRegion(region)
                .IsHttps(isHttps);

            if (!string.IsNullOrWhiteSpace(appId))
                builder.SetAppid(appId.Trim());
            if (!string.IsNullOrWhiteSpace(endpointSuffix))
                builder.SetEndpointSuffix(endpointSuffix.Trim());
            if (!string.IsNullOrWhiteSpace(host))
                builder.SetHost(host.Trim());

            var config = builder.Build();
            var cred = new DefaultQCloudCredentialProvider(secretId, secretKey, 600);

            _cos = new CosXmlServer(config, cred);
            _bucket = bucket;
            _region = region;
            _useMd5 = useMd5;
        }

        public string Name => "TencentCos";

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

                var req = new PutObjectRequest(_bucket, key, file)
                {
                    Region = _region
                };

                if (_useMd5 && !string.IsNullOrEmpty(md5Hex))
                {
                    // Store our own md5 for reliable "skip" checks.
                    req.SetRequestHeader(MetaMd5Header, md5Hex);
                }

                _cos.PutObject(req);
            }

            return true;
        }

        private bool IsSameOnServer(string localMd5Hex, string key)
        {
            try
            {
                var req = new HeadObjectRequest(_bucket, key)
                {
                    Region = _region
                };
                var res = _cos.HeadObject(req);

                if (TryGetHeader(res, MetaMd5Header, out var remoteMd5))
                    return string.Equals(localMd5Hex, remoteMd5, StringComparison.OrdinalIgnoreCase);

                // Fallback: ETag (may mismatch for multipart uploads)
                var etag = (res.eTag ?? string.Empty).Trim('\"');
                return string.Equals(localMd5Hex, etag, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static bool TryGetHeader(HeadObjectResult res, string name, out string value)
        {
            value = null;
            var headers = res?.responseHeaders;
            if (headers == null) return false;

            foreach (KeyValuePair<string, List<string>> kv in headers)
            {
                if (!string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (kv.Value != null && kv.Value.Count > 0)
                {
                    value = kv.Value[0];
                    return !string.IsNullOrEmpty(value);
                }

                return false;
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
    internal sealed class TencentCosCdnProvider : ICdnProvider
    {
        internal static bool IsSdkPresent() => false;

        internal TencentCosCdnProvider(
            string region,
            string bucket,
            bool useMd5,
            string appId,
            bool isHttps,
            string endpointSuffix,
            string host)
        {
        }

        public string Name => "TencentCos";

        public bool UploadFolder(string localFolder, string remotePrefix, out string errorMessage)
        {
            errorMessage = "Tencent COS SDK 未安装：请执行 Tools/BuildTool/腾讯云 安装COS SDK。";
            return false;
        }
    }
}
#endif

