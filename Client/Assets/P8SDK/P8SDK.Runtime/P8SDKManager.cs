using LitJson;
using UnityEngine;

namespace P8SDKTT
{
    public class P8SDKManager : MonoBehaviour
    {
        public const string VERSION = "2.0.33";

        private static P8SDKManager _instance;

        internal static P8SDKManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new GameObject("P8SDKManager").AddComponent<P8SDKManager>();
                    DontDestroyOnLoad(_instance.gameObject);
                }

                return _instance;
            }
        }

        static P8SDKManager()
        {
            // 字符串 -> 整数
            JsonMapper.RegisterImporter<string, int>(int.Parse);
            JsonMapper.RegisterImporter<string, long>(long.Parse);

            // 整数 -> 字符串
            JsonMapper.RegisterImporter<int, string>(intValue => intValue.ToString());
            JsonMapper.RegisterImporter<long, string>(intValue => intValue.ToString());
        }

        internal void HandleMsgFromNative(string msg)
        {
            WebGlUtils.HandleMsgFromNative(msg);
        }

        internal void LogToJs(string msg)
        {
#if UNITY_EDITOR
            Debug.Log(msg);
#else
            WebGlUtils.CallNative("P8Log", new JsonData[] { msg });
#endif
        }

        internal void Login(LoginOption option)
        {
            WebGlUtils.CallNative("Login", null, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                LoginOption o = (LoginOption)args;
                switch (callbackType)
                {
                    case "success":
                        {
                            JsonData data = callbackData["data"];
                            LoginResult loginResult = new LoginResult()
                            {
                                openid = data["openid"].ToString(),
                                session_key = data["session_key"].ToString(),
                                uid = data["uid"].ToString(),
                                appid = data["appid"].ToString(),
                            };
                            o.success?.Invoke(loginResult);
                            break;
                        }
                    case "fail":
                        {
                            o.fail?.Invoke(P8Utils.GetFailData(callbackData));
                            break;
                        }
                }
            }
        }

        internal void Pay(PayOption option)
        {
            JsonData arg0 = new JsonData();
            arg0["cp_order_id"] = option.cp_order_id;
            arg0["roleid"] = option.roleid;
            arg0["rolename"] = option.rolename;
            arg0["serverid"] = option.serverid;
            arg0["productid"] = option.productid;
            arg0["product_name"] = option.product_name;
            arg0["ext"] = option.ext;
            arg0["money"] = option.money;
            arg0["ce"] = option.ce;
            arg0["level"] = option.level;
            arg0["vip"] = option.vip;
            arg0["extraInfo"] = option.extraInfo;

            WebGlUtils.CallNative("Pay", new JsonData[] { arg0 }, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                PayOption o = (PayOption)args;
                int result = callbackData["result"].ToInt();
                switch (callbackType)
                {
                    case "success":
                        o.callback?.Invoke(new PayResult() { result = (PayResultType)result });
                        break;

                    case "fail":
                        o.callback?.Invoke(new PayResult() { result = (PayResultType)result });
                        break;
                }
            }
        }

        internal void PushLoginData(PushLoginDataOption option)
        {
            JsonData arg0 = new JsonData();
            arg0["sid"] = option.sid;
            arg0["roleid"] = option.roleid;
            arg0["rolename"] = option.rolename;
            arg0["level"] = option.level;
            arg0["vip"] = option.vip;
            arg0["username"] = option.username;
            arg0["onlinetime"] = option.onlinetime;

            WebGlUtils.CallNative("PushLoginData", new JsonData[] { arg0 }, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                PushLoginDataOption o = (PushLoginDataOption)args;
                switch (callbackType)
                {
                    case "success":
                        o.success?.Invoke();
                        break;
                    case "fail":
                        o.fail?.Invoke(P8Utils.GetFailData(callbackData));
                        break;
                }
            }
        }

        internal void UpgradeRecord(UpgradeRecordOption option)
        {
            JsonData arg0 = new JsonData();
            arg0["level"] = option.level;
            arg0["sid"] = option.sid;
            arg0["roleid"] = option.roleid;
            arg0["rolename"] = option.rolename;
            arg0["vip"] = option.vip;
            arg0["onlinetime"] = option.onlinetime;
            arg0["oaid"] = option.oaid;

            WebGlUtils.CallNative("UpgradeRecord", new JsonData[] { arg0 }, Callback, option);

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                UpgradeRecordOption o = (UpgradeRecordOption)args;
                switch (callbackType)
                {
                    case "success":
                        o.success?.Invoke();
                        break;
                    case "fail":
                        o.fail?.Invoke(P8Utils.GetFailData(callbackData));
                        break;
                }
            }
        }

        internal void SignLog(SignLogOption option)
        {
            JsonData arg0 = new JsonData();
            arg0["sid"] = option.sid;
            arg0["roleid"] = option.roleid;
            arg0["rolename"] = option.rolename;
            arg0["level"] = option.level;

            WebGlUtils.CallNative("SignLog", new JsonData[] { arg0 }, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                SignLogOption o = (SignLogOption)args;
                switch (callbackType)
                {
                    case "success":
                        o.success?.Invoke();
                        break;
                    case "fail":
                        o.fail?.Invoke(P8Utils.GetFailData(callbackData));
                        break;
                }
            }
        }

        internal void LevelUpgrade(LevelUpgradeOption option)
        {
            JsonData arg0 = new JsonData();
            arg0["level"] = option.level;
            arg0["level_status"] = option.level_status;
            WebGlUtils.CallNative("LevelUpgrade", new JsonData[] { arg0 }, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                LevelUpgradeOption o = (LevelUpgradeOption)args;
                switch (callbackType)
                {
                    case "success":
                        o.success?.Invoke();
                        break;
                    case "fail":
                        o.fail?.Invoke(P8Utils.GetFailData(callbackData));
                        break;
                }
            }
        }

        internal void RewardedAdLog(RewardedAdLogOption option)
        {
            JsonData arg0 = new JsonData();
            arg0["sid"] = option.sid;
            arg0["roleid"] = option.roleid;
            arg0["rolename"] = option.rolename;
            arg0["level"] = option.level;
            arg0["ad_slot"] = option.ad_slot;
            arg0["ad_unit_id"] = option.ad_unit_id;
            arg0["type"] = option.type;
            arg0["status"] = option.status;
            arg0["ad_positon"] = option.ad_positon;
            WebGlUtils.CallNative("RewardedAdLog", new JsonData[] { arg0 }, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                RewardedAdLogOption o = (RewardedAdLogOption)args;
                switch (callbackType)
                {
                    case "success":
                        o.success?.Invoke();
                        break;
                    case "fail":
                        o.fail?.Invoke(P8Utils.GetFailData(callbackData));
                        break;
                }
            }
        }

        internal void AdInit(AdInitOption option)
        {
            JsonData rewardedAdOption = new JsonData();
            rewardedAdOption["adSlot"] = option.rewardedAdOption.adSlot;
            rewardedAdOption["adUnitId"] = option.rewardedAdOption.adUnitId;
            JsonData interstitialAdOption = new JsonData();
            interstitialAdOption["adUnitId"] = option.interstitialAdOption.adUnitId;
            // interstitialAdOption["adSlot"] = option.interstitialAdOption.adSlot;
            JsonData bannerAdOption = new JsonData();
            bannerAdOption["adUnitId"] = option.bannerAdOption.adUnitId;
            // bannerAdOption["adSlot"] = option.bannerAdOption.adSlot;
            // bannerAdOption["height"] = option.bannerAdOption.height;
            bannerAdOption["width"] = option.bannerAdOption.width;
            bannerAdOption["left"] = option.bannerAdOption.left;
            bannerAdOption["top"] = option.bannerAdOption.top;
            JsonData customAdOption = new JsonData();
            customAdOption["adUnitId"] = option.customAdOption.adUnitId;
            // customAdOption["adSlot"] = option.customAdOption.adSlot;
            // customAdOption["height"] = option.customAdOption.height;
            customAdOption["width"] = option.customAdOption.width;
            customAdOption["left"] = option.customAdOption.left;
            customAdOption["top"] = option.customAdOption.top;

            WebGlUtils.CallNative("AdInit",
                rewardedAdOption, interstitialAdOption, bannerAdOption, customAdOption
            );
        }

        internal void RewardedAdShow(RewardedAdShowOption option)
        {
            JsonData arg0 = new JsonData();
            arg0["adPosition"] = option.adPosition;
            WebGlUtils.CallNative("RewardedAdShow", new JsonData[] { arg0 }, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                RewardedAdShowOption o = (RewardedAdShowOption)args;
                switch (callbackType)
                {
                    case "success":
                        o.success?.Invoke();
                        break;
                    case "fail":
                        o.fail?.Invoke(P8Utils.GetFailData(callbackData));
                        break;
                    case "close":
                        o.close?.Invoke();
                        break;
                }
            }
        }

        internal void InterstitialAdShow(InterstitialAdShowOption option)
        {
            JsonData arg0 = new JsonData();
            arg0["adPosition"] = option.adPosition;
            WebGlUtils.CallNative("InterstitialAdShow", new JsonData[] { arg0 }, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                InterstitialAdShowOption o = (InterstitialAdShowOption)args;
                switch (callbackType)
                {
                    case "close":
                        o.close?.Invoke();
                        break;

                    case "fail":
                        o.fail?.Invoke();
                        break;
                }
            }
        }

        internal void BannerAdShow()
        {
            WebGlUtils.CallNative("BannerAdShow");
        }

        internal void BannerAdHide()
        {
            WebGlUtils.CallNative("BannerAdHide");
        }

        internal void CustomAdShow()
        {
            WebGlUtils.CallNative("CustomAdShow");
        }

        internal void CustomAdHide()
        {
            WebGlUtils.CallNative("CustomAdHide");
        }

        internal void CustomAdOnClose(GeneralCompleteCallbackOption option)
        {
            WebGlUtils.CallNative("CustomAdOnClose", null, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                GeneralCompleteCallbackOption o = (GeneralCompleteCallbackOption)args;
                switch (callbackType)
                {
                    case "complete":
                        o.complete?.Invoke();
                        break;
                }
            }
        }

        internal void NavigateToScene(CallbackOption option)
        {
            WebGlUtils.CallNative("NavigateToScene", null, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                CallbackOption o = (CallbackOption)args;
                switch (callbackType)
                {
                    case "success":
                        o.success?.Invoke();
                        break;
                    case "fail":
                        o.fail?.Invoke();
                        break;
                }
            }
        }

        internal void ShowRevisitGuide(CallbackOption option)
        {
            WebGlUtils.CallNative("ShowRevisitGuide", null, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                CallbackOption o = (CallbackOption)args;
                switch (callbackType)
                {
                    case "success":
                        o.success?.Invoke();
                        break;
                    case "fail":
                        o.fail?.Invoke();
                        break;
                }
            }
        }

        internal void AddShortcut()
        {
            WebGlUtils.CallNative("AddShortcut");
        }

        internal void AddShortcut(CallbackOption option)
        {
            WebGlUtils.CallNative("AddShortcut", null, Callback, option);
            return;

            void Callback(object args, JsonData callbackData, string callbackType)
            {
                CallbackOption o = (CallbackOption)args;
                if (callbackType == "success") o.success?.Invoke();
                else if (callbackType == "fail") o.fail?.Invoke();
            }
        }
    }
}
