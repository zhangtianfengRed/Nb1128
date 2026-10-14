using System;
using System.IO;
using BuildTool.Config;
using BuildTool.Editor;
using NUnit.Framework;
using UnityEditor;

public sealed class DataNexusAutoTrackTests
{
    [TestCase("Xiaobing", true)]
    [TestCase("Cuipi", true)]
    [TestCase("Bubu", true)]
    [TestCase("Tianqiong", true)]
    [TestCase("Gongcheng", true)]
    [TestCase("Xbgj", true)]
    [TestCase("Zhenqian", true)]
    [TestCase("Yiqichong", true)]
    [TestCase("Shouxin", true)]
    [TestCase("Dingfeng", true)]
    [TestCase("Shilian", true)]
    public void AutoTrack_IsOptedInPerProduct(string product, bool expected)
    {
        var config = AssetDatabase.LoadAssetAtPath<BuildToolConfig>(
            "Assets/Editor/BuildTool/Configs/BuildToolConfig_WX_" + product + ".asset");
        Assert.That(config, Is.Not.Null);
        Assert.That(config.tencentAdsAutoTrack, Is.EqualTo(expected));
        if (product == "Xiaobing")
        {
            Assert.That(config.wechatAppId, Is.EqualTo("wx5cefe41aeab223dc"));
            Assert.That(config.tencentAdsUserActionSetId, Is.EqualTo("1223883256"));
        }
        else if (product == "Cuipi")
        {
            Assert.That(config.wechatAppId, Is.EqualTo("wx4d6062397df765c0"));
            Assert.That(config.tencentAdsUserActionSetId, Is.EqualTo("1223632890"));
            Assert.That(config.tencentAdsSecretEnvVarName, Is.EqualTo("DATANEXUS_CUIPI_SECRET_KEY"));
        }
        else if (product == "Xbgj")
        {
            Assert.That(config.wechatAppId, Is.EqualTo("wxa0fa3d9adafd5eea"));
            Assert.That(config.tencentAdsUserActionSetId, Is.EqualTo("1223599063"));
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void InjectedFlag_UsesBuildOptionAndReplacesStaleMode(bool autoTrack)
    {
        string dir = Path.Combine(Path.GetTempPath(), "numberbattle-auto-track-" + Guid.NewGuid().ToString("N"));
        string file = Path.Combine(dir, "game.js");
        Directory.CreateDirectory(dir);
        try
        {
            string payload = "GameGlobal.keep = true;\n//" + new string('x', 1200);
            File.WriteAllText(file, payload);
            Assert.That(TencentAdsInjectorApi.TryInject(file, "wx-test", "1",
                new string('a', 32), false, out string firstError, !autoTrack), Is.True, firstError);
            Assert.That(TencentAdsInjectorApi.TryInject(file, "wx-test", "1",
                new string('a', 32), false, out string error, autoTrack), Is.True, error);
            string result = File.ReadAllText(file);
            string value = autoTrack ? "true" : "false";
            Assert.That(result, Does.Contain("auto_track: " + value + ",")
                .And.Contain("if (!" + value + ")")
                .And.Contain(payload)
                .And.Not.Contain("/*AUTO_TRACK*/"));
        }
        finally { Directory.Delete(dir, true); }
    }
}
