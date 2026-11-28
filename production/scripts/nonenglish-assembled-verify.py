"""Static provenance, editable recipe and native controller binding verification."""
from pathlib import Path
import importlib.util,re,json,hashlib
ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('n',Path(__file__).with_name('nonenglish-assembled-roster.py'));N=importlib.util.module_from_spec(spec);spec.loader.exec_module(N)
A=N.A;OUT=N.OUT
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 idx={}
 for p in (ROOT/'Client/Assets').rglob('*.meta'):
  try:m=re.search(r'^guid: (\w+)',p.read_text(encoding='utf-8-sig'),re.M)
  except UnicodeError:continue
  if m:idx[m[1]]=p.with_suffix('')
 results=[];contracts=json.loads((OUT/'source-contract.json').read_text())
 for row in contracts:
  pf=A/row['prefab'];ds=N.W.docs(pf.read_text());paths=N.W.paths(ds);base=ROOT/'Client'/row['source'];recipe=json.loads((pf.parent/'Recipe.json').read_text());assert recipe['authoredSource']==row['source']and recipe['unitIndex']==row['unitIndex'];assert recipe['helmet']==0 and recipe['identity']==0 and not recipe['palette'] and not recipe['textureOverrides'];assert base.read_text().replace('m_Name: Base\n','m_Name: '+row['name']+'_Animated\n')==pf.read_text()
  q=[pf];seen=set();missing=[]
  while q:
   p=q.pop()
   if p in seen:continue
   assert p.exists(),p;seen.add(p)
   if p.suffix not in('.prefab','.controller','.anim','.mat','.asset','.shader'):continue
   try:s=p.read_text(encoding='utf-8-sig')
   except UnicodeError:continue
   for g in set(re.findall(r'guid: ([a-f0-9]{32})',s)):
    if g.startswith('0000000000000000'):continue
    if g not in idx:missing.append((p.as_posix(),g))
    else:q.append(idx[g])
  assert not missing,missing
  forbidden=[str(p)for p in seen if any(part.startswith('English_')for part in p.parts)or p.name.endswith('.skel.bytes')or '/sanguo/'in p.as_posix()or 'Spine'in p.as_posix()];assert not forbidden,forbidden
  clips=sorted(p for p in seen if p.suffix=='.anim');bindings=0
  for clip in clips:
   text=clip.read_text();bound=re.findall(r'^    path: (.*?)\n',text,re.M);assert all(p in paths for p in bound),(row['id'],clip,[p for p in bound if p not in paths]);bindings+=len(bound)
  native=A/f"Characters/{row['nativeUnit']}/Prefabs/{row['nativeUnit']}.prefab";native_ds=N.W.docs(native.read_text());native_controller=re.search(r'm_Controller: \{fileID: 9100000, guid: (\w+)',native.read_text())[1];controller=re.search(r'm_Controller: \{fileID: 9100000, guid: (\w+)',pf.read_text())[1];assert native_controller==controller
  for i,(k,s)in native_ds.items():
   if k==4 and N.W.ref(s,'m_Father')!=0:assert ds[i][1]==s,(row['id'],i,'native transform changed')
  dependencies={p.relative_to(ROOT).as_posix():sha(p)for p in sorted(seen)}
  results.append(dict(id=row['id'],nativeUnit=row['nativeUnit'],activeEnglishDependencies=[],activeSpineDependencies=[],nativeControllerUnchanged=True,nativeTransformsUnchanged=True,editableRecipeExact=True,clips=len(clips),bindingPaths=bindings,dependencyHashes=dependencies))
 (OUT/'ASSEMBLY_VERIFY.json').write_text(json.dumps(dict(roleCount=len(results),results=results),indent=2));print('PASS',len(results),'editable works, native controllers/transforms, all binding paths, zero English/Spine dependency')
if __name__=='__main__':main()
