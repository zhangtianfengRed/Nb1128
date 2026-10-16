from pathlib import Path
import re,json,hashlib,numpy as np
R=Path('D:/Nb');O=Path(__file__).parent;rows=[]
for family,sub in [('Curated_1006_Mage','NativePC'),('Curated_1011_Athena','ShortWeapon'),('Curated_1012_GuanYu','ShortWeapon')]:
 for p in (R/'Client/Assets/BadNorthReusable/GeneratedHeroes'/family/sub).rglob('*.asset'):
  t=p.read_text(encoding='utf-8-sig')
  if 'Mesh:' not in t:continue
  raw=bytes.fromhex(re.search(r'_typelessdata: (\w+)',t)[1]); n=int(re.search(r'm_VertexCount: (\d+)',t)[1]);stride=len(raw)//n
  assert stride==48,(p,stride)
  v=np.frombuffer(raw,dtype='<f4').reshape(n,12)[:,:3];tri=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',t)[1]),dtype='<u2').reshape(-1,3)
  size=np.ptp(v,axis=0);axes=sorted(range(3),key=lambda i:(-size[i],i))[:2];assert size[axes[1]]>1e-8
  uv=(v[:,axes]-v.min(axis=0)[axes])/size[axes]
  colors=set();nondeg=0;triangle_multicolor=0
  for ids in tri:
   a,b,c=uv[ids];area=abs(np.cross(b-a,c-a))
   if area<1e-8:continue
   nondeg+=1;local=set()
   for i in range(1,10):
    for j in range(1,10-i):
     pos=a*(i/10)+b*(j/10)+c*(1-(i+j)/10); x,y=np.minimum(255,np.floor(pos*256)).astype(int);col=(int(x//8)%2,int(y//8)%2);local.add(col);colors.add(col)
   triangle_multicolor+=len(local)>1
  assert triangle_multicolor>0 and len(colors)>1,p
  rows.append(dict(mesh=p.relative_to(R).as_posix(),sha256=hashlib.sha256(p.read_bytes()).hexdigest(),vertices=n,triangles=len(tri),projectionAxes=axes,nondegenerateProjectedTriangles=nondeg,trianglesSamplingMultipleCheckerColors=triangle_multicolor,checkerColors=len(colors)))
assert len(rows)>=6
(O/'reviewer-uv-checker-results.json').write_text(json.dumps(dict(status='PASS_OFFLINE_REFERENCE',scope='Independent planar UV formula on real serialized meshes and triangle-interior 8px checker sampling; no C# or Unity execution. No source data changed.',results=rows),indent=2),encoding='utf-8');print('PASS',len(rows),'actual meshes sample multiple checker colors')
