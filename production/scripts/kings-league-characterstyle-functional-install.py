"""Install approved blank functional art; exact sprite/RGB fields, preserve fill/state/layout."""
from pathlib import Path
import json,re,zipfile,uuid,hashlib,argparse
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';DEST=ROOT/'Client/Assets/KingsLeague/UI/CharacterStyleV1';NS=uuid.UUID('11f34680-c2af-4b0c-85af-9020c1c8ce53')
def guid(p):return uuid.uuid5(NS,p.relative_to(ROOT/'Client').as_posix()).hex
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 p=argparse.ArgumentParser();p.add_argument('--write',action='store_true');args=p.parse_args()
 choices={6988470793848428721:'toggle-off-194x56',2791018427119114847:'toggle-off-194x56',3529429693846689933:'toggle-on-194x56',4620304852810643765:'toggle-on-194x56',6275119753431798035:'title-plate-571x113',1823006969269018084:'title-plate-571x113',7582084413518389786:'title-plate-700x143',4358419412433996810:'progress-fill-180x34',8395739198585436800:'progress-fill-180x34',4663862209587318085:'progress-track-184x38',9209673969541010629:'progress-track-184x38'}
 ledger=json.loads((OUT/'master-coverage-ledger.json').read_text());plans=[r for r in ledger if r.get('kind')=='Image'and r.get('componentID')in choices and (r['componentID']!=7582084413518389786 or r['consumer'].endswith('/PropListViewUI.prefab'))];assert len(plans)==11
 outputs={r['id']:r for r in json.loads((OUT/'functional-process-outputs.json').read_text())};paths=sorted({r['consumer']for r in plans});backup=OUT/'batch12-functional-before.zip'
 if not backup.exists():
  assert args.write
  with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
   for path in paths:z.write(ROOT/path,path)
 images=[];assets=[];after={};template=(ROOT/'Client/Assets/KingsLeague/UI/Cards/KLCardCommon.png.meta').read_text(encoding='utf-8-sig')
 with zipfile.ZipFile(backup)as z:
  texts={path:z.read(path).decode('utf-8-sig')for path in paths}
  for row in plans:
   ident=row['componentID'];name=choices[ident];info=outputs[name];path=row['consumer'];m=re.search(r'(?m)^--- !u!114 &'+str(ident)+r'\r?\n.*?(?=^--- !u!|\Z)',texts[path],re.S);old=m[0];dest=DEST/(name+'.png');oldref=re.search(r'^  m_Sprite: (.+)$',old,re.M)[1];newref='{fileID: 21300000, guid: '+guid(dest)+', type: 3}';oldcolor=re.search(r'^  m_Color: (.+)$',old,re.M)[1];alpha=re.search(r'a: ([^}]+)',oldcolor)[1];color='{r: 1, g: 1, b: 1, a: '+alpha+'}'
   new=old.replace('  m_Sprite: '+oldref,'  m_Sprite: '+newref).replace('  m_Color: '+oldcolor,'  m_Color: '+color);texts[path]=texts[path].replace(old,new,1);images.append(dict(recordID=row['recordID'],consumer=path,componentID=ident,node=row['node'],oldSpriteReference=oldref,newSpriteReference=newref,oldColor=oldcolor,newColor=color,newAsset=dest.relative_to(ROOT).as_posix(),status='installed',preserved='Original Image type/fill/amount/raycast/Mask/Selectable state/visibility/RectTransform/text unchanged'))
  for name in sorted(set(choices.values())):
   info=outputs[name];dest=DEST/(name+'.png');data=(ROOT/info['output']).read_bytes();meta=re.sub(r'^guid: \w+','guid: '+guid(dest),template,flags=re.M);meta=re.sub(r'(spriteID:) \w+',r'\1 '+guid(dest),meta);b=info['nineSliceBandsLTRB'];meta=re.sub(r'spriteBorder: \{[^}]+\}',f'spriteBorder: {{x: {b[0]}, y: {b[1]}, z: {b[2]}, w: {b[3]}}}',meta)
   if args.write:dest.write_bytes(data);Path(str(dest)+'.meta').write_text(meta,encoding='utf-8')
   else:assert dest.read_bytes()==data and Path(str(dest)+'.meta').read_text()==meta
   assets.append(dict(asset=dest.relative_to(ROOT).as_posix(),guid=guid(dest),sha256=sha(data),provenance=info))
  for path,text in texts.items():
   data=text.encode('utf-8')
   if args.write:assert (ROOT/path).read_bytes()==z.read(path),path;(ROOT/path).write_bytes(data)
   else:assert (ROOT/path).read_bytes()==data,path
   after[path]=sha(data)
 result=dict(batch=12,images=images,assets=assets,afterHashes=after,status='Installed functional subset, full coverage active')
 if args.write:
  (OUT/'batch12-functional-installed-manifest.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
  with zipfile.ZipFile(OUT/'batch12-functional-after.zip','w',zipfile.ZIP_DEFLATED)as z:
   for path in paths:z.write(ROOT/path,path)
 else:assert json.loads((OUT/'batch12-functional-installed-manifest.json').read_text())==result
 print({'images':len(images),'assets':len(assets),'prefabs':len(paths)})
if __name__=='__main__':main()
