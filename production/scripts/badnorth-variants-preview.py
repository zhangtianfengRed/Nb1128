"""Fixed-camera body/size comparison from saved v3 prefabs; offline SDF threshold."""
from pathlib import Path
import re,json,importlib.util
import numpy as np
from PIL import Image,ImageDraw
spec=importlib.util.spec_from_file_location('b',Path(__file__).with_name('badnorth-character-repaired.py'));b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)
R=b.ROOT;O=Path('D:/Nb/production/reports/badnorth-variants-20261016');assets={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:Path(str(p)[:-5]) for p in R.rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(),re.M)}
f=b.legacy.field;ref=b.legacy.ref;vec=b.legacy.vec
def matrix(s):
 q=vec(f(s,'m_LocalRotation'));x,y,z,w=[q[k] for k in 'xyzw'];m=np.eye(4);m[:3,:3]=[[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]];m[:3,:3]*=np.array(list(vec(f(s,'m_LocalScale')).values()))[None,:];m[:3,3]=list(vec(f(s,'m_LocalPosition')).values());return m
def body(name,label):
 folder=R/'GeneratedHeroes'/name;ds=b.legacy.docs(folder/(name+'_Animated.prefab'));ts={i:s for i,(k,s) in ds.items() if k==4};got={ref(s,'m_GameObject'):i for i,s in ts.items()}
 def world(i):
  p=ref(ts[i],'m_Father');return world(p)@matrix(ts[i]) if p else matrix(ts[i])
 sr=next(s for k,s in ds.values() if k==212 and f(ds[ref(s,'m_GameObject')][1],'m_Name')=='BodySprite');sp=assets[re.search(r'm_Sprite: .*guid: (\w+)',sr)[1]];data=np.asarray(Image.open(sp).convert('RGBA'),dtype=float)[::-1]/255;h,w,_=data.shape;meta=Path(str(sp)+'.meta').read_text();pivot=vec(re.search(r'spritePivot: (.*)',meta)[1]);ppu=float(re.search(r'spritePixelsToUnits: (.*)',meta)[1]);lookup=np.asarray(Image.open(folder/'Parts.png').convert('RGBA'),dtype=float)[::-1]/255
 W,H,S=360,510,440;cam=np.array([[S,0,0,W/2],[0,-S,0,H-40],[0,0,1,0],[0,0,0,1]]);m=cam@world(got[ref(sr,'m_GameObject')]);a=np.array([[m[0,0]/ppu,-m[0,1]/ppu,m[0,3]-m[0,0]*pivot['x']*w/ppu+m[0,1]*(1-pivot['y'])*h/ppu],[m[1,0]/ppu,-m[1,1]/ppu,m[1,3]-m[1,0]*pivot['x']*w/ppu+m[1,1]*(1-pivot['y'])*h/ppu],[0,0,1]])
 yy,xx=np.mgrid[:H,:W];pt=np.stack([xx+.5,yy+.5,np.ones_like(xx)],-1)@np.linalg.inv(a).T;enc=b.sample(data,pt[:,:,0],h-pt[:,:,1]);part=b.sample(lookup,enc[:,:,0]*128,enc[:,:,1]*128);alpha=(enc[:,:,3]>.5)&(part[:,:,3]>.5);out=np.zeros((H,W,3));out[:]=[.14,.18,.23];out[alpha]=np.clip(part[alpha,:3]*(1+enc[alpha,2:3]),0,1);assert alpha.sum()>1000
 image=Image.fromarray(np.round(out*255).astype('uint8'));draw=ImageDraw.Draw(image)
 for i in range(11):
  y=H-40-i*.1*S;draw.line((8,y,25 if i%5==0 else 18,y),fill=(160,180,200));
  if i%5==0:draw.text((28,y-5),f'{i/10:.1f}',fill='white')
 draw.text((12,12),label,fill='white');draw.text((12,28),'Same camera: 440 px / unit',fill='white');draw.text((12,44),'Body-only comparison / saved Idle pose',fill='white');return image,dict(name=name,pixels=int(alpha.sum()),height=int(np.where(alpha)[0].max()-np.where(alpha)[0].min()+1))
samples=[('Variants_Soldier_Standard','Soldier / level 3 / 1.120'),('Variants_Hero_Standard','Hero / level 3 / 1.120'),('Variants_Hero_Standard_Giant','Giant hero / level 3 / 1.255')];frames=[];metrics=[]
for name,label in samples:
 im,m=body(name,label);frames.append(im);metrics.append(m)
assert metrics[2]['height']>metrics[1]['height']>0
sheet=Image.new('RGB',(1080,510));[sheet.paste(im,(i*360,0)) for i,im in enumerate(frames)];sheet.save(O/'fixed-scale-bodies.png');(O/'fixed-scale-bodies.json').write_text(json.dumps(dict(samples=metrics,limitations='Body-only saved Idle, true sprite lookup and transform scale; no attachments/Unity shader AA/runtime verification.'),indent=2));print(metrics)
