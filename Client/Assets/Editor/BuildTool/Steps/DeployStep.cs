using System;
using BuildTool.Adapters;
using BuildTool.Core;

namespace BuildTool.Steps
{
    internal sealed class DeployStep : IBuildStep
    {
        public string Name => "Deploy";

        public bool IsEnabled(BuildContext context) => StepUtility.IsEnabled(context, Name);

        public StepResult Execute(BuildContext context)
        {
            var start = DateTime.UtcNow;

            if (!context.UploadToPlatform)
                return StepResult.Success(Name, DateTime.UtcNow - start, "UploadToPlatform=false");

            if (!PlatformBuilderRegistry.TryCreate(context, out var builder, out var error))
                return StepResult.Fail(Name, BuildErrorCode.DeployFailed, DateTime.UtcNow - start, error);

            var code = builder.Upload(context);
            if (code != BuildErrorCode.Succeeded)
                return StepResult.Fail(Name, code, DateTime.UtcNow - start, "Upload failed.");

            return StepResult.Success(Name, DateTime.UtcNow - start);
        }
    }
}

