"""Report-only saved asset render. Fixed camera; no Unity or shader AA claim."""
from pathlib import Path
import importlib.util,re,json
import numpy as np
from PIL import Image,ImageDraw
sp=importlib.util.spec_from_file_location('w',Path(__file__).with_name('badnorth-curated-wave1.py'));w=importlib.util.module_from_spec(sp);sp.loader.exec_module(w)
A=w.A;O=w.O;idx={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:p.with_suffix('')for p in A.rglob('*.meta')if re.search(r'^guid: (\w+)',p.read_text(),re.M)}
def vector(s):return np.array([float(v)for v in re.findall(r'[xyzwrgba]: ([\d.eE+-]+)',s)])
def matrix(s):
 x,y,z,q=vector(w.fld(s,'m_LocalRotation'));m=np.eye(4);m[:3,:3]=[[1-2*(y*y+z*z),2*(x*y-z*q),2*(x*z+y*q)],[2*(x*y+z*q),1-2*(x*x+z*z),2*(y*z-x*q)],[2*(x*z-y*q),2*(y*z+x*q),1-2*(x*x+y*y)]];m[:3,:3]*=vector(w.fld(s,'m_LocalScale'))[None,:];m[:3,3]=vector(w.fld(s,'m_LocalPosition'));return m
def lookup(p):
 if p.suffix=='.png':return w.M.image(p)
 s=p.read_text();width=int(w.fld(s,'m_Width'));height=int(w.fld(s,'m_Height'));return np.frombuffer(bytes.fromhex(w.fld(s,'_typelessdata')),dtype='<f4').reshape(height,width,4).astype(float)
def render(prefab,label):
 ds=w.docs(prefab.read_text());ts={i:s for i,(k,s)in ds.items()if k==4};got={w.ref(s,'m_GameObject'):i for i,s in ts.items()};paths=w.paths(ds)
 root=paths[''];ts[root]=w.setv(w.setv(ts[root],'m_LocalPosition','{x: 0, y: 0, z: 0}'),'m_LocalRotation','{x: 0, y: 0, z: 0, w: 1}')
 if 'BounceAnim/SpearAim'in paths:ts[paths['BounceAnim/SpearAim']]=w.setv(ts[paths['BounceAnim/SpearAim']],'m_LocalRotation','{x: 0, y: 0.70710678, z: 0, w: 0.70710678}')
 def world(i):return world(w.ref(ts[i],'m_Father'))@matrix(ts[i])if w.ref(ts[i],'m_Father')else matrix(ts[i])
 W,H,S=540,400,360;camera=np.array([[S,0,0,110],[0,-S,0,H-45],[0,0,1,0],[0,0,0,1]]);out=np.empty((H,W,3));out[:]=[.14,.18,.23];draws=[]
 for i,(kind,s)in ds.items():
  if kind not in(212,23)or 'm_Enabled: 0'in s:continue
  go=w.ref(s,'m_GameObject');name=w.fld(ds[go][1],'m_Name')
  if name in('Shadow','Godray'):continue
  mg=re.search(r'fileID: 2100000, guid: (\w+)',s)
  if not mg:continue
  mat=idx[mg[1]].read_text();wm=camera@world(got[go]);order=int(w.fld(s,'m_SortingOrder'));draws.append((order,kind,s,mat,wm,name,go))
 for order,kind,s,mat,wm,name,go in sorted(draws,key=lambda x:x[0]):
  tint=w.M.vector(mat,'_Tint',[1,1,1,1]);rgba=np.zeros((H,W,4))
  if kind==212:
   sr=re.search(r'm_Sprite: \{fileID: (\d+), guid: (\w+)',s)
   if not sr:continue
   p=idx[sr[2]];data=w.M.image(p);h,ww,_=data.shape;meta=Path(str(p)+'.meta').read_text();ppu=float(re.search(r'spritePixelsToUnits: ([\d.]+)',meta)[1]);rect=[0,0,ww,h]
   blocks=re.split(r'^    - serializedVersion:',meta,flags=re.M)
   block=next((b for b in blocks if 'internalID: '+sr[1]in b),None)
   if block:
    r=re.search(r'      rect:\n(.*?)(?=      alignment:)',block,re.S)[1];rect=[float(re.search(r'\b'+k+r': ([\d.]+)',r)[1])for k in ['x','y','width','height']];pivot=vector(re.search(r'      pivot: (.*)',block)[1])
   else:pivot=vector(re.search(r'spritePivot: (.*)',meta)[1])
   x0,y0,rw,rh=rect;trans=np.array([[wm[0,0]/ppu,wm[0,1]/ppu,wm[0,3]-wm[0,0]*pivot[0]*rw/ppu-wm[0,1]*pivot[1]*rh/ppu],[wm[1,0]/ppu,wm[1,1]/ppu,wm[1,3]-wm[1,0]*pivot[0]*rw/ppu-wm[1,1]*pivot[1]*rh/ppu],[0,0,1]])
   if abs(np.linalg.det(trans))<1e-8:continue
   yy,xx=np.mgrid[:H,:W];pt=np.stack([xx+.5,yy+.5,np.ones_like(xx)],-1)@np.linalg.inv(trans).T;valid=(pt[:,:,0]>=0)&(pt[:,:,0]<rw)&(pt[:,:,1]>=0)&(pt[:,:,1]<rh);tex=w.B.sample(data,pt[:,:,0]+x0,pt[:,:,1]+y0)
   if '_PartTex:'in mat and 'ColoredCharacter'in idx[re.search(r'm_Shader:.*guid: (\w+)',mat)[1]].name:
    part=lookup(w.M.texpath(mat,'_PartTex'));off=w.M.vector(mat,'_PartOffset',[0,0,0,0]);tile=w.M.vector(mat,'_PartTexTiling',[128,128,1,1]);sample=w.B.sample(part,off[0]+tex[:,:,0]*tile[0],off[1]+tex[:,:,1]*tile[1]);rgba[:,:,:3]=sample[:,:,:3]*(1+tex[:,:,2:3])*tint[:3];rgba[:,:,3]=valid*(tex[:,:,3]>.5)*(sample[:,:,3]>.5)*tint[3]
   else:rgba=tex*tint;rgba[:,:,3]*=valid
  else:
   mf=next(t for k,t in ds.values()if k==33 and w.ref(t,'m_GameObject')==go);ms=idx[re.search(r'm_Mesh:.*guid: (\w+)',mf)[1]].read_text();raw=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',ms)[1]),dtype='<f4').reshape(-1,12);points=np.c_[raw[:,:3],np.ones(len(raw))]@wm.T;tri=np.frombuffer(bytes.fromhex(w.fld(ms,'m_IndexBuffer')),dtype='<u2').reshape(-1,3);texture=w.M.texpath(mat,'_MainTex');tex=lookup(texture)
   for ids in tri:
    a,b,c=points[ids,:2];area=np.cross(b-a,c-a)
    if abs(area)<1e-7:continue
    lo=np.maximum([0,0],np.floor(np.minimum(np.minimum(a,b),c)).astype(int));hi=np.minimum([W-1,H-1],np.ceil(np.maximum(np.maximum(a,b),c)).astype(int));
    if np.any(lo>hi):continue
    yy,xx=np.mgrid[lo[1]:hi[1]+1,lo[0]:hi[0]+1];px=xx+.5;py=yy+.5;u=((b[0]-px)*(c[1]-py)-(b[1]-py)*(c[0]-px))/area;v=((c[0]-px)*(a[1]-py)-(c[1]-py)*(a[0]-px))/area;valid=(u>=0)&(v>=0)&(u+v<=1);uv=u[:,:,None]*raw[ids[0],10:12]+v[:,:,None]*raw[ids[1],10:12]+(1-u-v)[:,:,None]*raw[ids[2],10:12];sample=w.B.sample(tex,uv[:,:,0]*tex.shape[1],uv[:,:,1]*tex.shape[0])*tint;region=rgba[lo[1]:hi[1]+1,lo[0]:hi[0]+1];region[valid]=sample[valid]
  alpha=np.clip(rgba[:,:,3:4],0,1);out=np.clip(rgba[:,:,:3],0,1)*alpha+out*(1-alpha)
 im=Image.fromarray(np.rint(out*255).astype('uint8'));ImageDraw.Draw(im).text((8,8),label,fill='white');return im
def main():
 rows=json.loads((O/'generated-works.json').read_text());images=[]
 for r in rows:
  im=render(A/r['prefab'],r['name']);im.save(O/(r['name']+'.png'));images.append(im)
 for unit in ['English_Spear','English_SwordShield','Viking_Tank']:
  images.append(render(A/f'Characters/{unit}/Prefabs/{unit}.prefab','Reference '+unit))
 sheet=Image.new('RGB',(540*4,400*2));[sheet.paste(im,(i%4*540,i//4*400))for i,im in enumerate(images)];sheet.save(O/'contactsheet-first.png');print('Rendered 5 new and 3 reference works at same scale')
if __name__=='__main__':main()
