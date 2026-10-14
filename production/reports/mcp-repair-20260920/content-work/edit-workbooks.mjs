import fs from 'node:fs/promises';
import {FileBlob, SpreadsheetFile} from '@oai/artifact-tool';
const output='E:/numberBattle/production/reports/mcp-repair-20260920/content-work/outputs';
await fs.mkdir(output,{recursive:true});
for(const name of ['Guide','Affix','Sound']) {
 const wb=await SpreadsheetFile.importXlsx(await FileBlob.load(`E:/numberBattle/production/reports/mcp-repair-20260920/content-baseline/xls(1)/xls/${name}.xlsx`));
 const s=wb.worksheets.getItemAt(0);
 if(name==='Guide') s.getRange('C9').values=[['战士们，开始战斗吧']];
 if(name==='Affix') {s.getRange('P112').values=[[100]];s.getRange('P177').values=[[100]];}
 if(name==='Sound') {
  s.getRange('A29:H29').copyFrom(s.getRange('A28:H28'),'all');
  s.getRange('A30:H30').copyFrom(s.getRange('A28:H28'),'all');
  s.getRange('A29:H30').values=[[1,'按钮点击',0,'Sound/button',1,0.3,100,false],[10005,'士兵死亡',0,'Sound/die1',1,0.3,100,false]];
 }
 const ranges=name==='Guide'?['A7:H9']:name==='Affix'?['N110:Q113','N175:Q178']:['A27:H30'];
 for(let i=0;i<ranges.length;i++) {
  console.log(name,(await wb.inspect({kind:'table',range:`${s.name}!${ranges[i]}`,include:'values,formulas',tableMaxRows:5,tableMaxCols:8})).ndjson);
  const blob=await wb.render({sheetName:s.name,range:ranges[i],scale:1,format:'png'});
  await fs.writeFile(`${output}/${name}-after-${i}.png`,new Uint8Array(await blob.arrayBuffer()));
 }
 console.log((await wb.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!',options:{useRegex:true,maxResults:20},summary:'formula error scan'})).ndjson);
 await (await SpreadsheetFile.exportXlsx(wb)).save(`${output}/${name}.xlsx`);
}
