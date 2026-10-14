#!/usr/bin/env node
'use strict';
// Release-specific safety gate. Never evaluate generated game.js or log credentials.
const fs = require('node:fs');
const path = require('node:path');
const https = require('node:https');
const crypto = require('node:crypto');
const ROOT = path.resolve(__dirname, '../..');
const PRODUCTS = require('./wx-all-sdk1511-release.json');
function createGate(product) {
const E=PRODUCTS[product];
if(!E) throw new Error('Unknown approved product');
const hasUmeng=['Xiaobing','Cuipi'].includes(product);
const BUILD = path.join(ROOT, 'Client/WXProj'+E.suffix);
const AA = path.join(ROOT, 'Client/BuildArtifacts'+E.suffix+'/ServerData/WebGL');
const BUCKET = 'oss-sz-open-static-5764f5a1abffe5c14064493e69db25aa';
const PREFIX = E.base+'/v'+E.version+'/wechat_'+product+'/';
const CDN = 'https://static2.zcoregames.com/' + PREFIX;
const OSS = BUCKET + '.oss-cn-shenzhen.aliyuncs.com';
const fail = message => { throw new Error(message); };
const digest = (data, algorithm = 'sha256', encoding = 'hex') => crypto.createHash(algorithm).update(data).digest(encoding);
function walk(dir) {
  return fs.readdirSync(dir, {withFileTypes:true}).sort((a,b)=>a.name.localeCompare(b.name)).flatMap(e => {
    const p = path.join(dir,e.name);
    if (e.isSymbolicLink()) fail('Symlink forbidden in release input');
    return e.isDirectory() ? walk(p) : e.isFile() ? [p] : [];
  });
}
function literal(text, name) {
  const matches = [...text.matchAll(new RegExp('\\b' + name + '\\s*:\\s*[\"\']([^\"\']+)[\"\']','g'))];
  if(matches.length !== 1) fail('Missing/ambiguous generated field: ' + name);
  return matches[0][1];
}
function prepare() {
  const buildManifest=JSON.parse(fs.readFileSync(path.join(ROOT,'Client/BuildOutput'+E.suffix+'/build-manifest.json'),'utf8'));
  if(buildManifest.result!=='Succeeded' || buildManifest.targetPlatform!=='WeChat' || buildManifest.buildVersion!==E.version ||
    buildManifest.cdnRemoteBaseUrl!==CDN.slice(0,-1) ||
    !['PlayerBuild','AddressablesBuild','PostProcess','TencentAdsInject'].every(name =>
      buildManifest.stepRecords.some(s=>s.step===name && s.status==='Succeeded')))
    fail('Final successful matching full build manifest required');
  const expectedMeta={'ad.runtimeConfig.generated':'true','ad.runtimeConfig.wechatAppId':E.appid,
    'ad.runtimeConfig.wechat.rewarded':E.rewarded,'ad.runtimeConfig.wechat.native':E.native,
    'ad.runtimeConfig.wechat.interstitial':'','ad.runtimeConfig.wechat.banner':'',
    'ad.runtimeConfig.douyin.rewarded':'','ad.runtimeConfig.douyin.interstitial':'','ad.runtimeConfig.douyin.banner':''};
  if(!E.source) expectedMeta['tencentads.inject.skipped']='DataNexus user action set id is not configured.';
  else {
    expectedMeta['tencentads.userActionSetId']=E.source;
    expectedMeta['tencentads.autoTrack']='true';
    expectedMeta['tencentads.secretEnvVarName']=E.env;
  }
  for(const [key,value] of Object.entries(expectedMeta)) {
    const matches=(buildManifest.meta||[]).filter(entry=>entry.key===key);
    if(matches.length!==1 || matches[0].value!==value) fail('Wrong or missing approved runtime ad configuration');
  }
  const mini = path.join(BUILD,'minigame');
  const web = path.join(BUILD,'webgl');
  const game = fs.readFileSync(path.join(mini,'game.js'),'utf8');
  if (literal(game,'DATA_CDN').replace(/\/$/,'') !== CDN.slice(0,-1)) fail('DATA_CDN is not the approved release URL');
  const project = JSON.parse(fs.readFileSync(path.join(mini,'project.config.json'),'utf8'));
  if(project.appid !== E.appid) fail('Wrong product AppID');
  const banned=Object.entries(PRODUCTS).filter(([name])=>name!==product).flatMap(([,e])=>[e.appid,e.base,e.source]).filter(Boolean);
  banned.push('numberbattle.redtianfeng.xyz');
  const vendor=fs.readFileSync(path.join(ROOT,'Client/ThirdParty/TencentAdsSDK/index.umd.js'));
  if(digest(vendor)!=='1fe7452dab04c7b26337983022261a92346d9318c5ae29545b7317c50434061f') fail('Official SDK 1.5.11 hash mismatch');
  if(E.source && !game.includes(vendor.toString('utf8'))) fail('Exact SDK 1.5.11 absent from emitted game');
  let sourceFound = false;
  if(walk(mini).some(p=>/\.(?:pem|key|pfx|p12|csv|env)$/i.test(p))) fail('Forbidden credential-like file in generated project');
  for(const p of walk(mini).filter(p=>/\.(js|json)$/.test(p))) {
    const raw = fs.readFileSync(p,'utf8');
    const t = require('./assert-shared-identity-allowlist.cjs')(raw,path.basename(p));
    if(/-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----|\b(?:appsecret|appSecret|AppSecret)\s*[:=]\s*["'][^"']+["']/.test(t)) fail('Forbidden private credential material in generated code');
    if(banned.some(x=>t.includes(x))) fail('Other product identity/CDN found in '+path.relative(mini,p));
    if(!E.source && /user_action_set_id|@dn-sdk|datanexus\.min/i.test(t)) fail('Disabled product has DataNexus injection');
    if (!hasUmeng && ((path.basename(p)==='game.js' && /umeng|uma\.init/i.test(t)) || /umeng|umtrack/i.test(path.basename(p)))) fail('Unapproved Umeng injection present');
    sourceFound ||= !!E.source && t.includes(E.source);
  }
  if(E.source && (!sourceFound || !new RegExp('\\buser_action_set_id\\s*:\\s*'+E.source+'\\b').test(game))) fail('Expected DataNexus data source absent');
  if(E.source && !/\bauto_track\s*:\s*true\b/.test(game)) fail('DataNexus automatic collection is not enabled');
  const data = literal(game,'DATA_FILE_MD5');
  if(hasUmeng && (!game.includes('// [UMENG INJECT START]') || !game.includes('// [UMENG INJECT END]'))) fail('Expected product Umeng injection absent');
  const code = literal(game,'CODE_FILE_MD5');
  if(!/^[a-f0-9]+$/i.test(data+code)) fail('Invalid generated file hash');
  if(E.source) require('./assert-scf-build.cjs')(mini,web,code,data);
  const map = new Map();
  function add(file, relative) {
    if(!/^[A-Za-z0-9_./-]+$/.test(relative) || relative.split('/').some(x=>x==='..'||x==='')) fail('Unsafe object key');
    const bytes = fs.readFileSync(file);
    const entry = {file:path.relative(ROOT,file).replace(/\\/g,'/'), key:PREFIX+relative, bytes:bytes.length, sha256:digest(bytes)};
    if(map.has(entry.key) && map.get(entry.key).sha256!==entry.sha256) fail('Conflicting object key');
    map.set(entry.key,entry);
  }
  for(const file of fs.readdirSync(web)) if(/\.(txt|br|wasm|bin)$/.test(file)) add(path.join(web,file),file);
  for(const file of walk(path.join(web,'StreamingAssets'))) add(file,path.relative(web,file).replace(/\\/g,'/'));
  for(const file of walk(AA)) add(file,'ServerData/WebGL/'+path.relative(AA,file).replace(/\\/g,'/'));
  const entries=[...map.values()].sort((a,b)=>a.key.localeCompare(b.key));
  for(const required of [data+'.webgl.data.unityweb.bin.txt',code+'.webgl.wasm.code.unityweb.wasm.br','StreamingAssets/aa/settings.json','StreamingAssets/aa/catalog.json','ServerData/WebGL/catalog_'+E.version+'.json','ServerData/WebGL/catalog_'+E.version+'.hash']) {
    if(!map.has(PREFIX+required)) fail('Required release asset missing: '+required);
  }
  if(map.get(PREFIX+data+'.webgl.data.unityweb.bin.txt').bytes!==Number(literal(game,'DATA_FILE_SIZE'))) fail('Data size mismatch');
  for(const e of entries.filter(e=>/\.(json|hash)$/.test(e.key))) {
    const t=fs.readFileSync(path.join(ROOT,e.file),'utf8');
    if(banned.some(x=>t.includes(x))) fail('Stale address in '+e.key);
    if(e.key.endsWith('.json')) {
      const doc=JSON.parse(t);
      const ids=[];
      function inspect(x) {if(typeof x==='string' && /^https?:\/\//i.test(x)) ids.push(x); else if(x && typeof x==='object') Object.values(x).forEach(inspect);}
      inspect(doc);
      for(const url of ids) {
        if(!url.startsWith(CDN)) fail('Unapproved catalog URL in '+e.key);
        if(!map.has(PREFIX+url.slice(CDN.length))) fail('Catalog resource absent from manifest');
      }
    }
  }
  if(!entries.some(e=>e.key.endsWith('.bundle'))) fail('No remote bundles');
  return {version:E.version,appid:project.appid,dataSource:E.source||null,cdn:CDN,bucket:BUCKET,entries};
}
function assertUrl(url, method='GET') {
  if(url.protocol!=='https:' || url.port || url.username || url.password || url.search || url.hash ||
    ![OSS,'static2.zcoregames.com'].includes(url.hostname) || !url.pathname.startsWith('/'+PREFIX) ||
    !/^[A-Za-z0-9_./-]+$/.test(url.pathname) || !['GET','PUT'].includes(method) ||
    (method==='PUT' && url.hostname!==OSS)) fail('Request outside approved release');
}
function providerErrorCode(xml) {
  // Fixed allowlist only: never return server Message, IDs or arbitrary XML text.
  const code=/<Code>\s*([A-Za-z]+)\s*<\/Code>/.exec(xml.slice(0,16384));
  const allowed=['AccessDenied','SignatureDoesNotMatch','InvalidAccessKeyId',
    'RequestTimeTooSkewed','InvalidSecurityToken','SecurityTokenExpired',
    'NoSuchBucket','NoSuchKey','FileAlreadyExists','InvalidArgument',
    'MalformedXML','InvalidDigest','BadDigest','InternalError','ServiceUnavailable'];
  return code && allowed.includes(code[1]) ? code[1] : 'Unknown';
}
function request(url, method='GET', headers={}, body=null) {
  assertUrl(url,method);
  return new Promise((resolve,reject)=>{
    const req=https.request(url,{method,headers},res=>{
      // Never follow redirects (including same-host redirects).
      const hash=crypto.createHash('sha256'); let bytes=0;
      const diagnostic=[]; let diagnosticBytes=0;
      const captureError=url.hostname===OSS && res.statusCode>=400;
      res.on('data',c=>{
        bytes+=c.length;hash.update(c);
        if(captureError && diagnosticBytes<16384) {
          const part=c.subarray(0,16384-diagnosticBytes);
          diagnostic.push(Buffer.from(part));diagnosticBytes+=part.length;
        }
      });
      res.on('end',()=>resolve({status:res.statusCode,bytes,sha256:hash.digest('hex'),
        providerCode:captureError ? providerErrorCode(Buffer.concat(diagnostic).toString('utf8')) : null}));
      res.on('error',()=>reject(new Error('Response stream failed')));
    });
    req.setTimeout(120000,()=>req.destroy(new Error('Request timeout')));
    req.on('error',()=>reject(new Error('HTTPS request failed')));
    req.end(body);
  });
}
function signedHeaders(method,key,body) {
  const id=process.env.WECHAT_STATIC2_OSS_ACCESS_KEY_ID;
  const secret=process.env.WECHAT_STATIC2_OSS_ACCESS_KEY_SECRET;
  if(!id||!secret) fail('OSS credential environment variables missing');
  if(!key.startsWith(PREFIX)) fail('Signing outside approved release');
  const date=new Date().toUTCString();
  const headers={Date:date};
  let md5='',type='',canonical='';
  if(body!==null) {
    md5=digest(body,'md5','base64');type='application/octet-stream';
    headers['Content-MD5']=md5;headers['Content-Type']=type;headers['Content-Length']=body.length;
    headers['x-oss-forbid-overwrite']='true';canonical='x-oss-forbid-overwrite:true\n';
  }
  const stringToSign=method+'\n'+md5+'\n'+type+'\n'+date+'\n'+canonical+'/'+BUCKET+'/'+key;
  headers.Authorization='OSS '+id+':'+crypto.createHmac('sha1',secret).update(stringToSign).digest('base64');
  return headers;
}
async function run(mode) {
  if(!['prepare','verify','upload'].includes(mode)) fail('Usage: product prepare|verify|upload');
  const manifest=prepare();
  if(mode==='prepare') {console.log(JSON.stringify(manifest,null,2));return;}
  for(const e of manifest.entries) {
    if(mode==='upload') {
      const url=new URL('https://'+OSS+'/'+e.key);
      const current=await request(url,'GET',signedHeaders('GET',e.key,null));
      if(current.status===200) {
        if(current.bytes!==e.bytes||current.sha256!==e.sha256) fail('Existing OSS object differs; refusing overwrite: '+e.key);
      } else if(current.status===404) {
        const body=fs.readFileSync(path.join(ROOT,e.file));
        if(body.length!==e.bytes||digest(body)!==e.sha256) fail('Local asset changed during upload');
        const put=await request(url,'PUT',signedHeaders('PUT',e.key,body),body);
        if(put.status!==200) fail('OSS PUT failed ('+put.status+', providerCode='+put.providerCode+'): '+e.key);
      } else fail('OSS GET failed ('+current.status+', providerCode='+current.providerCode+'): '+e.key);
    }
    const result=await request(new URL('https://static2.zcoregames.com/'+e.key));
    if(result.status!==200||result.bytes!==e.bytes||result.sha256!==e.sha256) fail('CDN verification failed ('+result.status+'): '+e.key);
    console.log('Verified '+e.key);
  }
  console.log('PASS: '+manifest.entries.length+' CDN objects match local SHA256 and size.');
}
return {prepare,run,assertUrl,providerErrorCode};
}
if(require.main===module) {
  try { createGate(process.argv[2]).run(process.argv[3]).catch(e=>{console.error(e.message);process.exitCode=1;}); }
  catch(e) { console.error(e.message);process.exitCode=1; }
}
module.exports={createGate,PRODUCTS};
