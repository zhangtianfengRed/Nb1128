"""Exact sibling labels over batch16 ivory panels; do not alter unrelated button/title text."""
from pathlib import Path
import json,re,hashlib,zipfile,argparse
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--write',action='store_true');ap.add_argument('--batch',type=int,default=17);args=ap.parse_args();ledger=json.loads((OUT/'master-coverage-ledger.json').read_text());nodes=['PopupUI/desTxt','DesktopShortcutTaskUI/taskDesc','DouyinSidebarTaskUI/taskDesc','SoliderUnlockUI/infoBox/des','SetUpUI/linkBox/versionTxt','SetUpUI/soundBox/vibrateTxt','SetUpUI/soundBox/soundTxt']if args.batch==17 else['GemSelectUI/Panel/EmptyTips','MainSoliderInfoUI/Box/Top/nameTxt'];rows=[r for r in ledger if r.get('node')in nodes];assert len(rows)==len(nodes);paths=sorted({r['consumer']for r in rows});backup=OUT/('batch'+str(args.batch)+'-panel-contrast-before.zip')
 if not backup.exists():
  assert args.write
  with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
   for path in paths:z.write(ROOT/path,path)
 changes=[];after={}
 with zipfile.ZipFile(backup)as z:
  texts={p:z.read(p).decode('utf-8-sig')for p in paths}
  for row in rows:
   path=row['consumer'];ident=row['componentID'];doc=re.search(r'(?m)^--- !u!114 &'+str(ident)+r'\r?\n.*?(?=^--- !u!|\Z)',texts[path],re.S)[0];field='m_fontColor'if'  m_fontColor:'in doc else'm_Color';m=re.search(r'^  '+field+r': (\{[^}]+\})',doc,re.M);old=m[1];alpha=re.search(r'a: ([^}]+)',old)[1];new='{r: 0.13, g: 0.19, b: 0.24, a: '+alpha+'}';changed=doc.replace('  '+field+': '+old,'  '+field+': '+new);fields=[dict(field=field,old=old,new=new)];packed=re.search(r'^  m_fontColor32:\s*\r?\n(?:    serializedVersion: \d+\r?\n)?    rgba: (\d+)',doc,re.M)
   if packed:
    value=(int(packed[1])&0xff000000)|sum(round(c*255)<<(i*8)for i,c in enumerate([.13,.19,.24]));changed=changed.replace('    rgba: '+packed[1],'    rgba: '+str(value));fields.append(dict(field='m_fontColor32',old=int(packed[1]),new=value))
   texts[path]=texts[path].replace(doc,changed,1);changes.append(dict(consumer=path,componentID=ident,node=row['node'],fields=fields,policy='Inspected sibling label lies on newly ivory panel; preserve text/font/outline/alpha/anchors; do not touch button/title text over separate darker source'))
  for path,text in texts.items():
   data=text.encode()
   if args.write:assert (ROOT/path).read_bytes()==z.read(path),path;(ROOT/path).write_bytes(data)
   else:assert (ROOT/path).read_bytes()==data
   after[path]=hashlib.sha256(data).hexdigest()
 result=dict(batch=args.batch,textColors=changes,afterHashes=after,status='Exact ivory sibling label contrast only')
 if args.write:
  (OUT/('batch'+str(args.batch)+'-panel-contrast-installed-manifest.json')).write_text(json.dumps(result,indent=2),encoding='utf-8')
  with zipfile.ZipFile(OUT/('batch'+str(args.batch)+'-panel-contrast-after.zip'),'w',zipfile.ZIP_DEFLATED)as z:
   for path in paths:z.write(ROOT/path,path)
 else:assert json.loads((OUT/('batch'+str(args.batch)+'-panel-contrast-installed-manifest.json')).read_text())==result
 print({'textColors':len(changes),'prefabs':len(paths)})
if __name__=='__main__':main()
