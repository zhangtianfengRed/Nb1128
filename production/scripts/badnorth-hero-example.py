"""Offline default hero composition from exact PC sprites and hierarchy, no Unity.

The source recipe matches the editor default. Outputs use PC source identity maps;
asset finalization waits for the core lane's adapted library prefabs.
"""
from pathlib import Path
import re,json,math,hashlib
import numpy as np
from PIL import Image
RAW=Path('D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets')
ROOT=Path('D:/Nb/Client/Assets/BadNorthReusable')
OUT=ROOT/'GeneratedHeroes/PC_Hero_Example'
REPORT=Path('D:/Nb/production/reports/badnorth-pc-20261015/hero-creator')
CAT=json.loads((ROOT/'Editor/HeroComposerCatalog.json').read_text())
STAGE=json.loads(Path('D:/BadNorth_PC_Extract/portable-sprites/manifest.json').read_text())
SPRITES={(r['guid'],r['fileID']):s for s in STAGE['sprites'] for r in s['rawReferences']}
def docs(path):return {int(i):(int(k),b) for k,i,b in re.findall(r'--- !u!(\d+) &(\d+)\n(.*?)(?=--- !u!|\Z)',path.read_text(),re.S)}
def field(b,k,default=''):
 m=re.search(r'^  '+re.escape(k)+r': (.*)$',b,re.M);return m.group(1).strip("'\"") if m else default
def ref(b,k):return int(re.search(r'fileID: (\d+)',field(b,k)).group(1))
def vec(s):return {k:float(v) for k,v in re.findall(r'([xyzwrgba]): ([-+\d.eE]+)',s)}
def under(a,b):return a==b or a.startswith(b+'/')
COLORS={x['key']:x['value'] for x in CAT['colors']};COLORS.update(Banner=dict(r=.32,g=.47,b=.63,a=1),DimPattern=dict(r=1,g=1,b=1,a=1))
def prepare(index,helmet='Round',level=2,hero=True,crown=False):
 lib=CAT['libraries'][index]; ds=docs(RAW/'GameObject'/(lib['name']+'.prefab'))
 gs={i:b for i,(k,b) in ds.items() if k==1};ts={i:b for i,(k,b) in ds.items() if k==4};root=next(i for i,b in ts.items() if not ref(b,'m_Father'))
 children={i:[int(x) for x in re.findall(r'^  - \{fileID: (\d+)\}',b,re.M)] for i,b in ts.items()};paths={root:''}
 def walk(i):
  for n,c in enumerate(children[i]):paths[c]=(paths[i]+'/'+str(n)).strip('/');walk(c)
 walk(root);by_path={p:i for i,p in paths.items()};gpaths={ref(ts[i],'m_GameObject'):p for i,p in paths.items()};nodes={n['path']:n for n in lib['nodes']}
 active={p:field(gs[ref(ts[i],'m_GameObject')],'m_IsActive')=='1' for p,i in by_path.items()};colors={}
 for n in lib['nodes']:
  p=n['path'];tokens=n['tokens']
  if 'Dead' in tokens or 'Blood' in tokens or 'Maybe' in tokens:active[p]=False
  if 'Alive' in tokens:active[p]=True
  if n['minLevel']>=0:active[p]=(n['maxLevel']!=0 and level>=max(0,n['minLevel']-1) and level<=n['maxLevel']) if hero else n['minLevel']<=level<=n['maxLevel']
  if not hero and 'Hero' in tokens:active[p]=crown
  if crown and 'Maybe' in tokens and '#HasCrown' in tokens:active[p]=True
  if 'Pick' in tokens:
   opts=[x for x in lib['nodes'] if x['group'] and '/'.join(x['path'].split('/')[:-1])==p]
   for j,x in enumerate(opts):active[x['path']]=j==0
  if n['color']:
   for q in n['colorTargets']:colors[q]=COLORS[n['color']]
 parents={p:('/'.join(p.split('/')[:-1]) if p else None) for p in by_path}
 local={}
 for p,i in by_path.items():
  b=ts[i];pos=vec(field(b,'m_LocalPosition'));sc=vec(field(b,'m_LocalScale'));q=vec(field(b,'m_LocalRotation'));a=2*math.atan2(q['z'],q['w']);co,si=math.cos(a),math.sin(a)
  local[p]=(np.array([[co*sc['x'],-si*sc['y'],pos['x']],[si*sc['x'],co*sc['y'],pos['y']],[0,0,1]]),pos['z'],sc['z'])
 if index==0:
  selected=next(n['path'] for n in lib['nodes'] if n['name']=='Base #Helmut')
  for p in by_path:
   if p and '/' not in p:active[p]=p==selected
  m,z,sz=local[selected];m=m.copy();m[:2,2]=0;local[selected]=(m,0,sz)
 else:
  body=next(n['path'] for n in lib['nodes'] if 'Body' in n['tokens']);old=next(n['path'] for n in lib['nodes'] if 'Helmet' in n['tokens'] and '#Pointy' in n['tokens']);new=next(n['path'] for n in lib['nodes'] if 'Helmet' in n['tokens'] and '#'+helmet in n['tokens'])
  for p in by_path:
   if p and '/' not in p:active[p]=p==body
  m,z,sz=local[body];m=m.copy();m[:2,2]=0;local[body]=(m,0,sz)
  if new!=old:parents[new]=parents[old];local[new]=local[old];active[old]=False;active[new]=True
 def world(p):
  m,z,sz=local[p];parent=parents[p]
  if parent is None:return m,z,sz,active[p]
  pm,pz,psz,on=world(parent);return pm@m,pz+psz*z,psz*sz,on and active[p]
 rendered=[]
 for sid,(k,b) in ds.items():
  if k!=212:continue
  p=gpaths[ref(b,'m_GameObject')];m,z,sz,on=world(p)
  if not on or field(b,'m_Enabled')!='1':continue
  sr=field(b,'m_Sprite');match=re.search(r'fileID: (\d+), guid: (\w+)',sr)
  if not match:continue
  sp=SPRITES[(match[2],int(match[1]))];color=colors.get(p,vec(field(b,'m_Color')))
  rendered.append(dict(path=p,matrix=m,z=z,sprite=sp,color=color,sourceRenderer=sid))
 return rendered,active,colors,by_path,ds
def compose(rendered,rect,size):
 w,h=size;x,y,rw,rh=rect;output=np.zeros((h,w,4),dtype=np.float64)
 for row in sorted(rendered,key=lambda r:r['z'],reverse=True):
  sp=row['sprite'];source=Image.open(sp['png']).convert('RGBA');sw,sh=source.size;ppu=sp['pixelsToUnits'];px,py=sp['pivot']
  # Top-left image coordinates -> sprite local -> world -> target top-left.
  sprite_matrix=np.array([[1/ppu,0,-px*sw/ppu],[0,-1/ppu,(1-py)*sh/ppu],[0,0,1]])
  target=np.array([[w/rw,0,-x*w/rw],[0,-h/rh,(y+rh)*h/rh],[0,0,1]])
  transform=target@row['matrix']@sprite_matrix;inv=np.linalg.inv(transform)
  im=source.transform((w,h),Image.Transform.AFFINE,tuple(inv[:2,:].ravel()),Image.Resampling.BILINEAR)
  rgba=np.asarray(im).astype(np.float64)/255;rgba*=np.array([row['color'][c] for c in 'rgba'])
  a=rgba[:,:,3:4];output[:,:,:3]=rgba[:,:,:3]*a+output[:,:,:3]*(1-a);output[:,:,3:4]=a+output[:,:,3:4]*(1-a)
 a=output[:,:,3:4];output[:,:,:3]=np.divide(output[:,:,:3],a,out=np.zeros_like(output[:,:,:3]),where=a>0)
 return Image.fromarray(np.round(np.clip(output,0,1)*255).astype('uint8'))
def bounds(rendered):
 points=[]
 for r in rendered:
  sp=r['sprite'];w,h=sp['canvas'];px,py=sp['pivot'];ppu=sp['pixelsToUnits']
  for x,y in [(0,0),(w,0),(w,h),(0,h)]:points.append((r['matrix']@np.array([(x-px*w)/ppu,(y-py*h)/ppu,1]))[:2])
 ps=np.array(points);mn=ps.min(0)-.08;mx=ps.max(0)+.08;return [*mn,*(mx-mn)]
def guid(path):return hashlib.md5(('BadNorthPC:HeroExample:'+path.relative_to(ROOT).as_posix()).encode()).hexdigest()
def meta(path,importer='DefaultImporter'):
 if path.suffix=='.prefab':importer='PrefabImporter'
 extra='  mainObjectFileID: 2100000\n' if path.suffix=='.mat' else ''
 Path(str(path)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(path)+'\n'+importer+':\n  externalObjects: {}\n'+extra+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
def finalize():
 rendered,active,colors,by_path,_=prepare(0)
 library=ROOT/'CharacterParts/Heroes2_Spriteshop/Prefabs/Heroes2_Spriteshop.prefab';ds=docs(library)
 selected=next(n['path'] for n in CAT['libraries'][0]['nodes'] if n['name']=='Base #Helmut')
 tids={i for p,i in by_path.items() if under(p,selected)};gids={ref(ds[i][1],'m_GameObject') for i in tids}
 ids=set(tids)|gids
 for g in gids:ids.update(int(i) for i in re.findall(r'component: \{fileID: (\d+)',ds[g][1]))
 paths_by_go={ref(ds[i][1],'m_GameObject'):p for p,i in by_path.items()}
 blocks=[]
 for i,(kind,b) in ds.items():
  if i not in ids:continue
  if kind==1:
   p=paths_by_go[i];b=re.sub(r'  m_IsActive: \d+',f'  m_IsActive: {int(active[p])}',b)
   if p==selected:b=re.sub(r'  m_Name: .*','  m_Name: PC_Hero_Example_Portrait',b)
  if kind==4 and i==by_path[selected]:
   b=re.sub(r'  m_Father: .*','  m_Father: {fileID: 0}',b);b=re.sub(r'  m_RootOrder: .*','  m_RootOrder: 0',b);b=re.sub(r'  m_LocalPosition: .*','  m_LocalPosition: {x: 0, y: 0, z: 0}',b)
  if kind==212:
   p=paths_by_go[ref(b,'m_GameObject')]
   if p in colors:b=re.sub(r'  m_Color: .*','  m_Color: {'+', '.join(f'{k}: {v}' for k,v in colors[p].items())+'}',b)
  blocks.append(f'--- !u!{kind} &{i}\n'+b)
 portrait=OUT/'PC_Hero_Example_Portrait.prefab';portrait.write_text('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join(blocks));meta(portrait)
 (OUT/'Materials').mkdir(exist_ok=True)
 source=ROOT/'Characters/English_SwordShield/Prefabs/English_SwordShield_Body.mat'
 material=OUT/'Materials/PC_Hero_Example_Body.mat';s=source.read_text()
 s=re.sub(r'  m_Name: .*','  m_Name: PC_Hero_Example_Body',s)
 s=re.sub(r'(_PartTex:\n\s+m_Texture:) .*',r'\1 {fileID: 2800000, guid: '+guid(OUT/'Parts.png')+', type: 3}',s)
 if '_PartOffset:' in s:s=re.sub(r'_PartOffset: .*','_PartOffset: {r: 0, g: 0, b: 0, a: 0}',s)
 else:s+='      _PartOffset: {r: 0, g: 0, b: 0, a: 0}\n'
 material.write_text(s);meta(material,'NativeFormatImporter')
 oldguid=re.search(r'guid: (\w+)',Path(str(source)+'.meta').read_text())[1]
 prefab=OUT/'PC_Hero_Example_Animated.prefab';s=(source.parent/'English_SwordShield.prefab').read_text().replace(oldguid,guid(material)).replace('m_Name: English_SwordShield','m_Name: PC_Hero_Example_Animated')
 prefab.write_text(s);meta(prefab)
 # Texture importer keeps the composed 128px lookup uncompressed, with no atlas trimming.
 png=OUT/'Parts.png';Path(str(png)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(png)+'''\nTextureImporter:
  externalObjects: {}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  textureType: 0
  textureShape: 1
  alphaUsage: 1
  alphaIsTransparency: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 100
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
  userData:
  assetBundleName:
  assetBundleVariant:
''')
 meta(OUT/'Recipe.json','TextScriptImporter')
 for folder in [ROOT/'GeneratedHeroes',OUT,OUT/'Materials']:
  Path(str(folder)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(folder)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
 return dict(animated=str(prefab),animatedGuid=guid(prefab),portrait=str(portrait),portraitNodes=len(gids))
def main():
 OUT.mkdir(parents=True,exist_ok=True);REPORT.mkdir(parents=True,exist_ok=True)
 portrait,*_=prepare(0);parts,*_=prepare(1)
 portrait_rect=bounds(portrait);portrait_image=compose(portrait,portrait_rect,(512,512));portrait_image.save(REPORT/'ExamplePortrait.png')
 part_image=compose(parts,[-.32,-.63,.64,1.26],(64,126));padded=Image.new('RGBA',(128,128));padded.paste(part_image,(0,2));padded.save(OUT/'Parts.png')
 recipe=dict(version=1,baseIndex=1,unitIndex=1,level=2,name='PC_Hero_Example',choices=[],colors=[dict(key=k,value=v) for k,v in COLORS.items()])
 (OUT/'Recipe.json').write_text(json.dumps(recipe,ensure_ascii=False,indent=2))
 report=dict(portraitSprites=len(portrait),partSprites=len(parts),portraitRect=portrait_rect,partRect=[-.32,-.63,.64,1.26],partsAlphaBounds=padded.getchannel('A').getbbox(),recipe='PC_Hero_Example/Recipe.json',sourcePolicy='PC sprite rectangle/pivot/PPU and exact transform hierarchy. Linear alpha-over software reference; Unity GPU rasterization is independently unverified.')
 report.update(finalize())
 (REPORT/'offline-example.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
if __name__=='__main__':main()
