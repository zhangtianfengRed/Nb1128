"""Independent PC prefab census and unknown animation path investigation."""
from pathlib import Path
import re,json,zlib,collections
OUT=Path(__file__).resolve().parent
BASE=Path('D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets')
target=0x05C70FD5
hits=[];prefabs=[];all_paths=set();names=set()
for p in BASE.rglob('*'):
    if p.suffix not in ('.prefab','.unity'):continue
    text=p.read_text(encoding='utf-8-sig');docs={m[2]:(int(m[1]),m[3]) for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)',text,re.M|re.S)}
    gos={};ts={}
    for fid,(ty,b) in docs.items():
        if ty==1:
            m=re.search(r'^  m_Name: (.*)',b,re.M)
            if m:gos[fid]=m[1];names.add(m[1])
        if ty in (4,224):
            go=re.search(r'm_GameObject: \{fileID: (-?\d+)',b);father=re.search(r'm_Father: \{fileID: (-?\d+)',b)
            if go and father:ts[fid]=(go[1],father[1])
    local=set()
    for fid in ts:
        chain=[];seen=set();at=fid
        while at in ts and at not in seen:
            seen.add(at);go,parent=ts[at];chain.insert(0,gos.get(go,'?'));at=parent
        for i in range(len(chain)):
            candidate='/'.join(chain[i:]);local.add(candidate)
            if zlib.crc32(candidate.encode())==target:hits.append({'file':p.relative_to(BASE).as_posix(),'path':candidate,'kind':'serialized hierarchy'})
    all_paths.update(local)
    if p.suffix=='.prefab':
        counts=collections.Counter(ty for ty,b in docs.values())
        prefabs.append({'path':p.relative_to(BASE).as_posix(),'gameObjects':counts[1],'spriteRenderers':counts[212],'meshRenderers':counts[23],'skinnedMeshRenderers':counts[137],'animators':counts[95],'legacyAnimation':counts[111],'scripts':counts[114],'rendererTotal':sum(counts[t] for t in (212,23,137)),'controllerGuids':sorted(set(re.findall(r'm_Controller: \{fileID: -?\d+, guid: ([a-f0-9]+)',text)))})
# BatchedSprite.Rend constructs an extra child named after its renderer.
for p in all_paths:
    candidate=p+'/'+p.split('/')[-1]
    if zlib.crc32(candidate.encode())==target:hits.append({'path':candidate,'kind':'BatchedSprite duplicate child hypothesis'})
scripts={}
for p in (BASE/'Scripts').rglob('*.cs.meta'):
    m=re.search(r'^guid: (\w+)',p.read_text(),re.M)
    if m:scripts[m[1]]=p.with_suffix('').relative_to(BASE).as_posix()
clip_bindings=[]
for p in (BASE/'AnimationClip').glob('*.anim'):
    t=p.read_text();items=[]
    for attr,path,classid,script in re.findall(r'    attribute: ([^\n]+)\n    path: ([^\n]*)\n    classID: (\d+)\n    script: ([^\n]+)',t):
        if classid=='114':
            g=re.search(r'guid: (\w+)',script)
            item={'property':attr,'path':path,'script':scripts.get(g[1],g[1]) if g else script}
            if item not in items:items.append(item)
    clip_bindings.append({'clip':p.name,'unresolvedPaths':sorted(set(re.findall(r'    path: (path_0x[^\n]+)',t))),'customBindings':items})
decoded={'0x05C70FD5':'BodyAnim/BodySprite/Head','0x351D8F9E':'sprite'}
assert all(zlib.crc32(s.encode())==int(h,16) for h,s in decoded.items())
result={'prefabs':prefabs,'unknownHashHits':hits,'decodedBindingHashes':decoded,'allHierarchyPathCount':len(all_paths),'animationClips':clip_bindings}
(OUT/'reviewer-raw-audit.json').write_text(json.dumps(result,indent=2)+'\n')
print('PREFABS',len(prefabs),'CLIPS',len(clip_bindings),'HASH HITS',hits)
print(json.dumps([r for r in prefabs if r['path'].split('/')[-1] in ('MonoHero.prefab','Ragdoll.prefab','Archer.prefab','Militia.prefab','Infantry.prefab','Infantry_0.prefab','English_Standard.prefab')],indent=2))
print('CUSTOM',json.dumps(sorted({(b['script'],b['property']) for c in clip_bindings for b in c['customBindings']}),indent=2))
