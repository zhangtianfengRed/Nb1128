"""Report-only representative poses from saved .anim and prefab YAML.
Uses the existing fixed-camera native decoder; no source/Assets writes.
"""
from pathlib import Path
import importlib.util,re,math,json
from PIL import Image
import numpy as np
SP=importlib.util.spec_from_file_location('preview',Path(__file__).with_name('badnorth-curated-preview.py'));P=importlib.util.module_from_spec(SP);SP.loader.exec_module(P)
W=P.w;A=P.A;OUT=P.O
def value(text):
    if text.startswith('{'):return np.array([float(v)for v in re.findall(r': ([-+]?Infinity|[-+\d.eE]+)',text)])
    return np.array([float(text)])
def evaluate(keys,time):
    if time<=keys[0][0]:return keys[0][1]
    if time>=keys[-1][0]:return keys[-1][1]
    l,r=next((a,b)for a,b in zip(keys,keys[1:])if a[0]<=time<b[0]);dt=r[0]-l[0];u=(time-l[0])/dt
    return np.array([a if math.isinf(m)or math.isinf(n)else (2*u**3-3*u*u+1)*a+(u**3-2*u*u+u)*dt*m+(-2*u**3+3*u*u)*b+(u**3-u*u)*dt*n for a,m,b,n in zip(l[1],l[3],r[1],r[2])])
def sample(prefab,clip,time):
    ds=W.docs(prefab.read_text());paths=W.paths(ds);text=clip.read_text();transforms={};sprites={}
    for section,field in [('m_PositionCurves','m_LocalPosition'),('m_RotationCurves','m_LocalRotation'),('m_ScaleCurves','m_LocalScale')]:
      match=re.search(r'^  '+section+r':\n(.*?)(?=^  m_)',text,re.M|re.S)
      if not match:continue
      for data,path in re.findall(r'^  - curve:\n(.*?)^    path: (.*?)\n',match[1],re.M|re.S):
        keys=[(float(t),value(v),value(a),value(b))for t,v,a,b in re.findall(r'        time: ([^\n]+)\n        value: ([^\n]+)\n        inSlope: ([^\n]+)\n        outSlope: ([^\n]+)',data)]
        assert path in paths,(clip,path)
        vv=evaluate(keys,time)
        if field=='m_LocalRotation':vv/=np.linalg.norm(vv)
        transforms[path,field]=vv
    for (path,field),vv in transforms.items():
      i=paths[path];kind,s=ds[i];s=W.setv(s,field,'{'+', '.join(f'{c}: {n:.9g}'for c,n in zip('xyzw',vv))+'}');ds[i]=(kind,s)
    match=re.search(r'^  m_PPtrCurves:\n(.*?)(?=^  m_)',text,re.M|re.S)
    if match:
      for data,attribute,path in re.findall(r'^  - curve:\n(.*?)^    attribute: (.*?)\n    path: (.*?)\n',match[1],re.M|re.S):
        if attribute!='m_Sprite':continue
        keys=[(float(t),v)for t,v in re.findall(r'    - time: ([^\n]+)\n      value: (\{[^}]+\})',data)]
        if not keys:continue
        selected=next((v for t,v in reversed(keys)if t<=time),keys[0][1]);go=W.ref(ds[paths[path]][1],'m_GameObject')
        ri=next(i for i,(k,s)in ds.items()if k==212 and W.ref(s,'m_GameObject')==go);kind,s=ds[ri];ds[ri]=(kind,W.setv(s,'m_Sprite',selected));sprites[path]=selected
    # Runtime preview normalizes source placement. Keep authored root scale.
    rt=paths[''];kind,s=ds[rt];ds[rt]=(kind,W.setv(W.setv(s,'m_LocalPosition','{x: 0, y: 0, z: 0}'),'m_LocalRotation','{x: 0, y: 0, z: 0, w: 1}'))
    original=W.docs
    W.docs=lambda _:ds
    try:image=P.render(prefab,prefab.parent.name+' '+clip.stem+f' {time:.3f}s')
    finally:W.docs=original
    return image,dict(clip=str(clip),time=time,transformCurves=len(transforms),spriteKeys=sprites)
def main():
    rows=[('Curated_1011_Athena','English_Spear','Spearman'),('Curated_1013_Caesar','English_SwordShield','Swordsman'),('Curated_1015_Charlie','Viking_Tank','Onehanded')]
    images=[];records=[]
    for name,unit,family in rows:
      for prefab in[A/'GeneratedHeroes'/name/(name+'_Animated.prefab'),A/'Characters'/unit/'Prefabs'/(unit+'.prefab')]:
        for action,t in [('Attack',0),('Attack',.3333333),('Run',0),('Run',.16666667)]:
          im,record=sample(prefab,A/'Characters'/unit/'Animations'/(family+'_'+action+'.anim'),t);images.append(im);records.append(dict(prefab=str(prefab),**record))
    width,height=images[0].size;sheet=Image.new('RGB',(width*4,height*6))
    for n,im in enumerate(images):sheet.paste(im,(n%4*width,n//4*height))
    sheet.save(OUT/'motion-reference-contactsheet.png');(OUT/'motion-reference-samples.json').write_text(json.dumps(dict(note='Final serialized vector Hermite/PPtr poses; fixed frontal orthographic CPU approximation, not Unity rendering. No source changes.',samples=records),indent=2));print('Rendered24 poses /3 new versus3 originalPC at common camera')
if __name__=='__main__':main()
