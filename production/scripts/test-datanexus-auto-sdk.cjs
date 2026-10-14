// Offline actual SDK 1.5.11 + production injection template. No network or real credentials.
const fs = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const path = require('node:path');
const crypto = require('node:crypto');
const root = path.resolve(__dirname, '../..');
const sdkSource = fs.readFileSync(path.join(root,'Client/ThirdParty/TencentAdsSDK/index.umd.js'),'utf8');
assert.equal(crypto.createHash('sha256').update(sdkSource).digest('hex'),
    '1fe7452dab04c7b26337983022261a92346d9318c5ae29545b7317c50434061f',
    'Vendor must match official @dn-sdk/minigame@1.5.11 UMD bytes');
const cs = fs.readFileSync(path.join(root,'Client/Assets/Editor/BuildTool/Editor/TencentAdsInjectorApi.cs'),'utf8');
const template = cs.match(/var template = @"([\s\S]*?)";/)[1].replace(/""/g,'"');
for (const autoTrack of [false,true]) {
    const handlers = {show:[],hide:[]}, storage = {}, timers = [], calls=[];
    const wx = {
        createCanvas:()=>({}),
        getSystemInfoSync:()=>({platform:'devtools',system:'Windows 11',SDKVersion:'3.16.2',version:'8.0.61',model:'test',brand:'test'}),
        getAccountInfoSync:()=>({miniProgram:{appId:'wx-test',envVersion:'release',version:'0.0.16'}}),
        getLaunchOptionsSync:()=>({scene:1001,query:{}}), getEnterOptionsSync:()=>({scene:1001,query:{}}),
        getStorageSync:k=>storage[k], setStorageSync:(k,v)=>storage[k]=v,
        onShow:f=>handlers.show.push(f), onHide:f=>handlers.hide.push(f), onError:()=>{}, onNetworkStatusChange:()=>{},
        getNetworkType:o=>o.success({networkType:'wifi'}), request:()=>{}
    };
    const c={wx,calls,console:{log:()=>{},warn:()=>{},error:()=>{}},
        setTimeout:(f,n)=>{timers.push({f,n});return timers.length;},clearTimeout:()=>{},setInterval:()=>1,clearInterval:()=>{},
        TextEncoder,TextDecoder,Date,Math,Uint8Array,ArrayBuffer};
    c.global=c;c.GameGlobal=c;
    vm.createContext(c);
    const probe = `
        var __probeTrack=module.exports.SDK.prototype.track;
        module.exports.SDK.prototype.track=function(name,params) {
            var automatic=Object.getOwnPropertySymbols(params||{}).some(function(s){return s.description==='autoTrack' && params[s]===true;});
            calls.push({name:name,automatic:automatic});
            return __probeTrack.call(this,name,params);
        };`;
    const generated=template.replace('/*SDK_CONTENT_PLACEHOLDER*/',sdkSource+'\n'+probe)
        .replace('/*FALLBACK_APP_ID_PLACEHOLDER*/','wx-test').replace('/*USER_ACTION_SET_ID*/','1')
        .replace('/*SECRET_KEY*/','a'.repeat(32)).replaceAll('/*AUTO_TRACK*/',String(autoTrack));
    vm.runInContext(generated,c);
    assert.equal(c.dnSDK.getInitResult().inited,true);
    assert.equal(c.dnSDK.sdk_version,'1.5.11','Actual initialized SDK version, not a comment');
    assert.equal(c.dnSDK.config.auto_track,autoTrack);
    assert.equal(c.dnSDK.config.user_action_set_id,1);
    assert.equal(c.dnSDK.config.appid,'wx-test');
    assert.equal(c.dnSDK.setOpenId('o'+'t'.repeat(27)).code,0);
    vm.runInContext(generated,c); // top-level guard must prevent a second instance
    handlers.show.forEach(fn=>fn({scene:1001,query:{}}));
    handlers.hide.forEach(fn=>fn({}));
    for(const name of ['START_APP','ENTER_FOREGROUND','ENTER_BACKGROUND']) {
        const events=calls.filter(e=>e.name===name);
        assert.equal(events.length,1,name+' must not double-report');
        assert.equal(events[0].automatic,autoTrack,name+' ownership must match product setting');
    }
    assert.equal(c.dnSDK.track('LEVEL_PASS',{level_id:1001002,enter_level_id:0.25,ad_cnt:0,duration:60}).code,0);
    assert.equal(c.dnSDK.track('AD_VIDEO_FINISH',{ad_type:1}).code,0);
    assert.doesNotThrow(()=>c.dnSDK.flush());
    const business=calls.filter(e=>e.name==='LEVEL_PASS');
    assert.equal(business.length,1);
    assert.equal(business[0].automatic,false);
}
console.log('PASS: official SDK 1.5.11 hash/runtime version + injection, identity and event acceptance; auto/manual lifecycle exactly once; offline only (not delivery acceptance)');
