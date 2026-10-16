"""Portable banner sample assets/CPU QA from actual PC sprite components. No Unity."""
import importlib.util,re,json,math,struct,hashlib,uuid
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
sp=importlib.util.spec_from_file_location('hero',Path(__file__).with_name('badnorth-hero-example.py'));H=importlib.util.module_from_spec(sp);sp.loader.exec_module(H)
ROOT=H.ROOT;REPORT=Path('D:/Nb/production/reports/badnorth-variants-20261016');OUT=ROOT/'Environment/GeneratedBannerSamples';CAT=json.loads((ROOT/'Editor/BannerCatalog.json').read_text());NS=uuid.UUID('0b95ca44-ab73-41d9-b88d-cf890ad4d540')
def guid(f):
 meta=Path(str(f)+'.meta')
 if meta.exists():return re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1]
 return uuid.uuid5(NS,f.relative_to(ROOT).as_posix()).hex
def meta(f,kind='DefaultImporter'):
 target=Path(str(f)+'.meta')
 if not target.exists():target.write_text('fileFormatVersion: 2\nguid: '+guid(f)+'\n'+kind+':\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
def vecmat(b):
 po=H.vec(H.field(b,'m_LocalPosition'));sc=H.vec(H.field(b,'m_LocalScale'));q=H.vec(H.field(b,'m_LocalRotation'));a=2*math.atan2(q['z'],q['w']);co,si=math.cos(a),math.sin(a)
 return np.array([[co*sc['x'],-si*sc['y'],po['x']],[si*sc['x'],co*sc['y'],po['y']],[0,0,1.]])
def prepare(option,motif=0):
 ds=H.docs(H.RAW/'GameObject/Banners2_Spriteshop.prefab');gs={i:b for i,(k,b)in ds.items()if k==1};ts={i:b for i,(k,b)in ds.items()if k==4};rt=next(i for i,b in ts.items()if not H.ref(b,'m_Father'));children={i:[int(x)for x in re.findall(r'^  - \{fileID: (\d+)\}',b,re.M)]for i,b in ts.items()};paths={rt:''}
 def walk(i):
  for n,c in enumerate(children[i]):paths[c]=(paths[i]+'/'+str(n)).strip('/');walk(c)
 walk(rt);bp={p:i for i,p in paths.items()};gpaths={H.ref(ts[i],'m_GameObject'):p for p,i in bp.items()};selected=option['path'];local={p:vecmat(ts[i])for p,i in bp.items()};local[selected]=np.diag([.2291724,.22917241,1]);local[selected][0,2]=-.007
 def world(path):
  if path==selected:return local[path]
  return world(path.rsplit('/',1)[0])@local[path]
 slot=selected+'/'+option['slotPath'];slotworld=world(slot)
 glyph=None
 if motif:
  f=H.RAW/CAT['motifs'][motif-1]['source'];a=re.search(r'infoSprite: \{fileID: (\d+), guid: (\w+)',f.read_text());sprite=H.SPRITES[(a[2],int(a[1]))];w,h=sprite['canvas'];pp=sprite['pixelsToUnits'];worldsize=np.array([w/pp,h/pp])*.22710001;slotsize=np.array([option['slotSize'][x]for x in('x','y')])*np.diag(slotworld)[:2];ratio=worldsize/slotsize;local[selected][0,0]*=ratio[0];local[selected][1,1]*=ratio[1];slotworld=world(slot)
  glyph=dict(path='Trait emblem',matrix=np.diag([.22710001,.22710001,1]),z=-1,sprite=sprite,color=dict(r=.18,g=.18,b=.18,a=1),glyph=True)
 local[selected][:2,2]-=slotworld[:2,2]
 result=[]
 for i,(kind,b)in ds.items():
  if kind!=212:continue
  path=gpaths[H.ref(b,'m_GameObject')]
  if not H.under(path,selected):continue
  q=re.search(r'fileID: (\d+), guid: (\w+)',H.field(b,'m_Sprite'))
  if not q:continue
  sp=H.SPRITES[(q[2],int(q[1]))];result.append(dict(path=path,matrix=world(path),z=0,sprite=sp,color=H.vec(H.field(b,'m_Color')),decal=any('Decal'in H.field(gs[H.ref(ts[bp['/'.join(path.split('/')[:n])]],'m_GameObject')],'m_Name').split(' ')for n in range(len(selected.split('/')),len(path.split('/'))+1))))
 if glyph:result.append(glyph)
 return result

def render(rows,rect,size):
 w,h=size;x,y,rw,rh=rect;output=np.zeros((h,w,4),float)
 for row in rows:
  sp=row['sprite'];source=Image.open(sp['png']).convert('RGBA');sw,sh=source.size;ppu=sp['pixelsToUnits'];px,py=sp['pivot']
  sm=np.array([[1/ppu,0,-px*sw/ppu],[0,-1/ppu,(1-py)*sh/ppu],[0,0,1]]);target=np.array([[w/rw,0,-x*w/rw],[0,-h/rh,(y+rh)*h/rh],[0,0,1]])
  inv=np.linalg.inv(target@row['matrix']@sm);im=source.transform((w,h),Image.Transform.AFFINE,tuple(inv[:2,:].ravel()),Image.Resampling.BILINEAR);rgba=np.array(im).astype(float)/255
  if row.get('glyph'):
   output[:,:,1]=rgba[:,:,3];continue
  rgba*=np.array([row['color'][c]for c in 'rgba']);a=rgba[:,:,3:4]
  if row.get('decal'):
   output[:,:,0]=output[:,:,0]*(1-a[:,:,0])+rgba[:,:,0]*a[:,:,0];continue
  olda=output[:,:,3:4];alpha=a+olda*(1-a);rgb=rgba[:,:,:3]*a+output[:,:,:3]*olda*(1-a);output[:,:,:3]=np.divide(rgb,alpha,out=np.zeros_like(rgb),where=alpha>0);output[:,:,3:4]=alpha
 return Image.fromarray(np.round(np.clip(output,0,1)*255).astype('uint8'))

def decode(im):
 a=np.array(im).astype(float)/255;field=np.clip(a[:,:,0:1]*2,0,1);tint=np.array([.32,.47,.63]);cloth=(1-field)+field*tint;glyph=tint*(1-field)+field;rgb=cloth*(1-a[:,:,1:2])+glyph*a[:,:,1:2];a[:,:,:3]=rgb;return Image.fromarray(np.round(a*255).astype('uint8'))

def bake(rows):
 bb=H.bounds([r for r in rows if not r.get('decal')]);pad=8/150;bb[0]+=.08-pad;bb[1]+=.08-pad;bb[2]-=2*(.08-pad);bb[3]-=2*(.08-pad);size=tuple(math.ceil(x*150)for x in bb[2:]);im=render(rows,bb,size)
 return im,bb

def mesh(path,width,height):
 border=8/150;vertices=[];indices=[]
 for i in range(13):
  t=i/12;u=(border+t*(width-border))/width
  for y,v in [(-height+border,0),(border,1)]:vertices.append([t*(width-border),y,0,0,0,-1,1,0,0,1,1,1,1,1,u,v])
 for i in range(12):v=i*2;indices.extend([v,v+1,v+2,v+2,v+1,v+3])
 text=(ROOT/'Shared/Models/Archer_Arrow.asset').read_text();text=re.sub(r'm_Name: .*','m_Name: '+path.stem,text);text=re.sub(r'indexCount: \d+','indexCount: 72',text);text=re.sub(r'vertexCount: \d+','vertexCount: 26',text);text=re.sub(r'm_VertexCount: \d+','m_VertexCount: 26',text);text=re.sub(r'm_IndexBuffer: .*','m_IndexBuffer: '+struct.pack('<72H',*indices).hex(),text)
 ch=[]
 for channel in range(14):
  dim,offset={0:(3,0),1:(3,12),2:(4,24),3:(4,40),4:(2,56)}.get(channel,(0,0));ch.append(f'    - stream: 0\n      offset: {offset}\n      format: 0\n      dimension: {dim}\n')
 text=re.sub(r'    m_Channels:\n.*?(?=    m_DataSize:)', '    m_Channels:\n'+''.join(ch),text,flags=re.S);data=struct.pack('<'+str(26*16)+'f',*(v for row in vertices for v in row));text=re.sub(r'm_DataSize: \d+','m_DataSize: '+str(len(data)),text);text=re.sub(r'_typelessdata: .*','_typelessdata: '+data.hex(),text)
 center=f'{{x: {(width-border)/2}, y: {-height/2+border}, z: 0}}';extent=f'{{x: {(width-border)/2}, y: {height/2}, z: .012}}';text=re.sub(r'm_Center: .*','m_Center: '+center,text);text=re.sub(r'm_Extent: .*','m_Extent: '+extent,text);path.write_text(text);meta(path,'NativeFormatImporter');return vertices

def prefab(path,meshpath,matpath):
 # Use verified source fields for MeshRenderer/Filter, independent default GameObject/Transform.
 docs=H.docs(ROOT/'Characters/English_Standard/Prefabs/English_Standard.prefab');renderer=next(b for k,b in docs.values()if k==23);filter=next(b for k,b in docs.values()if k==33)
 renderer=re.sub(r'm_GameObject: .*','m_GameObject: {fileID: 1001}',renderer);renderer=re.sub(r'm_Materials:\n(?:  - .*\n)+','m_Materials:\n  - {fileID: 2100000, guid: '+guid(matpath)+', type: 2}\n',renderer);renderer=re.sub(r'm_SortingOrder: .*','m_SortingOrder: 30',renderer)
 filter=re.sub(r'm_GameObject: .*','m_GameObject: {fileID: 1001}',filter);filter=re.sub(r'm_Mesh: .*','m_Mesh: {fileID: 4300000, guid: '+guid(meshpath)+', type: 2}',filter)
 text='%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!1 &1001\nGameObject:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  serializedVersion: 6\n  m_Component:\n  - component: {fileID: 4001}\n  - component: {fileID: 33001}\n  - component: {fileID: 23001}\n  - component: {fileID: 114001}\n  m_Layer: 0\n  m_Name: '+path.stem+'\n  m_TagString: Untagged\n  m_IsActive: 1\n--- !u!4 &4001\nTransform:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 1001}\n  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n  m_LocalPosition: {x: 0, y: 0, z: 0}\n  m_LocalScale: {x: 1, y: 1, z: 1}\n  m_Children: []\n  m_Father: {fileID: 0}\n--- !u!33 &33001\n'+filter+'--- !u!23 &23001\n'+renderer+'--- !u!114 &114001\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 1001}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {fileID: 11500000, guid: '+guid(ROOT/'Runtime/BadNorthBannerWave.cs')+', type: 3}\n  m_Name: \n  m_EditorClassIdentifier: \n  baseMesh: {fileID: 4300000, guid: '+guid(meshpath)+', type: 2}\n  amplitude: .012\n  frequency: 1.3\n'
 path.write_text(text);meta(path,'PrefabImporter')

def main():
 OUT.mkdir(parents=True,exist_ok=True);REPORT.mkdir(parents=True,exist_ok=True)
 for f in [ROOT/'Runtime/BadNorthBannerWave.cs',ROOT/'Runtime/Shaders/BannerRGBA.shader',ROOT/'Editor/BadNorthBannerComposer.cs',ROOT/'Editor/BannerCatalog.json']:meta(f,'MonoImporter'if f.suffix=='.cs'else'ShaderImporter'if f.suffix=='.shader'else'TextScriptImporter')
 samples=[]
 for i,option in enumerate(CAT['options']):
  for motif in ([0, next((j+1 for j,m in enumerate(CAT['motifs'])if m['id']=='Hero_Trait_Giant'),1)]if i==0 else[0]):
   name=option['id']+('_Giant'if motif else'');folder=OUT/name;folder.mkdir(exist_ok=True);im,bb=bake(prepare(option,motif));tex=folder/'Flag.png';im.save(tex)
   # Adopt an existing single-sprite full-canvas importer; no source importer mutation.
   template=(ROOT/'Shared/RebuiltSprites/Archer0002.png.meta').read_text();template=re.sub(r'^guid: .*','guid: '+guid(tex),template,flags=re.M);template=re.sub(r'filterMode: 0','filterMode: 1',template);Path(str(tex)+'.meta').write_text(template)
   meshpath=folder/'FlagMesh.asset';verts=mesh(meshpath,bb[2],bb[3]);mat=folder/'Flag.mat'
   mat.write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  serializedVersion: 6\n  m_ObjectHideFlags: 0\n  m_Name: '+name+'\n  m_Shader: {fileID: 4800000, guid: '+guid(ROOT/'Runtime/Shaders/BannerRGBA.shader')+', type: 3}\n  m_ShaderKeywords: \n  m_CustomRenderQueue: 3000\n  m_SavedProperties:\n    serializedVersion: 3\n    m_TexEnvs:\n      _MainTex:\n        m_Texture: {fileID: 2800000, guid: '+guid(tex)+', type: 3}\n        m_Scale: {x: 1, y: 1}\n        m_Offset: {x: 0, y: 0}\n    m_Floats: {}\n    m_Colors:\n      _Tint: {r: .32, g: .47, b: .63, a: 1}\n      _BattleTint: {r: 1, g: 1, b: 1, a: 1}\n');meta(mat,'NativeFormatImporter');pf=folder/(name+'.prefab');prefab(pf,meshpath,mat)
   samples.append({'name':name,'motif':motif,'prefab':pf.relative_to(ROOT).as_posix(),'bounds':bb,'texturePixels':list(im.size),'opaquePixels':int(np.count_nonzero(np.array(im)[:,:,3])),'vertices':26,'segments':12,'border':8})
 for folder in [OUT,ROOT/'Runtime/Shaders']+list(OUT.iterdir()):
  if folder.is_dir()and not Path(str(folder)+'.meta').exists():Path(str(folder)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(folder)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
 (REPORT/'banner-samples.json').write_text(json.dumps(samples,indent=2)+'\n')
 sheet=Image.new('RGBA',(900,420),(35,42,52,255));draw=ImageDraw.Draw(sheet)
 for i,s in enumerate(samples):
  im=decode(Image.open(OUT/s['name']/'Flag.png').convert('RGBA'));im.thumbnail((260,150));x=(i%3)*300+15;y=(i//3)*210+30;sheet.alpha_composite(im,(x,y));draw.text((x,y+155),s['name'],fill='white')
 sheet.convert('RGB').save(REPORT/'banner-shapes.png');print(json.dumps(samples,indent=2))
if __name__=='__main__':main()
