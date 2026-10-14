'use strict';
const fs=require('node:fs');
const path=require('node:path');
function metadataFromData(bytes){
 const magic=Buffer.from('UnityWebData1.0\0');
 if(bytes.length<magic.length+4 || !bytes.subarray(0,magic.length).equals(magic)) throw new Error('Invalid emitted Unity data header');
 const headerEnd=bytes.readUInt32LE(magic.length);
 if(headerEnd<magic.length+4 || headerEnd>bytes.length) throw new Error('Invalid emitted Unity data bounds');
 let cursor=magic.length+4,metadata=null;
 while(cursor<headerEnd){
  if(cursor+12>headerEnd) throw new Error('Truncated Unity data entry');
  const offset=bytes.readUInt32LE(cursor),size=bytes.readUInt32LE(cursor+4),length=bytes.readUInt32LE(cursor+8);
  cursor+=12;
  if(length===0 || cursor+length>headerEnd || offset<headerEnd || offset+size>bytes.length) throw new Error('Invalid Unity data entry bounds');
  const name=bytes.subarray(cursor,cursor+length).toString('utf8');cursor+=length;
  if(name==='Il2CppData/Metadata/global-metadata.dat'){
   if(metadata!==null) throw new Error('Duplicate emitted IL2CPP metadata');
   metadata=bytes.subarray(offset,offset+size);
  }
 }
 if(!metadata || metadata.length<8 || metadata.readUInt32LE(0)!==0xfab11baf) throw new Error('Valid emitted IL2CPP metadata required');
 return metadata;
}
module.exports=function assertScfBuild(mini,web,code,data){
 const framework=fs.readFileSync(path.join(mini,'webgl.wasm.framework.unityweb.js'),'utf8');
 if(!framework.includes('DN_BeginOpenIdLogin') || !framework.includes('request_timeout') || !framework.includes('getAccountInfoSync') || !/\.request\s*\(/.test(framework)) throw new Error('Generated native HTTPS identity bridge absent');
 // IL2CPP managed string literals are shipped in the data archive metadata, not WASM.
 if(!/^[a-f0-9]+$/i.test(data)) throw new Error('Invalid emitted data identity');
 const metadata=metadataFromData(fs.readFileSync(path.join(web,data+'.webgl.data.unityweb.bin.txt')));
 const endpoint='https://1476155335-hui9z7rz0x.ap-guangzhou.tencentscf.com';
 if(!metadata.includes(Buffer.from(endpoint,'utf8'))) throw new Error('Approved SCF endpoint absent from emitted IL2CPP metadata');
};
module.exports.metadataFromData=metadataFromData;
