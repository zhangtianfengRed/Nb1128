"""New full-character example, CPU pixel-center algorithm shared with creator BakeLookup.
Does not modify MyHero, old portrait outputs, source textures/importers or base prefabs.
"""
import importlib.util,json,re,hashlib
from pathlib import Path
import numpy as np
from PIL import Image
spec=importlib.util.spec_from_file_location('legacy',Path(__file__).with_name('badnorth-hero-example.py'));legacy=importlib.util.module_from_spec(spec);spec.loader.exec_module(legacy)
ROOT=legacy.ROOT;OUT=ROOT/'GeneratedHeroes/MyHero_Repaired';REPORT=Path('D:/Nb/production/reports/badnorth-character-builder-20261016')
TARGET=legacy.docs(ROOT/'CharacterParts/PartTex_Spriteshop/Prefabs/PartTex_Spriteshop.prefab')
SPRITEPATHS={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:Path(str(p)[:-5]) for p in (ROOT/'Shared/RebuiltSprites').glob('*.meta')}
def guid(p):return hashlib.md5(('BadNorthPC:CharacterBuilder:'+p.relative_to(ROOT).as_posix()).encode()).hexdigest()
def meta(p,importer='DefaultImporter'):
 if p.suffix=='.prefab':importer='PrefabImporter'
 extra='  mainObjectFileID: 2100000\n' if p.suffix=='.mat' else ''
 Path(str(p)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {guid(p)}\n{importer}:\n  externalObjects: {{}}\n'+extra+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
def sample(data,x,y):
 x=x-.5;y=y-.5;x0=np.floor(x).astype(int);y0=np.floor(y).astype(int);fx=x-x0;fy=y-y0;h,w,_=data.shape
 def pixel(a,b):
  valid=(a>=0)&(a<w)&(b>=0)&(b<h);return data[np.clip(b,0,h-1),np.clip(a,0,w-1)]*valid[...,None]
 return (pixel(x0,y0)*(1-fx[...,None])+pixel(x0+1,y0)*fx[...,None])*(1-fy[...,None])+(pixel(x0,y0+1)*(1-fx[...,None])+pixel(x0+1,y0+1)*fx[...,None])*fy[...,None]
def bake(helmet,level,native,crown=False,hero=False):
 legacy.COLORS.update(Steel=dict(r=.75,g=.75,b=.75,a=1),Gold=dict(r=.9,g=.8,b=.5,a=1),Guilded=dict(r=1,g=.94,b=.57,a=1))
 rendered,*_=legacy.prepare(1,helmet,level,hero,crown)
 canvas=np.zeros((126,64,4));yy,xx=np.mgrid[:126,:64];points=np.stack([(xx+.5)/100-.32,(yy+.5)/100-.63,np.ones_like(xx)],-1)
 for row in sorted(rendered,key=lambda r:r['z'],reverse=True):
  sp=row['sprite'];target=TARGET[row['sourceRenderer']][1];sg=re.search(r'm_Sprite: .*guid: (\w+)',target)[1];p=SPRITEPATHS[sg]
  data=np.asarray(Image.open(p).convert('RGBA')).astype(float)[::-1]/255;local=points@np.linalg.inv(row['matrix']).T;w,h=sp['canvas'];px,py=sp['pivot'];sx=local[:,:,0]*sp['pixelsToUnits']+px*w;sy=local[:,:,1]*sp['pixelsToUnits']+py*h
  rgba=sample(data,sx,sy)*np.array([row['color'][c] for c in 'rgba']);valid=(sx>=0)&(sy>=0)&(sx<w)&(sy<h);rgba*=valid[...,None]
  alpha=rgba[:,:,3:4];canvas[:,:,:3]=rgba[:,:,:3]*alpha+canvas[:,:,:3]*(1-alpha);canvas[:,:,3:4]=alpha+canvas[:,:,3:4]*(1-alpha)
 canvas[:,:,:3]=np.divide(canvas[:,:,:3],canvas[:,:,3:4],out=np.zeros_like(canvas[:,:,:3]),where=canvas[:,:,3:4]>0)
 result=native.copy();result[:126,:64]=canvas
 return Image.fromarray(np.round(np.clip(result[::-1],0,1)*255).astype('uint8')),rendered
def main():
 OUT.mkdir(parents=True,exist_ok=True);(OUT/'Materials').mkdir(exist_ok=True)
 index={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:Path(str(p)[:-5]) for p in ROOT.rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(),re.M)}
 src=ROOT/'Characters/English_SwordShield/Prefabs/English_SwordShield_Body.mat';mat=src.read_text();tg=re.search(r'_PartTex:\n\s+m_Texture:.*guid: (\w+)',mat)[1];off=re.search(r'_PartOffset: \{r: ([^,]+), g: ([^,]+)',mat);ox,oy=map(lambda x:round(float(x)),off.groups());atlas=np.asarray(Image.open(index[tg]).convert('RGBA')).astype(float)[::-1]/255;native=atlas[oy:oy+128,ox:ox+128].copy();assert native.shape==(128,128,4)
 png,rendered=bake('Beanie',0,native);png.save(OUT/'Parts.png')
 texturemeta=(ROOT/'GeneratedHeroes/PC_Hero_Example/Parts.png.meta').read_text();texturemeta=re.sub(r'guid: \w+','guid: '+guid(OUT/'Parts.png'),texturemeta,count=1);(OUT/'Parts.png.meta').write_text(texturemeta)
 destmat=OUT/'Materials/MyHero_Repaired_Body.mat';mat=re.sub(r'm_Name: .*','m_Name: MyHero_Repaired_Body',mat);mat=re.sub(r'(_PartTex:\n\s+m_Texture:) .*',r'\1 {fileID: 2800000, guid: '+guid(OUT/'Parts.png')+', type: 3}',mat);mat=re.sub(r'_PartOffset: .*','_PartOffset: {r: 0, g: 0, b: 0, a: 0}',mat);destmat.write_text(mat);meta(destmat,'NativeFormatImporter')
 original=(src.parent/'English_SwordShield.prefab').read_text();oldguid=re.search('guid: (\\w+)',Path(str(src)+'.meta').read_text())[1];new=original.replace(oldguid,guid(destmat)).replace('m_Name: English_SwordShield','m_Name: MyHero_Repaired_Animated');prefab=OUT/'MyHero_Repaired_Animated.prefab';prefab.write_text(new);meta(prefab)
 # Editor Instantiate explicitly normalizes root position/rotation before saving.
 ds=legacy.docs(prefab);root=next((i,s) for i,(k,s) in ds.items() if k==4 and legacy.ref(s,'m_Father')==0);normalized=re.sub(r'm_LocalPosition: .*','m_LocalPosition: {x: 0, y: 0, z: 0}',root[1]);normalized=re.sub(r'm_LocalRotation: .*','m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}',normalized);prefab.write_text(prefab.read_text().replace(root[1],normalized))
 # Same default Idle pose sampled by BadNorthCharacter.Play during Editor Save.
 ds=legacy.docs(prefab);text=prefab.read_text();clip=(ROOT/'Characters/English_SwordShield/Animations/Swordsman_Idle.anim').read_text();first=re.search(r'value: (\{fileID: 21300000, guid: \w+, type: 3\})',clip)[1]
 for _,(kind,body) in ds.items():
  if kind==212 and '_Body' not in body:
   go=ds[legacy.ref(body,'m_GameObject')][1]
   if legacy.field(go,'m_Name')=='BodySprite':text=text.replace(body,re.sub(r'm_Sprite: .*','m_Sprite: '+first,body))
  if kind==4 and legacy.field(ds[legacy.ref(body,'m_GameObject')][1],'m_Name')=='BounceAnim':text=text.replace(body,re.sub(r'm_LocalPosition: .*','m_LocalPosition: {x: 0, y: 0.2, z: 0}',body))
 prefab.write_text(text)
 recipe=dict(version=2,unitIndex=1,name='MyHero_Repaired',helmet=4,level=0,equipment=0,crown=False,bodyTint=dict(r=1,g=1,b=1,a=1),equipmentTint=dict(r=1,g=1,b=1,a=1),steel=dict(r=.75,g=.75,b=.75,a=1),gold=dict(r=.9,g=.8,b=.5,a=1),gilded=dict(r=1,g=.94,b=.57,a=1))
 (OUT/'Recipe.json').write_text(json.dumps(recipe,ensure_ascii=False,indent=2));meta(OUT/'Recipe.json','TextScriptImporter')
 for d in [OUT,OUT/'Materials']:
  Path(str(d)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {guid(d)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
 # Deterministic reference fixture for all supported armor / helmet combinations.
 fixture=REPORT/'cpu-reference';fixture.mkdir(exist_ok=True);metrics=[]
 for helmet in ['Pointy','Kettle','Square','Beanie','Round']:
  for level in range(3):
   image,parts=bake(helmet,level,native);image.save(fixture/f'{helmet}_{level}.png');metrics.append(dict(helmet=helmet,level=level,visibleSprites=len(parts),rgbaSha256=hashlib.sha256(image.tobytes()).hexdigest()))
 (REPORT/'repaired-example.json').write_text(json.dumps(dict(prefab=str(prefab),guid=guid(prefab),recipe=recipe,visibleSprites=len(rendered),fixtures=metrics,algorithm='Bottom-left pixel centers, local inverse TRS, pivot+PPU, transparent bilinear sampling, straight RGBA tint, alpha-over, unpremultiply; source lookup outside 64x126 preserved. Matches C# BakeLookup rules.'),ensure_ascii=False,indent=2));print(guid(prefab))
if __name__=='__main__':main()
