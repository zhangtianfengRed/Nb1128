// Pure VM mocks. No network, SDK credentials, Unity or build output required.
const fs = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const source = fs.readFileSync(path.join(root, 'Client/Assets/Plugins/WebGL/TencentAdsBridge.jslib'), 'utf8');
function harness() {
    let now = 1000, id = 0;
    const timers = new Map(), logs = [], calls = [];
    const c = { LibraryManager: { library: {} }, mergeInto: Object.assign, UTF8ToString: x => x,
        Date: { now: () => now }, console: { log: x => logs.push(x) },
        setTimeout: fn => { timers.set(++id, fn); return id; }, clearTimeout: n => timers.delete(n) };
    vm.createContext(c); vm.runInContext(source, c);
    for (const [k,v] of Object.entries(c.LibraryManager.library)) if (typeof v === 'function') c[k.replace(/^\$/, '')] = v;
    const sdk = { getInitResult: () => ({inited: true}), setOpenId: () => ({code:0}),
        track: n => { calls.push(n); return {code:0}; },
        onRegister: () => {calls.push('REGISTER');return {code:0};},
        onTutorialFinish: () => {calls.push('TUTORIAL_FINISH');return {code:0};} };
    return { c, sdk, calls, logs, timers, tick(ms=500) {now += ms; const t=[...timers.values()]; timers.clear();t.forEach(f=>f());} };
}
{
    const h=harness(); h.c.DN_TrackEvent('LOAD_FINISH','{}'); h.c.DN_TrackEvent('LEVEL_ENTER','{}');
    h.c.DN_SetOpenId('private-id'); assert.equal(h.calls.length,0);
    h.c.dnSDK=h.sdk; h.tick(); assert.deepEqual(h.calls,['LOAD_FINISH','LEVEL_ENTER']);
    assert.equal(h.timers.size,0); assert(!h.logs.join('').includes('private-id'));
}
{
    const h=harness(); h.c.dnSDK=h.sdk; h.c.DN_TrackEvent('LOAD_FINISH','{}'); h.tick();
    assert.equal(h.calls.length,0); h.sdk.getInitResult=()=>({inited:false});h.c.DN_SetOpenId('id');h.tick();
    assert.equal(h.calls.length,0);h.sdk.getInitResult=()=>({inited:true});h.tick();assert.equal(h.calls.length,1);
}
{
    const h=harness();h.c.dnSDK=h.sdk;h.sdk.setOpenId=()=>{throw Error('private-id');};
    h.c.DN_SetOpenId('id');h.c.DN_TrackEvent('LEVEL_ENTER','{}');assert.equal(h.calls.length,0);
    h.sdk.setOpenId=()=>({code:101});h.tick();assert.equal(h.calls.length,0);
    h.sdk.setOpenId=()=>({code:0});h.tick();assert.deepEqual(h.calls,['LEVEL_ENTER']);assert(!h.logs.join('').includes('private-id'));
}
{
    const h=harness();h.c.dnSDK=h.sdk;h.c.DN_SetOpenId('id');
    h.sdk.track=()=>({code:100});h.c.DN_TrackEvent('LEVEL_ENTER','{}');h.c.DN_TrackEvent('LEVEL_PASS','{}');
    assert.equal(h.c.DNBridgeGetState().queue.length,2);
    h.sdk.track=n=>{h.calls.push(n);return {code:n==='LEVEL_ENTER'?101:0};};h.tick();
    assert.deepEqual(h.calls,['LEVEL_ENTER','LEVEL_PASS']);assert(h.logs.some(x=>x.includes('rejected event=LEVEL_ENTER code=101')));
}
{
    const h=harness();for(let i=0;i<129;i++)h.c.DN_TrackEvent('LEVEL_ENTER','{}');
    assert.equal(h.c.DNBridgeGetState().queue.length,128);assert(h.logs.some(x=>x.includes('queue_full')));
    h.tick(120000);assert.equal(h.c.DNBridgeGetState().queue.length,0);assert.equal(h.timers.size,0);
    h.c.dnSDK=h.sdk;h.c.DN_SetOpenId('id');h.c.DN_OnRegister();h.c.DN_OnTutorialFinish();
    assert.deepEqual(h.calls,['REGISTER','TUTORIAL_FINISH']);
}
{
    const h=harness();h.c.DN_TrackEvent('LEVEL_ENTER','{invalid-private');
    assert.equal(h.c.DNBridgeGetState().queue.length,0);assert(!h.logs.join('').includes('private'));
}
// Run the actual C# injection template with only a mocked SDK body and dummy values.
{
    const h=harness();h.c.dnSDK=h.sdk;h.c.DN_SetOpenId('id');
    h.sdk.track=()=>undefined;h.c.DN_TrackEvent('LEVEL_ENTER','{}');
    assert(h.logs.some(x=>x.includes('rejected event=LEVEL_ENTER code=-1')));
    let identified=0;h.c.dnSDK={...h.sdk,setOpenId:()=>{identified++;return {code:0};},track:n=>{h.calls.push(n);return {code:0};}};
    h.c.DN_TrackEvent('LEVEL_EXIT','{}');assert.equal(identified,1);assert.deepEqual(h.calls,['LEVEL_EXIT']);
}
{
    const cs=fs.readFileSync(path.join(root,'Client/Assets/Editor/BuildTool/Editor/TencentAdsInjectorApi.cs'),'utf8');
    let template=cs.match(/var template = @"([\s\S]*?)";/)[1].replace(/""/g,'"');
    template=template.replace('/*SDK_CONTENT_PLACEHOLDER*/','module.exports = { SDK: FakeSDK };')
        .replace('/*FALLBACK_APP_ID_PLACEHOLDER*/','dummy').replace('/*USER_ACTION_SET_ID*/','1').replace('/*SECRET_KEY*/','dummy');
    for(const autoTrack of [false,true]) for(const inited of [true,false]) {
        let config, constructors=0;const logs=[],events=[],handlers={show:[],hide:[]};
        const wx={onShow:f=>handlers.show.push(f),onHide:f=>handlers.hide.push(f)};
        function FakeSDK(c){
            constructors++;config=c;this.getInitResult=()=>({inited});
            this.onAppStart=()=>{events.push('START_APP');return {code:0};};
            this.track=n=>{events.push(n);return {code:0};};this.flush=()=>{};
            if(inited && c.auto_track) {
                events.push('START_APP');
                wx.onShow(()=>events.push('ENTER_FOREGROUND'));
                wx.onHide(()=>events.push('ENTER_BACKGROUND'));
            }
        }
        const c={FakeSDK,console:{log:x=>logs.push(x),warn:x=>logs.push(x),error:x=>logs.push(x)},wx};
        const generated=template.replaceAll('/*AUTO_TRACK*/',String(autoTrack));
        vm.runInNewContext(generated,c);assert.equal(config.auto_track,autoTrack);
        vm.runInNewContext(generated,c);assert.equal(constructors,1,'Duplicate injection must not initialize SDK twice');
        if(!inited){assert.equal(events.length,0);assert.equal(handlers.show.length,0);continue;}
        assert.equal(handlers.show.length,1);assert.equal(handlers.hide.length,1);
        handlers.show.forEach(f=>f());handlers.hide.forEach(f=>f());
        assert.deepEqual(events,['START_APP','ENTER_FOREGROUND','ENTER_BACKGROUND']);
        c.dnSDK.track('LEVEL_PASS');assert.equal(events.filter(e=>e==='LEVEL_PASS').length,1);
        config.on_report_complete({code:0,message:'private-message',data:{info:{openid:'private-id'},actions:[{action_type:'LEVEL_PASS',action_param:{secret:'private-secret'}}]}});
        assert(logs.some(x=>x.includes('delivered event=LEVEL_PASS code=0')));assert(!logs.join('').includes('private'));
        config.on_report_complete({code:101,data:{actions:[{action_type:'LEVEL_PASS'}]}});
        assert(logs.some(x=>x.includes('delivery_failed event=LEVEL_PASS code=101')));
    }
}
console.log('PASS: DataNexus FIFO/readiness/identity/rejection/expiry/overflow/privacy/injection callbacks/manual and auto lifecycle exclusivity');
