using System;
using BuildTool.Core;

namespace BuildTool.Providers
{
    internal static class CdnProviderRegistry
    {
        internal static bool TryCreate(BuildContext context, out ICdnProvider provider, out string error)
        {
            provider = null;
            error = string.Empty;

            if (string.IsNullOrEmpty(context.CdnProvider) || string.Equals(context.CdnProvider, "None", StringComparison.OrdinalIgnoreCase))
                return true;

            if (string.Equals(context.CdnProvider, "LocalFolder", StringComparison.OrdinalIgnoreCase))
            {
                provider = new LocalFolderCdnProvider(context.Config.cdnLocalFolder);
                return true;
            }

            if (string.Equals(context.CdnProvider, AliyunOssProviderFactory.ProviderName, StringComparison.OrdinalIgnoreCase))
            {
                return AliyunOssProviderFactory.TryCreate(context, out provider, out error);
            }

            if (string.Equals(context.CdnProvider, TencentCosProviderFactory.ProviderName, StringComparison.OrdinalIgnoreCase))
            {
                return TencentCosProviderFactory.TryCreate(context, out provider, out error);
            }

            error = $"Unknown CDN provider: {context.CdnProvider}";
            return false;
        }
    }
}

