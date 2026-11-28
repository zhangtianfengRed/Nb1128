"""Create independent native-tool works; never rewrites original character sources.

Authored Base prefabs hold native topology, controller, edited material lookups
and any extra parts. Recipe version4 points back to those exact editable bases.
"""
from pathlib import Path
import json,re,uuid,importlib.util,hashlib,argparse,struct,shutil
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[2]
def module(name,file):
 s=importlib.util.spec_from_file_location(name,ROOT/'production/scripts'/file);m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
W=module('nonenglish_wave','badnorth-curated-wave1.py');A=W.A
OUT=ROOT/'production/reports/nonenglish-assembled-roster-20261019'
ROWS=[(1001,'Sword','Viking_Sword',5,[.32,.38,.37]),(1002,'Spear','Viking_SwordShield',6,[.31,.40,.42]),(1003,'Archer','Viking_Archer',7,[.32,.40,.34]),(1006,'Mage','Priest',14,[.29,.35,.44]),(1011,'Athena','Viking_SwordShield',6,[.42,.46,.45]),(1012,'GuanYu','Viking_Twohanded',12,[.28,.37,.31]),(1013,'Caesar','Viking_SwordShield',6,[.43,.27,.28]),(1014,'Robin','Viking_Archer',7,[.29,.39,.28]),(1016,'Jiaxu','Priest',14,[.36,.30,.40]),(1017,'Infantry','Viking_Sword',5,[.38,.35,.29]),(1019,'Halberd','Viking_Twohanded',12,[.34,.39,.39]),(1023,'Crossbow','Viking_TankArcher',8,[.37,.34,.29])]
ROWS += [(1007,'IronGuard','Viking_SwordShield',6,[.36,.40,.42]),(1008,'StoneThrower','Viking_TankArcher',8,[.44,.39,.28]),(1025,'TigerWarrior','Viking_Berserker',10,[.44,.29,.22]),(1026,'QinGuard','Viking_Tank',11,[.31,.34,.31])]
ROWS=[r if r[0]!=1023 else (r[0],r[1],r[2],r[3],[.30,.39,.44])for r in ROWS]
ROWS.sort()
INDEX=W.M.INDEX
def guid(p):return uuid.uuid5(uuid.NAMESPACE_URL,'NonEnglishNativeRoster20261019/'+p.relative_to(A).as_posix()).hex
W.guid=guid
def recolor_pixels(pixels,main,native=False):
 result=pixels.copy();rgb=pixels[:,:,:3];lum=rgb@np.array([.299,.587,.114]);mask=(rgb[:,:,2]>rgb[:,:,0]*1.08)&(rgb[:,:,1]>rgb[:,:,0]*1.04)&(pixels[:,:,3]>.5)
 c=np.array(main);result[mask,:3]=np.clip(c[None,:]*np.clip(lum[mask,None]/.40,.4,1.7),0,.84)
 if native:
  cloth=(rgb.max(axis=2)<.34)&(rgb.max(axis=2)>.085)&(pixels[:,:,3]>.5);result[cloth,:3]=np.clip(c[None,:]*(lum[cloth,None]/.27),0,.62);mask|=cloth
 assert np.array_equal(result[:,:,3],pixels[:,:,3]);return result,int(np.any(np.abs(result[:,:,:3]-pixels[:,:,:3])>1e-10,axis=2).sum())
def own_materials(ds,out,unit,main):
 text=W.serialize(ds);changed=[]
 mg=set(re.findall(r'fileID: 2100000, guid: (\w+)',text))
 for g in sorted(mg):
  mp=INDEX[g];s=mp.read_text();isbody='ColoredCharacter' in INDEX[re.search(r'm_Shader:.*guid: (\w+)',s)[1]].name
  if not isbody:continue
  pixels=W.M.image(W.M.texpath(s,'_PartTex'));offset=W.M.vector(s,'_PartOffset',[0,0,0,0]);tile=W.M.vector(s,'_PartTexTiling',[128,128,1,1]);x,y=map(int,offset[:2]);width,height=map(int,tile[:2]);pixels=pixels[y:y+height,x:x+width].copy();colored,n=recolor_pixels(pixels,main,True);tp=out/'Palette'/f'{mp.stem}Lookup.asset';W.texture(tp,colored);s=re.sub(r'_PartOffset: \{[^}]+\}','_PartOffset: {r: 0, g: 0, b: 0, a: 0}',s)
  s=re.sub(r'(_PartTex:\n\s+m_Texture:) .*',r'\1 {fileID: 2800000, guid: '+guid(tp)+', type: 2}',s);p=out/'Palette'/(mp.stem+'.mat');p.write_text(W.setv(s,'m_Name',out.name+'_Body'));W.meta(p,'NativeFormatImporter',2100000);text=text.replace(g,guid(p));changed.append(dict(material=mp.relative_to(A).as_posix(),changedRGBPixels=n,alphaExact=True))
 if unit=='Priest':
  original=A/'Characters/Priest/Texture2D/PriestParts.png';pixels=W.M.image(original);colored,n=recolor_pixels(pixels,main)
  if '1016_'in out.name:
   rgb=pixels[:,:,:3];lum=rgb@np.array([.299,.587,.114]);darkhair=(rgb[:,:,0]>rgb[:,:,1]*1.35)&(rgb[:,:,1]<.60)&(pixels[:,:,3]>.5);darkhair[:,350:]=False;darkhair[:,:25]=False;darkhair[:586]=False;darkhair[864:]=False;colored[darkhair,:3]=np.array([.23,.22,.24])[None,:]*np.clip(lum[darkhair,None]/.35,.55,1.3);n=int(np.any(np.abs(colored[:,:,:3]-pixels[:,:,:3])>1e-10,axis=2).sum())
  p=out/'Palette/PriestParts.png';Image.fromarray(np.rint(colored[::-1]*255).astype('uint8')).save(p);mt=Path(str(original)+'.meta').read_text();og=re.search(r'^guid: (\w+)',mt,re.M)[1];Path(str(p)+'.meta').write_text(re.sub(r'^guid: \w+','guid: '+guid(p),mt,flags=re.M));text=text.replace(og,guid(p));changed.append(dict(material='PriestParts',changedRGBPixels=n,alphaExact=True))
 return W.docs(text),changed
def shield_art(ds,out,rid):
 filename='red-iron-shield.png'if rid in (1007,1013) else 'bronze-teal-shield.png';source=OUT/'art-inputs'/filename
 if rid not in (1002,1007,1011,1013)or not source.exists():return ds,[]
 pp=W.paths(ds);tr=pp['BounceAnim/ShieldAimer/ShieldAnim/Shield'];go=W.ref(ds[tr][1],'m_GameObject');mi=next(i for i,(k,s)in ds.items()if k==33 and W.ref(s,'m_GameObject')==go);ri=next(i for i,(k,s)in ds.items()if k==23 and W.ref(s,'m_GameObject')==go);oldmesh=INDEX[re.search(r'm_Mesh:.*guid: (\w+)',ds[mi][1])[1]];oldmat=INDEX[re.search(r'fileID: 2100000, guid: (\w+)',ds[ri][1])[1]]
 png=out/'Equipment'/filename;shutil.copyfile(source,png);template=(A/'GeneratedHeroes/Variants_Hero_Standard/Parts.png.meta').read_text();Path(str(png)+'.meta').write_text(re.sub(r'^guid: \w+','guid: '+guid(png),template,flags=re.M))
 ms=oldmesh.read_text();raw=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',ms)[1]),dtype='<f4').reshape(-1,12).copy();xy=raw[:,:2];lo=xy.min(0);span=xy.max(0)-lo;img=Image.open(source).convert('RGBA');bounds=img.getchannel('A').getbbox();x0,y0,x1,y1=bounds;u0,v0=x0/img.width,1-y1/img.height;su,sv=(x1-x0)/img.width,(y1-y0)/img.height;raw[:,10:12]=(xy-lo)/span*[su,sv]+[u0,v0];mp=out/'Equipment/ShieldMesh.asset';ms=re.sub(r'_typelessdata: \w+','_typelessdata: '+raw.astype('<f4').tobytes().hex(),ms);mp.write_text(W.setv(ms,'m_Name',out.name+'_Shield'));W.meta(mp,'NativeFormatImporter',4300000)
 mt=oldmat.read_text();mt=re.sub(r'(_MainTex:\n\s+m_Texture:) .*',r'\1 {fileID: 2800000, guid: '+guid(png)+', type: 3}',mt);mt=re.sub(r'_Tint: \{[^}]+\}','_Tint: {r: 1, g: 1, b: 1, a: 1}',mt);mat=out/'Equipment/Shield.mat';mat.write_text(W.setv(mt,'m_Name',out.name+'_Shield'));W.meta(mat,'NativeFormatImporter',2100000)
 k,s=ds[mi];ds[mi]=(k,re.sub(r'(m_Mesh:.*guid: )\w+',r'\g<1>'+guid(mp),s));k,s=ds[ri];ds[ri]=(k,re.sub(r'(fileID: 2100000, guid: )\w+',r'\g<1>'+guid(mat),s))
 return ds,[dict(slot='BounceAnim/ShieldAimer/ShieldAnim/Shield',image=png.relative_to(ROOT).as_posix(),sourceImageSha256=hashlib.sha256(source.read_bytes()).hexdigest(),geometry='native shield vertices/indices/TRS unchanged; owned planar UV')]
def staff_art(ds,out,rid):
 source=OUT/'art-inputs/blue-crystal-focus.png'
 if rid!=1006 or not source.exists():return ds,[]
 old=Image.open(OUT/'art-inputs/priest-original-staff-crop.png').convert('RGBA');new=Image.open(source).convert('RGBA');ob=old.getchannel('A').point(lambda a:255 if a>=16 else 0).getbbox();nb=new.getchannel('A').point(lambda a:255 if a>=16 else 0).getbbox();ratio=(nb[3]-nb[1])/(ob[3]-ob[1]);ppu=1024*ratio;oldgrip=.43*old.height;newgrip=(new.height-nb[3])+(oldgrip-(old.height-ob[3]))*ratio;griprow=int(new.height-newgrip);alpha=np.asarray(new)[:,:,3];ys=slice(max(0,griprow-25),min(new.height,griprow+25));xs=np.where(alpha[ys]>=128)[1];px=float(np.median(xs))/new.width;py=newgrip/new.height
 png=out/'Equipment/BlueCrystalStaff.png';shutil.copyfile(source,png);meta=(A/'Shared/RebuiltSprites/Spear_0.png.meta').read_text();meta=re.sub(r'^guid: \w+','guid: '+guid(png),meta,flags=re.M);meta=re.sub(r'spriteID: \w+','spriteID: '+guid(png),meta);meta=re.sub(r'spritePixelsToUnits: [\d.eE+-]+',f'spritePixelsToUnits: {ppu:.12g}',meta);meta=re.sub(r'spritePivot: \{[^}]+\}',f'spritePivot: {{x: {px:.12g}, y: {py:.12g}}}',meta);meta=re.sub(r'maxTextureSize: 2048','maxTextureSize: 4096',meta);Path(str(png)+'.meta').write_text(meta)
 pp=W.paths(ds);path='Rig/BodyFeel/Body/ShoulderSocketRight/ShoulderRight/HandGrip/Staff/StaffVisual';go=W.ref(ds[pp[path]][1],'m_GameObject');ri=next(i for i,(k,s)in ds.items()if k==212 and W.ref(s,'m_GameObject')==go);k,s=ds[ri];s=W.setv(s,'m_Sprite',f'{{fileID: 21300000, guid: {guid(png)}, type: 3}}');ds[ri]=(k,s)
 return ds,[dict(slot=path,image=png.relative_to(ROOT).as_posix(),sourceImageSha256=hashlib.sha256(source.read_bytes()).hexdigest(),spritePivot=[px,py],pixelsPerUnit=ppu,oldOpaqueLength=ob[3]-ob[1],newOpaqueLength=nb[3]-nb[1],geometry='native StaffVisual TRS, HandGrip, seven animation curves unchanged; uniform opaque-length registration')]
def create(row):
 rid,label,unit,ui,main=row;name=f'NonEnglish_{rid}_{label}';out=A/'GeneratedHeroes'/name
 W.folder(out);W.folder(out/'Source');W.folder(out/'Palette');W.folder(out/'Equipment')
 src=A/f'Characters/{unit}/Prefabs/{unit}.prefab';ds=W.docs(src.read_text());rt,go=W.marker(ds);ds[go]=(1,W.setv(ds[go][1],'m_Name','Base'));ds[rt]=(4,W.setv(W.setv(ds[rt][1],'m_LocalPosition','{x: 0, y: 0, z: 0}'),'m_LocalRotation','{x: 0, y: 0, z: 0, w: 1}'));ds,changes=own_materials(ds,out,unit,main)
 ds,parts=shield_art(ds,out,rid);ds,staff=staff_art(ds,out,rid);parts+=staff
 base=out/'Source/Base.prefab';base.write_text(W.serialize(ds));W.meta(base,'PrefabImporter');pf=out/(name+'_Animated.prefab');pf.write_text(W.serialize(ds).replace('m_Name: Base\n','m_Name: '+name+'_Animated\n'));W.meta(pf,'PrefabImporter')
 recipe=json.loads((A/'GeneratedHeroes/Variants_Hero_Standard/Recipe.json').read_text());recipe.update(version=4,name=name,unitIndex=ui,helmet=0,equipment=0,identity=0,scaleMode=0,crown=False,bannerIndex=0,palette=[],textureOverrides=[],authoredSource=base.relative_to(ROOT/'Client').as_posix());rp=out/'Recipe.json';rp.write_text(json.dumps(recipe,indent=2,ensure_ascii=False));W.meta(rp,'TextScriptImporter')
 char=next(s for k,s in ds.values()if k==114 and '  actions:'in s);actions=re.search(r'  actions:\n(.*?)(?=  actionLayers:)',char,re.S)[1];controller=re.search(r'm_Controller: \{fileID: 9100000, guid: (\w+)',pf.read_text())[1]
 return dict(id=rid,name=name,nativeUnit=unit,unitIndex=ui,prefab=pf.relative_to(A).as_posix(),assetPath=pf.relative_to(ROOT/'Client').as_posix(),source=base.relative_to(ROOT/'Client').as_posix(),rootFileID=go,guid=guid(pf),controller=INDEX[controller].relative_to(A).as_posix(),actions=re.findall(r'^  - (.*)',actions,re.M),paletteChanges=changes,assembledParts=parts,nativeAttackAction=None,authoredRootScale=W.M.vector(ds[rt][1],'m_LocalScale',[1,1,1]).tolist(),sha256=hashlib.sha256(pf.read_bytes()).hexdigest())
def main():
 migrated=[A/f'GeneratedHeroes/{name}/Recipe.json'for name in ['NonEnglish_1006_Mage','NonEnglish_1016_Jiaxu']]
 if any(p.exists()and json.loads(p.read_text()).get('unitIndex')!=14 for p in migrated):
  raise RuntimeError('1006/1016 have moved to native body/bow assemblies. Do not overwrite them with the historical Priest batch. Use production/reports/jiaxu-native-assembly-20261019/build_jiaxu.py and its reviewed source contracts.')
 OUT.mkdir(parents=True,exist_ok=True);rows=[create(r)for r in ROWS]
 catpath=A/'Editor/CuratedSourceCatalog.json';catalog=json.loads(catpath.read_text());old=[s for s in catalog['sources']if '/NonEnglish_'not in s['path']];catalog['sources']=old+[dict(path=r['source'],unit=r['nativeUnit'],label=r['name'],lockedEquipment=True)for r in rows];catpath.write_text(json.dumps(catalog,indent=2,ensure_ascii=False))
 (OUT/'source-contract.json').write_text(json.dumps(rows,indent=2,ensure_ascii=False));print('Created',len(rows),'independent native works; source-contract.json')
if __name__=='__main__':main()
