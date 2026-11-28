"""Replace inspected inherited button sprite overrides only; preserve native prefab bytes."""
from pathlib import Path
import re,json,hashlib,zipfile,argparse
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
MAP={'dfa57662821bfc449947a4a37b4e1430':'14b38009b4e853489dd0f7e4ef0dd859','cb1c63ea9ab482f42a15b246a7a9f309':'dba6a740083554ef8001ea948be9e721'}
PATHS=['Client/Assets/AddressablesContent/Prefab/Bag/BagUI.prefab','Client/Assets/AddressablesContent/Prefab/Gem/GemSynthUI.prefab','Client/Assets/AddressablesContent/Prefab/Gem/GemWashUI.prefab','Client/Assets/Resources/Prefab/Fight/FightBalanceViewUI.prefab']
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 p=argparse.ArgumentParser();p.add_argument('--write',action='store_true');args=p.parse_args();backup=OUT/'batch10-overrides-before.zip'
 if not backup.exists():
  assert args.write
  with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
   for path in PATHS:z.write(ROOT/path,path)
 rows=[];after={}
 with zipfile.ZipFile(backup)as z:
  for path in PATHS:
   before=z.read(path);text=before.decode('utf-8-sig')
   pattern=r'(?m)^    - target: \{fileID: (-?\d+), guid: (\w+), type: 3\}\r?\n      propertyPath: m_Sprite\r?\n      value: *\r?\n      objectReference: \{fileID: 21300000, guid: (\w+), type: 3\}'
   def replace(m):
    if m[3]not in MAP:return m[0]
    new=m[0].replace('objectReference: {fileID: 21300000, guid: '+m[3], 'objectReference: {fileID: 21300000, guid: '+MAP[m[3]])
    rows.append(dict(consumer=path,instanceSourceGUID=m[2],componentID=int(m[1]),field='m_Sprite override',oldGUID=m[3],newGUID=MAP[m[3]],old=m[0],new=new,policy='Inherited layout, Image color, Selectable states and text unchanged; original generated template sprite restored through explicit instance override'))
    return new
   changed=re.sub(pattern,replace,text).encode('utf-8');after[path]=sha(changed)
   if args.write:
    assert (ROOT/path).read_bytes()==before,path
    (ROOT/path).write_bytes(changed)
   else:assert (ROOT/path).read_bytes()==changed,path
 assert len(rows)==5,len(rows)
 result=dict(batch=10,overrides=rows,afterHashes=after,status='installed exact inherited button override subset; full coverage active')
 target=OUT/'batch10-overrides-installed-manifest.json'
 if args.write:
  target.write_text(json.dumps(result,indent=2),encoding='utf-8')
  with zipfile.ZipFile(OUT/'batch10-overrides-after.zip','w',zipfile.ZIP_DEFLATED)as z:
   for path in PATHS:z.write(ROOT/path,path)
 else:assert json.loads(target.read_text())==result
 print({'overrides':len(rows),'prefabs':len(PATHS),'verified':True})
if __name__=='__main__':main()
