using System;
using BuildTool.Adapters;
using BuildTool.Core;

namespace BuildTool.Steps
{
    internal sealed class PostProcessStep : IBuildStep
    {
        public string Name => "PostProcess";

        public bool IsEnabled(BuildContext context) => StepUtility.IsEnabled(context, Name);

        public StepResult Execute(BuildContext context)
        {
            var start = DateTime.UtcNow;

            if (!PlatformBuilderRegistry.TryCreate(context, out var builder, out var error))
                return StepResult.Fail(Name, BuildErrorCode.PostProcessFailed, DateTime.UtcNow - start, error);

            var code = builder.PostProcess(context);
            if (code != BuildErrorCode.Succeeded)
                return StepResult.Fail(Name, code, DateTime.UtcNow - start, "PostProcess failed.");

            return StepResult.Success(Name, DateTime.UtcNow - start);
        }
    }
}

