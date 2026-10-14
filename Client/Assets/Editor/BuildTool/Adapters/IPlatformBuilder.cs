using BuildTool.Core;

namespace BuildTool.Adapters
{
    internal interface IPlatformBuilder
    {
        string Name { get; }

        /// <summary>
        /// Ensure scripting define symbols are set for this platform.
        /// Returns true if defines were changed (a compilation/domain reload may be required).
        /// </summary>
        bool SetupDefines(BuildContext context);
        BuildErrorCode BuildPlayer(BuildContext context);
        BuildErrorCode PostProcess(BuildContext context);
        BuildErrorCode Upload(BuildContext context);
    }
}

