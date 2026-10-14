using BuildTool.Core;

namespace BuildTool.Providers
{
    internal static class TencentCosProviderFactory
    {
        internal const string ProviderName = "TencentCos";

        internal static bool TryCreate(BuildContext context, out ICdnProvider provider, out string error)
        {
            provider = null;
            error = string.Empty;

            if (!TencentCosCdnProvider.IsSdkPresent())
            {
                error = "Tencent COS SDK 未安装/未导入：请执行 Tools/BuildTool/腾讯云 安装COS SDK。";
                return false;
            }

            provider = new TencentCosCdnProvider(
                context.Config.tencentCosRegion,
                context.Config.tencentCosBucket,
                context.Config.cdnUseMd5,
                context.Config.tencentCosAppId,
                context.Config.tencentCosIsHttps,
                context.Config.tencentCosEndpointSuffix,
                context.Config.tencentCosHost);
            return true;
        }
    }
}

