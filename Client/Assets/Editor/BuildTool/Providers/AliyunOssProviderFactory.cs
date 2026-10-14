using BuildTool.Config;
using BuildTool.Core;

namespace BuildTool.Providers
{
    internal static class AliyunOssProviderFactory
    {
        internal const string ProviderName = "Aliyun";

        internal static bool TryCreate(BuildContext context, out ICdnProvider provider, out string error)
        {
            provider = null;
            error = string.Empty;

            if (!AliyunOssCdnProvider.IsSdkPresent())
            {
                error = "Aliyun OSS SDK 未安装/未导入：请执行 Tools/BuildTool/阿里云 安装OSS SDK。";
                return false;
            }

            provider = new AliyunOssCdnProvider(
                context.Config.aliyunEndpoint,
                context.Config.aliyunBucket,
                context.Config.cdnUseMd5);
            return true;
        }
    }
}

