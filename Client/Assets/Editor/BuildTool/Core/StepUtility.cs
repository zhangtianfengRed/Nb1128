using System;

namespace BuildTool.Core
{
    internal static class StepUtility
    {
        internal static bool IsEnabled(BuildContext context, string stepName)
        {
            if (string.IsNullOrWhiteSpace(context.StepsCsv))
                return true;

            var parts = context.StepsCsv.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                if (string.Equals(p.Trim(), stepName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}

