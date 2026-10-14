mergeInto(LibraryManager.library, {
    // 内部状态：用于解决“onShow先触发、后init导致resume没跑 / 事件早于init导致丢失”的问题
    // 说明：不要在运行时引用 LibraryManager，本文件仅在 mergeInto 阶段可用。
    // 运行时统一把状态挂在 globalThis 上。
    _UMA_GetState: function () {
        var g = (typeof globalThis !== 'undefined') ? globalThis : (typeof window !== 'undefined' ? window : (typeof global !== 'undefined' ? global : {}));
        if (!g.__UMA_BRIDGE_STATE__) {
            g.__UMA_BRIDGE_STATE__ = { inited: false, queue: [] };
        }
        return g.__UMA_BRIDGE_STATE__;
    },

    _UMA_TryGetUma: function () {
        // 兼容 umtrack-tt-game / umtrack-wx-game：默认挂载到 tt.uma / wx.uma
        try {
            if (typeof tt !== 'undefined' && tt && tt.uma) return tt.uma;
            if (typeof wx !== 'undefined' && wx && wx.uma) return wx.uma;
            // 兼容我们注入到全局的对象名（不同模板差异）
            if (typeof GameGlobal !== 'undefined' && GameGlobal && (GameGlobal.uma || GameGlobal.umeng)) return GameGlobal.uma || GameGlobal.umeng;
            if (typeof globalThis !== 'undefined' && globalThis && (globalThis.uma || globalThis.umeng)) return globalThis.uma || globalThis.umeng;
            if (typeof window !== 'undefined' && window && (window.uma || window.umeng)) return window.uma || window.umeng;
            if (typeof global !== 'undefined' && global && (global.uma || global.umeng)) return global.uma || global.umeng;
        } catch (e) { }
        return null;
    },

    _UMA_TryResumeNow: function (uma) {
        try {
            if (!uma || typeof uma.resume !== 'function') return;
            // 关键：很多情况下 onShow 已经在游戏启动瞬间触发过了，而当时还没调用 uma.init，resume 会被跳过。
            // 这里在 init 之后手动补一次 resume，确保 session/队列发送逻辑启动。
            if (typeof tt !== 'undefined' && tt && typeof tt.getLaunchOptionsSync === 'function') {
                uma.resume(tt.getLaunchOptionsSync(), true);
                return;
            }
            if (typeof wx !== 'undefined' && wx && typeof wx.getLaunchOptionsSync === 'function') {
                uma.resume(wx.getLaunchOptionsSync(), true);
                return;
            }
        } catch (e) {
            try { console.warn('[UmengBridge] resume() failed:', e && (e.message || e)); } catch (_) { }
        }
    },

    _UMA_FlushQueueIfPossible: function () {
        var state = (typeof globalThis !== 'undefined' && globalThis.__UMA_BRIDGE_STATE__) ? globalThis.__UMA_BRIDGE_STATE__ : null;
        if (!state || !state.queue || !state.queue.length) return;
        var uma = null;
        try { uma = this._UMA_TryGetUma(); } catch (e) { uma = null; }
        if (!uma) return;
        if (typeof uma.trackEvent !== 'function' && typeof uma.onEvent !== 'function') return;

        var q = state.queue;
        state.queue = [];
        for (var i = 0; i < q.length; i++) {
            var item = q[i];
            try {
                if (typeof uma.trackEvent === 'function') uma.trackEvent(item.eventName, item.props || {});
                else uma.onEvent(item.eventName, item.props || {});
            } catch (e) {
                // 若 flush 失败，为避免死循环就不回填队列了，只打日志
                try { console.warn('[UmengBridge] flush event failed:', item && item.eventName, e && (e.message || e)); } catch (_) { }
            }
        }
        try { console.log('[UmengBridge] flushed queued events:', q.length); } catch (_) { }
    },

    // 初始化友盟SDK
    UMA_Init: function (appKeyPtr, debug) {
        var appKey = UTF8ToString(appKeyPtr);
        var isDebug = debug !== 0;
        
        try {
            var state = (typeof globalThis !== 'undefined' && globalThis.__UMA_BRIDGE_STATE__) ? globalThis.__UMA_BRIDGE_STATE__ : null;
            if (!state) {
                state = (typeof globalThis !== 'undefined') ? (globalThis.__UMA_BRIDGE_STATE__ = { inited: false, queue: [] }) : { inited: false, queue: [] };
            }

            // 直接查找 SDK 实例（不通过 this，因为 mergeInto 上下文 this 指向不对）
            var umeng = null;
            try {
                if (typeof tt !== 'undefined' && tt && tt.uma) umeng = tt.uma;
                else if (typeof wx !== 'undefined' && wx && wx.uma) umeng = wx.uma;
                else if (typeof GameGlobal !== 'undefined' && GameGlobal && (GameGlobal.uma || GameGlobal.umeng)) umeng = GameGlobal.uma || GameGlobal.umeng;
                else if (typeof globalThis !== 'undefined' && globalThis && (globalThis.uma || globalThis.umeng)) umeng = globalThis.uma || globalThis.umeng;
                else if (typeof window !== 'undefined' && window && (window.uma || window.umeng)) umeng = window.uma || window.umeng;
                else if (typeof global !== 'undefined' && global && (global.uma || global.umeng)) umeng = global.uma || global.umeng;
            } catch (e) { umeng = null; }
            
            if (!umeng) {
                console.error('[UmengBridge] UMA_Init: 友盟SDK未找到（期望 tt.uma 或 wx.uma），请确保已正确注入并在运行环境为小游戏容器');
                try {
                    console.log('[UmengBridge] UMA_Init debug globals:', {
                        hasTT: (typeof tt !== 'undefined'),
                        hasWX: (typeof wx !== 'undefined'),
                        hasGameGlobal: (typeof GameGlobal !== 'undefined'),
                        ttUma: (typeof tt !== 'undefined' && tt && !!tt.uma),
                        wxUma: (typeof wx !== 'undefined' && wx && !!wx.uma),
                        gameGlobalUma: (typeof GameGlobal !== 'undefined' && GameGlobal && !!GameGlobal.uma),
                        gameGlobalUmeng: (typeof GameGlobal !== 'undefined' && GameGlobal && !!GameGlobal.umeng),
                    });
                } catch (e) { }
                return;
            }
            
            // 调用友盟初始化
            if (typeof umeng.init === 'function') {
                umeng.init({
                    appKey: appKey,
                    debug: isDebug,
                    // 参考 RuinsSurvivor：开启 openid 逻辑（若后台配置 secret 可自动取）
                    useOpenid: true,
                    autoGetOpenid: true
                });
                console.log('[UmengBridge] 友盟初始化成功，AppKey: ' + appKey);

                // 补一次 resume，解决"onShow 先触发、init 后调用导致 resume 没执行"的情况
                try {
                    if (typeof tt !== 'undefined' && tt && typeof tt.getLaunchOptionsSync === 'function') {
                        umeng.resume(tt.getLaunchOptionsSync(), true);
                    } else if (typeof wx !== 'undefined' && wx && typeof wx.getLaunchOptionsSync === 'function') {
                        umeng.resume(wx.getLaunchOptionsSync(), true);
                    }
                } catch (e) {
                    try { console.warn('[UmengBridge] resume() failed:', e && (e.message || e)); } catch (_) { }
                }

                // 标记已初始化并 flush 早到事件
                state.inited = true;
                try {
                    // flush 队列中的早到事件
                    if (state.queue && state.queue.length > 0) {
                        var q = state.queue;
                        state.queue = [];
                        for (var i = 0; i < q.length; i++) {
                            var item = q[i];
                            try {
                                if (typeof umeng.trackEvent === 'function') umeng.trackEvent(item.eventName, item.props || {});
                                else if (typeof umeng.onEvent === 'function') umeng.onEvent(item.eventName, item.props || {});
                            } catch (e) {
                                try { console.warn('[UmengBridge] flush event failed:', item && item.eventName, e && (e.message || e)); } catch (_) { }
                            }
                        }
                        try { console.log('[UmengBridge] flushed queued events:', q.length); } catch (_) { }
                    }
                } catch (e) { }
            } else {
                console.warn('[UmengBridge] UMA_Init: 友盟SDK未提供init方法，keys=', Object.keys(umeng || {}));
            }
        } catch (e) {
            console.error('[UmengBridge] 初始化失败: ' + e.message);
        }
    },
    
    // 上报事件
    UMA_TrackEvent: function (eventNamePtr, paramsPtr, params2Ptr) {
        var eventName = UTF8ToString(eventNamePtr);
        var params = UTF8ToString(paramsPtr);
        var params2 = UTF8ToString(params2Ptr);
        
        try {
            var state = (typeof globalThis !== 'undefined' && globalThis.__UMA_BRIDGE_STATE__) ? globalThis.__UMA_BRIDGE_STATE__ : null;
            if (!state) {
                state = (typeof globalThis !== 'undefined') ? (globalThis.__UMA_BRIDGE_STATE__ = { inited: false, queue: [] }) : { inited: false, queue: [] };
            }

            // 直接查找 SDK 实例（不通过 this，因为 mergeInto 上下文 this 指向不对）
            var umeng = null;
            try {
                if (typeof tt !== 'undefined' && tt && tt.uma) umeng = tt.uma;
                else if (typeof wx !== 'undefined' && wx && wx.uma) umeng = wx.uma;
                else if (typeof GameGlobal !== 'undefined' && GameGlobal && (GameGlobal.uma || GameGlobal.umeng)) umeng = GameGlobal.uma || GameGlobal.umeng;
                else if (typeof globalThis !== 'undefined' && globalThis && (globalThis.uma || globalThis.umeng)) umeng = globalThis.uma || globalThis.umeng;
                else if (typeof window !== 'undefined' && window && (window.uma || window.umeng)) umeng = window.uma || window.umeng;
                else if (typeof global !== 'undefined' && global && (global.uma || global.umeng)) umeng = global.uma || global.umeng;
            } catch (e) { umeng = null; }
            
            if (!umeng) {
                console.error('[UmengBridge] UMA_TrackEvent: 友盟SDK未找到（期望 tt.uma 或 wx.uma） event=' + eventName);
                // SDK 还没就绪时先缓存事件，等待后续 init/resume 后 flush
                try {
                    if (!state.queue) state.queue = [];
                    state.queue.push({ eventName: eventName, props: {} });
                } catch (_) { }
                return;
            }
            
            // 解析参数
            var eventParams = {};
            if (params && params.length > 0) {
                try {
                    eventParams = JSON.parse(params);
                } catch (e) {
                    console.warn('[UmengBridge] 参数JSON解析失败: ' + e.message);
                }
            }
            
            // 合并第二个参数（如果有）
            if (params2 && params2.length > 0) {
                try {
                    var params2Obj = JSON.parse(params2);
                    Object.assign(eventParams, params2Obj);
                } catch (e) {
                    console.warn('[UmengBridge] 参数2 JSON解析失败: ' + e.message);
                }
            }
            
            // 调用友盟事件上报
            if (typeof umeng.trackEvent === 'function') {
                umeng.trackEvent(eventName, eventParams);
                // 若之前有缓存事件，尝试顺便 flush
                try {
                    if (state.queue && state.queue.length > 0 && state.inited) {
                        var q = state.queue;
                        state.queue = [];
                        for (var i = 0; i < q.length; i++) {
                            var item = q[i];
                            try {
                                if (typeof umeng.trackEvent === 'function') umeng.trackEvent(item.eventName, item.props || {});
                                else if (typeof umeng.onEvent === 'function') umeng.onEvent(item.eventName, item.props || {});
                            } catch (e) {
                                try { console.warn('[UmengBridge] flush event failed:', item && item.eventName, e && (e.message || e)); } catch (_) { }
                            }
                        }
                        try { console.log('[UmengBridge] flushed queued events:', q.length); } catch (_) { }
                    }
                } catch (e) { }
            } else if (typeof umeng.onEvent === 'function') {
                umeng.onEvent(eventName, eventParams);
                try {
                    if (state.queue && state.queue.length > 0 && state.inited) {
                        var q = state.queue;
                        state.queue = [];
                        for (var i = 0; i < q.length; i++) {
                            var item = q[i];
                            try {
                                if (typeof umeng.trackEvent === 'function') umeng.trackEvent(item.eventName, item.props || {});
                                else if (typeof umeng.onEvent === 'function') umeng.onEvent(item.eventName, item.props || {});
                            } catch (e) {
                                try { console.warn('[UmengBridge] flush event failed:', item && item.eventName, e && (e.message || e)); } catch (_) { }
                            }
                        }
                        try { console.log('[UmengBridge] flushed queued events:', q.length); } catch (_) { }
                    }
                } catch (e) { }
            } else {
                console.warn('[UmengBridge] UMA_TrackEvent: 友盟SDK未提供事件上报方法，keys=', Object.keys(umeng || {}));
                // 方法未就绪也先缓存
                try {
                    if (!state.queue) state.queue = [];
                    state.queue.push({ eventName: eventName, props: eventParams });
                } catch (_) { }
            }
        } catch (e) {
            console.error('[UmengBridge] 上报事件失败: ' + e.message);
        }
    }
});
