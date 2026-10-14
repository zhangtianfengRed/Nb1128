using Game.Com.Network;
using NUnit.Framework;

public sealed class DataNexusIdentityTests
{
    [TestCase("wx5cefe41aeab223dc")]
    [TestCase("wx4d6062397df765c0")]
    [TestCase("wx1e40d5c4672b1012")]
    [TestCase("wxa0fa3d9adafd5eea")]
    [TestCase("wx875db20ecac366b9")]
    [TestCase("wx4acbd76678156d21")]
    [TestCase("wx2ae6ef6b52a007d8")]
    [TestCase("wx879a5d90c8a4c94b")]
    [TestCase("wx7386ffedabfcb4d0")]
    [TestCase("wx56ffd5735d49973a")]
    [TestCase("wx6fa25d2079a71097")]
    public void SupportedProductsRequireSuccessfulMatchingIdentity(string appId)
    {
        Assert.That(LoginService.IsSupportedIdentityApp(appId), Is.True);
        var json = "{\"success\":true,\"appid\":\"" + appId + "\",\"openid\":\"test-user\"}";
        Assert.That(LoginService.TryReadTencentOpenIdResponse(json, appId, out var id), Is.True);
        Assert.That(id, Is.EqualTo("test-user"));
        Assert.That(LoginService.TryReadTencentOpenIdResponse(json.Replace("true", "false"), appId, out id), Is.False);
        Assert.That(LoginService.TryReadTencentOpenIdResponse(json.Replace("test-user", ""), appId, out id), Is.False);
        Assert.That(LoginService.TryReadTencentOpenIdResponse(json.Replace("test-user", "bad user"), appId, out id), Is.False);
        Assert.That(LoginService.TryReadTencentOpenIdResponse(json.Replace("test-user", "bad\\n"), appId, out id), Is.False);
        Assert.That(LoginService.TryReadTencentOpenIdResponse(json.Replace(appId, "wx0000000000000000"), appId, out id), Is.False);
    }

    [TestCase("ttd651a0ec4837399007")]
    [TestCase("wx0000000000000000")]
    [TestCase("")]
    [TestCase(null)]
    public void UnknownOrDouyinProductFailsClosed(string appId)
    {
        Assert.That(LoginService.IsSupportedIdentityApp(appId), Is.False);
        Assert.That(LoginService.TryReadTencentOpenIdResponse("{}", appId, out var id), Is.False);
        Assert.That(id, Is.Empty);
    }

    [TestCase("{\"dn_error\":\"request_failed\"}")]
    [TestCase("invalid")]
    [TestCase("{}")]
    [TestCase("")]
    [TestCase("{\"stMsgHead\":{\"iCmd\":100,\"szOpenId\":\"legacy\"}}")]
    public void ErrorsAndLegacySocketResponsesAreNotIdentities(string json)
    {
        Assert.That(LoginService.TryReadTencentOpenIdResponse(json, "wx5cefe41aeab223dc", out var id), Is.False);
        Assert.That(id, Is.Empty);
    }

    [TestCase("")]
    [TestCase("wss://request.puffergame.cn")]
    [TestCase("http://example.com/login")]
    [TestCase("https://user@example.com/login")]
    [TestCase("https://example.com/login?secret=x")]
    [TestCase("https://example.com/login#x")]
    [TestCase("https://127.0.0.1/login")]
    [TestCase("https://localhost/login")]
    public void UnsafeEndpointFailsClosed(string endpoint) =>
        Assert.That(LoginService.IsValidIdentityEndpoint(endpoint), Is.False);

    [Test] public void HttpsEndpointIsSupported() =>
        Assert.That(LoginService.IsValidIdentityEndpoint("https://example.com/login"), Is.True);

    [Test] public void ProductionIdentityEndpointIsConfiguredAndVerifiedOrigin()
    {
        Assert.That(LoginService.WeChatIdentityEndpoint, Is.EqualTo("https://1476155335-hui9z7rz0x.ap-guangzhou.tencentscf.com"));
        Assert.That(LoginService.IsValidIdentityEndpoint(LoginService.WeChatIdentityEndpoint), Is.True);
    }
}
