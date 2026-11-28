using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

public sealed class LoadingLogoVisibilityTests
{
    [Test]
    public void LoadingScene_SerializedTransformLinksAreReciprocal()
    {
        // Check the YAML before Unity can silently repair an orphan during import.
        var yaml = File.ReadAllText("Assets/Scenes/Loading.unity");
        var prefabs = Regex.Matches(yaml,
                @"(?ms)^--- !u!1001 &(\d+)\r?\n(.*?)(?=^--- !u!|\z)").Cast<Match>()
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);
        var transforms = new Dictionary<string, string>();
        foreach (Match block in Regex.Matches(yaml,
                     @"(?ms)^--- !u!(?:4|224) &(\d+)(?: stripped)?\r?\n(.*?)(?=^--- !u!|\z)"))
        {
            var body = block.Groups[2].Value;
            if (!body.Contains("m_Father:"))
            {
                var instance = Regex.Match(body, @"m_PrefabInstance: \{fileID: (\d+)\}").Groups[1].Value;
                Assert.That(prefabs.ContainsKey(instance), Is.True, "Missing prefab instance " + instance);
                var parent = Regex.Match(prefabs[instance], @"m_TransformParent: \{fileID: (\d+)\}").Groups[1].Value;
                Assert.That(parent, Is.Not.Empty, "Missing prefab parent " + instance);
                body += "\nm_Children: []\nm_Father: {fileID: " + parent + "}";
            }
            transforms.Add(block.Groups[1].Value, body);
        }
        Assert.That(transforms.Count, Is.GreaterThan(0));
        foreach (var transform in transforms)
        {
            var father = Regex.Match(transform.Value, @"m_Father: \{fileID: (\d+)\}").Groups[1].Value;
            Assert.That(father, Is.Not.Empty, transform.Key);
            if (father != "0")
            {
                Assert.That(transforms.ContainsKey(father), Is.True, "Missing parent of " + transform.Key);
                Assert.That(SerializedChildren(transforms[father]).Count(id => id == transform.Key),
                    Is.EqualTo(1), "Parent must list child exactly once: " + transform.Key);
            }
            foreach (var child in SerializedChildren(transform.Value))
            {
                Assert.That(transforms.ContainsKey(child), Is.True, "Missing child " + child);
                Assert.That(Regex.Match(transforms[child], @"m_Father: \{fileID: (\d+)\}").Groups[1].Value,
                    Is.EqualTo(transform.Key), "Child parent mismatch: " + child);
            }
        }
    }

    private static string[] SerializedChildren(string transform)
    {
        var children = Regex.Match(transform, @"(?s)m_Children:(.*?)m_Father:").Groups[1].Value;
        return Regex.Matches(children, @"fileID: (\d+)").Cast<Match>()
            .Select(match => match.Groups[1].Value).ToArray();
    }

    [TestCase("wx5cefe41aeab223dc", "BgIcon My Little Legion")]
    [TestCase("wx4d6062397df765c0", "BgIcon Cuipi")]
    [TestCase("wx1e40d5c4672b1012", "BgIcon Bubu")]
    [TestCase("wxa0fa3d9adafd5eea", "BgIcon Xbgj")]
    [TestCase("wx875db20ecac366b9", "BgIcon Tianqiong")]
    [TestCase("wx4acbd76678156d21", "BgIcon Gongcheng")]
    [TestCase("wx56ffd5735d49973a", "BgIcon Dingfeng")]
    [TestCase("wx6fa25d2079a71097", "BgIcon Shilian")]
    [TestCase("wx2ae6ef6b52a007d8", "BgIcon Yiqichong")]
    [TestCase("wx879a5d90c8a4c94b", "BgIcon Zhenqian")]
    [TestCase("wx7386ffedabfcb4d0", "BgIcon Shouxin")]
    public void EachWechatProduct_HasExactlyItsOwnCentralLogo(string appId, string expected)
    {
        AssertLogo(PlatformUINodeVisibility.TargetPlatform.Wechat, appId, expected);
    }

    [TestCase("tt490a3fb7d76c738407", "BgIcon (2)")]
    [TestCase("ttd651a0ec4837399007", "BgIcon Nao")]
    [TestCase("other-douyin", "BgIcon (1)")]
    public void Douyin_StillHasExactlyItsOwnCentralLogo(string appId, string expected)
    {
        AssertLogo(PlatformUINodeVisibility.TargetPlatform.Douyin, appId, expected);
    }

    private static void AssertLogo(PlatformUINodeVisibility.TargetPlatform platform, string appId, string expected)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Loading.unity", OpenSceneMode.Additive);
        try
        {
            var entries = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlatformUINodeVisibility>(true))
                .SelectMany(component => component.Entries)
                .Where(entry => entry.node != null && entry.node.name.StartsWith("BgIcon"));
            var visible = entries.Where(entry => PlatformUINodeVisibility.IsActiveOnPlatform(
                    entry, platform, appId))
                .Select(entry => entry.node.name).ToArray();
            Assert.That(visible, Is.EqualTo(new[] { expected }), appId);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [TestCase("wx7386ffedabfcb4d0", "BgIcon Shouxin")]
    [TestCase("wx879a5d90c8a4c94b", "BgIcon Zhenqian")]
    [Category("WeChatRuntime")]
    public void Wechat_ApplyNow_OnlyOwnLogoActiveInHierarchy(string appId, string expected)
    {
#if !WECHAT_MINIGAME || DOUYIN_MINIGAME
        Assert.Ignore("Requires WECHAT_MINIGAME without DOUYIN_MINIGAME; run the WeChat validation matrix separately.");
#endif
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Loading.unity", OpenSceneMode.Additive);
        try
        {
            var components = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlatformUINodeVisibility>(true)).ToArray();
            foreach (var component in components)
            {
                var serialized = new SerializedObject(component);
                serialized.FindProperty("editorPreviewAppId").stringValue = appId;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                component.ApplyNow();
            }
            var visible = components.SelectMany(component => component.Entries)
                .Where(entry => entry.node != null && entry.node.name.StartsWith("BgIcon") && entry.node.activeInHierarchy)
                .Select(entry => entry.node.name).ToArray();
            Assert.That(visible, Is.EqualTo(new[] { expected }), appId);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }
}
