using System;
using System.IO;
using System.Text.RegularExpressions;
using BuildTool.Config;
using BuildTool.Editor;
using NUnit.Framework;
using UnityEngine;

public sealed class WeChatCuipiXiaobingVariantContractTests
{
    [Test]
    public void CuipiConfig_IsProductScopedAndUsesNextVersion()
    {
        string text = File.ReadAllText(Path.Combine(Application.dataPath,
            "Editor", "BuildTool", "Configs", "BuildToolConfig_WX_Cuipi.asset"));

        Match version = Regex.Match(text, @"(?m)^\s*buildVersion:\s*0\.0\.(\d+)\s*$");
        Assert.That(version.Success, Is.True, "Cuipi config must contain a three-part 0.0.x version.");
        Assert.That(int.Parse(version.Groups[1].Value), Is.GreaterThanOrEqualTo(12),
            "Cuipi must stay above the previously uploaded 0.0.11 test build.");

        Assert.That(text, Does.Contain("outputRoot: BuildOutputCuipi")
                .And.Contain("addressablesBuildPath: ServerData")
            .And.Contain("wechatProjectOutputDir: WXProjCuipi")
            .And.Contain("cdnBaseUrl: https://static2.zcoregames.com/cuipigongjianzhan2026")
            .And.Contain("cdnPrefixPattern: v{version}/{platform}_Cuipi")
            .And.Contain("appId: wx4d6062397df765c0")
            .And.Contain("wechatAppId: wx4d6062397df765c0")
            .And.Contain("wechatRewardedAdId: adunit-1e6c9afc820aea68")
            .And.Contain("wechatNativeAdId: adunit-9b5c3378a5bfa47c")
            .And.Contain("tencentAdsUserActionSetId: 1223632890")
            .And.Contain("tencentAdsAutoTrack: 1")
            .And.Contain("tencentAdsSecretEnvVarName: DATANEXUS_CUIPI_SECRET_KEY")
            .And.Not.Contain("xiaobingclg2026"));
    }

    [Test]
    public void CuipiSecret_DoesNotFallBackToXiaobingGenericSecret()
    {
        const string genericName = "DATANEXUS_SECRET_KEY";
        const string cuipiName = "DATANEXUS_CUIPI_SECRET_KEY";
        string oldGeneric = Environment.GetEnvironmentVariable(genericName, EnvironmentVariableTarget.Process);
        string oldCuipi = Environment.GetEnvironmentVariable(cuipiName, EnvironmentVariableTarget.Process);
        var config = ScriptableObject.CreateInstance<BuildToolConfig>();
        try
        {
            Environment.SetEnvironmentVariable(genericName, new string('a', 32), EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable(cuipiName, null, EnvironmentVariableTarget.Process);
            config.tencentAdsSecretEnvVarName = cuipiName;

            bool ok = DataNexusSecretEnvironment.TryResolve(config, out string resolved,
                out string resolvedName, out string error);

            Assert.That(ok, Is.False);
            Assert.That(resolved, Is.Empty);
            Assert.That(resolvedName, Is.EqualTo(cuipiName));
            Assert.That(error, Does.Contain(cuipiName));
        }
        finally
        {
            Environment.SetEnvironmentVariable(genericName, oldGeneric, EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable(cuipiName, oldCuipi, EnvironmentVariableTarget.Process);
            UnityEngine.Object.DestroyImmediate(config);
        }
    }

    [Test]
    public void AddressablesOverride_IsRestoredAfterWholePipeline()
    {
        string step = File.ReadAllText(Path.Combine(Application.dataPath,
            "Editor", "BuildTool", "Steps", "AddressablesBuildStep.cs"));

        Assert.That(step, Does.Contain("context.Finalizers.Add")
            .And.Contain("remoteRestore.Restore()")
            .And.Contain("builtinRestore.Restore()")
            .And.Not.Contain("addressables.remote.persisted"));
    }

    [Test]
    public void LoadingScene_UsesDedicatedCuipiLogoAndAppIdRules()
    {
        string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes", "Loading.unity"));
        const string cuipiGuid = "9c4bc9ca91524ff9aa6be88e61b4eb51";
        const string xiaobingGuid = "275bb9c930449644ba99abd2ab14c744";

        Assert.That(scene, Does.Contain("remark: WeChat Cuipi icon")
            .And.Contain("remark: WeChat Cuipi app icon")
            .And.Contain("remark: Hide Xiaobing icon for Cuipi app")
            .And.Contain("appIds: wx4d6062397df765c0")
            .And.Contain("guid: " + cuipiGuid)
            .And.Contain("guid: " + xiaobingGuid));
        Assert.That(Regex.Matches(scene, Regex.Escape("guid: " + cuipiGuid)).Count, Is.EqualTo(1));
    }

    [Test]
    public void CuipiLogo_IsTransparentAndPreservesSoldierUpperArtwork()
    {
        string root = Path.Combine(Application.dataPath, "Resources1", "GUI", "Loading");
        Texture2D source = LoadPng(Path.Combine(root, "Title 5.png"));
        Texture2D cuipi = LoadPng(Path.Combine(root, "Title Cuipi.png"));
        try
        {
            Assert.That(cuipi.width, Is.EqualTo(source.width));
            Assert.That(cuipi.height, Is.EqualTo(source.height));
            var sourcePixels = source.GetPixels32();
            var cuipiPixels = cuipi.GetPixels32();
            int topRows = source.height - 760;
            for (int y = topRows; y < source.height; y++)
            {
                int row = y * source.width;
                for (int x = 0; x < source.width; x++)
                    Assert.That(cuipiPixels[row + x], Is.EqualTo(sourcePixels[row + x]));
            }

            Assert.That(cuipiPixels[0].a, Is.Zero);
            Assert.That(cuipiPixels[source.width - 1].a, Is.Zero);
            Assert.That(cuipiPixels[(source.height - 1) * source.width].a, Is.Zero);
            Assert.That(cuipiPixels[cuipiPixels.Length - 1].a, Is.Zero);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(source);
            UnityEngine.Object.DestroyImmediate(cuipi);
        }
    }

    private static Texture2D LoadPng(string path)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false), Is.True, path);
        return texture;
    }
}
