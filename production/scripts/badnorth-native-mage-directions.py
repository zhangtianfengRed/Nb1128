"""Report-only eight aim directions using the runtime LookRotation up-vector rule."""
from pathlib import Path
import importlib.util,numpy as np,math
from PIL import Image
import inspect
sp=importlib.util.spec_from_file_location('p',Path(__file__).with_name('badnorth-curated-preview.py'));p=importlib.util.module_from_spec(sp);sp.loader.exec_module(p);pf=p.A/'GeneratedHeroes/Curated_1006_Mage/Curated_1006_Mage_Animated.prefab';ds=p.w.docs(pf.read_text());aimgo=p.w.ref(ds[p.w.paths(ds)['BounceAnim/SpearAim']][1],'m_GameObject');original=p.matrix;images=[]
source=inspect.getsource(p.render).replace('W,H,S=540,400,360','W,H,S=540,500,260').replace('[[S,0,0,110],[0,-S,0,H-45]','[[S,0,0,270],[0,-S,0,310]');exec(source,p.__dict__)
for degrees in range(0,360,45):
 f=np.array([math.cos(math.radians(degrees)),math.sin(math.radians(degrees)),0]);up=np.array([0,0,-1])if abs(f[1])>.99 else np.array([0,1,0]);right=np.cross(up,f);right/=np.linalg.norm(right);u=np.cross(f,right);rot=np.stack([right,u,f],axis=1)
 def matrix(s):
  result=original(s)
  if p.w.ref(s,'m_GameObject')==aimgo:result[:3,:3]=rot*p.vector(p.w.fld(s,'m_LocalScale'))[None,:]
  return result
 p.matrix=matrix;images.append(p.render(pf,f'Native PC Mage / direction {degrees}'))
p.matrix=original;w,h=images[0].size;sheet=Image.new('RGB',(w*4,h*2))
for i,im in enumerate(images):sheet.paste(im,(i%4*w,i//4*h))
sheet.save(p.O.parent/'badnorth-native-mage-20261016/eight-directions.png')
print('Eight native aim directions rendered; no Unity/depth/AA claim')
