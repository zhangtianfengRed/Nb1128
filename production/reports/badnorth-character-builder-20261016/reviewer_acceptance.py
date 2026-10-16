"""Read-only generated prefab acceptance; writes review evidence only.
Usage: python reviewer_acceptance.py Assets/BadNorthReusable/GeneratedCharacters/Example
The folder may be absolute or relative to Client. No Unity or implementation imports.
"""
from pathlib import Path
import argparse,re,json,hashlib
ROOT=Path('D:/Nb');T=ROOT/'Client/Assets/BadNorthReusable';O=Path(__file__).parent
ap=argparse.ArgumentParser();ap.add_argument('folder');args=ap.parse_args();folder=Path(args.folder)
if not folder.is_absolute():folder=ROOT/'Client'/folder
assert folder.is_dir(),folder
errors=[];checks=[]
def require(condition,message):
 if not condition:errors.append(message)
def docs(s):return {int(i):(int(k),b)for k,i,b in re.findall(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)',s,re.M|re.S)}
def field(b,k):
 m=re.search(r'^  '+k+r': *(.*)',b,re.M);return m[1]if m else ''
def reference(b,k):
 m=re.search(r'fileID: (-?\d+)',field(b,k));return int(m[1])if m else 0
index={}
for meta in T.rglob('*.meta'):
 m=re.search(r'^guid: (\w+)',meta.read_text(encoding='utf-8-sig'),re.M)
 if m:index[m[1]]=meta.with_suffix('')
known={'0'*32,'0000000000000000e000000000000000','0000000000000000f000000000000000'}
for p in folder.rglob('*'):
 if p.suffix not in ('.prefab','.mat','.controller','.anim'):continue
 s=p.read_text(encoding='utf-8-sig')
 for g in set(re.findall(r'guid: ([a-f0-9]{32})',s)):require(g in index or g in known,f'{p.name}: unresolved external {g}')
 if p.suffix!='.prefab' or p.stem.endswith('_Portrait'):continue
 ds=docs(s);trs={i:b for i,(k,b)in ds.items()if k==4};got={reference(b,'m_GameObject'):i for i,b in trs.items()}
 def path(i):
  b=trs[i];dad=reference(b,'m_Father');return (path(dad)+'/'+field(ds[reference(b,'m_GameObject')][1],'m_Name')).strip('/')if dad else ''
 paths={path(i):reference(b,'m_GameObject')for i,b in trs.items()};require(len(paths)==len(trs),f'{p.name}: duplicate hierarchy paths')
 for i,(k,b)in ds.items():
  require(not re.search(r'^  m_ObjectHideFlags: [1-9]',b,re.M),f'{p.name}: transient hideflags object {i}')
  require('m_ForceRenderingOff: 1'not in b,f'{p.name}: forceRenderingOff {i}')
  for fid in re.findall(r'\{fileID: (-?\d+)\}',b):require(int(fid)==0 or int(fid)in ds,f'{p.name}: unresolved local {fid}')
 anim=[b for k,b in ds.values()if k==95];require(len(anim)==1,f'{p.name}: expected one Animator')
 if not anim:continue
 cg=re.search(r'guid: (\w+)',field(anim[0],'m_Controller'));require(cg is not None,f'{p.name}: no controller')
 if not cg or cg[1]not in index:continue
 controller=index[cg[1]];clipguids=set(re.findall(r'm_Motion: \{fileID: 7400000, guid: (\w+)',controller.read_text()))
 curve_count=0
 for g in clipguids:
  require(g in index,f'{p.name}: missing controller clip {g}')
  if g not in index:continue
  for bp in set(re.findall(r'^    path: *(.*)',index[g].read_text(),re.M)):
   require(bp in paths,f'{p.name}: clip {index[g].name} missing path {bp}');curve_count+=1
 for i,(k,b)in ds.items():
  if k not in (212,23):continue
  gp=path(got[reference(b,'m_GameObject')]);ms=re.search(r'^  m_Materials:.*?\n(.*?)(?=^  \w)',b,re.M|re.S)
  if not ms:continue
  for mg in re.findall(r'guid: (\w+)',ms[1]):
   if mg not in index:continue
   m=index[mg];material=m.read_text();pg=re.search(r'_PartTex:\n\s+m_Texture:.*guid: (\w+)',material)
   if pg and pg[1]in index and folder in index[pg[1]].parents:
    sg=re.search(r'm_Shader:.*guid: (\w+)',material)
    require(sg is not None and sg[1]in index and 'Shader "BadNorthReusable/Unlit/ColoredCharacter"'in index[sg[1]].read_text(),f'{p.name}: generated body lookup applied to non-body renderer {gp}')
 checks.append({'prefab':str(p.relative_to(ROOT)),'controller':str(controller.relative_to(ROOT)),'hierarchyPaths':len(paths),'clips':len(clipguids),'clipPathsChecked':curve_count})
require(bool(checks),'No animated prefab found in requested folder')
protected=json.loads((O/'reviewer-user-baseline.json').read_text())
for r in protected:require((ROOT/r['path']).exists()and hashlib.sha256((ROOT/r['path']).read_bytes()).hexdigest()==r['sha256'],'Protected changed: '+r['path'])
result={'scope':'serialized references, live paths, transient flags, exact body shader target, 41 protected user files; option semantics/pixel correctness require separate comparison','status':'FAIL'if errors else 'PASS_SCOPED','checks':checks,'errors':errors,'unityRun':False}
(O/'reviewer-acceptance-results.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2));raise SystemExit(bool(errors))
