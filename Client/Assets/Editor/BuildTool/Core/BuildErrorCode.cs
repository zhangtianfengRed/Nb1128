namespace BuildTool.Core
{
    public enum BuildErrorCode
    {
        Succeeded = 0,

        InvalidArguments = 10,
        InvalidConfiguration = 11,
        RequiresRestart = 12,

        InitFailed = 20,
        AddressablesBuildFailed = 30,
        CDNUploadFailed = 40,
        PlayerBuildFailed = 50,
        PostProcessFailed = 60,
        DeployFailed = 70,

        UnhandledException = 99
    }
}

