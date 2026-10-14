using System.IO;
using NUnit.Framework;
using UnityEngine;

public sealed class WeChatXbgjVariantContractTests
{
    [Test]
    public void XbgjConfig_HasOwnAdsDataNexusAndNoBorrowedUmeng()
    {
        string text = File.ReadAllText(Path.Combine(Application.dataPath,
            "Editor/BuildTool/Configs/BuildToolConfig_WX_Xbgj.asset"));
        Assert.That(text, Does.Contain("appId: wxa0fa3d9adafd5eea")
            .And.Contain("wechatAppId: wxa0fa3d9adafd5eea")
            .And.Contain("cdnBaseUrl: https://static2.zcoregames.com/xiaobinggongjianzhan2026")
            .And.Contain("cdnPrefixPattern: v{version}/{platform}_Xbgj")
            .And.Contain("outputRoot: BuildOutputXbgj")
            .And.Contain("addressablesBuildPath: BuildArtifactsXbgj/ServerData")
            .And.Contain("wechatProjectOutputDir: WXProjXbgj")
            .And.Contain("wechatMemorySizeMb: 496")
            .And.Contain("wechatRewardedAdId: adunit-f4771f06c076756a")
            .And.Contain("wechatNativeAdId: adunit-a83a25e1f894dd71")
            .And.Contain("tencentAdsUserActionSetId: 1223599063")
            .And.Contain("tencentAdsSecretEnvVarName: DATANEXUS_XBGJ_SECRET_KEY")
            .And.Contain("steps: Init,AddressablesBuild,PlayerBuild,PostProcess,TencentAdsInject")
            .And.Not.Contain("UmengInject")
            .And.Not.Contain("xiaobingclg2026")
            .And.Not.Contain("cuipigongjianzhan2026")
            .And.Not.Contain("bubuguoxianguang2026")
            .And.Not.Contain("1223883256").And.Not.Contain("1223632890"));
    }
}
