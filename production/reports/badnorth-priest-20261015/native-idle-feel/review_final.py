"""Independent final-YAML step/Hermite sampling, no Unity or source writes."""
from pathlib import Path
import importlib.util
import json
import math
import re
import hashlib

ROOT=Path(__file__).resolve().parents[4]
REPORT=Path(__file__).resolve().parent
spec=importlib.util.spec_from_file_location('rig_review',ROOT/'production/scripts/badnorth-priest-rig-qa.py')
Q=importlib.util.module_from_spec(spec);spec.loader.exec_module(Q)
Q.vec=lambda text:tuple(float(v) for v in re.findall(r'[xyzw]: ([^,}\s]+)',text))
rig=Q.Rig()
live_root=Q.ROOT
Q.ROOT=REPORT/'baseline/Client/Assets/BadNorthReusable/Characters/Priest'
before_rig=Q.Rig()
Q.ROOT=live_root
for path,node in before_rig.nodes.items():
    new_path=path.replace('Rig/Body','Rig/BodyFeel/Body',1) if path.startswith('Rig/Body') else path
    assert new_path in rig.nodes,new_path
    for attr in ('position','rotation','scale'):
        assert rig.nodes[new_path][attr]==node[attr],(new_path,'rest pose changed',attr)

def sample(clip,t):
    state={p:{k:v for k,v in n.items() if k!='parent'} for p,n in rig.nodes.items()}
    for p in state:state[p]['alpha']=0 if p.endswith('/HealSigil') else 1
    for path,attr,keys in clip['curves']:
        if t<=keys[0][0]:value=keys[0][1]
        elif t>=keys[-1][0]:value=keys[-1][1]
        else:
            # Exact key starts the next step, never the preceding interval.
            left=max((k for k in keys if k[0]<=t),key=lambda k:k[0])
            right=min((k for k in keys if k[0]>t),key=lambda k:k[0])
            dt=right[0]-left[0];u=(t-left[0])/dt
            value=tuple(a if math.isinf(m) or math.isinf(n) else (2*u**3-3*u*u+1)*a+(u**3-2*u*u+u)*dt*m+(-2*u**3+3*u*u)*b+(u**3-u*u)*dt*n for a,m,b,n in zip(left[1],left[3],right[1],right[2]))
        assert all(math.isfinite(v) for v in value),(clip['action'],path,attr,t,value)
        if attr=='rotation':
            length=math.sqrt(sum(v*v for v in value));value=tuple(v/length for v in value)
        state[path][attr]=value[0] if attr=='alpha' else value
    matrices={'':(1,0,0,0,1,0)}
    for p in sorted(state,key=lambda p:p.count('/')):
        s=state[p];x,y,_=s['position'];_,_,z,w=s['rotation'];sx,sy,_=s['scale'];c=1-2*z*z;sn=2*z*w
        matrices[p]=Q.compose(matrices[rig.nodes[p]['parent']],(c*sx,-sn*sy,x,sn*sx,c*sy,y))
    return state,matrices

clips={a:rig.clip(a) for a in ('Idle','Run','Walk','Cast','Heal','Hit','Death')}
results={}
style='Rig/BodyFeel'
assert style in rig.nodes
for action,clip in clips.items():
    bindings=[(p,a) for p,a,keys in clip['curves']]
    assert len(bindings)==65 and len(set(bindings))==65,(action,len(bindings))
    for p in rig.policy['staticBindPaths'].values():assert all(b[0]!=p for b in bindings),(action,p)
    times={clip['length']*n/120 for n in range(121)}
    for p,a,keys in clip['curves']:
        if p==style:
            for t,*_ in keys:times.update(max(0,min(clip['length'],t+d)) for d in (-1e-7,0,1e-7))
    error=0
    for t in sorted(times):
        state,mats=sample(clip,t)
        palm=rig.sprite_point(mats,'ArmRight',*rig.policy['semanticAnchors']['rightHandAtlasPixel'])
        grip=Q.point(mats[rig.policy['semanticAnchors']['handGripPath']]);staff=Q.point(mats[rig.policy['semanticAnchors']['staffGripPath']])
        error=max(error,math.dist(palm,grip),math.dist(grip,staff))
        if action=='Death':
            assert state[style]['position']==(0,0,0) and state[style]['scale']==(1,1,1) and state[style]['rotation']==(0,0,0,1)
        if action=='Hit' and t>=.25:
            assert state[style]['position']==(0,0,0) and state[style]['scale']==(1,1,1)
    assert error<1e-7,(action,error)
    start=sample(clip,0)[0];end=sample(clip,clip['length'])[0]
    if clip['loop']:
        assert max(abs(a-b) for p in start for k in ('position','rotation','scale') for a,b in zip(start[p][k],end[p][k]))<1e-6,action
    results[action]={'sampleCount':len(times),'gripMaxError':error,'bindings':len(bindings),'loop':clip['loop']}
cast=sample(clips['Cast'],.5)[1];heal=sample(clips['Heal'],0)[1]
delta=max(abs(a-b) for p in cast for a,b in zip(cast[p],heal[p]));assert delta<1e-7,delta
results['castHealWorldMatrixDelta']=delta
before=json.loads((REPORT/'reviewer-current-before.json').read_text(encoding='utf-8-sig'))
protected=[r for r in before if r['path'].endswith('.mat') or (r['path'].startswith('Client/') and '/Animations/' not in r['path'] and '/Priest' not in r['path'] and '_Priest' not in r['path'])]
for r in protected:assert hashlib.sha256((ROOT/r['path']).read_bytes()).hexdigest()==r['sha256'],r['path']
results['protectedExistingFiles']=len(protected)
wrapper_rows=[r for r in before if '/AddressablesContent/' in r['path'] and '_Priest' in r['path'] and r['path'].endswith('.prefab')]
assert len(wrapper_rows)==6
for row in wrapper_rows:
    docs=Q.I.documents((ROOT/row['path']).read_text(encoding='utf-8-sig'))
    transforms={i:d for i,(kind,d) in docs.items() if kind==4}
    def wrapper_path(i):
        d=transforms[i];father=Q.I.reference(d,'m_Father');name=Q.I.scalar(docs[Q.I.reference(d,'m_GameObject')][1],'m_Name')
        return (wrapper_path(father)+'/' if father else '')+name
    paths={wrapper_path(i) for i in transforms}
    for clip in clips.values():
        for p,attr,keys in clip['curves']:assert sum(w.endswith('/'+p) for w in paths)==1,(row['path'],p)
results['wrappersResolvingAllClipPaths']=6
(REPORT/'reviewer-final-results.json').write_text(json.dumps(results,indent=2)+'\n')
print(json.dumps(results,indent=2))
