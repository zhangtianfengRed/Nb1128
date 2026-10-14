"""Independent read-only original/native contract and Hermite retiming comparison."""
from pathlib import Path
import importlib.util,json,re,math,hashlib
import numpy as np
ROOT=Path(__file__).resolve().parents[4];REPORT=Path(__file__).parent;SRC=ROOT/'Client/Assets/BadNorthReusable/Characters/Priest'
spec=importlib.util.spec_from_file_location('integration',ROOT/'production/scripts/badnorth-integrate-prefabs.py');I=importlib.util.module_from_spec(spec);spec.loader.exec_module(I)
sha=lambda p:hashlib.sha256(Path(p).read_bytes()).hexdigest()
baseline=json.loads((REPORT/'independent-native-reference-baseline.json').read_text())
for p,h in baseline.items():assert sha(ROOT/p)==h,p
old=json.loads((REPORT/'baseline/production/reports/badnorth-character-integration/prefab-manifest.json').read_text())
kept=[p for p in old['replacedPrefabs'] if p['source']!='Priest']+old['retainedPrefabs']
for p in kept:assert sha(ROOT/p['path'])==p['sha256'],p['path']
for p in old['replacedPrefabs']+old['retainedPrefabs']:assert sha(ROOT/(p['path']+'.meta'))==p['metaSha256'],p['path']
refs=json.loads((ROOT/'production/reports/badnorth-roster-replacement-20261013/baseline-hashes.json').read_text())['refs']
for p in refs:assert sha(p['Path'])==p['Hash'].lower(),p['Path']
def vec(s):return np.array([float(x.replace('Infinity','inf')) for x in re.findall(r': ([-+\w.]+)',s)])
def parse(text):
    curves={}
    for section in ['m_PositionCurves','m_RotationCurves','m_ScaleCurves']:
        content=re.search(r'^  '+section+r':(.*?)(?=^  m_)',text,re.M|re.S)[1]
        for data,path in re.findall(r'^  - curve:\n(.*?)^    path: (.*?)\n',content,re.M|re.S):
            keys=[(float(t),vec(v),vec(i),vec(o)) for t,v,i,o in re.findall(r'        time: ([^\n]+)\n        value: ([^\n]+)\n        inSlope: ([^\n]+)\n        outSlope: ([^\n]+)',data)]
            curves[section,path]=keys
    ptr=text.split('  m_PPtrCurves:',1)[1].split('  m_SampleRate:',1)[0]
    refs=re.findall(r'value: (\{fileID: [^\n]+)',ptr)
    mapping=text.split('    pptrCurveMapping:',1)[1].split('  m_AnimationClipSettings:',1)[0]
    actual=re.findall(r'^    - (\{fileID: [^\n]+)',mapping,re.M)
    assert refs==actual,('PPtr mapping differs',refs,actual)
    return curves,ptr
def eval(keys,t):
    if t<=keys[0][0]:return keys[0][1]
    if t>=keys[-1][0]:return keys[-1][1]
    a,b=next((a,b)for a,b in zip(keys,keys[1:])if a[0]<=t<b[0]);h=b[0]-a[0];u=(t-a[0])/h
    out=[]
    for x,y,ms,ns in zip(a[1],b[1],a[3],b[2]):
        out.append(x if math.isinf(ms) or math.isinf(ns) else (2*u**3-3*u*u+1)*x+(u**3-2*u*u+u)*h*ms+(-2*u**3+3*u*u)*y+(u**3-u*u)*h*ns)
    return np.array(out)
maximum=0.;checks=0
for action,source in [('Idle','Spearman_Idle'),('Run','Spearman_Run'),('Walk','Spearman_Walk'),('Death','Spearman_Death')]:
    before=(ROOT/('Client/Assets/BadNorthReusable/Characters/English_Spear/Animations/'+source+'.anim')).read_text()
    after=(SRC/('Animations/Priest_'+action+'.anim')).read_text();a,ap=parse(before);b,bp=parse(after)
    # New effect reset curves may exist; all original native transform channels stay identical.
    for k,keys in a.items():
        assert k in b,k
        assert len(keys)==len(b[k]),k
        for oldkey,newkey in zip(keys,b[k]):
            assert abs(oldkey[0]-newkey[0])<1e-8
            for x,y in zip(oldkey[1:],newkey[1:]):assert np.allclose(x,y,atol=1e-8,equal_nan=True),k
    assert ap==bp,(action,'Original body PPtr frame keys changed')
original,_=parse((ROOT/'Client/Assets/BadNorthReusable/Characters/English_Spear/Animations/Spearman_Attack.anim').read_text())
cast,_=parse((SRC/'Animations/Priest_Cast.anim').read_text());heal,_=parse((SRC/'Animations/Priest_Heal.anim').read_text())
for key,keys in original.items():
    assert key in cast and key in heal,key
    for t in np.linspace(0,.5,241):
        nt=t*5/3 if t<=.3 else .5+(t-.3)*1.5
        delta=float(abs(eval(keys,t)-eval(cast[key],nt)).max());maximum=max(maximum,delta);checks+=1
    for t in np.linspace(.3,.5,97):
        delta=float(abs(eval(keys,t)-eval(heal[key],(t-.3)*1.5)).max());maximum=max(maximum,delta);checks+=1
    assert np.allclose(eval(cast[key],.5),eval(heal[key],0),atol=1e-7),key
assert maximum<1e-6,maximum
docs=I.documents((SRC/'Prefabs/Priest.prefab').read_text());names=I.gameobjects(docs)
assert names['Priest']==1001
assert not any(n in names for n in ['ShoulderLeft','ShoulderRight','ArmLeft','ArmRight','Neck','HandGrip'])
policy=json.loads((SRC/'Source/PriestAuthoring.json').read_text());assert policy['shapeOffset']==[256,128] and policy['colorUV']=='encoded.rg' and policy['colorAlphaUsed']==False
for action in ['Idle','Run','Walk','Cast','Heal','Hit','Death']:parse((SRC/('Animations/Priest_'+action+'.anim')).read_text())
result={'untouchedNativeReferenceHashes':len(baseline),'otherWrapperExactBytes':len(kept),'wrapperMetaHashes':156,'originalRefConfigHashes':len(refs),'nativeRetimingSamples':checks,'nativeRetimingMaxError':maximum,'originalBodyFramesAndCurvesPreserved':['Idle','Run','Walk','Death'],'all7PPtrBindingMappingsMatch':True,'sourceRoot1001':True,'noShoulderSleeveRig':True}
(REPORT/'independent-native-contract-results.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
