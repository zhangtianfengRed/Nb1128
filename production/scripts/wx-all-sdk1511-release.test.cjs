'use strict';
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const crypto=require('node:crypto');
const {createGate,PRODUCTS}=require('./wx-all-sdk1511-cdn-gate.cjs');
const root=path.resolve(__dirname,'../..');
let checks=0;
assert.equal(Object.keys(PRODUCTS).length,11);
assert.equal(Object.values(PRODUCTS).filter(e=>e.source).length,11);
assert.equal(new Set(Object.values(PRODUCTS).map(e=>e.appid)).size,11);
assert.equal(new Set(Object.values(PRODUCTS).map(e=>e.suffix)).size,11);
for(const [name,e] of Object.entries(PRODUCTS)){
 const config=fs.readFileSync(path.join(root,'Client/Assets/Editor/BuildTool/Configs/BuildToolConfig_WX_'+name+'.asset'),'utf8');
 function value(key){const m=config.match(new RegExp('^  '+key+':([^\\r\\n]*)','m'));assert.ok(m,key);return m[1].trim();}
 assert.equal(value('wechatAppId'),e.appid);
 // A completed BuildTool invocation may already have auto-advanced saved next version.
 assert.ok([e.version,e.version.replace(/\d+$/,n=>String(Number(n)+1))].includes(value('buildVersion')));
 assert.equal(value('cdnBaseUrl'),'https://static2.zcoregames.com/'+e.base);
 assert.equal(value('cdnPrefixPattern'),'v{version}/{platform}_'+name);
 assert.equal(value('tencentAdsUserActionSetId'),e.source);
 assert.equal(value('tencentAdsSecretEnvVarName'),e.env);
 assert.equal(value('tencentAdsAutoTrack'),e.source?'1':'0');
 assert.equal(value('wechatRewardedAdId'),e.rewarded);
 assert.equal(value('wechatNativeAdId'),e.native);
 for(const key of ['wechatBannerAdId','wechatInterstitialAdId']) assert.equal(value(key),'');
 const gate=createGate(name);
 const prefix=e.base+'/v'+e.version+'/wechat_'+name+'/';
 gate.assertUrl(new URL('https://static2.zcoregames.com/'+prefix+'asset.bundle'));
 assert.throws(()=>gate.assertUrl(new URL('http://static2.zcoregames.com/'+prefix+'asset.bundle')));
 assert.throws(()=>gate.assertUrl(new URL('https://static2.zcoregames.com/'+prefix+'asset.bundle'),'PUT'));
 assert.throws(()=>gate.assertUrl(new URL('https://evil.example/'+prefix+'asset.bundle')));
 assert.throws(()=>gate.assertUrl(new URL('https://static2.zcoregames.com/'+prefix+'asset.bundle?key=secret')));
 for(const [other,o] of Object.entries(PRODUCTS)) if(other!==name)
  assert.throws(()=>gate.assertUrl(new URL('https://static2.zcoregames.com/'+o.base+'/v'+o.version+'/wechat_'+other+'/asset.bundle')));
 assert.equal(gate.providerErrorCode('<Code>AccessDenied</Code><Message>secret-value</Message>'),'AccessDenied');
 assert.equal(gate.providerErrorCode('<Code>secret-value</Code>'),'Unknown');
 checks++;
}
const script=fs.readFileSync(path.join(__dirname,'wx-all-sdk1511-cdn-gate.cjs'),'utf8');
assert.ok(script.includes("headers['x-oss-forbid-overwrite']='true'"));
assert.ok(script.includes('Existing OSS object differs; refusing overwrite'));
assert.ok(script.includes('current.sha256!==e.sha256'));
assert.ok(script.includes('result.sha256!==e.sha256'));
assert.ok(script.includes("if(E.source) require('./assert-scf-build.cjs')"));
assert.ok(script.includes('Disabled product has DataNexus injection'));
const sdk=fs.readFileSync(path.join(root,'Client/ThirdParty/TencentAdsSDK/index.umd.js'));
assert.equal(crypto.createHash('sha256').update(sdk).digest('hex'),'1fe7452dab04c7b26337983022261a92346d9318c5ae29545b7317c50434061f');
assert.throws(()=>createGate('Douyin'));
console.log('PASS: '+checks+' product/config matrices, URL isolation, redaction, SDK hash and no-overwrite invariants. No network/build/upload.');
