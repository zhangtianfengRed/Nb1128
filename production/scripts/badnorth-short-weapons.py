"""Explicit create-only short weapon variants for curated1011/1012, report QA.
Leaves whole-body animation/frame assets and original weapon resources untouched.
"""
from pathlib import Path
import importlib.util,json,re,hashlib,zipfile,argparse
import numpy as np
ROOT=Path(__file__).resolve().parents[2]
def load(name,file):
 s=importlib.util.spec_from_file_location(name,ROOT/'production/scripts'/file);m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
M=load('mage','badnorth-native-mage.py');G=M.g;A=G.A;O=ROOT/'production/reports/badnorth-native-mage-20261016';ROWS={1011:'Curated_1011_Athena',1012:'Curated_1012_GuanYu'}
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def snapshot():
 marker=O/'short-weapons-before.json'
 if marker.exists():return json.loads(marker.read_text())
 paths=[]
 for role,name in ROWS.items():paths.extend(p for p in(A/'GeneratedHeroes'/name).rglob('*')if p.is_file())
 W=load('wave','badnorth-curated-integrate.py');paths.extend(p for p,r in W.refs()if r in ROWS);paths.extend(p.with_name(p.name+'.meta')for p,r in W.refs()if r in ROWS)
 records={p.relative_to(ROOT).as_posix():sha(p)for p in paths}
 with zipfile.ZipFile(O/'short-weapons-before.zip','w',zipfile.ZIP_DEFLATED)as z:
  for p in paths:z.write(p,p.relative_to(ROOT).as_posix())
 marker.write_text(json.dumps(records,indent=2));return records
def prism(points,depth):
 verts=[(x,y,z)for z in(-depth,depth)for x,y in points];n=len(points);tri=[]
 remaining=list(range(n));area=sum(points[i][0]*points[(i+1)%n][1]-points[(i+1)%n][0]*points[i][1]for i in range(n));sign=1 if area>0 else -1;faces=[]
 def cross(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
 while len(remaining)>3:
  for j,cur in enumerate(remaining):
   prev=remaining[j-1];nxt=remaining[(j+1)%len(remaining)];a,b,c=points[prev],points[cur],points[nxt]
   if cross(a,b,c)*sign<=1e-12:continue
   if any(all(v*sign>=-1e-12 for v in(cross(a,b,points[k]),cross(b,c,points[k]),cross(c,a,points[k])))for k in remaining if k not in(prev,cur,nxt)):continue
   faces.append((prev,cur,nxt));remaining.pop(j);break
  else:raise ValueError('No valid polygon ear')
 faces.append(tuple(remaining))
 assert abs(sum(abs(cross(points[a],points[b],points[c]))for a,b,c in faces)-abs(area))<1e-10,'Triangulation area differs from polygon'
 for a,b,c in faces:tri.extend([(a,c,b),(n+a,n+b,n+c)])
 for j in range(n):k=(j+1)%n;tri.extend([(j,k,n+k),(j,n+k,n+j)])
 return verts,tri
def scale_chain(ds,parent):
 result=np.ones(3)
 while parent:
  s=ds[parent][1];result*=np.array([float(x)for x in re.findall(r'[xyz]: ([\d.eE+-]+)',G.fld(s,'m_LocalScale'))]);parent=G.ref(s,'m_Father')
 return result
def main():
 p=argparse.ArgumentParser();p.add_argument('--write',action='store_true');args=p.parse_args();before=snapshot()
 if not args.write:print('Saved existing12wrappers/2source baseline',len(before));return
 assert all(not(A/'GeneratedHeroes'/n/'ShortWeapon').exists()for n in ROWS.values()),'Create-only: short variants already exist'
 report=[]
 for role,name in ROWS.items():
  out=A/'GeneratedHeroes'/name;target=out/'ShortWeapon';G.folder(target);M.N=target
  pf=out/(name+'_Animated.prefab');source=out/'Source/Base.prefab';final=G.docs(pf.read_text());paths=G.paths(final);parent=paths['BounceAnim/SpearAim/SpearAnim/Spear_0'];chain=scale_chain(final,parent)
  # Match Mage first-look grip-to-tip .49 and total .67 at fixed scale.
  lengthscale=1/float(chain[0]);x=lambda n:n*lengthscale
  pieces=[('ShortPole',[.30,.28,.25],[(-.18,-.012),(.365,-.012),(.365,.012),(-.18,.012)],.012)]
  if role==1011:
   pieces.extend([('ShortSpearTip',[.69,.70,.67],[(.34,-.027),(.405,-.046),(.49,0),(.405,.046),(.34,.027)],.018),('ShortCollar',[.49,.46,.35],[(.325,-.018),(.365,-.018),(.365,.018),(.325,.018)],.016)])
  else:
   pieces.extend([('ShortCrescentBlade',[.64,.65,.62],[(.315,-.012),(.37,-.040),(.45,-.027),(.49,.020),(.463,.074),(.405,.117),(.423,.065),(.385,.026),(.315,.018)],.018),('ShortCollar',[.47,.41,.28],[(.30,-.018),(.34,-.018),(.34,.023),(.30,.023)],.016)])
  # Original sprite bundled hands with the pole. Preserve readable grip size,
  # not the shaft scaling; old hand geometry is kept for GuanYu.
  if role==1011:
   pieces.extend([('ShortGripBack',[.61,.62,.58],[(-.056,-.027),(-.008,-.035),(-.008,.032),(-.056,.029)],.015),('ShortGripFront',[.70,.71,.66],[(-.008,-.035),(.044,-.027),(.044,.028),(-.008,.032)],.015)])
  white=target/'Neutral.asset';G.texture(white,np.ones((1,1,4)));assets=[]
  for label,color,poly,depth in pieces:
   grip='Grip'in label;actual=[(a if grip else x(a),b)for a,b in poly];verts,tri=prism(actual,depth);mp=M.mesh3(label,verts,tri);mat=target/(label+'.mat');G.material(mat,color,white);assets.append((label,mp,mat,4 if grip else 3))
  for file in[source,pf]:
   ds=G.docs(file.read_text());pp=G.paths(ds);parent=pp['BounceAnim/SpearAim/SpearAnim/Spear_0'];go=G.ref(ds[parent][1],'m_GameObject')
   for i,(k,s)in list(ds.items()):
    if k not in(23,212):continue
    g=G.ref(s,'m_GameObject');namego=G.fld(ds[g][1],'m_Name')
    if g==go or namego in('Pole','CrescentBlade','BronzeCollar'):ds[i]=(k,G.setv(s,'m_Enabled',0))
   for label,mp,mat,order in assets:G.addpiece(ds,parent,label,mp,mat,order)
   file.write_text(G.serialize(ds))
  recipe=out/'Recipe.json';r=json.loads(recipe.read_text());r['equipment']=0;recipe.write_text(json.dumps(r,ensure_ascii=False,indent=2))
  spec=dict(role=role,worldGripToTip=.49,worldTotalLength=.67,sourceStaticScaleChain=chain.tolist(),shaftLocal=[x(-.18),x(.365)],gripRemainsUnscaled=True,solidDepth=True,parts=[a[0]for a in assets]);(target/'WeaponSpec.json').write_text(json.dumps(spec,indent=2));G.meta(target/'WeaponSpec.json','TextScriptImporter');report.append(spec)
 (O/'short-weapon-geometry.json').write_text(json.dumps(report,indent=2));print('Created independent short variants',report)
if __name__=='__main__':main()
