"""Report-only CPU evaluation of serialized native animation/PPtr curves."""
from pathlib import Path
import importlib.util,json,re,math
from PIL import Image,ImageDraw
import numpy as np
ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('motion',Path(__file__).with_name('badnorth-curated-motion-preview.py'));M=importlib.util.module_from_spec(spec);spec.loader.exec_module(M)
OUT=ROOT/'production/reports/nonenglish-assembled-roster-20261019';A=M.A
def multiply(a,b):
 x,y,z,w=a;X,Y,Z,W=b;return np.array([w*X+x*W+y*Z-z*Y,w*Y-x*Z+y*W+z*X,w*Z+x*Y-y*X+z*W,w*W-x*X-y*Y-z*Z])
class MaterialText:
 def __init__(self,text):self.text=text
 def read_text(self,*args,**kwargs):return self.text
def sample(prefab,clip,time):
 # Existing proxy omits native Euler and float curves; supply them before the
 # saved-pose rasterizer runs. Unity Euler rotation order is Z, X, then Y.
 original=M.P.render;text=clip.read_text();record={}
 def render(path,label):
  ds=M.W.docs('');paths=M.W.paths(ds);match=re.search(r'^  m_EulerCurves:\n(.*?)(?=^  m_)',text,re.M|re.S)
  if match:
   for data,p in re.findall(r'^  - curve:\n(.*?)^    path: (.*?)\n',match[1],re.M|re.S):
    keys=[(float(t),M.value(v),M.value(a),M.value(b))for t,v,a,b in re.findall(r'        time: ([^\n]+)\n        value: ([^\n]+)\n        inSlope: ([^\n]+)\n        outSlope: ([^\n]+)',data)]
    e=M.evaluate(keys,time)*math.pi/360;x,y,z=e;q=multiply(multiply([0,math.sin(y),0,math.cos(y)],[math.sin(x),0,0,math.cos(x)]),[0,0,math.sin(z),math.cos(z)]);i=paths[p];k,s=ds[i];ds[i]=(k,M.W.setv(s,'m_LocalRotation','{'+', '.join(f'{c}: {n:.9g}'for c,n in zip('xyzw',q))+'}'))
  match=re.search(r'^  m_FloatCurves:\n(.*?)(?=^  m_)',text,re.M|re.S);proxies=[]
  if match:
   for data,attribute,p in re.findall(r'^  - curve:\n(.*?)^    attribute: (.*?)\n    path: (.*?)\n',match[1],re.M|re.S):
    if attribute=='aimInterpolator' and 'BounceAnim/BowAimer'in paths:
     keys=[(float(t),M.value(v),M.value(a),M.value(b))for t,v,a,b in re.findall(r'        time: ([^\n]+)\n        value: ([^\n]+)\n        inSlope: ([^\n]+)\n        outSlope: ([^\n]+)',data)];blend=float(M.evaluate(keys,time)[0]);q=np.array([0,math.sqrt(.5)*blend,0,1+(math.sqrt(.5)-1)*blend]);q/=np.linalg.norm(q);i=paths['BounceAnim/BowAimer'];k,s=ds[i];ds[i]=(k,M.W.setv(s,'m_LocalRotation','{'+', '.join(f'{c}: {n:.9g}'for c,n in zip('xyzw',q))+'}'));continue
    if attribute not in ('m_Color.a','material._Tint.a')or p not in paths:continue
    keys=[(float(t),M.value(v),M.value(a),M.value(b))for t,v,a,b in re.findall(r'        time: ([^\n]+)\n        value: ([^\n]+)\n        inSlope: ([^\n]+)\n        outSlope: ([^\n]+)',data)];alpha=float(M.evaluate(keys,time)[0]);go=M.W.ref(ds[paths[p]][1],'m_GameObject');ri=next((i for i,(k,s)in ds.items()if k in(212,23)and M.W.ref(s,'m_GameObject')==go),None)
    if ri is None:continue
    k,s=ds[ri];old=re.search(r'fileID: 2100000, guid: (\w+)',s)[1];mat=M.P.idx[old].read_text();tint=M.W.M.vector(mat,'_Tint',[1,1,1,1]);tint[3]*=alpha;fake=('f'+str(len(proxies)+1).zfill(31));mat=re.sub(r'_Tint: \{[^}]+\}','_Tint: {'+', '.join(f'{c}: {n:.9g}'for c,n in zip('rgba',tint))+'}',mat);M.P.idx[fake]=MaterialText(mat);ds[ri]=(k,s.replace(old,fake));proxies.append(fake)
  reader=M.W.docs;M.W.docs=lambda _:ds
  try:return original(path,label)
  finally:
   M.W.docs=reader
   for key in proxies:M.P.idx.pop(key,None)
 M.P.render=render
 try:return M.sample(prefab,clip,time)
 finally:M.P.render=original
def main():
 rows=json.loads((OUT/'source-contract.json').read_text());images=[];samples=[]
 for r in rows:
  pf=A/r['prefab'];unit=r['nativeUnit'];clips=list((A/'Characters'/unit/'Animations').glob('*.anim'));idle=next(c for c in clips if c.stem in r['actions'] and c.stem.endswith('_Idle') and 'Shoot'not in c.stem)
  selected=[idle,next(c for c in clips if c.stem in r['actions'] and c.stem.endswith('_Run')),next(c for c in clips if c.stem==r.get('nativeAttackAction'))if r.get('nativeAttackAction')else next(c for c in clips if c.stem in r['actions'] and (c.stem.endswith('_Attack') or c.stem.endswith('_Cast') or c.stem.endswith('_Shoot_Shoot'))),next(c for c in clips if c.stem in r['actions'] and c.stem.endswith('_Death'))]
  roleframes=[]
  for clip in selected:
   stop=float(re.search(r'm_StopTime: ([\d.eE+-]+)',clip.read_text())[1])
   for t in [0,stop*.5]:
    im,record=sample(pf,clip,t);roleframes.append(im);samples.append(dict(id=r['id'],**record))
  idleim=roleframes[0];idleim.save(OUT/(str(r['id'])+'-idle.png'));images.append(idleim)
  sheet=Image.new('RGB',(540*4,400*2));[sheet.paste(im,(i%4*540,i//4*400))for i,im in enumerate(roleframes)];sheet.save(OUT/(str(r['id'])+'-native-actions.png'))
  ds=M.W.docs(pf.read_text());paths=M.W.paths(ds);r['authoredRootScale']=M.P.vector(M.W.fld(ds[paths['']][1],'m_LocalScale')).tolist();pixels=np.asarray(idleim);visible=np.any(pixels!=pixels[-1,-1],axis=2);visible[:100]=False;ys,xs=np.where(visible);r['groundY']=float((355-(ys.max()+1))/360/r['authoredRootScale'][1]);r['groundPolicy']='root-local idle0 saved-alpha CPU proxy bottom edge; quantization <=1/(360*scaleY); no ambience';print(r['id'],unit,'8 native poses',flush=True)
 sheet=Image.new('RGB',(540*4,400*math.ceil(len(images)/4)));[sheet.paste(im,(i%4*540,i//4*400))for i,im in enumerate(images)];sheet.save(OUT/'NATIVE_ASSEMBLED_FIRST.png');(OUT/'native-pose-samples.json').write_text(json.dumps(dict(note='Saved asset CPU proxy; not Unity rendering. Actual native controller clip keys and Hermite positions/quaternions/Euler/float alpha; no live animator blend/shader AA acceptance.',samples=samples),indent=2));(OUT/'source-contract.json').write_text(json.dumps(rows,indent=2,ensure_ascii=False))
if __name__=='__main__':main()
