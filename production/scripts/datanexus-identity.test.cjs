const { readFileSync } = require('node:fs');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const source = readFileSync('Client/Assets/Plugins/WebGL/DataNexusIdentity.jslib', 'utf8');
const apps = ['wx5cefe41aeab223dc','wx4d6062397df765c0','wx1e40d5c4672b1012','wxa0fa3d9adafd5eea','wx875db20ecac366b9','wx4acbd76678156d21','wx2ae6ef6b52a007d8','wx879a5d90c8a4c94b','wx7386ffedabfcb4d0','wx56ffd5735d49973a','wx6fa25d2079a71097'];
function setup(appId = apps[0]) {
  let library, clock, options, aborted = 0, requests = 0;
  const ctx = { LibraryManager: { library: {} }, mergeInto: (_, x) => library = x,
    UTF8ToString: x => x, stringToNewUTF8: x => x,
    setTimeout: f => (clock = f, 1), clearTimeout: () => {},
    wx: { getAccountInfoSync: () => ({miniProgram:{appId}}), request: x => {
      requests++; options=x; return {abort(){aborted++; x.fail({errMsg:'private'});}};
    }}
  };
  vm.createContext(ctx); vm.runInContext(source, ctx);
  for (const [k,v] of Object.entries(library)) if (!k.endsWith('__deps')) ctx[k.replace(/^\$/, '')] = v;
  return { ctx, start: (url='https://example.com/login', id=appId, code='test-code') => ctx.DN_BeginOpenIdLogin(url,JSON.stringify({appId:id,code}),id),
    options: () => options, poll: () => ctx.DN_PollOpenIdLogin(), timeout: () => clock(),
    aborted: () => aborted, requests: () => requests,
    success: (body={success:true,appid:appId,openid:'test-user'}) => options.success({statusCode:200,data:JSON.stringify(body)}) };
}
let tests = 0;
function test(name, body) { body(); tests++; console.log('PASS ' + name); }
test('client bridge and server have exactly the same eleven identity products', () => {
  const client=readFileSync('Client/Assets/Src/Game/Com/Network/LoginService.cs','utf8');
  const server=readFileSync('server/wechat-login/index.js','utf8');
  const ids = text => [...new Set(text.match(/wx[a-f0-9]{16}/g) || [])].sort();
  assert.deepEqual(ids(client),[...apps].sort());
  assert.deepEqual(ids(source),[...apps].sort());
  assert.deepEqual(ids(server),[...apps].sort());
});
test('configured production endpoint is the verified SCF origin', () => {
  const client = readFileSync('Client/Assets/Src/Game/Com/Network/LoginService.cs','utf8');
  const endpoint = /public const string WeChatIdentityEndpoint = "([^"]+)";/.exec(client)?.[1];
  assert.equal(endpoint,'https://1476155335-hui9z7rz0x.ap-guangzhou.tencentscf.com');
  const s=setup(); assert.equal(s.start(endpoint),0); assert.equal(s.options().url,endpoint);
});
for (const appId of apps) test('own AppID exchange '+appId, () => {
  const s=setup(appId); assert.equal(s.start(),0); assert.equal(s.start(),1);
  assert.equal(s.options().method,'POST'); assert.equal(s.options().data.appId,appId);
  assert.equal(s.options().data.code,'test-code'); s.success({success:true,appid:appId,openid:'test-user',session_key:'private'});
  assert.deepEqual(JSON.parse(s.poll()),{success:true,appid:appId,openid:'test-user'});
  assert.equal(s.aborted(),1); s.options().fail(); assert.equal(JSON.parse(s.poll()).success,true);
});
test('timeout and cancellation suppress stale callbacks', () => {
  const s=setup(); s.start(); const old=s.options(); s.timeout();
  assert.match(s.poll(),/request_timeout/); assert.equal(s.aborted(),1);
  s.ctx.DN_CancelOpenIdLogin(); s.start(); old.success({statusCode:200,data:JSON.stringify({success:true,appid:apps[0],openid:'old'})});
  assert.equal(s.poll(),0); s.ctx.DN_CancelOpenIdLogin(); assert.equal(s.aborted(),2);
});
test('malformed/binary/oversized/status/redirect responses fail closed', () => {
  for (const event of [{statusCode:200,data:'x'.repeat(4097)}, {statusCode:200,data:'not-json'},
      {statusCode:200,data:new ArrayBuffer(1)}, {statusCode:302,data:'{}'}, {statusCode:500,data:'private'}]) {
    const s=setup(); s.start(); s.options().success(event); assert.equal(s.poll(),'{"dn_error":"request_failed"}');
  }
});
test('missing/wrong product identity and unsuccessful exchange rejected', () => {
  for (const result of [{success:false,appid:apps[0],openid:'user'}, {success:true,appid:apps[1],openid:'user'},
      {success:true,appid:apps[0]}, {success:true,appid:apps[0],openid:' '}, {success:true,appid:apps[0],openid:'user\n'}, {success:1,appid:apps[0],openid:'user'}]) {
    const s=setup(); s.start(); s.success(result); assert.match(s.poll(),/request_failed/);
  }
});
test('invalid endpoint and unsupported/cross-app product never requests', () => {
  for (const url of ['', 'http://example.com', 'wss://example.com', 'https://user@example.com',
      'https://example.com?code=x', 'https://example.com#x', 'https://example.com:8443', 'https://example.com\\@evil.com']) {
    const s=setup(); assert.equal(s.start(url),2); assert.equal(s.requests(),0);
  }
  for (const id of ['ttd651a0ec4837399007','wx0000000000000000',apps[1]]) {
    const s=setup(); assert.equal(s.start(undefined,id),2); assert.equal(s.requests(),0);
  }
});
test('Douyin host or unavailable account API never requests', () => {
  const s=setup(); s.ctx.tt={}; assert.equal(s.start(),2); assert.equal(s.requests(),0);
  delete s.ctx.tt; delete s.ctx.wx.getAccountInfoSync; assert.equal(s.start(),2); assert.equal(s.requests(),0);
});
test('synchronous request error is sanitized', () => {
  const s=setup(); s.ctx.wx.request=()=>{throw Error('private');}; assert.equal(s.start(),0);
  assert.equal(s.poll(),'{"dn_error":"request_failed"}');
});
test('synchronous completion abort and reentrant fail cannot corrupt success', () => {
  const s=setup(); let aborted=0;
  s.ctx.wx.request=x=>{x.success({statusCode:200,data:JSON.stringify({success:true,appid:apps[0],openid:'user'})});return {abort(){aborted++;x.fail();}};};
  s.start(); assert.equal(aborted,1); assert.equal(JSON.parse(s.poll()).openid,'user');
});
console.log('DataNexusIdentity '+tests+'/'+tests+' PASS');
