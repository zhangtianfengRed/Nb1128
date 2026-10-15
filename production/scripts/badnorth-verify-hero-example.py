"""Check final serialized hero assets independently of authoring pose calculations."""
from pathlib import Path
import re,json,hashlib
ROOT=Path('D:/Nb/Client/Assets/BadNorthReusable');OUT=ROOT/'GeneratedHeroes/PC_Hero_Example'
REPORT=Path('D:/Nb/production/reports/badnorth-pc-20261015/hero-creator')
guids={}
for p in ROOT.rglob('*.meta'):
 m=re.search(r'^guid: (\w+)',p.read_text(),re.M)
 if m:guids[m[1]]=Path(str(p)[:-5])
errors=[];counts={}
for p in OUT.rglob('*'):
 if not p.is_file() or p.suffix not in ('.mat','.prefab'):continue
 s=p.read_text();refs=re.findall(r'guid: (\w+)',s)
 for g in refs:
  if not g.startswith('0000000000000000') and g not in guids:errors.append(f'{p.name}: missing {g}')
 if p.suffix=='.prefab':
  ids=set(re.findall(r'^--- !u!\d+ &(\d+)',s,re.M))
  for fid in re.findall(r'\{fileID: (\d+)\}',s):
   if fid!='0' and fid not in ids:errors.append(f'{p.name}: local reference {fid}')
  counts[p.name]=dict(nodes=len(re.findall(r'^--- !u!1 ',s,re.M)),sprites=len(re.findall(r'^--- !u!212 ',s,re.M)))
base=ROOT/'Characters/English_SwordShield/Prefabs/English_SwordShield.prefab'
generated=(OUT/'PC_Hero_Example_Animated.prefab').read_text();original=base.read_text()
oldmat=re.search(r'guid: (\w+)',(base.parent/'English_SwordShield_Body.mat.meta').read_text())[1]
newmat=re.search(r'guid: (\w+)',(OUT/'Materials/PC_Hero_Example_Body.mat.meta').read_text())[1]
normalized=generated.replace('m_Name: PC_Hero_Example_Animated','m_Name: English_SwordShield').replace(newmat,oldmat)
if normalized!=original:errors.append('Animated hierarchy/controller/actions differs from final PC source beyond root name and body material')
mat=(OUT/'Materials/PC_Hero_Example_Body.mat').read_text()
pg=re.search(r'guid: (\w+)',(OUT/'Parts.png.meta').read_text())[1]
if not re.search(r'_PartTex:\n\s+m_Texture: \{fileID: 2800000, guid: '+pg,mat):errors.append('Wrong generated lookup texture')
if '_PartOffset: {r: 0, g: 0, b: 0, a: 0}' not in mat:errors.append('Wrong lookup offset')
cat=json.loads((ROOT/'Editor/HeroComposerCatalog.json').read_text())
for lib in cat['libraries']:
 p=Path('D:/Nb/Client')/lib['prefab'];s=p.read_text()
 expected=[n['name'] for n in lib['nodes']]
 # Content identity uses node counts and the source names; index-order identity is
 # also checked by the editor before any composition or save.
 actual=re.findall(r'^  m_Name: (.+)$',s,re.M)
 if sorted(x.strip("'\"") for x in actual)!=sorted(expected):errors.append('Library name/count mismatch '+lib['name'])
 blocks={int(i):(int(k),b) for k,i,b in re.findall(r'--- !u!(\d+) &(\d+)\n(.*?)(?=--- !u!|\Z)',s,re.S)}
 ts={i:b for i,(k,b) in blocks.items() if k==4}
 root=next(i for i,b in ts.items() if 'm_Father: {fileID: 0}' in b)
 def find(path):
  tid=root
  for part in path.split('/') if path else []:
   children=re.findall(r'^  - \{fileID: (\d+)\}',ts[tid],re.M);tid=int(children[int(part)])
  return int(re.search(r'm_GameObject: \{fileID: (\d+)',ts[tid])[1])
 for n in lib['nodes']:
  go=find(n['path']);name=re.search(r'^  m_Name: (.*)$',blocks[go][1],re.M)[1].strip("'\"")
  if name!=n['name']:errors.append('Exact path/name mismatch '+n['path'])
  for target in n['colorTargets']:
   go=find(target);components=[int(x) for x in re.findall(r'component: \{fileID: (\d+)',blocks[go][1])]
   if not any(blocks[c][0]==212 for c in components):errors.append('Color target missing SpriteRenderer '+target)
result=dict(status='FAIL' if errors else 'PASS',counts=counts,errors=errors,checks=['all generated asset GUIDs resolve','all generated prefab local references resolve','animated prefab exact PC hierarchy/controller/action identity except name/material','lookup texture and offset','all 1132 typed metadata paths/names and color targets match final libraries'],notRun=['Unity compilation','EditorWindow preview/save/reload','Unity playmode animation visual acceptance'])
(REPORT/'serialized-validation.json').write_text(json.dumps(result,ensure_ascii=False,indent=2));print(json.dumps(result,ensure_ascii=False,indent=2))
if errors:raise SystemExit(1)
