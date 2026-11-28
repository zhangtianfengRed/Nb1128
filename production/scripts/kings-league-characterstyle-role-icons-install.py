"""Install actual-role portraits at original Unit icon keys; stage two identity-safe aliases."""
from pathlib import Path
import json,re,hashlib,zipfile,argparse,uuid
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';NS=uuid.UUID('11f34680-c2af-4b0c-85af-9020c1c8ce53')
def sha(b):return hashlib.sha256(b).hexdigest()
def guid(p):return uuid.uuid5(NS,p.relative_to(ROOT/'Client').as_posix()).hex
def main():
 p=argparse.ArgumentParser();p.add_argument('--write',action='store_true');args=p.parse_args();ref='Client/Assets/Resources/Ref/tb_unit_ref.json';later=OUT/'batch14-icon-alias-before.zip'
 if later.exists():
  with zipfile.ZipFile(later)as z:units=json.loads(z.read(ref))['datas']
 else:units=json.loads((ROOT/ref).read_text(encoding='utf-8-sig'))['datas']
 poses={r['roleType']:r for r in json.loads((OUT/'role-icon-production-outputs.json').read_text())};mapping={}
 for r in units:
  key=r['icon'];role=r['soliderType']
  if role not in poses:continue
  if key in mapping:assert mapping[key]==role or {mapping[key],role}=={1013,1014},(key,role)
  mapping[key]=1013 if key.endswith('/add_CC')else role
 assert len(mapping)==25
 backup=OUT/'batch13-role-icons-before.zip'
 if not backup.exists():
  assert args.write
  with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
   for key in sorted(mapping):
    target=ROOT/('Client/Assets/AddressablesContent/'+key+'.png')
    for q in[target,Path(str(target)+'.meta')]:z.write(q,q.relative_to(ROOT).as_posix())
 changes=[];aliases=[]
 with zipfile.ZipFile(backup)as z:
  for key,role in sorted(mapping.items()):
   target=ROOT/('Client/Assets/AddressablesContent/'+key+'.png');rel=target.relative_to(ROOT).as_posix();data=(ROOT/poses[role]['output']).read_bytes();before=z.read(rel)
   if args.write:assert target.read_bytes()==before,rel;target.write_bytes(data)
   else:assert target.read_bytes()==data,rel
   assert Path(str(target)+'.meta').read_bytes()==z.read(rel+'.meta')
   changes.append(dict(path=rel,dynamicKey=key,roleType=role,beforeSHA256=sha(before),afterSHA256=sha(data),metadataSHA256=sha(z.read(rel+'.meta')),provenance=poses[role],identityNote='Legacy add_CC retained for Caesar/CardRef consumers; separate Unit1014 alias required before marking two-role shared key resolved'if key.endswith('/add_CC')else''))
 template=(ROOT/'Client/Assets/KingsLeague/UI/Cards/KLCardCommon.png.meta').read_text(encoding='utf-8-sig')
 for role in[1013,1014]:
  target=ROOT/('Client/Assets/KingsLeague/UI/CharacterStyleV1/Resources/GUI/Icon/Card/add_role'+str(role)+'.png');data=(ROOT/poses[role]['output']).read_bytes();meta=re.sub(r'^guid: \w+','guid: '+guid(target),template,flags=re.M);meta=re.sub(r'(spriteID:) \w+',r'\1 '+guid(target),meta);meta=re.sub(r'spriteBorder: \{[^}]+\}','spriteBorder: {x: 0, y: 0, z: 0, w: 0}',meta)
  if args.write:
   target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(data);Path(str(target)+'.meta').write_text(meta,encoding='utf-8')
   for folder in list(target.parents):
    if folder.name=='CharacterStyleV1':break
    fm=Path(str(folder)+'.meta')
    if not fm.exists():fm.write_text(f'fileFormatVersion: 2\nguid: {guid(folder)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n',encoding='utf-8')
  else:assert target.read_bytes()==data and Path(str(target)+'.meta').read_text()==meta
  aliases.append(dict(asset=target.relative_to(ROOT).as_posix(),roleType=role,guid=guid(target),dynamicKey='GUI/Icon/Card/add_role'+str(role),sha256=sha(data),status='resource alias staged; source Unit.xlsx + UnitJSON narrow visual-field sync pending'))
 result=dict(batch=13,pixelChanges=changes,aliases=aliases,status='25 real Unit portrait keys installed; 1013/1014 config alias sync pending, full coverage active')
 if args.write:
  (OUT/'batch13-role-icons-installed-manifest.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
  with zipfile.ZipFile(OUT/'batch13-role-icons-after.zip','w',zipfile.ZIP_DEFLATED)as z:
   for r in changes:z.write(ROOT/r['path'],r['path'])
 else:assert json.loads((OUT/'batch13-role-icons-installed-manifest.json').read_text())==result
 print({'sameKeyPortraits':len(changes),'aliases':len(aliases),'metadataUnchanged':True})
if __name__=='__main__':main()
