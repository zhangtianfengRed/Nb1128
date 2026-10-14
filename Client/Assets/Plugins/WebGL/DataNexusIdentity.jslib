mergeInto(LibraryManager.library, {
    $DNIdentity: { current: null },
    $DNIdentityFinish__deps: ['$DNIdentity'],
    $DNIdentityFinish: function (state, result) {
        if (DNIdentity.current !== state || state.done) return;
        state.done = true;
        state.result = result;
        clearTimeout(state.timer);
        var task = state.task;
        state.task = null;
        if (task) { try { task.abort(); } catch (_) {} }
    },
    DN_BeginOpenIdLogin__deps: ['$DNIdentity', '$DNIdentityFinish'],
    DN_BeginOpenIdLogin: function (urlPtr, jsonPtr, appIdPtr) {
        if (DNIdentity.current && !DNIdentity.current.done) return 1;
        var url = UTF8ToString(urlPtr), request = UTF8ToString(jsonPtr), appId = UTF8ToString(appIdPtr);
        var allowed = ['wx5cefe41aeab223dc', 'wx4d6062397df765c0', 'wx1e40d5c4672b1012',
            'wxa0fa3d9adafd5eea', 'wx875db20ecac366b9', 'wx4acbd76678156d21', 'wx2ae6ef6b52a007d8',
            'wx879a5d90c8a4c94b', 'wx7386ffedabfcb4d0', 'wx56ffd5735d49973a', 'wx6fa25d2079a71097'];
        // No credentials, query, fragment, port or non-HTTPS transport.
        if (!/^https:\/\/[a-z0-9.-]+\.[a-z]{2,}(\/[^?#\s\\]*)?$/.test(url) ||
            allowed.indexOf(appId) < 0 || !request || request.length > 4096) return 2;
        var body;
        try {
            if (typeof wx === 'undefined' || typeof tt !== 'undefined' || typeof wx.request !== 'function') return 2;
            var account = wx.getAccountInfoSync();
            if (!account || !account.miniProgram || account.miniProgram.appId !== appId) return 2;
            body = JSON.parse(request);
            if (!body || body.appId !== appId || typeof body.code !== 'string' ||
                !body.code || body.code.length > 1024 || Object.keys(body).length !== 2) return 2;
        } catch (_) { return 2; }
        var state = { done: false, result: '', task: null, timer: null };
        DNIdentity.current = state;
        var fail = function () { DNIdentityFinish(state, '{"dn_error":"request_failed"}'); };
        state.timer = setTimeout(function () {
            DNIdentityFinish(state, '{"dn_error":"request_timeout"}');
        }, 15000);
        try {
            state.task = wx.request({
                url: url, method: 'POST', data: body,
                header: { 'content-type': 'application/json' },
                timeout: 15000, dataType: 'text', responseType: 'text', enableCache: false,
                success: function (event) {
                    if (DNIdentity.current !== state || state.done) return;
                    if (!event || event.statusCode !== 200 || typeof event.data !== 'string' || event.data.length > 4096) { fail(); return; }
                    try {
                        var result = JSON.parse(event.data);
                        if (!result || result.success !== true || result.appid !== appId ||
                            typeof result.openid !== 'string' || !result.openid || result.openid.length > 128 ||
                            /[^A-Za-z0-9_-]/.test(result.openid)) { fail(); return; }
                        // Only identity fields; never forward session_key/provider error text.
                        DNIdentityFinish(state, JSON.stringify({ success: true, appid: appId, openid: result.openid }));
                    } catch (_) { fail(); }
                },
                fail: fail
            });
            if (state.done && state.task) {
                try { state.task.abort(); } catch (_) {}
                state.task = null;
            }
        } catch (_) { fail(); }
        request = ''; body = null;
        return 0;
    },
    DN_PollOpenIdLogin__deps: ['$DNIdentity', '$stringToNewUTF8'],
    DN_PollOpenIdLogin: function () {
        var state = DNIdentity.current;
        // IL2CPP owns and frees the allocated return string.
        return state && state.done ? stringToNewUTF8(state.result) : 0;
    },
    DN_CancelOpenIdLogin__deps: ['$DNIdentity', '$DNIdentityFinish'],
    DN_CancelOpenIdLogin: function () {
        if (DNIdentity.current) DNIdentityFinish(DNIdentity.current, '{"dn_error":"cancelled"}');
        DNIdentity.current = null;
    }
});
