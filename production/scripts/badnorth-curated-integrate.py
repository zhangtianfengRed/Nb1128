"""Opt-in wave1 visual migration; default is strict read-only verification.

Only the five approved roles' 30 visual subtrees may change. The old integration
manifest remains historical evidence; this manifest records the intentional move
from90/66 to120/36 without rebasing the other126 wrappers.
"""
from pathlib import Path
import argparse,importlib.util,json,re,hashlib,zipfile,math
ROOT=Path(__file__).resolve().parents[2];A=ROOT/'Client/Assets';O=ROOT/'production/reports/badnorth-curated-wave1-20261016'
spec=importlib.util.spec_from_file_location('legacy',ROOT/'production/scripts/badnorth-integrate-prefabs.py');legacy=importlib.util.module_from_spec(spec);spec.loader.exec_module(legacy)
NAMES={1006:'Curated_1006_Mage',1011:'Curated_1011_Athena',1012:'Curated_1012_GuanYu',1013:'Curated_1013_Caesar',1015:'Curated_1015_Charlie'}
def digest(b):return hashlib.sha256(b).hexdigest()
def source(role):
    name=NAMES[role];return A/'BadNorthReusable/GeneratedHeroes'/name/(name+'_Animated.prefab')
def refs():
    rows=json.loads((A/'Resources/Ref/tb_unit_ref.json').read_text(encoding='utf-8-sig'))['datas'];links={r[k]:r['soliderType']for r in rows for k in('link','link01')};assert len(links)==156
    return [(A/'AddressablesContent'/(link+'.prefab'),role)for link,role in sorted(links.items())]
def snapshot(allow_create=False):
    path=O/'integration-before.json'
    if path.exists():return json.loads(path.read_text())
    assert allow_create,'Missing pre-task snapshot; use --snapshot-only before any mutation, never silently rebase'
    files=[p for p,r in refs()]+[p.with_name(p.name+'.meta')for p,r in refs()]+list((A/'Resources/Ref').glob('*.json'))
    for root in(A/'BadNorthReusable',A/'Src'):
      files.extend(p for p in root.rglob('*')if p.is_file())
    result={p.relative_to(ROOT).as_posix():digest(p.read_bytes())for p in files}
    O.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(O/'integration-wrapper-before.zip','w',zipfile.ZIP_DEFLATED)as z:
      for p,r in refs():z.write(p,p.relative_to(ROOT).as_posix())
    path.write_text(json.dumps(result,indent=2));return result
def check_dependencies(targets,overrides):
    index={}
    previous=O/'curated-prefab-manifest.json'
    if previous.exists():
      # Re-read actual metadata in the previous closure plus all new work
      # folders, rather than repeatedly reading unrelated project metadata.
      candidates={ROOT/p for p in json.loads(previous.read_text()).get('dependencyHashes',{})if p.endswith('.meta')}
      for role in NAMES:candidates.update(source(role).parent.rglob('*.meta'))
    else:candidates=A.rglob('*.meta')
    for meta in candidates:
      m=re.search(r'^guid: ([0-9a-f]{32})$',meta.read_text(encoding='utf-8-sig'),re.M)
      if m:index[m[1]]=meta.with_suffix('')
    expanded=False
    pending=list(targets);visited=set();materials=set()
    while pending:
      p=pending.pop()
      if p in visited:continue
      visited.add(p);assert p.exists(),p
      if p.suffix not in('.prefab','.mat','.controller','.anim','.asset','.shader'):continue
      text=overrides[p].decode('utf-8') if p in overrides else p.read_text(encoding='utf-8-sig')
      for guid in set(re.findall(r'guid: ([0-9a-f]{32})',text)):
        if guid.startswith('0000000000000000'):continue
        if guid not in index and not expanded:
          for meta in A.rglob('*.meta'):
            m=re.search(r'^guid: ([0-9a-f]{32})$',meta.read_text(encoding='utf-8-sig'),re.M)
            if m:index[m[1]]=meta.with_suffix('')
          expanded=True
        assert guid in index,(str(p),guid);pending.append(index[guid])
      if p.suffix=='.mat' and 'BadNorthReusable' in str(p):
        sg=re.search(r'm_Shader:.*guid: ([a-f0-9]{32})',text)
        if sg and index[sg[1]].stem=='Unlit_Decal':continue # Deliberately inactive native shadow.
        materials.add(p);assert 'm_CustomRenderQueue: 3000' in text,p
        assert sg and re.search(r'ZWrite\s+Off',index[sg[1]].read_text()),p
    hashes={p.relative_to(ROOT).as_posix():digest(overrides[p]if p in overrides else p.read_bytes())for p in sorted(visited)}
    for p in sorted(visited):
      meta=p.with_name(p.name+'.meta')
      if meta.exists():hashes[meta.relative_to(ROOT).as_posix()]=digest(meta.read_bytes())
    return len(visited),len(materials),hashes
def verify_source(path):
    docs=legacy.documents(path.read_text(encoding='utf-8-sig'))
    roots=[doc for kind,doc in docs.values()if kind==4 and legacy.reference(doc,'m_Father')==0];assert len(roots)==1,path
    rootgo=legacy.reference(roots[0],'m_GameObject')
    values=re.findall(r'[xyz]: ([\d.eE+-]+)',legacy.scalar(roots[0],'m_LocalScale'))
    assert len(values)==3 and all(math.isfinite(float(v))and float(v)>0 for v in values),(path,'rootScale must be finite positive')
    for script in(legacy.CHARACTER,'89950adbb46f5e709d2046c12f0dcaa8'):
      matches=[doc for kind,doc in docs.values()if kind==114 and 'guid: '+script in doc]
      assert len(matches)==1 and legacy.reference(matches[0],'m_GameObject')==rootgo,(path,'Character/curated marker must share root')
      if script==legacy.CHARACTER:
        character=matches[0]
        def array(key):
          block=re.search(r'^  '+key+r':\n(.*?)(?=^  \w|\Z)',character,re.M|re.S)
          assert block,(path,key)
          return re.findall(r'^  - (.+)$',block[1],re.M)
        actions=array('actions');statepaths=array('actionStatePaths');layers=legacy.scalar(character,'actionLayers')
        assert len(actions)==len(statepaths)==len(layers)//8 and len(layers)%8==0,(path,'parallel action arrays mismatch')
        assert all(p.endswith('.'+a)for a,p in zip(actions,statepaths)),(path,'action/state index mismatch')
        if 'Curated_1006_' in str(path):assert 'Priest_Cast'in actions and 'Priest_Heal'not in actions,(path,'Mage exposes cast only, not heal')
    assert sum(kind==95 and legacy.reference(doc,'m_GameObject')==rootgo for kind,doc in docs.values())==1,(path,'root Animator missing')
def main():
    parser=argparse.ArgumentParser();parser.add_argument('--write',action='store_true');parser.add_argument('--snapshot-only',action='store_true');args=parser.parse_args()
    before=snapshot(args.snapshot_only)
    if args.snapshot_only:print('Baseline saved',len(before));return
    manifestpath=O/'curated-prefab-manifest.json';old=json.loads(manifestpath.read_text())if manifestpath.exists()else None
    entries=[];allowed=set();targets=[];outputs={}
    for role in NAMES:verify_source(source(role))
    for p,role in refs():
      if role not in NAMES:continue
      key=p.relative_to(ROOT).as_posix();allowed.add(key);data=p.read_bytes();docs=legacy.documents(data.decode('utf-8-sig').replace('\r\n','\n'))
      if args.write and old is None:assert digest(data)==before[key],(key,'changed since pre-task baseline')
      keep,body,points,wrapperhash=legacy.wrapper(docs)
      with zipfile.ZipFile(O/'integration-wrapper-before.zip')as z:original=legacy.documents(z.read(key).decode('utf-8-sig').replace('\r\n','\n'))
      assert legacy.wrapper(original)[3]==wrapperhash,(key,'wrapper changed')
      visual,visualroot=legacy.source_visual(NAMES[role],body,set(keep),source(role))
      generated=(legacy.HEADER+''.join(legacy.children(doc,points+[visualroot])if ident==body else doc for ident,(_,doc)in keep.items())+visual).encode()
      count=legacy.check_local_refs(generated.decode())
      assert generated.count(b'guid: 89950adbb46f5e709d2046c12f0dcaa8')==1,(key,'curated marker must exist once')
      if not args.write:assert data==generated,(key,'source/wrapper mismatch')
      outputs[p]=generated
      entries.append(dict(path=key,roleType=role,source=source(role).relative_to(ROOT).as_posix(),sha256=digest(generated),wrapperSha256=wrapperhash,documentCount=count));targets.append(p)
    assert len(entries)==30
    # Explicit task ownership exceptions; every other existing file is strict.
    ui='Client/Assets/Src/Game/Modules/Main/Tab/Solider/BadNorthUIPreview.cs';scene='Client/Assets/BadNorthReusable/BadNorthPreview.unity'
    tint='Client/Assets/BadNorthReusable/Runtime/BattleUnitTint.cs'
    creator='Client/Assets/BadNorthReusable/Editor/BadNorthHeroCreator.cs'
    build='Client/Assets/BadNorthReusable/Editor/BadNorthBuild.cs'
    hooks={ui,scene,tint,creator,build}
    protected=0
    for key,sha in before.items():
      if key in allowed or key in hooks:continue
      assert digest((ROOT/key).read_bytes())==sha,(key,'protected file changed');protected+=1
    uitext=(ROOT/ui).read_text();body=re.search(r'public static bool IsMapped\(int type\)(.*?)\n    }',uitext,re.S)[1]
    for role in NAMES:assert 'type == '+str(role)in body,('UI gate missing',role)
    deps,mats,dependencyhashes=check_dependencies(targets,outputs)
    result=dict(mapping={str(r):source(r).relative_to(ROOT).as_posix()for r in NAMES},sourcePrefabHashes={str(r):digest(source(r).read_bytes())for r in NAMES},replacedPrefabs=entries,protectedFiles=protected,otherWrappers=126,totalMappedPrefabs=120,remainingOriginalPrefabs=36,dependencyFiles=deps,dependencyHashes=dependencyhashes,materials=mats,authorizedHookHashes={p:digest((ROOT/p).read_bytes())for p in sorted(hooks)})
    if args.write:
      for p,data in outputs.items():p.write_bytes(data)
      manifestpath.write_text(json.dumps(result,ensure_ascii=False,indent=2))
    else:assert result==old,'manifest mismatch'
    print('PASS',len(entries),'new wrappers;126 others protected;',protected,'protected files;',deps,'dependencies;',mats,'materials;UI5roles')
if __name__=='__main__':main()
