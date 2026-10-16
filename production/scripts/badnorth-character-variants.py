"""Generate new v3 visual examples and source-rule fixtures; never rewrite old works."""
from pathlib import Path
import re,json,hashlib,importlib.util,argparse
import numpy as np
from PIL import Image
spec=importlib.util.spec_from_file_location('builder',Path(__file__).with_name('badnorth-character-repaired.py'));b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)
R=b.ROOT;O=Path('D:/Nb/production/reports/badnorth-variants-20261016')
parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--generate',action='store_true',help='Write the four new example prefabs, fixtures and Preview entries');parser.add_argument('--overwrite',action='store_true',help='Explicitly replace existing generated examples; destroys their manual prefab/recipe edits and attached banner integration')
args=parser.parse_args()
if not args.generate:print('Dry run: no files written. Use badnorth-verify-variants.py for validation. --generate creates four new examples; existing folders require explicit --overwrite.');raise SystemExit(0)
names=['Variants_Soldier_Standard','Variants_Hero_Standard','Variants_Hero_Standard_Giant','Variants_Berserker_Shield10']
existing=[n for n in names if (R/'GeneratedHeroes'/n).exists()]
if existing and not args.overwrite:raise SystemExit('Existing works preserved; generation refused: '+', '.join(existing))
O.mkdir(exist_ok=True)
index={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:Path(str(p)[:-5]) for p in R.rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(),re.M)}
def guid(p):return hashlib.md5(('BadNorthPC:Variants20261016:'+p.relative_to(R).as_posix()).encode()).hexdigest()
def meta(p,kind='DefaultImporter',fileid=0):
 extra=f'  mainObjectFileID: {fileid}\n' if fileid else ''
 Path(str(p)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {guid(p)}\n'+('folderAsset: yes\n' if p.is_dir() else '')+kind+':\n  externalObjects: {}\n'+extra+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
def native(unit):
 mat=(R/f'Characters/{unit}/Prefabs/{unit}_Body.mat').read_text();tg=re.search(r'_PartTex:\n\s+m_Texture:.*guid: (\w+)',mat)[1];ox,oy=[round(float(x)) for x in re.search(r'_PartOffset: \{r: ([^,]+), g: ([^,]+)',mat).groups()];a=np.asarray(Image.open(index[tg]).convert('RGBA'),dtype=float)[::-1]/255;return a[oy:oy+128,ox:ox+128].copy(),mat
def create(name,identity=0,mode=1,berserker=False):
 unit='Viking_Berserker' if berserker else 'English_Standard';folder=R/'GeneratedHeroes'/name;folder.mkdir(exist_ok=True);meta(folder);text=(R/f'Characters/{unit}/Prefabs/{unit}.prefab').read_text();text=text.replace('m_Name: '+unit,'m_Name: '+name+'_Animated')
 scale=1 if berserker else 1.255 if mode==2 else 1.12;old=1.12;count=0
 recipe=dict(version=3,name=name,unitIndex=10 if berserker else 4,helmet=0 if berserker else 1,identity=identity,squadLevel=3,scaleMode=0 if berserker else mode,level=2,equipment=8 if berserker else 0,crown=False,bannerIndex=0,bannerMotif=0,bannerExtraTip=True,bannerFlipPattern=False,bannerWidth=1,bannerHeight=1,bannerColor=dict(r=.25,g=.5,b=.75,a=1),bodyTint=dict(r=1,g=1,b=1,a=1),equipmentTint=dict(r=1,g=1,b=1,a=1),steel=dict(r=.75,g=.75,b=.75,a=1),gold=dict(r=.9,g=.8,b=.5,a=1),gilded=dict(r=1,g=.94,b=.57,a=1))
 if not berserker:
  array,mat=native(unit);png,parts=b.bake('Pointy',2,array,False,bool(identity));count=len(parts);png.save(folder/'Parts.png');tm=(R/'GeneratedHeroes/PC_Hero_Example/Parts.png.meta').read_text();Path(str(folder/'Parts.png')+'.meta').write_text(re.sub(r'^guid: \w+','guid: '+guid(folder/'Parts.png'),tm,flags=re.M))
  mdir=folder/'Materials';mdir.mkdir(exist_ok=True);meta(mdir);dest=mdir/(name+'_Body.mat');mat=re.sub(r'm_Name: .*','m_Name: '+name+'_Body',mat);mat=re.sub(r'(_PartTex:\n\s+m_Texture:) .*',r'\1 {fileID: 2800000, guid: '+guid(folder/'Parts.png')+', type: 3}',mat);mat=re.sub(r'_PartOffset: .*','_PartOffset: {r: 0, g: 0, b: 0, a: 0}',mat);dest.write_text(mat);meta(dest,'NativeFormatImporter',2100000)
  original=re.search(r'^guid: (\w+)',(R/f'Characters/{unit}/Prefabs/{unit}_Body.mat.meta').read_text(),re.M)[1];text=text.replace(original,guid(dest))
 if berserker:
  mesh=R/'Shared/Models/Weapons_VikingShield_10.asset';g=re.search(r'^guid: (\w+)',Path(str(mesh)+'.meta').read_text(),re.M)[1];text=re.sub(r'(m_Mesh: \{fileID: 4300000, guid: )\w+',r'\g<1>'+g,text)
 dest=folder/(name+'_Animated.prefab');dest.write_text(text);ds=b.legacy.docs(dest)
 for _,(kind,s) in ds.items():
  if kind!=4:continue
  n=b.legacy.field(ds[b.legacy.ref(s,'m_GameObject')][1],'m_Name');new=s
  if b.legacy.ref(s,'m_Father')==0:
   new=re.sub(r'm_LocalPosition: .*','m_LocalPosition: {x: 0, y: 0, z: 0}',new);new=re.sub(r'm_LocalRotation: .*','m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}',new);new=re.sub(r'm_LocalScale: .*',f'm_LocalScale: {{x: {scale}, y: {scale}, z: {scale}}}',new)
  if n=='BounceAnim':new=re.sub(r'm_LocalPosition: .*','m_LocalPosition: {x: 0, y: 0.2, z: 0}',new)
  if n=='Billboard' and mode==2:
   sc=b.legacy.vec(b.legacy.field(s,'m_LocalScale'));new=re.sub(r'm_LocalScale: .*','m_LocalScale: {'+', '.join(f'{k}: {v*old/scale:.9g}' for k,v in sc.items())+'}',new)
  text=text.replace(s,new)
 clip=(R/f'Characters/{unit}/Animations/Swordsman_Idle.anim').read_text();first=re.search(r'value: (\{fileID: 21300000, guid: \w+, type: 3\})',clip)[1]
 for _,(kind,s) in ds.items():
  if kind==212 and b.legacy.field(ds[b.legacy.ref(s,'m_GameObject')][1],'m_Name')=='BodySprite':text=text.replace(s,re.sub(r'm_Sprite: .*','m_Sprite: '+first,s))
 dest.write_text(text);meta(dest,'PrefabImporter');(folder/'Recipe.json').write_text(json.dumps(recipe,indent=2));meta(folder/'Recipe.json','TextScriptImporter')
 return dict(name=name,prefab=str(dest.relative_to(R)),guid=guid(dest),scale=scale,flagCompensation=old/scale if mode==2 else 1,visibleParts=count,recipe=recipe)
rows=[create('Variants_Soldier_Standard'),create('Variants_Hero_Standard',1),create('Variants_Hero_Standard_Giant',1,2),create('Variants_Berserker_Shield10',berserker=True)]
array,_=native('English_Standard');fixtures=[]
for identity in [0,1]:
 for helmet in ['Pointy','Kettle','Square','Beanie','Round']:
  for level in range(3):
   im,parts=b.bake(helmet,level,array,False,bool(identity));p=O/('cpu-hero' if identity else 'cpu-minion');p.mkdir(exist_ok=True);im.save(p/f'{helmet}_{level}.png');fixtures.append(dict(identity=identity,helmet=helmet,armorIndex=level,parts=len(parts),rgbaSha256=hashlib.sha256(im.tobytes()).hexdigest()))
scene=R/'BadNorthPreview.unity';text=scene.read_text();start=text.index('  prefabs:\n');end=text.index('--- !u!',start);block=text[start:end]
for row in rows:
 if 'guid: '+row['guid'] not in block:block+='  - {fileID: 1709254077376921, guid: '+row['guid']+', type: 3}\n'
text=text[:start]+block+text[end:];scene.write_text(text)
(O/'variant-examples.json').write_text(json.dumps(dict(examples=rows,fixtures=fixtures),indent=2));print(json.dumps(rows,indent=2))

