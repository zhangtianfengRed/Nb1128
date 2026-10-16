"""Read actual serialized meshes and original prefab transforms; no generator execution."""
from pathlib import Path
import re,json,zipfile,hashlib
import numpy as np
R=Path('D:/Nb');O=Path(__file__).parent;A=R/'Client/Assets/BadNorthReusable';B=json.loads((O/'reviewer-baseline.json').read_text())['files'];rows=[]
def docs(t):return {i:(int(k),s)for k,i,s in re.findall(r'^--- !u!(\d+) &(-?\d+)\n(.*?)(?=^--- !u!|\Z)',t.replace('\r\n','\n'),re.M|re.S)}
def trim(t):return re.sub(r'^  m_Children:.*?(?=^  m_Father:)', '',t,flags=re.M|re.S)
with zipfile.ZipFile(O/'short-weapons-before.zip')as z:
 for name in ['Curated_1011_Athena','Curated_1012_GuanYu']:
  d=A/'GeneratedHeroes'/name
  for p in [d/'Source/Base.prefab',d/(name+'_Animated.prefab')]:
   key=p.relative_to(R).as_posix();original=z.read(key);assert hashlib.sha256(original).hexdigest()==B[key];old=docs(original.decode());new=docs(p.read_text());count=0
   for i,(kind,t)in old.items():
    if kind==4:assert trim(new[i][1])==trim(t),(key,'existing transform changed',i);count+=1
   assert count>0,(key,'no original transforms parsed')
   rows.append({'prefab':key,'oldTransformValuesPreserved':count})
  extrema=[]
  for p in(d/'ShortWeapon').glob('*.asset'):
   t=p.read_text()
   if 'Mesh:'not in t:continue
   vertices=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',t)[1]),dtype='<f4').reshape(-1,12)[:,:3];tri=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',t)[1]),dtype='<u2').reshape(-1,3);n=len(vertices)//2;poly=vertices[:n,:2];area=abs(sum(np.cross(poly[j],poly[(j+1)%n])for j in range(n)))/2
   front=[v for v in tri if np.all(v<n)];summed=sum(abs(np.cross(poly[b]-poly[a],poly[c]-poly[a]))/2 for a,b,c in front);assert abs(float(area-summed))<1e-7,(p,'overlapping triangulation');assert len(front)==n-2
   if 'Grip'not in p.stem:extrema.extend(vertices[:,0].tolist())
   rows.append({'mesh':p.name,'polygonArea':float(area),'frontTriangleArea':float(summed),'hasDepth':bool(np.ptp(vertices[:,2])>0)})
  assert abs((max(extrema)-min(extrema))*1.12-.67)<1e-6 and abs(max(extrema)*1.12-.49)<1e-6
  recipe=json.loads((d/'Recipe.json').read_text());assert recipe['equipment']==0
catalog=json.loads((A/'Editor/CuratedSourceCatalog.json').read_text())['sources']
assert all(x['lockedEquipment']for x in catalog if '1011_'in x['path']or '1012_'in x['path'])
(O/'reviewer-short-geometry-results.json').write_text(json.dumps({'status':'PASS_SERIALIZED','worldLength':.67,'worldGripToTip':.49,'recipeEquipmentZeroAndCatalogLocked':True,'results':rows},indent=2));print('PASS original transforms/body scale, actual mesh triangulation/depth, .67 lengths and recipe source locking')
