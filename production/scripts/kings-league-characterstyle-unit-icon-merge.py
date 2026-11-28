"""Merge artifact-authored visual aliases while preserving all unrelated XLSX/JSON bytes."""
from pathlib import Path
import json,zipfile,xml.etree.ElementTree as ET,re,hashlib
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';SOURCE=ROOT/'xls(1)/xls/Unit.xlsx';REF=ROOT/'Client/Assets/Resources/Ref/tb_unit_ref.json';NS={'s':'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
def sha(b):return hashlib.sha256(b).hexdigest()
def cells(z):
 ss=[''.join(e.itertext())for e in ET.fromstring(z.read('xl/sharedStrings.xml')).findall('s:si',NS)];out={}
 for c in ET.fromstring(z.read('xl/worksheets/sheet1.xml')).findall('.//s:c',NS):
  v=c.find('s:v',NS);value=v.text if v is not None else None
  if c.get('t')=='s':value=ss[int(value)]
  elif c.get('t')=='inlineStr':value=''.join(c.find('s:is',NS).itertext())
  out[c.get('r')]=(value,c.findtext('s:f',None,NS),c.get('s'))
 return out
def main():
 plan=json.loads((OUT/'unit-icon-alias-source-plan.json').read_text());assert len(plan)==186;before=OUT/'Unit-icon-before.xlsx';assert SOURCE.read_bytes()==before.read_bytes(),'Concurrent source change'
 backup=OUT/'batch14-icon-alias-before.zip';assert not backup.exists(),'Refuse overwrite original transaction archive'
 with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
  for p in[SOURCE,REF]:z.write(p,p.relative_to(ROOT).as_posix())
 with zipfile.ZipFile(before)as b,zipfile.ZipFile(OUT/'Unit-icon-authored.xlsx')as a:
  oldcells=cells(b);authored=cells(a);xml=b.read('xl/worksheets/sheet1.xml').decode();changes=[]
  for r in plan:
   addr=r['address'];assert oldcells[addr][0]==r['old']and authored[addr][0]==r['new'];assert oldcells['F'+addr[2:]][0]==str(r['soliderType']);assert oldcells['A'+addr[2:]][0]==r['rowID']
   m=re.search(r'<c\b(?=[^>]*\br="'+addr+r'")[^>]*>.*?</c>',xml);assert m;old=m[0];head=old[:old.index('>')+1];head=re.sub(r'\bt="[^"]+"','t="inlineStr"',head);assert 't="inlineStr"'in head;new=head+'<is><t>'+r['new']+'</t></is></c>';xml=xml.replace(old,new,1);changes.append(dict(address=addr,old=old,new=new))
  preserved=OUT/'Unit-icon-preserved.xlsx'
  with zipfile.ZipFile(preserved,'w')as z:
   for info in b.infolist():z.writestr(info,xml.encode()if info.filename=='xl/worksheets/sheet1.xml'else b.read(info.filename))
 with zipfile.ZipFile(before)as b,zipfile.ZipFile(preserved)as n:
  assert b.namelist()==n.namelist();members=[p for p in b.namelist()if b.read(p)!=n.read(p)];assert members==['xl/worksheets/sheet1.xml'];now=cells(n);diff=[k for k in oldcells if oldcells[k]!=now[k]];assert set(diff)=={r['address']for r in plan}
 # Keep original JSON formatting; replace only the two authorized role icon fields.
 raw=REF.read_bytes();text=raw.decode('utf-8-sig');records=[]
 def change(m):
  line=m[0];r=json.loads(line.rstrip(',\r\n'))
  if r.get('soliderType')not in[1013,1014]:return line
  assert r['icon']=='GUI/Icon/Card/add_CC';new='GUI/Icon/Card/add_role'+str(r['soliderType']);records.append(dict(id=r['id'],soliderType=r['soliderType'],field='icon',old=r['icon'],new=new));assert line.count('"icon":"GUI/Icon/Card/add_CC"')==1;return line.replace('"icon":"GUI/Icon/Card/add_CC"','"icon":"'+new+'"')
 text=re.sub(r'(?m)^\{"id":[^\r\n]+',change,text);assert len(records)==186;newraw=text.encode('utf-8');oldparsed=json.loads(raw);newparsed=json.loads(newraw)
 for a,b in zip(oldparsed['datas'],newparsed['datas']):
  delta=[k for k in a if a[k]!=b[k]];assert delta==(['icon']if a['soliderType']in[1013,1014]else[])
 SOURCE.write_bytes(preserved.read_bytes());REF.write_bytes(newraw)
 result=dict(batch=14,status='PASS visual aliases only',authoring='@oai/artifact-tool',workbookCells=changes,JSONFields=records,changedXLSXMembers=members,otherXLSXMembersByteIdentical=True,sourceBeforeSHA256=sha(before.read_bytes()),sourceAfterSHA256=sha(SOURCE.read_bytes()),refBeforeSHA256=sha(raw),refAfterSHA256=sha(newraw),unchanged='stat/link/skill/all non-icon fields, all styles/formulas/sharedStrings/native worksheet members preserved')
 (OUT/'batch14-icon-alias-installed-manifest.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
 with zipfile.ZipFile(OUT/'batch14-icon-alias-after.zip','w',zipfile.ZIP_DEFLATED)as z:
  for p in[SOURCE,REF]:z.write(p,p.relative_to(ROOT).as_posix())
 print({'sourceCells':len(changes),'JSONIconFields':len(records),'onlySheet1MemberChanged':True})
if __name__=='__main__':main()
