namespace BuildTool.Providers
{
    internal interface ICdnProvider
    {
        string Name { get; }
        bool UploadFolder(string localFolder, string remotePrefix, out string errorMessage);
    }
}

