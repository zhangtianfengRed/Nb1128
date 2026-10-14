(function () {
    let P8Utils = {};

    P8Utils.SendCallback = function (callTarget, callbackId, data, callbackType) {

        // 尝试不同�?Unity 实例获取方式
        let unityInstance = null;

        // 方法1: 原有的访问方�?
        if (globalThis.GameGlobal && globalThis.GameGlobal.globalUnityInstance) {
            console.log("1");
            unityInstance = globalThis.GameGlobal.globalUnityInstance;
        }

        // 方法2: 尝试�?window 对象获取
        if (!unityInstance && window && window.unityInstance) {
            console.log("2");
            unityInstance = window.unityInstance;
            // 赋�?
            globalThis.GameGlobal.globalUnityInstance = unityInstance;
        }

        // 方法3: 尝试从全局变量获取
        if (!unityInstance && globalThis.unityInstance) {
            console.log("3");
            unityInstance = globalThis.unityInstance;
            // 赋�?
            globalThis.GameGlobal.globalUnityInstance = unityInstance;
        }

        // 方法4: 检�?Module 对象（WebGL 常见�?
        if (!unityInstance && globalThis.Module && globalThis.Module.unityInstance) {
            console.log("4");
            unityInstance = globalThis.Module.unityInstance;
            // 赋�?
            globalThis.GameGlobal.globalUnityInstance = unityInstance;
        }

        // 如果仍没有找到实例，则尝试查找全局�?Unity 对象
        if (!unityInstance) {
            console.log("5");
            for (const key in globalThis) {
                if (key.includes('Unity') && globalThis[key] && typeof globalThis[key].SendMessage === 'function') {
                    unityInstance = globalThis[key];
                    // 赋�?
                    globalThis.GameGlobal.globalUnityInstance = unityInstance;
                    break;
                }
            }
        }

        if (unityInstance && typeof unityInstance.SendMessage === 'function') {
            unityInstance.SendMessage("P8SDKManager", "HandleMsgFromNative", JSON.stringify({
                callTarget: callTarget,
                callbackId: callbackId,
                callbackType: callbackType,
                data: data,
            }));
            console.log("find Unity instance to send message :ok");
        } else {
            console.log("Cannot find Unity instance to send message :fail");
            // 可以考虑使用事件系统作为备选方�?
            const event = new CustomEvent('UnityMessage', {
                detail: {
                    objectName: "P8SDKManager",
                    methodName: "HandleMsgFromNative",
                    message: JSON.stringify({
                        callTarget: callTarget,
                        callbackId: callbackId,
                        callbackType: callbackType,
                        data: data,
                    })
                }
            });
            document.dispatchEvent(event);
        }
    };

    P8Utils.UnityCallJsAsync = function (msg) {
        let callObj = JSON.parse(msg);
        let callTarget = callObj.callTarget;
        let sdkFunctions = globalThis.GameGlobal.SdkFunctions;

        // console.log("[P8 BRIDGE] >>> " + callTarget);

        if (!sdkFunctions.hasOwnProperty(callTarget) || typeof (sdkFunctions[callTarget]) !== "function") {
            console.error("UnityCallJs fail, " + callTarget + " is not exists or is not a function.");
            return;
        }

        globalThis.GameGlobal.SdkFunctions[callTarget](callObj);
    };

    if (globalThis.GameGlobal === undefined)
        globalThis.GameGlobal = {};
    globalThis.GameGlobal.P8Utils = P8Utils;
})();

(function () {
    /*
    * callObj: {
    *   callbackId: "",     // string
    *   callArgs: {},       // array
    * }
    */

    let sdkFunctions = {
        P8Log: function (callObj) {
            console.log("[UNITY P8LOG] >>>> " + callObj.callArgs[0]);
        },

        Login: function (callObj) {
            P8SDK.login().then(res => {
                globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "success");
            }).catch(err => {
                globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, err, "fail");
            });
        },

        Pay: function (callObj) {
            let arg0 = callObj.callArgs[0];
            P8SDK.pay(arg0).then((res) => {
                globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "success");
            }).catch(err => {
                globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, err, "fail");
            });
        },

        AdInit: function (callObj) {
            let arg0 = callObj.callArgs[0];
            let arg1 = callObj.callArgs[1];
            let arg2 = callObj.callArgs[2];
            let arg3 = callObj.callArgs[3];
            P8SDK.ttADinit(arg0, arg1, arg2, arg3);
        },

        RewardedAdShow: function (callObj) {
            P8SDK.videoADShow(
                () => {
                    if (callObj && callObj.callbackId) globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "success");
                },
                () => {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "close");
                },
                (err) => {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, err, "fail");
                },
                callObj.callArgs[0].adPosition
            );
        },

        InterstitialAdShow: function (callObj) {
            P8SDK.sceneADShow(
                () => {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "close");
                },
                () => {
                    if (callObj && callObj.callbackId) globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "fail");
                },
                callObj.callArgs[0].adPosition
            );
        },

        BannerAdShow: function (callObj) {
            P8SDK.bannerAdShow();
        },

        BannerAdHide: function (callObj) {
            P8SDK.bannerAdHide();
        },

        CustomAdShow: function (callObj) {
            P8SDK.customADShow();
        },

        CustomAdHide: function (callObj) {
            P8SDK.customADHide();
        },

        CustomAdOnClose: function (callObj) {
            P8SDK.customADOnclose(() => {
                globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "close");
            });
        },

        OnActiveFunc: function (callObj) {
            P8LogSDK.onActiveFunc().then((res) => {
                // {result:"0",msg:""}
                if (res.result == 0) {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "success");
                } else if (res.result == 1) {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "fail");
                }
            });
        },

        PushLoginData: function (callObj) {
            P8LogSDK.pushLoginData(callObj.callArgs[0]).then((res) => {
                // {result:"0",data:{errorcode:200,msg:""}}
                if (res.result == 0) {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "success");
                } else if (res.result == 1) {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "fail");
                }
            });
        },

        UpgradeRecord: function (callObj) {
            P8LogSDK.upGradeRecord(callObj.callArgs[0]).then((res) => {
                // {result:"0", data: {errorcode: 200, msg: "上报成功"}}
                if (res.result == 0) {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "success");
                } else if (res.result == 1) {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "fail");
                }
            });
        },

        SignLog: function (callObj) {
            P8LogSDK.signLog(callObj.callArgs[0]).then((res) => {
                // {result:"0", data: {errorcode: 200, msg: "上报成功"}}
                if (res.result == 0) {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "success");
                } else if (res.result == 1) {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "fail");
                }
            });
        },

        RewardedAdLog: function (callObj) {
            P8LogSDK.wxVideoLog(callObj.callArgs[0]).then((res) => {
                // {result:"0", data: {errorcode: 200, msg: "上报成功"}}
                if (res.result == 0) {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "success");
                } else if (res.result == 1) {
                    globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, res, "fail");
                }
            });
        },

        TutorialFinish: function (callObj) {
            P8LogSDK.tutorialFinish(callObj.callArgs[0]);
        },

        LevelUpgrade: function (callObj) {
            P8LogSDK.levelUpGrade(callObj.callArgs[0]);
        },

        NavigateToScene: function (callObj) {
            P8SDK.navigateToScene(() => {
                if (callObj && callObj.callbackId) globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "success");
            }, () => {
                if (callObj && callObj.callbackId) globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "fail");
            });
        },

        ShowRevisitGuide: function (callObj) {
            P8SDK.showRevisitGuide(() => {
                if (callObj && callObj.callbackId) globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "success");
            }, () => {
                if (callObj && callObj.callbackId) globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "fail");
            });
        },

        AddShortcut: function (callObj) {
            P8SDK.addShortcut(() => {
                if (callObj && callObj.callbackId) globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "success");
            }, () => {
                if (callObj && callObj.callbackId) globalThis.GameGlobal.P8Utils.SendCallback(callObj.callTarget, callObj.callbackId, null, "fail");
            });
        }
    };
    if (globalThis.GameGlobal === undefined)
        globalThis.GameGlobal = {};
    globalThis.GameGlobal.SdkFunctions = sdkFunctions;
})();
