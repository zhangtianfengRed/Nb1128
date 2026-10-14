'use strict';
const { test } = require('node:test');
const assert = require('node:assert/strict');
const { EventEmitter } = require('node:events');
const { createHandler } = require('./index.js');
const apps = [
  ['wx4d6062397df765c0','CUIPI','cuipi'], ['wx5cefe41aeab223dc','XIAOBINGCLG','xiaobingclg'],
  ['wxa0fa3d9adafd5eea','XBGJ','xbgj'], ['wx1e40d5c4672b1012','BUBU','bubu'],
  ['wx875db20ecac366b9','TIANQIONG','tianqiong'], ['wx4acbd76678156d21','GONGCHENG','gongcheng'],
  ['wx2ae6ef6b52a007d8','YIQICHONG','yiqichong'],
  ['wx879a5d90c8a4c94b','ZHENQIAN','zhenqian'],
  ['wx7386ffedabfcb4d0','SHOUXIN','shouxin'],
  ['wx56ffd5735d49973a','DINGFENG','dingfeng'],
  ['wx6fa25d2079a71097','SHILIAN','shilian']
];
const env = Object.fromEntries(apps.map((a,i) => ['WX_APP_SECRET_'+a[1], (i+1).toString(16).repeat(32)]));
const openid = 'o_test_OpenId_1234567890123456';
function harness({status=200, body=JSON.stringify({openid, session_key:'FORBIDDEN_SESSION'}), mode}={}) {
  const calls=[];
  const transport = { get(options, cb) {
    calls.push(options);
    const req = new EventEmitter(); req.destroy=()=>{req.destroyed=true;};
    if (mode==='throw') throw new Error('secret_raw_error');
    if (mode==='stall') return req;
    process.nextTick(()=>{
      if(mode==='error'){req.emit('error',new Error('secret_raw_error'));return;}
      const res = new EventEmitter(); res.statusCode=status;res.resume=()=>{};res.destroy=()=>{};
      cb(res);
      if(mode==='abort') {res.emit('aborted');return;}
      res.emit('data',Buffer.from(body));res.emit('end');
    });
    return req;
  }};
  return {calls, run:createHandler({env,transport}), transport};
}
function input(extra={}) {return {httpMethod:'POST',body:JSON.stringify({appId:apps[0][0],code:'valid_code_123',...extra})};}
for (const [appId,key,variant] of apps) test('own identity '+variant,async()=>{
  const h=harness();const result=await h.run(input({appId,variant}));
  assert.equal(result.statusCode,200);
  assert.deepEqual(JSON.parse(result.body),{success:true,appid:appId,openid});
  assert.equal(result.headers['Cache-Control'],'no-store');
  assert.equal(h.calls[0].hostname,'api.weixin.qq.com');assert.equal(h.calls[0].rejectUnauthorized,true);
  const url=new URL('https://api.weixin.qq.com'+h.calls[0].path);
  assert.equal(url.searchParams.get('appid'),appId);assert.equal(url.searchParams.get('secret'),env['WX_APP_SECRET_'+key]);
  assert(!result.body.includes('session'));assert(!result.body.includes('FORBIDDEN'));
});
test('legacy xiaobing is Xbgj only',async()=>{
  const h=harness(); const r=await h.run({variant:'xiaobing',code:'abc'});
  assert.equal(JSON.parse(r.body).appid,apps[2][0]);
  assert.equal((await h.run(input({variant:'xiaobing',appId:apps[1][0]}))).statusCode,400);
});
for(const variant of ['__proto__','constructor','toString','unknown']) test('reject prototype/unknown '+variant,async()=>{
  const h=harness();assert.equal((await h.run(input({variant}))).statusCode,400);assert.equal(h.calls.length,0);
});
for (const body of [{appId:'wx0000000000000000'}, {appId:null}, {code:''}, {code:'bad&secret=x'}, {code:'a'.repeat(257)}, {variant:'gongcheng'}, {variant:7}]) test('reject malformed '+JSON.stringify(body),async()=>{
  const h=harness();assert.equal((await h.run(input(body))).statusCode,400);assert.equal(h.calls.length,0);
});
test('unknown app does not access secrets or network',async()=>{
  let accesses=0;const h=harness();const run=createHandler({env:new Proxy({}, {get(){accesses++;throw Error();}}),transport:h.transport});
  assert.equal((await run(input({appId:'wx0000000000000000'}))).statusCode,400);assert.equal(accesses,0);assert.equal(h.calls.length,0);
});
test('missing canonical Xbgj does not borrow legacy or other secret',async()=>{
  const h=harness();const run=createHandler({env:{WX_APP_SECRET_XIAOBING:'1'.repeat(32)},transport:h.transport});
  assert.equal((await run(input({appId:apps[2][0]}))).statusCode,503);assert.equal(h.calls.length,0);
});
for (const [appId,key,variant] of apps) test('missing own secret fails closed '+variant,async()=>{
  const h=harness();const others={...env};delete others['WX_APP_SECRET_'+key];
  const run=createHandler({env:others,transport:h.transport});
  const result=await run(input({appId,variant}));
  assert.equal(result.statusCode,503);assert.equal(JSON.parse(result.body).error,'APP_NOT_CONFIGURED');
  assert.equal(h.calls.length,0);
});
test('HTTP method and bodies rejected before network',async()=>{
  const h=harness();
  for(const e of [{...input(),httpMethod:'GET'}, {...input(),body:'x'.repeat(5000)}, {...input(),body:'not json'}, {...input(),body:'[]'}, {...input(),body:'null'}, {...input(),body:{}}, {...input(),isBase64Encoded:true,body:'%%%'}]) assert.notEqual((await h.run(e)).statusCode,200);
  assert.equal(h.calls.length,0);
});
test('strict base64 and requestContext v2 POST accepted',async()=>{
  const h=harness();const e=input();delete e.httpMethod;e.requestContext={http:{method:'POST'}};e.isBase64Encoded=true;e.body=Buffer.from(e.body).toString('base64');
  assert.equal((await h.run(e)).statusCode,200);
});
for(const spec of [{status:302},{status:500},{body:'broken'}, {body:'null'}, {body:'[]'}, {body:'x'.repeat(8193)}, {body:JSON.stringify({errcode:40029,errmsg:'sensitive server detail'})}, {body:JSON.stringify({openid:'bad'})}, {mode:'error'}, {mode:'throw'}, {mode:'abort'}]) test('sanitized upstream '+JSON.stringify(spec).slice(0,70),async()=>{
  const h=harness(spec);const result=await h.run(input());assert.equal(result.statusCode,502);
  assert.deepEqual(Object.keys(JSON.parse(result.body)).sort(),['error','success']);
  assert(!result.body.includes('secret'));assert(!result.body.includes('sensitive'));assert(!result.body.includes('session'));
});
test('wall clock deadline bounds stalled upstream',async()=>{
  const h=harness({mode:'stall'});const before=Date.now();const r=await h.run(input());
  assert.equal(r.statusCode,504);assert(Date.now()-before<6500);
});
