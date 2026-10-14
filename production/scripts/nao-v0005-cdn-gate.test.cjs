'use strict';
// Offline pure guard cases: never reads credentials or contacts OSS/CDN.
const assert=require('node:assert/strict');
const {isOwnGeneratedUrl}=require('./nao-v0005-cdn-gate.cjs');
const base='https://numberbattle.redtianfeng.xyz/naozigenbushang2026';
for(const url of [base,base+'/',base+'/v0.0.5/douyin_Nao',base+'/v0.0.5/douyin_Nao/',
  base+'/v0.0.5/douyin_Nao/aa/settings.json'])
  assert.equal(isOwnGeneratedUrl(url),true,url);
for(const url of [base+'/../foreign/',base+'/v0.0.99/douyin_Nao/aa/settings.json',
  base+'/v0.0.5/douyin_Nao/../../other/',base+'/v0.0.5/douyin_Nao/%2e%2e/foreign/',
  base+'?redirect=other',base+'#other',base.replace('https:','http:'),
  base.replace('numberbattle.redtianfeng.xyz','api.redtianfeng.xyz'),
  base.replace('https://','https://user@'),base+'-other/'])
  assert.equal(isOwnGeneratedUrl(url),false,url);
console.log('PASS: 15 offline generated URL isolation cases');
