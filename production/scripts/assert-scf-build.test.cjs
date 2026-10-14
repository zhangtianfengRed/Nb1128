'use strict';
const assert=require('node:assert/strict');
const parse=require('./assert-scf-build.cjs').metadataFromData;
const magic=Buffer.from('UnityWebData1.0\0'),name=Buffer.from('Il2CppData/Metadata/global-metadata.dat');
function fixture(){
 const end=magic.length+4+12+name.length,b=Buffer.alloc(end+8);
 magic.copy(b);b.writeUInt32LE(end,magic.length);
 const p=magic.length+4;b.writeUInt32LE(end,p);b.writeUInt32LE(8,p+4);b.writeUInt32LE(name.length,p+8);name.copy(b,p+12);
 b.writeUInt32LE(0xfab11baf,end);return b;
}
assert.equal(parse(fixture()).length,8);
for(const change of [b=>b.subarray(0,5),b=>{b[0]=0;return b},b=>{b.writeUInt32LE(999999,magic.length);return b},b=>{b.writeUInt32LE(1,magic.length+4);return b},b=>{b.writeUInt32LE(999999,magic.length+8);return b},b=>{b.writeUInt32LE(999999,magic.length+12);return b},b=>{b[b.length-8]=0;return b}]) assert.throws(()=>parse(change(fixture())));
console.log('PASS: 8 emitted Unity data metadata parser cases');
