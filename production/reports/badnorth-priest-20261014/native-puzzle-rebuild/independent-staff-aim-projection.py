"""Independent projection of the serialized staff rotation for arbitrary 2D targets."""
from pathlib import Path
import math,json,re,importlib.util
import numpy as np
ROOT=Path(__file__).resolve().parents[4]
text=(ROOT/'Client/Assets/BadNorthReusable/Characters/Priest/Prefabs/Priest.prefab').read_text()
# Read the actual serialized visual transform, not just the authoring policy.
spec=importlib.util.spec_from_file_location('integration',ROOT/'production/scripts/badnorth-integrate-prefabs.py');I=importlib.util.module_from_spec(spec);spec.loader.exec_module(I)
docs=I.documents(text);go=I.gameobjects(docs)['Spear_0'];tr=I.transform(docs,go)
q=np.array([float(x) for x in re.findall(r': ([-+0-9.eE]+)',I.scalar(docs[tr][1],'m_LocalRotation'))]);assert np.allclose(q,[.5,-.5,-.5,.5]);x,y,z,w=q
runtime=(ROOT/'Client/Assets/BadNorthReusable/Runtime/BadNorthBattleAnimator.cs').read_text()
before=Path(__file__).with_name('runtime-aim-before.cs.txt').read_text()
a=before.index('        void ApplyAim()');b=before.index('        public bool TryGetShotOrigin',a)
c=runtime.index('        void ApplyAim()');d=runtime.index('        public bool TryGetShotOrigin',c)
assert before[:a]==runtime[:c] and before[b:]==runtime[d:],'Unrelated runtime change'
assert 'family == "Priest" ? new Vector3(-local.y, local.x, 0f)' in runtime[c:d]
assert ': Mathf.Abs(Vector3.Dot(local.normalized, Vector3.up)) > .99f ? Vector3.back : Vector3.up;' in runtime[c:d]
assert 'Quaternion.LookRotation(local, aimUp)' in runtime[c:d]
staff=np.array([[1-2*y*y-2*z*z,2*x*y-2*z*w,2*x*z+2*y*w],[2*x*y+2*z*w,1-2*x*x-2*z*z,2*y*z-2*x*w],[2*x*z-2*y*w,2*y*z+2*x*w,1-2*x*x-2*y*y]])
def look(forward,up):
    right=np.cross(up,forward);right/=np.linalg.norm(right);up=np.cross(forward,right)
    return np.column_stack((right,up,forward))
rows=[]
for angle in [0,45,80,82,85,89,90,91,95,98,100,135,180,225,260,265,269,270,271,275,280,315]:
    world=np.array([math.cos(math.radians(angle)),math.sin(math.radians(angle)),0.])
    for mirror in [1,-1]:
        parent=np.diag([mirror,1,1]);local=parent@world
        oldup=np.array([0.,0.,-1.]) if abs(local[1])>.99 else np.array([0.,1.,0.])
        newup=np.array([-local[1],local[0],0.])
        old=parent@look(local,oldup)@staff;new=parent@look(local,newup)@staff
        rows.append({'worldAngle':angle,'mirror':mirror,'oldProjectedPlaneArea':abs(float(np.linalg.det(old[:2,:2]))),'priestPerpendicularUpProjectedArea':abs(float(np.linalg.det(new[:2,:2])))})
signed=[]
for sx in [-1,1]:
 for sy in [-1,1]:
  for scales in [(1.,1.,1.),(.55,1.2,1.)]:
   parent=np.diag([sx*scales[0],sy*scales[1],scales[2]])
   for angle in range(360):
    world=np.array([math.cos(math.radians(angle)),math.sin(math.radians(angle)),0.]);local=np.linalg.inv(parent)@world;local/=np.linalg.norm(local)
    m=parent@look(local,np.array([-local[1],local[0],0.]))@staff;area=abs(float(np.linalg.det(m[:2,:2])));axis=m[:,1]/np.linalg.norm(m[:,1]);dot=float(np.dot(axis,world))
    assert area>.01 and dot>.999999,(angle,sx,sy,scales,area,dot)
    signed.append((area,dot))
out={'scope':'Actual serialized staff quaternion; actual Priest-only ApplyAim branch; Unity LookRotation basis; camera XY projection. Original non-Priest expression and all code outside ApplyAim unchanged.','cases':rows,'oldMin':min(r['oldProjectedPlaneArea'] for r in rows),'priestUpMin':min(r['priestPerpendicularUpProjectedArea'] for r in rows),'actualBranchVerified':True,'signedScaleAllAngleCases':len(signed),'signedScaleMinPlaneArea':min(a for a,d in signed),'minStaffAxisDotWorldAim':min(d for a,d in signed)}
Path(__file__).with_name('independent-staff-aim-projection.json').write_text(json.dumps(out,indent=2)+'\n')
print(json.dumps({'oldMin':out['oldMin'],'priestUpMin':out['priestUpMin'],'nearVerticalOldCases':[r for r in rows if r['oldProjectedPlaneArea']<.01]},indent=2))
