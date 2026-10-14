using LitJson;
using UnityEngine;
using UnityEngine.UI;

namespace P8SDKTT.UI
{
    public class P8SDKPanelUI : MonoBehaviour
    {
        [SerializeField] private Button _loginButton;
        [SerializeField] private Button _payButton;

        [SerializeField] private Button _pushLoginDataButton;
        [SerializeField] private Button _upgradeRecordButton;
        [SerializeField] private Button _signLogButton;
        [SerializeField] private Button _levelUpgradeButton;
        [SerializeField] private Button _rewardedAdLogButton;

        [SerializeField] private Button _adInitButton;
        [SerializeField] private Button _videoAdShowButton;
        [SerializeField] private Button _sceneAdShowButton;

        [SerializeField] private Button _bannerAdShowButton;
        [SerializeField] private Button _bannerAdHideButton;

        [SerializeField] private Button _customAdShowButton;
        [SerializeField] private Button _customAdHideButton;
        [SerializeField] private Button _customAdOnCloseButton;

        [SerializeField] private Button _navigateToSceneButton;
        [SerializeField] private Button _showRevisitGuideButton;
        [SerializeField] private Button _addShortcutButton;

        public void Awake()
        {
            _loginButton.onClick.AddListener(LoginButton_OnClick);

            _payButton.onClick.AddListener(PayButton_OnClick);

            _pushLoginDataButton.onClick.AddListener(PushLoginDataButton_OnClick);
            _upgradeRecordButton.onClick.AddListener(UpgradeRecordButton_OnClick);
            _signLogButton.onClick.AddListener(SignLogButton_OnClick);
            _levelUpgradeButton.onClick.AddListener(LevelUpgradeButton_OnClick);
            _rewardedAdLogButton.onClick.AddListener(RewardedAdLogButton_OnClick);

            _adInitButton.onClick.AddListener(AdInitButton_OnClick);
            _videoAdShowButton.onClick.AddListener(RewardedAdShowButton_OnClick);
            _sceneAdShowButton.onClick.AddListener(InterstitialAdShowButton_OnClick);
            _bannerAdHideButton.onClick.AddListener(BannerAdHideButton_OnClick);
            _bannerAdShowButton.onClick.AddListener(BannerAdShowButton_OnClick);

            _customAdShowButton.onClick.AddListener(CustomAdShowButton_OnClick);
            _customAdHideButton.onClick.AddListener(CustomAdHideButton_OnClick);
            _customAdOnCloseButton.onClick.AddListener(CustomAdOnCloseButton_OnClick);

            _navigateToSceneButton.onClick.AddListener(NavigateToSceneButton_OnClick);
            _showRevisitGuideButton.onClick.AddListener(ShowRevisitGuideButton_OnClick);
            _addShortcutButton.onClick.AddListener(AddShortcutButton_OnClick);
        }

        private void LoginButton_OnClick()
        {
            P8SDK.Login(new LoginOption()
            {
                success = res => P8SDK.Log($"login success: {JsonMapper.ToJson(res)}"),
                fail = res => P8SDK.Log($"login fail: {JsonMapper.ToJson(res)}"),
            });
        }

        private void PayButton_OnClick()
        {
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
        }

        private void PushLoginDataButton_OnClick()
        {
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
        }

        private void UpgradeRecordButton_OnClick()
        {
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
        }

        private void SignLogButton_OnClick()
        {
            P8SDK.SignLog(new SignLogOption()
            {
                level = "9999",
                roleid = "test_roleid",
                rolename = "test_rolename",
                sid = "test_sid",
                success = () => P8SDK.Log($"SignLog success."),
                fail = res => P8SDK.Log($"SignLog fail: {JsonMapper.ToJson(res)}"),
            });
        }

        private void LevelUpgradeButton_OnClick()
        {
            P8SDK.LevelUpgrade(new LevelUpgradeOption()
            {
                level = "L0000_test",
                level_status = "pass_test",
                success = () => P8SDK.Log($"LevelUpgrade success."),
                fail = res => P8SDK.Log($"LevelUpgrade fail: {JsonMapper.ToJson(res)}"),
            });
        }

        private void RewardedAdLogButton_OnClick()
        {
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
        }

        private void AdInitButton_OnClick()
        {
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
        }

        private void RewardedAdShowButton_OnClick()
        {
            P8SDK.RewardedAdShow(new RewardedAdShowOption()
            {
                adPosition = "test_rewarded_ad_position",
                success = () => P8SDK.Log($"RewardedAdShow success."),
                fail = (err) => P8SDK.Log($"RewardedAdShow fail {JsonMapper.ToJson(err)}."),
                close = () => P8SDK.Log($"RewardedAdShow close."),
            });
        }

        private void InterstitialAdShowButton_OnClick()
        {
            P8SDK.InterstitialAdShow(new InterstitialAdShowOption()
            {
                adPosition = "test_interstitial_ad_position",
                close = () => P8SDK.Log($"InterstitialAdShow close."),
                fail = () => P8SDK.Log($"InterstitialAdShow fail."),
            });
        }

        private void BannerAdShowButton_OnClick()
        {
            P8SDK.BannerAdShow();
        }

        private void BannerAdHideButton_OnClick()
        {
            P8SDK.BannerAdHide();
        }

        private void CustomAdShowButton_OnClick()
        {
            P8SDK.CustomAdShow();
        }

        private void CustomAdHideButton_OnClick()
        {
            P8SDK.CustomAdHide();
        }

        private void CustomAdOnCloseButton_OnClick()
        {
            P8SDK.CustomAdOnClose(new GeneralCompleteCallbackOption()
            {
                complete = () => P8SDK.Log($"模版广告关闭."),
            });
        }

        private void NavigateToSceneButton_OnClick()
        {
            P8SDK.NavigateToScene(new CallbackOption()
            {
                success = () => P8SDK.Log("跳转侧边栏成功"),
                fail = () => P8SDK.Log("跳转侧边栏失败"),
            });
        }

        private void AddShortcutButton_OnClick()
        {
            P8SDK.AddShortcut();
        }

        private void ShowRevisitGuideButton_OnClick()
        {
            P8SDK.ShowRevisitGuide(new CallbackOption()
            {
                success = () => P8SDK.Log("复访的提示弹窗成功"),
                fail = () => P8SDK.Log("复访的提示弹窗失败")
            });
        }
    }
}