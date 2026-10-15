"""Independent PC source-to-recipient runtime curve and binding audit."""
from pathlib import Path
import json,re,zlib,hashlib,collections
OUT=Path(__file__).resolve().parent;ROOT=OUT.parents[2]
T=ROOT/'Client/Assets/BadNorthReusable';S=Path('D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets')
catalog=json.loads((T/'PCCharacterCatalog.json').read_text())['characters']
exclusions=json.loads((OUT/'recipient-binding-exclusions.json').read_text())['exclusions']
excluded={(x['recipient'],x['path'])for x in exclusions}
sprites=json.loads(Path('D:/BadNorth_PC_Extract/portable-sprites/manifest.json').read_text())['sprites']
raw_sprite={(x['guid'],str(x['fileID'])):r['sha256']for r in sprites for x in r['rawReferences']}
target_sprite={}
for meta in (T/'Shared/RebuiltSprites').glob('*.png.meta'):
    g=re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1];target_sprite[g]=hashlib.sha256(meta.with_suffix('').read_bytes()).hexdigest()
def docs(text):return {int(m[2]):(int(m[1]),m[3])for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)',text,re.M|re.S)}
def field(s,k):
    m=re.search(r'^  '+k+r': (.*)$',s,re.M);return m[1]if m else ''
def paths(text):
    ds=docs(text);trs={i:d for i,(k,d)in ds.items()if k==4};out={}
    def one(i):
        if i in out:return out[i]
        d=trs[i];father=int(re.search(r'fileID: (-?\d+)',field(d,'m_Father'))[1]);go=int(re.search(r'fileID: (-?\d+)',field(d,'m_GameObject'))[1])
        out[i]=(one(father)+'/'+field(ds[go][1],'m_Name')).strip('/')if father else '';return out[i]
    for i in trs:one(i)
    return set(out.values())
def section(text,key):
    m=re.search(r'^  '+key+r':[^\n]*\n(.*?)(?=^  \w|\Z)',text,re.M|re.S);return m[1]if m else ''
def items(text,key):
    body=section(text,key);return [x for x in re.split(r'(?=^  - )',body,flags=re.M)if x.strip()]
ptr=re.compile(r'\{fileID: (213\d+), guid: ([a-f0-9]{32}), type: \d+\}')
def normalize_pointer(text,source):
    text='\n'.join(line.rstrip() for line in text.splitlines())+'\n'
    return ptr.sub(lambda m:'SPRITE_PIXELS:'+ (raw_sprite[(m[2],m[1])]if source else target_sprite[m[2]]),text)
sections=('m_RotationCurves','m_EulerCurves','m_PositionCurves','m_ScaleCurves','m_FloatCurves','m_PPtrCurves')
results=[];custom_omitted=[];all_names=set();errors=[]
for role in catalog:
    name=role['name'];valid=paths((T/role['prefab']).read_text());rawpaths=paths((S/'GameObject'/f'{name}.prefab').read_text());role_clips=[]
    # Controller-source coverage is independent of the output catalog's action list.
    source_guids={}
    for p in (S/'AnimationClip').glob('*.anim'):
        source_guids[re.search(r'^guid: (\w+)',p.with_suffix('.anim.meta').read_text(),re.M)[1]]=p.stem
    expected=set()
    for controller in role['sourceControllers']:
        expected.update(source_guids[g]for g in re.findall(r'guid: (\w+)',(S/controller).read_text())if g in source_guids)
    assert expected=={a['name']for a in role['animations']},(name,'coverage',expected)
    for a in role['animations']:
        clip=a['name'];all_names.add(clip);src=(S/'AnimationClip'/f'{clip}.anim').read_text();dst=(T/a['path']).read_text();recipient=name+'/'+clip
        curve_paths=set();kept=0;removed=0
        for key in sections:
            expected_items=[]
            for item in items(src,key):
                pm=re.search(r'^    path: *(.*)$',item,re.M)
                if not pm:continue
                old=pm[1];path='BodyAnim/BodySprite/Head'if old.startswith('path_0x5C70FD5_')else old
                if name.startswith('Longship_')and clip.startswith('Longship_Ui_'):
                    candidates=[p for p in valid if p.endswith('/'+path)]
                    assert len(candidates)==1,(name,clip,path,candidates);path=candidates[0]
                if path not in valid:
                    assert (recipient,path)in excluded,(recipient,path,'unreported drop')
                    assert path not in rawpaths,(recipient,path,'removed actual source node')
                    removed+=1;continue
                if re.search(r'^    classID: 114$',item,re.M):
                    if 'attribute: aimInterpolator' in item:
                        item=re.sub(r'^    script: .*','    script: {fileID: 11500000, guid: 7b70f6fd270c5e9d8ee76d965d8be4dd, type: 3}',item,flags=re.M)
                        assert '7b70f6fd270c5e9d8ee76d965d8be4dd' in (T/role['prefab']).read_text(),recipient
                    elif key!='m_PPtrCurves' or 'script_0x351D8F9E_'not in item:
                        custom_omitted.append({'recipient':recipient,'section':key,'path':path,'attribute':re.search(r'^    attribute: (.*)$',item,re.M)[1]});continue
                    else:
                        item=re.sub(r'^    attribute: .*','    attribute: m_Sprite',item,flags=re.M).replace('    classID: 114','    classID: 212')
                        item=re.sub(r'^    script: .*','    script: {fileID: 0}',item,flags=re.M)
                item=re.sub(r'^    path:.*','    path: '+path,item,flags=re.M)
                expected_items.append(normalize_pointer(item,True).strip());kept+=1;curve_paths.add(path)
            actual=[normalize_pointer(item,False).strip()for item in items(dst,key)]
            assert expected_items==actual,(recipient,key,'curve values/times/slopes/order changed')
        for k in ('m_StopTime','m_LoopTime','m_StartTime','m_SampleRate'):
            assert re.search(r'\b'+k+r': ([^\n]+)',src)[1]==re.search(r'\b'+k+r': ([^\n]+)',dst)[1],(recipient,k)
        hashpaths={zlib.crc32(p.encode()):p for p in valid}
        generic=section(dst,'m_ClipBindingConstant').split('    pptrCurveMapping:')[0]
        bindings=re.findall(r'      path: (\d+)',generic)
        assert bindings,(recipient,'no generic bindings')
        for h in bindings:assert int(h)in hashpaths and hashpaths[int(h)]in curve_paths,(recipient,'invalid generic CRC',h)
        assert {hashpaths[int(h)]for h in bindings}==curve_paths,(recipient,'unbound curve path')
        assert 'path_0x'not in dst,recipient
        for custom in items(dst,'m_FloatCurves'):
            if 'classID: 114' in custom:assert 'attribute: aimInterpolator' in custom and '7b70f6fd270c5e9d8ee76d965d8be4dd' in custom,recipient
        role_clips.append({'clip':clip,'keptRuntimeCurves':kept,'inapplicableRuntimeCurves':removed,'genericBindings':len(bindings)})
    results.append({'role':name,'clipCount':len(role_clips),'clips':role_clips})
result={'recipients':len(results),'recipientClipCount':sum(r['clipCount']for r in results),'distinctClips':len(all_names),'roles':results,'customBindingsOmitted':custom_omitted,'result':'PASS source runtime curves/times/slopes and sprite pixels; recipient paths/CRC; source controller coverage. Editor curves/controller state behavior need separate review.'}
result['status']='NEEDS_CUSTOM_BINDING_DISPOSITION' if custom_omitted else 'PASS'
(OUT/'reviewer-animation-results.json').write_text(json.dumps(result,indent=2)+'\n')
print({k:v for k,v in result.items()if k!='roles'})
