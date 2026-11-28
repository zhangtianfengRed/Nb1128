import fs from 'node:fs/promises';
import {createRequire} from 'node:module';
import {pathToFileURL} from 'node:url';
const req=createRequire('C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/package.json');
const {FileBlob,SpreadsheetFile}=await import(pathToFileURL(req.resolve('@oai/artifact-tool')).href);
const dir='D:/Nb/production/reports/kings-league-characterstyle-ui-20261021';
const plan=JSON.parse(await fs.readFile(`${dir}/unit-icon-alias-source-plan.json`,'utf8'));
const wb=await SpreadsheetFile.importXlsx(await FileBlob.load(`${dir}/Unit-icon-before.xlsx`));
const sheet=wb.worksheets.getItemAt(0);
for(const r of plan){
 if(sheet.getRange(r.address).values[0][0]!==r.old)throw Error(`Unexpected old icon ${r.address}`);
 const row=r.address.slice(2);
 if(Number(sheet.getRange('F'+row).values[0][0])!==r.soliderType)throw Error(`Unexpected role ${row}`);
 sheet.getRange(r.address).values=[[r.new]];
}
wb.recalculate();
for(const r of plan)if(sheet.getRange(r.address).values[0][0]!==r.new)throw Error('Author verification failed');
const preview=await wb.render({sheetName:sheet.name,range:'AV1212:AV1217',scale:1,format:'png'});
await fs.writeFile(`${dir}/UNIT_ICON_ALIAS_SOURCE_QA.png`,new Uint8Array(await preview.arrayBuffer()));
await(await SpreadsheetFile.exportXlsx(wb)).save(`${dir}/Unit-icon-authored.xlsx`);
console.log(JSON.stringify({authored:plan.length,scope:'Only AV icon values for roles1013/1014; preservation merge next'}));
