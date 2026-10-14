using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BuildTool.Editor;
using NUnit.Framework;
using UnityEngine;

public sealed class WeChatXiaobingAdsDataNexusContractTests
{
    private static string ProjectRoot => Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;

    [Test]
    public void XiaobingConfig_UsesDedicatedIdentityAdsAndDataSource()
    {
        string config = File.ReadAllText(Path.Combine(Application.dataPath,
            "Editor", "BuildTool", "Configs", "BuildToolConfig_WX_Xiaobing.asset"));

        Assert.That(config, Does.Contain("appId: wx5cefe41aeab223dc")
            .And.Contain("wechatAppId: wx5cefe41aeab223dc")
            .And.Contain("wechatRewardedAdId: adunit-4b41d9d1fe79212c")
            .And.Contain("wechatNativeAdId: adunit-a1ecc4676fd12322")
            .And.Contain("tencentAdsUserActionSetId: 1223883256"));
    }

    [Test]
    public void NativeAdId_IsPlumbedButNotAutoShownOrReclassified()
    {
        string runtimeConfig = File.ReadAllText(Path.Combine(Application.dataPath,
            "Src", "Game", "Modules", "Ad", "AdBuildRuntimeConfig.cs"));
        string sync = File.ReadAllText(Path.Combine(Application.dataPath,
            "Editor", "BuildTool", "Core", "AdRuntimeConfigSync.cs"));
        string wrapper = File.ReadAllText(Path.Combine(Application.dataPath,
            "Src", "Game", "Modules", "Ad", "Platform", "WXAdWrapper.cs"));

        Assert.That(runtimeConfig, Does.Contain("wechat_native_id")
            .And.Contain("GetWeChatNativeId"));
        Assert.That(sync, Does.Contain("wechat_native_id")
            .And.Contain("wechatNativeAdId"));
        Assert.That(wrapper, Does.Not.Contain("GetWeChatNativeId")
            .And.Not.Contain("CreateCustomAd"),
            "Native/custom ad must remain configuration-only until a business UI placement is approved.");
        Assert.That(wrapper, Does.Contain("DEFAULT_REWARDED_ID = \"\"")
            .And.Not.Contain("DEFAULT_REWARDED_ID = \"adunit-"),
            "A missing build config must not fall back to another WeChat product's rewarded placement.");
    }

    [Test]
    public void DataNexusInjection_UsesNumericPerBuildIdAndEnvironmentSecret()
    {
        string injector = File.ReadAllText(Path.Combine(Application.dataPath,
            "Editor", "BuildTool", "Editor", "TencentAdsInjectorApi.cs"));
        string step = File.ReadAllText(Path.Combine(Application.dataPath,
            "Editor", "BuildTool", "Steps", "TencentAdsInjectStep.cs"));

        Assert.That(injector, Does.Contain("user_action_set_id: /*USER_ACTION_SET_ID*/,")
            .And.Not.Contain("user_action_set_id: '/*USER_ACTION_SET_ID*/'")
            .And.Contain("long.TryParse")
            .And.Contain("IsValidSecretKey"));
        Assert.That(step, Does.Contain("context.Config.tencentAdsUserActionSetId")
            .And.Contain("DataNexusSecretEnvironment.TryResolve(context.Config")
            .And.Contain("context.Config.wechatAppId ?? string.Empty")
            .And.Contain("fallbackAppId = (context.Config.appId ?? string.Empty).Trim()")
            .And.Contain("Skip: DataNexus user action set id is not configured for this build."));
    }

    [Test]
    public void DataNexusInjection_ReplacesStaleTaggedBlock()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "numberbattle-datanexus-contract-" + Guid.NewGuid().ToString("N"));
        string gameJs = Path.Combine(tempDir, "game.js");
        Directory.CreateDirectory(tempDir);
        try
        {
            string stale = "// [TENCENT ADS INJECT START]\n" +
                           "var staleConfig = { user_action_set_id: 1, appid: 'wx-stale' };\n" +
                           "// [TENCENT ADS INJECT END]\n";
            string originalPayload = "GameGlobal.keepOriginalPayload = function () { return true; };\n" + new string('x', 1200);
            File.WriteAllText(gameJs, stale + originalPayload);

            bool ok = TencentAdsInjectorApi.TryInject(
                gameJs, "wx-fresh", "1223883256", new string('a', 32), false, out string error);
            Assert.That(ok, Is.True, error);

            string injected = File.ReadAllText(gameJs);
            Assert.That(Regex.Matches(injected, Regex.Escape("// [TENCENT ADS INJECT START]")).Count, Is.EqualTo(1));
            Assert.That(injected, Does.Contain("user_action_set_id: 1223883256,")
                .And.Contain("appId = 'wx-fresh'")
                .And.Contain(originalPayload)
                .And.Not.Contain("wx-stale"));
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    [Test]
    public void DataNexusInjection_MissingOrInvalidSecretFailsClosed()
    {
        string unusedGameJs = Path.Combine(Path.GetTempPath(), "game.js");

        Assert.That(TencentAdsInjectorApi.TryInject(
            unusedGameJs, "wx-test", "1223883256", string.Empty, false, out string missingError), Is.False);
        Assert.That(missingError, Does.Contain("DATANEXUS_SECRET_KEY"));

        Assert.That(TencentAdsInjectorApi.TryInject(
            unusedGameJs, "wx-test", "1223883256", new string('g', 32), false, out string invalidError), Is.False);
        Assert.That(invalidError, Does.Contain("DATANEXUS_SECRET_KEY"));
    }

    [Test]
    public void SourceAssetsAndDocs_DoNotContainPlaintextDataNexusSecretLiteral()
    {
        string[] roots =
        {
            Application.dataPath,
            Path.Combine(ProjectRoot, "Docs"),
            Path.Combine(ProjectRoot, "production", "reports"),
        };
        var files = roots.Where(Directory.Exists)
            .SelectMany(root => Directory.GetFiles(root, "*.*", SearchOption.AllDirectories))
            .Where(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                           path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ||
                           path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) ||
                           path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ||
                           path.EndsWith(".js", StringComparison.OrdinalIgnoreCase));
        var assignment = new Regex(
            "(?i)(['\"]?secret_key['\"]?\\s*[=:]\\s*['\"]?[0-9a-f]{32}|SecretKey\\s*=\\s*['\"][0-9a-f]{32})");

        string[] offending = files.Where(path => assignment.IsMatch(File.ReadAllText(path))).ToArray();
        Assert.That(offending, Is.Empty,
            "Plaintext DataNexus secrets must not be committed: " + string.Join(", ", offending));
    }
}
