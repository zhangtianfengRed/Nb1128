mergeInto(LibraryManager.library, {
    $DNBridgeGetGlobal: function () {
        return typeof globalThis !== 'undefined' ? globalThis : (typeof window !== 'undefined' ? window : global);
    },
    $DNBridgeGetState__deps: ['$DNBridgeGetGlobal'],
    $DNBridgeGetState: function () {
        var g = DNBridgeGetGlobal();
        return g.__DN_BRIDGE_STATE__ || (g.__DN_BRIDGE_STATE__ = {
            queue: [], openId: '', sdk: null, identified: false, timer: null, deadline: 0
        });
    },
    $DNBridgeGetSdk__deps: ['$DNBridgeGetGlobal'],
    $DNBridgeGetSdk: function () {
        return typeof GameGlobal !== 'undefined' && GameGlobal.dnSDK ? GameGlobal.dnSDK : DNBridgeGetGlobal().dnSDK;
    },
    $DNBridgeLog: function (stage, eventName, code) {
        // Never print SDK messages, identifiers, request bodies or properties.
        var name = typeof eventName === 'string' && /^[A-Z_]{1,64}$/.test(eventName) ? eventName : 'UNKNOWN';
        console.log('[DataNexus] ' + stage + ' event=' + name + ' code=' + (typeof code === 'number' ? code : -1));
    },
    $DNBridgeFlushQueue__deps: ['$DNBridgeGetState', '$DNBridgeGetSdk', '$DNBridgeLog'],
    $DNBridgeFlushQueue: function () {
        var state = DNBridgeGetState();
        if (state.timer !== null) { clearTimeout(state.timer); state.timer = null; }
        var now = Date.now();
        while (state.queue.length && now - state.queue[0].created >= 120000) {
            DNBridgeLog('expired', state.queue.shift().eventName, -2);
        }
        var sdk = DNBridgeGetSdk();
        if (state.sdk !== sdk) { state.sdk = sdk; state.identified = false; }
        var ready = false;
        try { ready = !!(sdk && typeof sdk.getInitResult === 'function' && sdk.getInitResult().inited); } catch (e) {}
        if (ready && !state.identified && state.openId) {
            try {
                var identityResult = sdk.setOpenId(state.openId);
                state.identified = !!(identityResult && identityResult.code === 0);
                if (!state.identified) DNBridgeLog('identity_rejected', 'IDENTITY', identityResult && identityResult.code);
            } catch (e) { DNBridgeLog('identity_failed', 'IDENTITY', -1); }
        }
        if (ready && state.identified) {
            while (state.queue.length) {
                var item = state.queue[0];
                var result;
                try {
                    if (item.type === 'register') result = sdk.onRegister();
                    else if (item.type === 'tutorialFinish') result = sdk.onTutorialFinish();
                    else result = sdk.track(item.eventName, item.props);
                } catch (e) { result = { code: -1 }; }
                // 100 means not initialized. Retain FIFO head for bounded retry.
                if (result && result.code === 100) break;
                state.queue.shift();
                DNBridgeLog(result && result.code === 0 ? 'accepted' : 'rejected', item.eventName, result && result.code);
            }
        }
        if ((state.queue.length || (state.openId && !state.identified)) && now < state.deadline) {
            state.timer = setTimeout(DNBridgeFlushQueue, 500);
        } else if (state.queue.length) {
            while (state.queue.length) DNBridgeLog('expired', state.queue.shift().eventName, -2);
        }
    },
    $DNBridgeInvoke__deps: ['$DNBridgeGetState', '$DNBridgeFlushQueue', '$DNBridgeLog'],
    $DNBridgeInvoke: function (item) {
        var state = DNBridgeGetState();
        if (item.type === 'setOpenId') {
            if (!item.openId) return;
            state.openId = item.openId;
            state.identified = false;
        } else {
            if (state.queue.length >= 128) { DNBridgeLog('queue_full', item.eventName, -3); return; }
            item.created = Date.now();
            state.queue.push(item);
        }
        if (!state.deadline || Date.now() >= state.deadline || item.type === 'setOpenId') state.deadline = Date.now() + 120000;
        DNBridgeFlushQueue();
    },
    DN_SetOpenId__deps: ['$DNBridgeInvoke'],
    DN_SetOpenId: function (ptr) { DNBridgeInvoke({ type: 'setOpenId', openId: UTF8ToString(ptr) }); },
    DN_TrackEvent__deps: ['$DNBridgeInvoke', '$DNBridgeLog'],
    DN_TrackEvent: function (namePtr, propsPtr) {
        var name = UTF8ToString(namePtr);
        var props;
        try { props = JSON.parse(UTF8ToString(propsPtr) || '{}'); }
        catch (e) { DNBridgeLog('invalid_json', name, -4); return; }
        DNBridgeInvoke({ type: 'track', eventName: name, props: props });
    },
    DN_OnRegister__deps: ['$DNBridgeInvoke'],
    DN_OnRegister: function () { DNBridgeInvoke({ type: 'register', eventName: 'REGISTER' }); },
    DN_OnTutorialFinish__deps: ['$DNBridgeInvoke'],
    DN_OnTutorialFinish: function () { DNBridgeInvoke({ type: 'tutorialFinish', eventName: 'TUTORIAL_FINISH' }); }
});
