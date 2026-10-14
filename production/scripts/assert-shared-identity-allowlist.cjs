'use strict';
// Exempt only the exact shared native bridge allowlist from foreign-identity scans.
// This is static inspection, never evaluation of generated game code.
const approved=['wx5cefe41aeab223dc','wx4d6062397df765c0','wx1e40d5c4672b1012',
 'wxa0fa3d9adafd5eea','wx875db20ecac366b9','wx4acbd76678156d21'];
module.exports=function stripVerifiedAllowlist(text, basename){
 if(basename!=='webgl.wasm.framework.unityweb.js') return text;
 const pattern=/var allowed=\[([^\]]*)\];/g;
 const matches=[...text.matchAll(pattern)];
 if(matches.length!==1) throw new Error('Expected exactly one shared identity allowlist');
 const match=matches[0];
 let ids;
 try { ids=JSON.parse('['+match[1]+']'); } catch (_) { throw new Error('Invalid shared identity allowlist'); }
 // Exact historical releases: six original products, then Yiqichong, Zhenqian,
 // Shouxin. Current source adds the two formally enrolled Dingfeng/Shilian apps.
 // No arbitrary subsets, permutations, duplicates or foreign IDs are exempted.
 const extensions=['wx2ae6ef6b52a007d8','wx879a5d90c8a4c94b','wx7386ffedabfcb4d0','wx56ffd5735d49973a','wx6fa25d2079a71097'];
 const versions=[0,1,2,3,5].map(count=>JSON.stringify([...approved,...extensions.slice(0,count)]));
 if(!versions.includes(JSON.stringify(ids))) throw new Error('Shared identity allowlist changed');
 const before=text.slice(Math.max(0,match.index-350),match.index);
 const after=text.slice(match.index+match[0].length,match.index+match[0].length+750);
 if(!before.includes('DN_BeginOpenIdLogin(') ||
    !after.includes('allowed.indexOf(appId)<0') ||
    !after.includes('account.miniProgram.appId!==appId'))
  throw new Error('Shared identity rejection guards absent');
 return text.slice(0,match.index)+'var allowed=[];'+text.slice(match.index+match[0].length);
};
