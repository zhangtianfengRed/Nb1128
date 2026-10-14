using System;
using BuildTool.Core;

namespace BuildTool.Adapters
{
    internal static class PlatformBuilderRegistry
    {
        internal static bool TryCreate(BuildContext context, out IPlatformBuilder builder, out string error)
        {
            builder = null;
            error = string.Empty;

            if (string.Equals(context.TargetPlatform, "Douyin", StringComparison.OrdinalIgnoreCase))
            {
                builder = new DouyinPlatformBuilder();
                return true;
            }

            if (string.Equals(context.TargetPlatform, "WeChat", StringComparison.OrdinalIgnoreCase))
            {
                builder = new WeChatPlatformBuilder();
                return true;
            }

            if (string.Equals(context.TargetPlatform, "WebGL", StringComparison.OrdinalIgnoreCase))
            {
                builder = new WebGLPlatformBuilder();
                return true;
            }

            error = $"No platform builder registered for {context.TargetPlatform}.";
            return false;
        }
    }
}

