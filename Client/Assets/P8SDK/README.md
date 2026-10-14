# P8SDK(抖音小游戏) v2.0.33u1 接口文档

## 必读

* 导入插件后请点击顶部菜单 P8SDK/P8SDK初始化（将会创建"StreamingAssets/__cp_js_files"目录，并将必要js文件复制到该目录下）。
* 所有接口功能，可在 /P8SDK/Scene/P8SDK_Sample 场景中测试。
* 所有接口均在P8SDKTT命名空间下的P8SDK类调用，均为静态方法。
* 以下仅提供接口说明，接口参数说明在P8SDK.cs源文件内查阅。
* 如果发现无法识别P8SDKSpace命名空间，请在`Assets/P8SDK/P8SDK.Runtime/P8SDK.Runtime.asmdef`程序集定义文件中勾选`Auto Referenced`或在自行定义的程序集定义文件中引入`P8SDK.Runtime.asmdef`，并点击`Apply`

## 一、登录

* 登录，必接，在启动游戏后调用

``` csharp
P8SDK.Login(new LoginOption()
{
    success = res => P8SDK.Log($"login success: {JsonMapper.ToJson(res)}"),
    fail = res => P8SDK.Log($"login fail: {JsonMapper.ToJson(res)}"),
});

public struct LoginResult
{
    public string openid;
    public string session_key;
    public string uid;
    public string appid;
}
```

## 二、支付

### SDK支付，必接

``` csharp
P8SDK.Pay(new PayOption()
{
    cp_order_id = "test_cp_order_id",
    roleid = "test_roleid",
    rolename = "test_rolename",
    serverid = "test_serverid",
    productid = "test_productid",
    product_name = "test_product_name",
    ext = "test_ext",
    money = "test_money",
    ce = "test_ce",
    level = "test_level",
    vip = "test_vip",
    extraInfo = new JsonData()
    {
        ["name"] = "test_name", 
        ["age"] = 22
    },
    callback = res => P8SDK.Log($"Pay result: {JsonMapper.ToJson(res)}"),
});
```

## 三、关键行为上报

### 1、登录行为上报，必接

``` csharp
P8SDK.PushLoginData(new PushLoginDataOption()
{
    sid = "test_sid",
    level = "10",
    oaid = "test_oaid",
    onlinetime = "9999",
    roleid = "test_roleid",
    rolename = "test_rolename",
    username = "test_username",
    vip = "9999",
    success = () => P8SDK.Log($"PushLoginData success."),
    fail = res => P8SDK.Log($"PushLoginData fail: {JsonMapper.ToJson(res)}"),
});
```

### 2、角色升级上报，必接

* 每次玩家升级时调用

``` csharp
P8SDK.UpgradeRecord(new UpgradeRecordOption()
{
    level = "1",
    oaid = "test_oaid",
    onlinetime = "9999",
    roleid = "test_roleid",
    rolename = "test_rolename",
    sid = "test_sid",
    vip = "9999",
    success = () => P8SDK.Log($"UpgradeRecord success."),
    fail = res => P8SDK.Log($"UpgradeRecord fail: {JsonMapper.ToJson(res)}"),
});
```

### 3、新创角色上报

* 传入对应的请求参数，只有初次注册的时候会统计

``` csharp
P8SDK.SignLog(new SignLogOption()
{
    level = "9999",
    roleid = "test_roleid",
    rolename = "test_rolename",
    sid = "test_sid",
    success = () => P8SDK.Log($"SignLog success."),
    fail = res => P8SDK.Log($"SignLog fail: {JsonMapper.ToJson(res)}"),
});
```

### 4、关卡进出上报

``` csharp
P8SDK.LevelUpgrade(new LevelUpgradeOption()
{
    level = "L0000_test",
    level_status = "pass_test"
});
```

### 5、广告点击上报 按需接入

* 注意：接入我们sdk流量主广告功能已内置此上报，会自动上报广告点击数据。
* 如不接入我们sdk流量主广告功能，请接入此方法手动上报数据。

``` csharp
P8SDK.RewardedAdLog(new RewardedAdLogOption()
{
    sid = "test_sid",// 游戏服id
    roleid = "test_roleid",//角色id
    rolename = "test_rolename",// 角色名
    level = "test_level",// 角色等级
    ad_slot = "test_ad_slot",// 广告位创建的名称 在微信后台申请的广告位的名称
    ad_unit_id = "test_ad_unit_id", // 广告位id
    type = "test_type",// 'BannerAd' 横幅 'RewardedVideoAd' 激励视频 'InterstitialAd' 插屏广告 'CustomAd' 模板广告
    status = "test_status",// 点击传入 0 观看成功传入 1 banner广告点击就算成功
    ad_positon = "test_ad_positon",// 广告展示位置 选填
    success = () => P8SDK.Log($"RewardedAdLog success."),
    fail = res => P8SDK.Log($"RewardedAdLog fail: {JsonMapper.ToJson(res)}"),
});
```

## 四、广告接入

### 1、初始化广告

``` csharp
P8SDK.AdInit(new AdInitOption()
{
    rewardedAdOption = new RewardedAdOption()
    {
        adUnitId = "10d8h22c0cf751sd1o",
        adSlot = "复活角色",
    },
    interstitialAdOption = new InterstitialAdOption()
    {
        adUnitId = "ar4r8wl9vt1461d208"
    },
    bannerAdOption = new BannerAdOption()
    {
        adUnitId = "7ffl6idl5ia19iqpkr",
    },
});
```

### 2、激励广告视频

``` csharp
P8SDK.RewardedAdShow(new RewardedAdShowOption()
{
    adPosition = "test_rewarded_ad_position",
    success = () => P8SDK.Log($"RewardedAdShow success."),
    fail = (err) => P8SDK.Log($"RewardedAdShow fail {JsonMapper.ToJson(err)}."),
    close = () => P8SDK.Log($"RewardedAdShow close."),
});
```

### 3、插屏广告视频

``` csharp
P8SDK.InterstitialAdShow(new InterstitialAdShowOption()
{
    adPosition = "test_interstitial_ad_position",
    close = () => P8SDK.Log($"InterstitialAdShow close."),
    fail = () => P8SDK.Log($"InterstitialAdShow fail."),
});
```

### 4、Banner广告

* 显示 Banner

``` csharp
P8SDK.BannerAdShow();
```

* 隐藏 Banner

``` csharp
P8SDK.BannerAdHide();
```

### 5、模版广告

* 显示模版广告

``` csharp
P8SDK.CustomAdShow();
```

* 隐藏模版广告

``` csharp
P8SDK.CustomAdHide();
```

* 注册模版广告关闭事件

``` csharp
P8SDK.CustomAdOnClose(new GeneralCompleteCallbackOption()
{
    complete = () => P8SDK.Log($"模版广告关闭."),
});
```

## 五、抖音功能

### 1、跳转侧边栏

``` csharp
P8SDK.NavigateToScene(new CallbackOption()
{
    success = () => P8SDK.Log("跳转侧边栏成功"),
    fail = () => P8SDK.Log("跳转侧边栏失败"),
});
```

### 2、添加到桌面

``` csharp
P8SDK.AddShortcut();
```

### 3、调起引导用户复访的提示弹窗

``` csharp
P8SDK.ShowRevisitGuide(new CallbackOption()
{
    success = () => P8SDK.Log("复访的提示弹窗成功"),
    fail = () => P8SDK.Log("复访的提示弹窗失败")
});
```