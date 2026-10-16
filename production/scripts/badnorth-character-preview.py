"""Offline orthographic Idle verification using saved prefab, sprite keys, lookup and shield mesh.
Approximate SDF threshold/AA; not a Unity runtime screenshot. Does not modify assets.
"""
from pathlib import Path
import re,json,importlib.util
import numpy as np
from PIL import Image,ImageDraw
spec=importlib.util.spec_from_file_location('builder',Path(__file__).with_name('badnorth-character-repaired.py'));b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)
R=b.ROOT;O=b.REPORT;d=b.legacy.docs(R/'GeneratedHeroes/MyHero_Repaired/MyHero_Repaired_Animated.prefab');f=b.legacy.field;ref=b.legacy.ref;vec=b.legacy.vec
assets={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:Path(str(p)[:-5]) for p in R.rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(),re.M)}
trans={i:s for i,(k,s) in d.items() if k==4};got={ref(s,'m_GameObject'):i for i,s in trans.items()}
def path(i):
 p=ref(trans[i],'m_Father');return (path(p)+'/'+f(d[ref(trans[i],'m_GameObject')][1],'m_Name')).strip('/') if p else ''
paths={path(i):i for i in trans}
def local(s):
 q=vec(f(s,'m_LocalRotation'));x,y,z,w=[q[k] for k in 'xyzw'];m=np.eye(4);m[:3,:3]=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]];m[:3,:3]*=np.array(list(vec(f(s,'m_LocalScale')).values()))[None,:];m[:3,3]=list(vec(f(s,'m_LocalPosition')).values());return m
base={i:local(s) for i,s in trans.items()}
def world(i,frame):
 m=base[i].copy()
 if i==paths['BounceAnim']:m[1,3]=[.2,.205,.21,.205][frame]
 p=ref(trans[i],'m_Father');return world(p,frame)@m if p else m
clip=(R/'Characters/English_SwordShield/Animations/Swordsman_Idle.anim').read_text();keys=re.findall(r'value: \{fileID: 21300000, guid: (\w+)',clip);assert len(keys)==4
lookup=np.asarray(Image.open(R/'GeneratedHeroes/MyHero_Repaired/Parts.png').convert('RGBA'),dtype=float)[::-1]/255
W,H,S=360,390,440;camera=np.array([[S,0,0,W/2],[0,-S,0,H-45],[0,0,1,0],[0,0,0,1]])
frames=[];metrics=[]
for n,key in enumerate(keys):
 screen=np.zeros((H,W,4));screen[:]=[.14,.18,.23,1];p=assets[key];data=np.asarray(Image.open(p).convert('RGBA'),dtype=float)[::-1]/255;h,w,_=data.shape
 meta=Path(str(p)+'.meta').read_text();pivot=vec(re.search(r'spritePivot: (.*)',meta)[1]);ppu=float(re.search(r'spritePixelsToUnits: (.*)',meta)[1]);m=camera@world(paths['BodyAnim/BodySprite/BodySprite'],n);a=np.array([[m[0,0]/ppu,-m[0,1]/ppu,m[0,3]-m[0,0]*pivot['x']*w/ppu+m[0,1]*(1-pivot['y'])*h/ppu],[m[1,0]/ppu,-m[1,1]/ppu,m[1,3]-m[1,0]*pivot['x']*w/ppu+m[1,1]*(1-pivot['y'])*h/ppu],[0,0,1]])
 yy,xx=np.mgrid[:H,:W];pt=np.stack([xx+.5,yy+.5,np.ones_like(xx)],-1)@np.linalg.inv(a).T;enc=b.sample(data,pt[:,:,0],h-pt[:,:,1]);part=b.sample(lookup,enc[:,:,0]*128,enc[:,:,1]*128);alpha=(enc[:,:,3]>.5)&(part[:,:,3]>.5);screen[alpha,:3]=np.clip(part[alpha,:3]*(1+enc[alpha,2:3]),0,1)
 shield=paths['BounceAnim/ShieldAimer/ShieldAnim/Shield'];go=ref(trans[shield],'m_GameObject');mesh=next(s for k,s in d.values() if k==33 and ref(s,'m_GameObject')==go);ms=assets[re.search(r'm_Mesh: .*guid: (\w+)',mesh)[1]].read_text();vertices=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',ms)[1]),dtype='<f4').reshape(-1,12);tri=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',ms)[1]),dtype='<u2').reshape(-1,3);v=np.c_[vertices[:,:3],np.ones(len(vertices))]@(camera@world(shield,n)).T
 renderer=next(s for k,s in d.values() if k==23 and ref(s,'m_GameObject')==go);mat=assets[re.search(r'm_Materials:\n  - .*guid: (\w+)',renderer)[1]].read_text();tex=assets[re.search(r'_MainTex:\n\s+m_Texture:.*guid: (\w+)',mat)[1]];palette=np.asarray(Image.open(tex).convert('RGBA'),dtype=float)[::-1]/255;ph,pw,_=palette.shape;uv=vertices[:,10:12];count=0
 for t in sorted(tri,key=lambda t:np.mean(v[t,2]),reverse=True):
  xy=v[t,:2];lo=np.maximum(np.floor(xy.min(0)).astype(int),0);hi=np.minimum(np.ceil(xy.max(0)).astype(int),[W-1,H-1]);matrix=np.vstack([xy.T,np.ones(3)])
  if abs(np.linalg.det(matrix))<1e-8 or np.any(hi<lo):continue
  ys,xs=np.mgrid[lo[1]:hi[1]+1,lo[0]:hi[0]+1];weights=np.stack([xs+.5,ys+.5,np.ones_like(xs)],-1)@np.linalg.inv(matrix).T;inside=np.min(weights,axis=2)>=-1e-6;texuv=weights@uv[t];c=b.sample(palette,texuv[:,:,0]*pw,texuv[:,:,1]*ph);mask=inside&(c[:,:,3]>.01);region=screen[lo[1]:hi[1]+1,lo[0]:hi[0]+1];region[mask]=c[mask];count+=int(mask.sum())
 image=Image.fromarray(np.round(np.clip(screen,0,1)*255).astype('uint8')).convert('RGB');ImageDraw.Draw(image).text((12,12),f'Idle {n+1} - CPU / saved assets',fill='white');frames.append(image);metrics.append(dict(frame=n,bodyPixels=int(alpha.sum()),shieldTrianglePixels=count))
assert all(r['bodyPixels']>1000 and r['shieldTrianglePixels']>100 for r in metrics),metrics
sheet=Image.new('RGB',(W*4,H));[sheet.paste(im,(i*W,0)) for i,im in enumerate(frames)];sheet.save(O/'repaired-full-idle.png');frames[0].save(O/'repaired-full-idle.gif',save_all=True,append_images=frames[1:],duration=167,loop=0)
(O/'repaired-full-idle.json').write_text(json.dumps(dict(frames=metrics,limitations='Offline orthographic render; actual saved Sprite/lookup/Mesh UV and parent TRS, approximate SDF threshold, no Unity derivative AA, no shadow. Does not establish runtime acceptance.'),indent=2));print(metrics)
