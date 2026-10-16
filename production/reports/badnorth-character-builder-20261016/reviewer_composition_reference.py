"""Independent raw-PC source-space composition reference, not execution of C#."""
from pathlib import Path
import json,re,hashlib,math
import numpy as np
from PIL import Image,ImageDraw
R=Path('D:/Nb');T=R/'Client/Assets/BadNorthReusable';O=Path(__file__).parent;S=Path('D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets')
lib=next(x for x in json.loads((T/'Editor/HeroComposerCatalog.json').read_text())['libraries']if x['name']=='PartTex_Spriteshop')
ds={int(i):(int(k),b)for k,i,b in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',(S/'GameObject/PartTex_Spriteshop.prefab').read_text(),re.M|re.S)}
def f(b,k):return re.search(r'^  '+k+r': *(.*)',b,re.M)[1]
def ref(b,k):return int(re.search(r'fileID: (\d+)',f(b,k))[1])
def vec(v):return {k:float(x)for k,x in re.findall(r'([xyzwrgba]): ([-+\d.eE]+)',v)}
ts={i:b for i,(k,b)in ds.items()if k==4};root=next(i for i,b in ts.items()if ref(b,'m_Father')==0);paths={root:''}
def walk(i):
 for n,ch in enumerate(re.findall(r'^  - \{fileID: (\d+)\}',ts[i],re.M)):
  ch=int(ch);paths[ch]=(paths[i]+'/'+str(n)).strip('/');walk(ch)
walk(root);byp={p:i for i,p in paths.items()};gpaths={ref(ts[i],'m_GameObject'):p for i,p in paths.items()}
manifest=json.loads(Path('D:/BadNorth_PC_Extract/portable-sprites/manifest.json').read_text());sprites={(x['guid'],x['fileID']):r for r in manifest['sprites']for x in r['rawReferences']}
colors={'Steel':(.75,.75,.75,1),'Gold':(.9,.8,.5,1),'Guilded':(1,.94,.57,1)}
rows=[];sheet=Image.new('RGBA',(5*256,3*278),(30,36,44,255));draw=ImageDraw.Draw(sheet)
for hi,helmet in enumerate(['Pointy','Kettle','Square','Beanie','Round']):
 for level in range(3):
  parents={p:paths.get(ref(ts[i],'m_Father'))for p,i in byp.items()};active={p:f(ds[ref(ts[i],'m_GameObject')][1],'m_IsActive')=='1'for p,i in byp.items()};local={};tints={}
  for p,i in byp.items():
   b=ts[i];pos=vec(f(b,'m_LocalPosition'));sc=vec(f(b,'m_LocalScale'));q=vec(f(b,'m_LocalRotation'));assert abs(q['x'])<1e-7 and abs(q['y'])<1e-7
   ang=2*math.atan2(q['z'],q['w']);c,s=math.cos(ang),math.sin(ang);local[p]=(np.array([[c*sc['x'],-s*sc['y'],pos['x']],[s*sc['x'],c*sc['y'],pos['y']],[0,0,1]]),pos['z'],sc['z'])
  for n in lib['nodes']:
   p=n['path']
   if n['minLevel']>=0:active[p]=n['minLevel']<=level<=n['maxLevel']
   if 'Hero'in n['tokens']or'Maybe'in n['tokens']:active[p]=False
   if n['color']:
    for target in n['colorTargets']:tints[target]=colors[n['color']]
  body=next(n['path']for n in lib['nodes']if'Body'in n['tokens']);old=next(n['path']for n in lib['nodes']if'Helmet'in n['tokens']and'#Pointy'in n['tokens']);new=next(n['path']for n in lib['nodes']if'Helmet'in n['tokens']and'#'+helmet in n['tokens'])
  for p in byp:
   if p and '/'not in p:active[p]=p==body
  mat,z,sz=local[body];mat=mat.copy();mat[:2,2]=0;local[body]=(mat,z,sz)
  if new!=old:parents[new]=parents[old];local[new]=local[old];active[old]=False;active[new]=True
  cache={}
  def world(p):
   if p in cache:return cache[p]
   m,z,sz=local[p];dad=parents[p]
   if dad is None:v=(m,z,sz,active[p])
   else:
    pm,pz,psz,on=world(dad);v=(pm@m,pz+psz*z,psz*sz,on and active[p])
   cache[p]=v;return v
  layers=[]
  for kind,b in ds.values():
   if kind!=212:continue
   p=gpaths[ref(b,'m_GameObject')];m,z,sz,on=world(p)
   if not on or f(b,'m_Enabled')!='1':continue
   ptr=re.search(r'fileID: (\d+), guid: (\w+)',f(b,'m_Sprite'));sp=sprites[(ptr[2],int(ptr[1]))];layers.append((z,p,m,sp,tints.get(p,tuple(vec(f(b,'m_Color'))[c]for c in 'rgba'))))
  # Work in bottom-left arrays; sample pixel centres via inverse affine map.
  yy,xx=np.mgrid[:126,:64];points=np.stack(((xx+.5)/100-.32,(yy+.5)/100-.63,np.ones_like(xx)),axis=0).reshape(3,-1);canvas=np.zeros((126,64,4),float)
  for z,p,m,sp,tint in sorted(layers,key=lambda x:-x[0]):
   im=np.asarray(Image.open(sp['png']).convert('RGBA'),dtype=float)[::-1]/255;h,w=im.shape[:2];loc=np.linalg.inv(m)@points;sx=loc[0]*sp['pixelsToUnits']+sp['pivot'][0]*w;sy=loc[1]*sp['pixelsToUnits']+sp['pivot'][1]*h;inside=(sx>=0)&(sy>=0)&(sx<w)&(sy<h);fx=sx-.5;fy=sy-.5;x0=np.floor(fx).astype(int);y0=np.floor(fy).astype(int);dx=fx-x0;dy=fy-y0;c=np.zeros((sx.size,4))
   for ox,oy,weight in [(0,0,(1-dx)*(1-dy)),(1,0,dx*(1-dy)),(0,1,(1-dx)*dy),(1,1,dx*dy)]:
    x=x0+ox;y=y0+oy;valid=inside&(x>=0)&(y>=0)&(x<w)&(y<h);c[valid]+=im[y[valid],x[valid]]*weight[valid,None]
   c=c.reshape(126,64,4)*tint;a=c[:,:,3:4];canvas[:,:,:3]=c[:,:,:3]*a+canvas[:,:,:3]*(1-a);canvas[:,:,3:4]=a+canvas[:,:,3:4]*(1-a)
  a=canvas[:,:,3:4];canvas[:,:,:3]=np.divide(canvas[:,:,:3],a,out=np.zeros_like(canvas[:,:,:3]),where=a>0);raw=np.round(np.clip(canvas,0,1)*255).astype('uint8');image=Image.fromarray(raw[::-1]);dest=O/f'reference-{helmet}-{level}.png';image.save(dest)
  rows.append({'helmet':helmet,'level':level,'activeSpritePaths':[x[1]for x in layers],'rgbaSha256':hashlib.sha256(raw.tobytes()).hexdigest(),'opaquePixels':int((raw[:,:,3]>128).sum()),'image':dest.name});sheet.alpha_composite(image.resize((128,252)),(hi*256,level*278+24));draw.text((hi*256+4,level*278+4),f'{helmet} tier {level}',fill='white')
assert len(set(r['rgbaSha256']for r in rows))==15
assert all(r['opaquePixels']>0 for r in rows)
sheet.save(O/'reference-15-combinations.png');(O/'reviewer-15-reference.json').write_text(json.dumps({'status':'PASS_REFERENCE_ONLY','note':'Independent raw-source 2D affine/bilinear source-over reference. C# not executed. All source rotations planar; 15 distinct nonempty left64x126 canvases. Output PNG top-left; arrays bottom-left.','combinations':rows},indent=2));print('PASS_REFERENCE_ONLY 15 distinct nonempty compositions; C# not executed')
