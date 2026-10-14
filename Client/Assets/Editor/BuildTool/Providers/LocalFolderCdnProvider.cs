using System.IO;

namespace BuildTool.Providers
{
    internal sealed class LocalFolderCdnProvider : ICdnProvider
    {
        private readonly string _root;

        internal LocalFolderCdnProvider(string rootFolder)
        {
            _root = rootFolder;
        }

        public string Name => "LocalFolder";

        public bool UploadFolder(string localFolder, string remotePrefix, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (string.IsNullOrEmpty(_root))
            {
                errorMessage = "cdnLocalFolder is empty.";
                return false;
            }

            if (!Directory.Exists(localFolder))
            {
                errorMessage = $"Local folder not found: {localFolder}";
                return false;
            }

            var targetRoot = Path.Combine(_root, remotePrefix ?? string.Empty);
            Directory.CreateDirectory(targetRoot);
            CopyDirectory(localFolder, targetRoot);
            return true;
        }

        private static void CopyDirectory(string sourceDir, string targetDir)
        {
            Directory.CreateDirectory(targetDir);
            foreach (var file in Directory.GetFiles(sourceDir))
            {
                var name = Path.GetFileName(file);
                var dest = Path.Combine(targetDir, name);
                File.Copy(file, dest, true);
            }

            foreach (var dir in Directory.GetDirectories(sourceDir))
            {
                var name = Path.GetFileName(dir);
                var dest = Path.Combine(targetDir, name);
                CopyDirectory(dir, dest);
            }
        }
    }
}

