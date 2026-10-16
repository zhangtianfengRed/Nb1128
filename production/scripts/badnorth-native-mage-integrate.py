"""Scoped nativeMage/short-weapon migration. Default verifies; --write changes18 visuals.
Previous curated manifest stays historical and is never rewritten here.
"""
from pathlib import Path
import argparse,importlib.util,json,re,hashlib,zipfile
ROOT=Path(__file__).resolve().parents[2];A=ROOT/'Client/Assets';O=ROOT/'production/reports/badnorth-native-mage-20261016'
def load(name,file):
    spec=importlib.util.spec_from_file_location(name,ROOT/'production/scripts'/file);m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m);return m
W=load('wave','badnorth-curated-integrate.py');L=W.legacy
SOURCE=A/'BadNorthReusable/GeneratedHeroes/Curated_1006_Mage/Curated_1006_Mage_Animated.prefab'
NAMES={1006:'Curated_1006_Mage',1011:'Curated_1011_Athena',1012:'Curated_1012_GuanYu'}
PREFIXES=tuple('Client/Assets/BadNorthReusable/GeneratedHeroes/'+n+'/'for n in NAMES.values())
HOOKS={'Client/Assets/BadNorthReusable/Editor/CuratedSourceCatalog.json','Client/Assets/BadNorthReusable/Editor/BadNorthHeroCreator.cs'}
def sha(data):return hashlib.sha256(data).hexdigest()
def targets():return[(p,r)for p,r in W.refs()if r in NAMES]
def baseline(create=False):
    baseline_path=O/'integration-before.json'
    if baseline_path.exists():return json.loads(baseline_path.read_text())
    independent=O/'reviewer-baseline.json'
    if independent.exists():
      # Independently captured first-turn baseline, never current file values.
      records={k.replace('\\','/'):v for k,v in json.loads(independent.read_text())['files'].items()}
      for archive in[O/'mage-before.zip',O/'short-weapons-before.zip']:
        if not archive.exists():continue
        with zipfile.ZipFile(archive)as z:
          for name in z.namelist():assert sha(z.read(name))==records[name.replace('\\','/')],(archive,name,'frozen archive/baseline mismatch')
      return records
    assert create,'Baseline missing: use explicit --snapshot-only before changes'
    paths=[p for p,r in W.refs()]+[p.with_name(p.name+'.meta')for p,r in W.refs()]+list((A/'Resources/Ref').glob('*.json'))
    for root in[A/'BadNorthReusable',A/'Src']:paths.extend(p for p in root.rglob('*')if p.is_file())
    paths.append(ROOT/'production/reports/badnorth-curated-wave1-20261016/curated-prefab-manifest.json')
    records={entry_path.relative_to(ROOT).as_posix():sha(entry_path.read_bytes())for entry_path in paths};O.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(O/'mage-before.zip','w',zipfile.ZIP_DEFLATED)as z:
      for entry_path,role in targets():z.write(entry_path,entry_path.relative_to(ROOT).as_posix())
      for entry_path in SOURCE.parent.rglob('*'):
        if entry_path.is_file():z.write(entry_path,entry_path.relative_to(ROOT).as_posix())
    baseline_path.write_text(json.dumps(records,indent=2));return records
def verify_source():
    text=SOURCE.read_text();docs=L.documents(text);names=L.gameobjects(docs)
    assert 'Rig'not in names and 'BodyAnim'in names and 'BodySprite'in names,'Must use native whole-body hierarchy, no split Priest rig'
    rt=next(i for i,(k,s)in docs.items()if k==4 and L.reference(s,'m_Father')==0);go=L.reference(docs[rt][1],'m_GameObject');assert go==1001,'Preserve root external reference1001'
    char=next(s for k,s in docs.values()if k==114 and 'guid: '+L.CHARACTER in s)
    assert L.reference(char,'m_GameObject')==go
    def array(key):return re.findall(r'^  - (.+)$',re.search(r'^  '+key+r':\n(.*?)(?=^  \w|\Z)',char,re.M|re.S)[1],re.M)
    actions=array('actions');states=array('actionStatePaths');layers=L.scalar(char,'actionLayers')
    assert len(actions)==len(states)==len(layers)//8
    assert {'Spearman_Idle','Spearman_Run','Spearman_Attack','Spearman_Death'}.issubset(actions)
    assert not any('Priest_'in a for a in actions)
    assert all(s.endswith('.'+a)for a,s in zip(actions,states))
    marker=[s for k,s in docs.values()if k==114 and 'guid: 89950adbb46f5e709d2046c12f0dcaa8'in s]
    assert len(marker)==1 and L.reference(marker[0],'m_GameObject')==go
    # Native Spearman Attack0.5s and release0.3s are deliberately retained;
    # BaseAnimator rescales the full clip to the unchanged unit attack interval.
    clip=A/'BadNorthReusable/Characters/English_Spear/Animations/Spearman_Attack.anim'
    duration=float(re.search(r'm_StopTime: ([\d.]+)',clip.read_text())[1]);assert duration>=.3
    return dict(rootFileID=go,actions=len(actions),family='Spearman',attackLength=duration,release=.3,releaseRatio=.3/duration)
def main():
    p=argparse.ArgumentParser();p.add_argument('--write',action='store_true');p.add_argument('--snapshot-only',action='store_true');args=p.parse_args();before=baseline(args.snapshot_only)
    if args.snapshot_only:print('Saved baseline',len(before),'files/6wrappers/source archive');return
    contract=verify_source();mp=O/'native-mage-manifest.json';old=json.loads(mp.read_text())if mp.exists()else None;entries=[];outputs={};allowed=set()
    for meta in[SOURCE.with_name(SOURCE.name+'.meta'),SOURCE.parent/'Source/Base.prefab.meta']:
      key=meta.relative_to(ROOT).as_posix();assert sha(meta.read_bytes())==before[key],(key,'source loading GUID/import settings changed')
    with zipfile.ZipFile(O/'mage-before.zip')as z,zipfile.ZipFile(O/'short-weapons-before.zip')as shortz:
      for target,role in targets():
        key=target.relative_to(ROOT).as_posix();allowed.add(key);data=target.read_bytes();docs=L.documents(data.decode('utf-8-sig').replace('\r\n','\n'));kept,body,points,wrapperhash=L.wrapper(docs)
        orig=L.documents((z if role==1006 else shortz).read(key).decode('utf-8-sig').replace('\r\n','\n'));assert L.wrapper(orig)[3]==wrapperhash,(key,'gameplay wrapper changed')
        if args.write and old is None:assert sha(data)==before[key],(key,'changed since baseline')
        src=A/'BadNorthReusable/GeneratedHeroes'/NAMES[role]/(NAMES[role]+'_Animated.prefab')
        visual,vr=L.source_visual(NAMES[role],body,set(kept),src)
        generated=(L.HEADER+''.join(L.children(s,points+[vr])if i==body else s for i,(_,s)in kept.items())+visual).encode();L.check_local_refs(generated.decode())
        assert b'Priest_'not in generated and generated.count(b'guid: 89950adbb46f5e709d2046c12f0dcaa8')==1
        if not args.write:assert data==generated,(key,'source not synchronized')
        outputs[target]=generated;entries.append(dict(path=key,sha256=sha(generated),wrapperSha256=wrapperhash))
    assert len(outputs)==18
    protected=0
    for key,digest in before.items():
      if key.startswith(PREFIXES)and key.endswith('.meta'):
        assert sha((ROOT/key).read_bytes())==digest,(key,'pre-existing source metadata changed')
      if key in allowed or key in HOOKS or key.startswith(PREFIXES):continue
      assert sha((ROOT/key).read_bytes())==digest,(key,'protected file changed');protected+=1
    count,mats,hashes=W.check_dependencies(list(outputs),outputs)
    result=dict(baselineSource='reviewer-baseline.json'if not(O/'integration-before.json').exists()else'integration-before.json',source=SOURCE.relative_to(ROOT).as_posix(),sourceSHA256=sha(SOURCE.read_bytes()),contract=contract,replacedPrefabs=entries,otherWrappers=138,protectedFiles=protected,dependencyFiles=count,materials=mats,dependencyHashes=hashes,authorizedHookHashes={k:sha((ROOT/k).read_bytes())for k in sorted(HOOKS)})
    if args.write:
      for target,data in outputs.items():target.write_bytes(data)
      mp.write_text(json.dumps(result,indent=2))
    else:assert result==old,'Manifest mismatch'
    print('PASS18Mage/short weapon wrappers/138others;',protected,'protected;',count,'dependencies;',mats,'materials;',contract)
if __name__=='__main__':main()
