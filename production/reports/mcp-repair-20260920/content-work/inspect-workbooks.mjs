import fs from 'node:fs/promises';
import {FileBlob, SpreadsheetFile} from '@oai/artifact-tool';
for (const name of ['Guide','Affix','Sound']) {
 const wb=await SpreadsheetFile.importXlsx(await FileBlob.load(`E:/numberBattle/xls(1)/xls/${name}.xlsx`));
 console.log(name,(await wb.inspect({kind:'workbook,sheet,table',maxChars:2000,tableMaxRows:6,tableMaxCols:8})).ndjson);
 const s=wb.worksheets.getItemAt(0);const values=s.getUsedRange().values;
 console.log(name,JSON.stringify(values.slice(0,5)));
 console.log(name,JSON.stringify(values.map((r,i)=>({row:i+1,values:r})).filter(x=>[40030,30025,100050].includes(Number(x.values[0])))));
 await fs.writeFile(new URL(`${name}-cells.json`,import.meta.url),JSON.stringify(values));
 const blob=await wb.render({sheetName:s.name,range:name==='Sound'?'A1:H10':'A1:H8',scale:1,format:'png'});
 await fs.writeFile(new URL(`${name}-before.png`,import.meta.url),new Uint8Array(await blob.arrayBuffer()));
}
