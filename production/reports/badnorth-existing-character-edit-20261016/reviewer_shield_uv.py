from pathlib import Path
import json,re,numpy as np
from PIL import Image
R=Path('D:/Nb');O=Path(__file__).parent;A=R/'Client/Assets/BadNorthReusable'
w,h=Image.open(A/'Shared/Texture2D/Palette.png').size;rows=[]
cat=json.loads((A/'Editor/CharacterEquipmentCatalog.json').read_text())['options']
for e in cat:
 if 'Shield' not in e['path'] or e['kind']!='mesh':continue
 p=R/'Client'/e['asset'];t=p.read_text();raw=bytes.fromhex(re.search(r'_typelessdata: (\w+)',t)[1]);n=int(re.search(r'm_VertexCount: (\d+)',t)[1]);assert len(raw)//n==48
 uv=np.frombuffer(raw,dtype='<f4').reshape(n,12)[:,10:12];tri=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',t)[1]),dtype='<u2').reshape(-1,3)
 colors=set();count=0
 for ids in tri:
  a,b,c=uv[ids];d=b-a;f=c-a
  if abs(d[0]*f[1]-d[1]*f[0])<1e-10:continue
  local=set()
  for i in range(1,10):
   for j in range(1,10-i):
    pos=a*(i/10)+b*(j/10)+c*(1-(i+j)/10);x,y=np.floor(pos*np.array([w,h])).astype(int);col=(int(x//2)%2,int(y//2)%2);local.add(col);colors.add(col)
  count+=len(local)>1
 assert count>0 and len(colors)>1,p
 rows.append(dict(asset=e['asset'],textureSize=[w,h],trianglesWithMultiple2pxCheckerColors=count,checkerColors=len(colors),uvUnmodified=True))
assert len(rows)==12,len(rows)
(O/'reviewer-shield-uv-results.json').write_text(json.dumps(dict(status='PASS_OFFLINE_REFERENCE',scope='Actual native shield UVs and triangle interiors, Palette atlas dimensions; does not execute Unity shader',results=rows),indent=2));print('PASS',len(rows),'shields actual UV detail sampling',w,h)
