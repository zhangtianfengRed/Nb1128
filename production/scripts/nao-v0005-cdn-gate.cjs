#!/usr/bin/env node
'use strict';
// Release-specific safety gate. Never evaluate generated game.js or log credentials.
const fs = require('node:fs');
const path = require('node:path');
const https = require('node:https');
const crypto = require('node:crypto');
const ROOT = path.resolve(__dirname, '../..');
const BUILD = path.join(ROOT, 'Client/DouyinProjNaoV0005');
const AA = path.join(ROOT, 'Client/BuildArtifactsNaoV0005/ServerData/WebGL');
const BUCKET = 'numberbattle';
const PREFIX = 'naozigenbushang2026/v0.0.5/douyin_Nao/';
const CDN = 'https://numberbattle.redtianfeng.xyz/' + PREFIX;
const OSS = BUCKET + '.oss-cn-beijing.aliyuncs.com';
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
function isOwnGeneratedUrl(value) {
  try {
    const url=new URL(value);
    if(url.protocol!=='https:' || url.hostname!=='numberbattle.redtianfeng.xyz' ||
      url.port || url.username || url.password || url.search || url.hash) return false;
    const cachePath='/naozigenbushang2026';
    return url.pathname===cachePath || url.pathname===cachePath+'/' ||
      url.pathname==='/'+PREFIX.slice(0,-1) ||
      url.pathname.startsWith('/'+PREFIX);
  } catch { return false; }
}
function prepare() {
  const buildManifest=JSON.parse(fs.readFileSync(path.join(ROOT,'Client/BuildOutputNaoV0005/build-manifest.json'),'utf8'));
  if(buildManifest.result!=='Succeeded'||buildManifest.targetPlatform!=='Douyin'||
    buildManifest.buildVersion!=='0.0.5'||buildManifest.cdnRemoteBaseUrl!==CDN.slice(0,-1)||
    !['PlayerBuild','AddressablesBuild','PostProcess'].every(name => buildManifest.stepRecords.some(s =>
      s.step===name&&s.status==='Succeeded'))) fail('Final successful full Nao build manifest required');
  // BuildTool.CdnUploadStep: Douyin StreamingAssets/aa maps to /aa;
  // Addressables BuildTarget output maps to /ServerData/WebGL.
  // DouyinPlatformBuilder.TryResolveTtMinigameRoot prefers the child. Its
  // EnsureProjectAtSpecifiedDir also mirrors the child onto BUILD; two copies
  // are expected, but only the child is the tmg upload root (avoid webgl nesting).
  const candidates = [path.join(BUILD,'tt-minigame'), BUILD].filter(p =>
    fs.existsSync(path.join(p,'project.config.json')) && fs.existsSync(path.join(p,'game.js')));
  if(candidates.length===0) fail('Final Douyin mini-game root absent');
  const mini=candidates[0];
  if(candidates.length===2) {
    for(const name of ['project.config.json','game.js','game.json'])
      if((name==='project.config.json'
        ? JSON.stringify(JSON.parse(fs.readFileSync(path.join(candidates[0],name),'utf8'))) !== JSON.stringify(JSON.parse(fs.readFileSync(path.join(candidates[1],name),'utf8')))
        : digest(fs.readFileSync(path.join(candidates[0],name)))!==digest(fs.readFileSync(path.join(candidates[1],name)))))
        fail('Divergent mirrored Douyin project: '+name);
  }
  const project=JSON.parse(fs.readFileSync(path.join(mini,'project.config.json'),'utf8'));
  if(project.appid!=='ttd651a0ec4837399007') fail('Wrong Nao project AppID');
  const game=fs.readFileSync(path.join(mini,'game.js'),'utf8');
  if(literal(game,'APPID')!==project.appid) fail('Wrong generated APPID');
  if(literal(game,'DATA_CDN').replace(/\/$/,'')!==CDN.slice(0,-1)) fail('Wrong DATA_CDN');
  if(/api\.redtianfeng\.xyz|static2\.zcoregames\.com/.test(game)) fail('Foreign resource/cache URL');
  for(const hit of game.matchAll(/https?:\/\/numberbattle\.redtianfeng\.xyz[^"'\s,\)\]]*/g)) {
    if(!isOwnGeneratedUrl(hit[0])) fail('Foreign same-host resource/cache path');
  }
  if(project.projectname!=='脑子跟不上') fail('Wrong displayed project name');
  // GAME_NAME is Stark's binary basename, NOT the user-visible product name:
  // this export has cc5b...webgl.data.unityweb.bin.br and GAME_NAME="webgl".
  const binaryName=literal(game,'GAME_NAME');
  const dataHash=literal(game,'DATA_FILE_MD5');
  if(!/^[A-Za-z0-9_-]+$/.test(binaryName)||!/^[a-f0-9]+$/i.test(dataHash)) fail('Unsafe generated binary name');
  const binary=path.join(mini,'data-package',dataHash+'.'+binaryName+'.data.unityweb.bin.br');
  if(!fs.existsSync(binary)||fs.statSync(binary).size===0) fail('Generated data subpackage absent');
  if(!/\buseDataCDNAsStreamingAssetsUrl\s*:\s*true\b/.test(game)) fail('Expected remote StreamingAssets');
  if(!/\bloadDataPackageFromSubpackage\s*:\s*true\b/.test(game))
    fail('Non-subpackage data needs additional reviewed binary CDN mapping');
  if(/P8SDK|UMENG INJECT|DATANEXUS INJECT|TencentAdsInject/i.test(game)) fail('Unenrolled SDK bootstrap');
  const map=new Map();
  function add(file,relative) {
    if(!/^[A-Za-z0-9_./-]+$/.test(relative)||relative.split('/').some(x=>x==='..'||x==='')) fail('Unsafe key');
    if(!/\.(json|hash|bundle|xml|bin)$/.test(relative)) fail('Unreviewed resource extension: '+relative);
    const bytes=fs.readFileSync(file);
    const entry={file:path.relative(ROOT,file).replace(/\\/g,'/'),key:PREFIX+relative,bytes:bytes.length,sha256:digest(bytes)};
    if(map.has(entry.key)) fail('Duplicate object key');
    map.set(entry.key,entry);
  }
  const aa=path.join(mini,'StreamingAssets/aa');
  for(const file of walk(aa)) add(file,'aa/'+path.relative(aa,file).replace(/\\/g,'/'));
  for(const file of walk(AA)) add(file,'ServerData/WebGL/'+path.relative(AA,file).replace(/\\/g,'/'));
  for(const required of ['aa/settings.json','aa/catalog.json','ServerData/WebGL/catalog_0.0.5.json','ServerData/WebGL/catalog_0.0.5.hash'])
    if(!map.has(PREFIX+required)) fail('Required resource absent: '+required);
  const entries=[...map.values()].sort((a,b)=>a.key.localeCompare(b.key));
  if(!entries.some(e=>e.key.endsWith('.bundle'))) fail('No remote bundles');
  for(const e of entries.filter(e=>e.key.endsWith('.json'))) {
    const doc=JSON.parse(fs.readFileSync(path.join(ROOT,e.file),'utf8'));
    function inspect(x) {
      if(typeof x==='string' && /^https?:\/\//i.test(x)) {
        if(!x.startsWith(CDN)) fail('Unapproved catalog URL: '+e.key);
        if(!map.has(PREFIX+x.slice(CDN.length))) fail('Catalog dependency absent: '+e.key);
      } else if(x&&typeof x==='object') Object.values(x).forEach(inspect);
    }
    inspect(doc);
  }
  return {version:'0.0.5',appid:project.appid,cdn:CDN,bucket:BUCKET,entries};
}
function request(url, method='GET', headers={}, body=null) {
  if(url.protocol!=='https:' || ![OSS,'numberbattle.redtianfeng.xyz'].includes(url.hostname) || !url.pathname.startsWith('/'+PREFIX)) fail('Request outside approved release');
  return new Promise((resolve,reject)=>{
    const req=https.request(url,{method,headers},res=>{
      // Never follow redirects (including same-host redirects).
      const hash=crypto.createHash('sha256'); let bytes=0;
      res.on('data',c=>{bytes+=c.length;hash.update(c);});
      res.on('end',()=>resolve({status:res.statusCode,bytes,sha256:hash.digest('hex')}));
      res.on('error',()=>reject(new Error('Response stream failed')));
    });
    req.setTimeout(120000,()=>req.destroy(new Error('Request timeout')));
    req.on('error',()=>reject(new Error('HTTPS request failed')));
    req.end(body);
  });
}
function signedHeaders(method,key,body) {
  const id=process.env.ALIYUN_OSS_ACCESS_KEY_ID;
  const secret=process.env.ALIYUN_OSS_ACCESS_KEY_SECRET;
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
  if(!['prepare','verify','upload'].includes(mode)) fail('Usage: node production/scripts/nao-v0005-cdn-gate.cjs prepare|verify|upload');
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
        if(put.status!==200) fail('OSS PUT failed ('+put.status+'): '+e.key);
      } else fail('OSS GET failed ('+current.status+'): '+e.key);
    }
    const result=await request(new URL('https://numberbattle.redtianfeng.xyz/'+e.key));
    if(result.status!==200||result.bytes!==e.bytes||result.sha256!==e.sha256) fail('CDN verification failed ('+result.status+'): '+e.key);
    console.log('Verified '+e.key);
  }
  console.log('PASS: '+manifest.entries.length+' CDN objects match local SHA256 and size.');
}
if(require.main===module) run(process.argv[2]).catch(e=>{console.error(e.message);process.exitCode=1;});
module.exports={prepare,run,isOwnGeneratedUrl};
