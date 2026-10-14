'use strict';
const assert=require('node:assert/strict');
const strip=require('./assert-shared-identity-allowlist.cjs');
const file='webgl.wasm.framework.unityweb.js';
const declaration='var allowed=["wx5cefe41aeab223dc","wx4d6062397df765c0","wx1e40d5c4672b1012","wxa0fa3d9adafd5eea","wx875db20ecac366b9","wx4acbd76678156d21"];';
const fixture='function DN_BeginOpenIdLogin(a,b,c){'+declaration+'if(allowed.indexOf(appId)<0)return 2;if(account.miniProgram.appId!==appId)return 2;}';
assert.equal(strip(fixture,file),fixture.replace(declaration,'var allowed=[];'));
assert.equal(strip(fixture,'game.js'),fixture);
const currentDeclaration=declaration.replace('];',',"wx2ae6ef6b52a007d8","wx879a5d90c8a4c94b"];');
assert.equal(strip(fixture.replace(declaration,currentDeclaration),file),fixture.replace(declaration,'var allowed=[];'));
const extensions=['wx2ae6ef6b52a007d8','wx879a5d90c8a4c94b','wx7386ffedabfcb4d0','wx56ffd5735d49973a','wx6fa25d2079a71097'];
const makeDeclaration=extra=>declaration.replace('];',','+extra.map(id=>JSON.stringify(id)).join(',')+'];');
for(const count of [1,3,5]) {
 const exact=makeDeclaration(extensions.slice(0,count));
 assert.equal(strip(fixture.replace(declaration,exact),file),fixture.replace(declaration,'var allowed=[];'));
}
for(const extra of [extensions.slice(0,4),[...extensions].reverse(),[...extensions,extensions[0]],
 [...extensions.slice(0,4),'wx0000000000000000']])
 assert.throws(()=>strip(fixture.replace(declaration,makeDeclaration(extra)),file));
assert.throws(()=>strip(fixture.replace(declaration,currentDeclaration.replace('wx2ae6ef6b52a007d8','wx0000000000000000')),file));
for(const bad of [fixture.replace('wx5cefe41aeab223dc','wx56ffd5735d49973a'),fixture+declaration,
 fixture.replace('allowed.indexOf(appId)<0','false'),fixture.replace('account.miniProgram.appId!==appId','false'),
 fixture.replace('DN_BeginOpenIdLogin','other'),fixture.replace(declaration,'')]) assert.throws(()=>strip(bad,file));
const injected=strip(fixture+';var stolen="wx5cefe41aeab223dc";',file);
assert.match(injected,/wx5cefe41aeab223dc/); // Foreign scans still see identities outside the verified declaration.
console.log('PASS: legacy/current shared allowlists and foreign-identity rejection');
