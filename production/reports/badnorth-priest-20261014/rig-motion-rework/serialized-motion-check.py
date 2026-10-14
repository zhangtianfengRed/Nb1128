"""Independent 2D sampling of final Unity YAML transform curves (no generator poses())."""
from pathlib import Path
import re, math, json, importlib.util
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[4]
spec=importlib.util.spec_from_file_location('integration',ROOT/'production/scripts/badnorth-integrate-prefabs.py'); I=importlib.util.module_from_spec(spec);spec.loader.exec_module(I)
SRC=ROOT/'Client/Assets/BadNorthReusable/Characters/Priest'
def vector(s): return np.array([float(x) for x in re.findall(r': ([-+.\deE]+)',s)])
docs=I.documents((SRC/'Prefabs/Priest.prefab').read_text())
gos={ident:I.scalar(doc,'m_Name') for ident,(kind,doc) in docs.items() if kind==1}
trans={ident:doc for ident,(kind,doc) in docs.items() if kind==4}
def path(ident):
 d=trans[ident]; parent=I.reference(d,'m_Father'); name=gos[I.reference(d,'m_GameObject')]
 return (path(parent)+'/'+name).strip('/') if parent else ''
defaults={path(ident):{'p':vector(I.scalar(d,'m_LocalPosition')),'q':vector(I.scalar(d,'m_LocalRotation')),'s':vector(I.scalar(d,'m_LocalScale'))} for ident,d in trans.items()}
parents={path(ident):path(I.reference(d,'m_Father')) if I.reference(d,'m_Father') else None for ident,d in trans.items()}
def curves(text):
 result={}
 for section,end,attribute in [('m_RotationCurves','m_CompressedRotationCurves','q'),('m_PositionCurves','m_ScaleCurves','p'),('m_ScaleCurves','m_FloatCurves','s')]:
  segment=text.split('  '+section+':',1)[1].split('  '+end+':',1)[0]
  for body,node in re.findall(r'  - curve:\n(.*?)    path: ([^\n]+)',segment,re.S):
   keys=[]
   for t,v,ins,outs in re.findall(r'time: ([^\n]+)\n        value: ([^\n]+)\n        inSlope: ([^\n]+)\n        outSlope: ([^\n]+)',body):
    keys.append((float(t),vector(v),vector(ins),vector(outs)))
   assert keys,(section,node)
   result[(node,attribute)]=keys
 return result
def sample(keys,t):
 if t<=keys[0][0]:return keys[0][1].copy()
 if t>=keys[-1][0]:return keys[-1][1].copy()
 for (ta,va,ia,oa),(tb,vb,ib,ob) in zip(keys,keys[1:]):
  if ta<=t<=tb:
   h=tb-ta; u=(t-ta)/h
   return (2*u**3-3*u*u+1)*va+(u**3-2*u*u+u)*h*oa+(-2*u**3+3*u*u)*vb+(u**3-u*u)*h*ib
 raise AssertionError(t)
def matrices(ch,t,mirror=1):
 values={node:{a:v.copy() for a,v in d.items()} for node,d in defaults.items()}
 for (node,a),keys in ch.items():values[node][a]=sample(keys,t)
 result={}
 for node in sorted(values,key=lambda n:n.count('/')*100+len(n)):
  v=values[node];q=v['q']/np.linalg.norm(v['q']);angle=2*math.atan2(q[2],q[3]);c,s=math.cos(angle),math.sin(angle);sx,sy=v['s'][:2]
  m=np.array([[c*sx,-s*sy,v['p'][0]],[s*sx,c*sy,v['p'][1]],[0.,0.,1.]])
  if parents[node] is None:m=np.diag([mirror,1.,1.])@m
  else:m=result[parents[node]]@m
  result[node]=m
 return result
meta=(SRC/'Texture2D/PriestParts.png.meta').read_text(); atlas=Image.open(SRC/'Texture2D/PriestParts.png').convert('RGBA')
parts={}
for block in re.findall(r'^    - serializedVersion: 2\n(.*?)(?=^    - serializedVersion: 2|^    outline: \[\])',meta,re.S|re.M):
 name=re.search(r'      name: (.+)',block)
 if not name:continue
 name=name[1];rect=[int(re.search(r'        '+axis+r': (\d+)',block)[1]) for axis in ['x','y','width','height']]; pivot=[float(x) for x in re.search(r'      pivot: \{x: (.*?), y: (.*?)\}',block).groups()];sid=int(re.search(r'      internalID: (\d+)',block)[1]);x,y,w,h=rect
 rgba=np.asarray(atlas.crop((x,atlas.height-y-h,x+w,atlas.height-y)));ys,xs=np.where(rgba[:,:,3]>=128)
 cloud=np.array([(xs+.5-pivot[0]*w)/1024,(h-ys-.5-pivot[1]*h)/1024,np.ones(len(xs))])
 colors=rgba[ys,xs,:3].astype(int);face=(colors[:,0]>=180)&(colors[:,1]>=170)&(colors[:,2]>=160)&((colors.max(axis=1)-colors.min(axis=1))<=60)
 parts[sid]={'name':name,'rect':rect,'pivot':pivot,'cloud':cloud,'faceCloud':cloud[:,face] if name=='Head' else None}
renderers={}
for kind,d in docs.values():
 if kind!=212:continue
 go=I.reference(d,'m_GameObject');tr=next(k for k,td in trans.items() if I.reference(td,'m_GameObject')==go);sid=I.reference(d,'m_Sprite');part={**parts[sid]};part['cloud']=part['cloud'].copy();flipx=-1 if I.scalar(d,'m_FlipX')=='1' else 1;flipy=-1 if I.scalar(d,'m_FlipY')=='1' else 1;part['cloud'][0]*=flipx;part['cloud'][1]*=flipy;renderers[parts[sid]['name']]={'path':path(tr),'flipX':flipx,'flipY':flipy,**part}
def point_from_pixel(part,pixel):
 p=renderers[part];x,y,w,h=p['rect'];px,py=p['pivot'];return np.array([(pixel[0]-x-px*w)/1024,(atlas.height-pixel[1]-y-py*h)/1024,1.])
# Literal measured palm point lies inside the approved fist, not an arbitrary bone origin.
palm=point_from_pixel('ArmRight',(1463,292)); report={}
for clip in sorted((SRC/'Animations').glob('*.anim')):
 text=clip.read_text();duration=float(re.search(r'm_StopTime: (.+)',text)[1]);ch=curves(text);metrics={'samples':0,'maxFaceStaffOverlapCells':0,'maxPalmToStaffOpaque':0.,'maxNearShoulderLeft':0.,'maxNearShoulderRight':0.,'maxNearNeck':0.,'maxShoulderLeftToTorso':0.,'maxShoulderRightToTorso':0.,'maxNeckToTorso':0.,'minShoulderLeftOverlapCells':1000000,'minShoulderRightOverlapCells':1000000,'minNeckOverlapCells':1000000,'lowestFootRange':[1e9,-1e9]}
 for t in np.linspace(0,duration,max(81,int(duration*240)+1)):
  world=matrices(ch,float(t));metrics['samples']+=1
  palmworld=world[renderers['ArmRight']['path']]@palm;staff=world[renderers['Staff']['path']]@renderers['Staff']['cloud'];distance=float(np.sqrt(((staff[:2]-palmworld[:2,None])**2).sum(axis=0)).min());metrics['maxPalmToStaffOpaque']=max(metrics['maxPalmToStaffOpaque'],distance)
  faceworld=world[renderers['Head']['path']]@renderers['Head']['faceCloud'];facecells=set(map(tuple,np.rint(faceworld[:2].T/.001).astype(int)));staffcells=set(map(tuple,np.rint(staff[:2].T/.001).astype(int)));metrics['maxFaceStaffOverlapCells']=max(metrics['maxFaceStaffOverlapCells'],len(facecells&staffcells))
  for joint,part,key in [('ShoulderLeft','ArmLeft','maxNearShoulderLeft'),('ShoulderRight','ArmRight','maxNearShoulderRight'),('Neck','Head','maxNearNeck')]:
   jointpath=next((n for n in world if n.endswith('/'+joint)),None)
   if jointpath:
    origin=world[jointpath][:2,2];cloud=world[renderers[part]['path']]@renderers[part]['cloud'];dist=float(np.sqrt(((cloud[:2]-origin[:,None])**2).sum(axis=0)).min());metrics[key]=max(metrics[key],dist)
    torso=world[renderers['Torso']['path']]@renderers['Torso']['cloud']; torsoDistance=float(np.sqrt(((torso[:2]-origin[:,None])**2).sum(axis=0)).min());metrics['max'+joint+'ToTorso']=max(metrics['max'+joint+'ToTorso'],torsoDistance)
    radius=.045 if joint=='Neck' else .035
    def cells(points):
     near=points[:2,((points[:2]-origin[:,None])**2).sum(axis=0)<=radius*radius]
     return set(map(tuple,np.rint(near.T/.001).astype(int)))
    overlap=len(cells(cloud)&cells(torso));metric='min'+joint+'OverlapCells';metrics[metric]=min(metrics[metric],overlap)
  feet=[world[renderers[n]['path']]@renderers[n]['cloud'] for n in ['FootLeft','FootRight']];bottom=min(float(c[1].min()) for c in feet);metrics['lowestFootRange'][0]=min(metrics['lowestFootRange'][0],bottom);metrics['lowestFootRange'][1]=max(metrics['lowestFootRange'][1],bottom)
 # Loop is checked in world coordinates from the actual serialized channels.
 a,b=matrices(ch,0),matrices(ch,duration);metrics['maxLoopWorldDelta']=max(float(np.abs(a[n]-b[n]).max()) for n in a)
 report[clip.stem]=metrics
print(json.dumps(report,indent=2))
(ROOT/'production/reports/badnorth-priest-20261014/rig-motion-rework/independent-serialized-samples.json').write_text(json.dumps(report,indent=2)+'\n')



