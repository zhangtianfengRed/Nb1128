"""Create-only five curated visual works. Offline equivalent of assembler rules.
No Unity launch; source assets and existing works are never overwritten.
"""
from pathlib import Path
import json,re,hashlib,uuid,importlib.util,argparse,struct,zlib
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[2]
def module(name,file):
 s=importlib.util.spec_from_file_location(name,ROOT/'production/scripts'/file);m=importlib.util.module_from_spec(s);s.loader.exec_module(m);return m
M=module('palette','badnorth-palette-verify.py');B=module('compose','badnorth-character-repaired.py');I=B.legacy
A=M.ASSETS;O=ROOT/'production/reports/badnorth-curated-wave1-20261016';HEADER='%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
ROWS=[dict(id=1006,name='Mage',unit='Priest',unitIndex=13,helmet=0,main=[.29,.35,.42]),dict(id=1011,name='Athena',unit='English_Spear',unitIndex=3,helmet=1,main=[.59,.61,.59],equipment=3),dict(id=1012,name='GuanYu',unit='English_Spear',unitIndex=3,helmet=2,main=[.31,.37,.30]),dict(id=1013,name='Caesar',unit='English_SwordShield',unitIndex=1,helmet=3,main=[.37,.26,.27],equipment=3),dict(id=1015,name='Charlie',unit='Viking_Tank',unitIndex=11,helmet=0,main=[.30,.29,.28])]
def guid(p):return uuid.uuid5(uuid.NAMESPACE_URL,'BadNorthCuratedWave1/'+p.relative_to(A).as_posix()).hex
def meta(p,kind='DefaultImporter',fid=0):
 s='fileFormatVersion: 2\nguid: '+guid(p)+'\n'+('folderAsset: yes\n'if p.is_dir()else'')+kind+':\n  externalObjects: {}\n'+(f'  mainObjectFileID: {fid}\n'if fid else'')+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n';Path(str(p)+'.meta').write_text(s)
def folder(p):p.mkdir(parents=True,exist_ok=True);meta(p)
def docs(text):return {int(i):(int(k),s)for k,i,s in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',text,re.M|re.S)}
def fld(s,k):return re.search(r'^  '+re.escape(k)+r': (.*)',s,re.M)[1]
def ref(s,k):return int(re.search(r'fileID: (\d+)',fld(s,k))[1])
def setv(s,k,v):return re.sub(r'^  '+re.escape(k)+r': .*$',f'  {k}: {v}',s,flags=re.M)
def serialize(ds):return HEADER+''.join(f'--- !u!{k} &{i}\n{s}'for i,(k,s)in ds.items())
def paths(ds):
 ts={i:s for i,(k,s)in ds.items()if k==4}
 def p(i):return (p(ref(ts[i],'m_Father'))+'/'+fld(ds[ref(ts[i],'m_GameObject')][1],'m_Name')).strip('/')if ref(ts[i],'m_Father')else''
 return {p(i):i for i in ts}
def texture(p,pixels):
 h,w,_=pixels.shape;data=np.asarray(pixels,dtype='<f4').tobytes().hex();template=(A/'GeneratedHeroes/Palette_Demo/PaletteLookup.asset').read_text();template=setv(template,'m_Name',p.stem);template=setv(template,'m_Width',w);template=setv(template,'m_Height',h);template=setv(template,'m_CompleteImageSize',w*h*16);template=setv(template,'image data',w*h*16);template=setv(template,'_typelessdata',data);p.write_text(template);meta(p,'NativeFormatImporter',2800000)
def material(p,color,texturepath):
 shader=M.INDEX[next(g for g,q in M.INDEX.items()if q.name=='Unlit_FlatVoxel.shader')];sg=re.search(r'^guid: (\w+)',Path(str(shader)+'.meta').read_text(),re.M)[1]
 p.write_text(HEADER+f'''--- !u!21 &2100000
Material:
  serializedVersion: 6
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {p.stem}
  m_Shader: {{fileID: 4800000, guid: {sg}, type: 3}}
  m_ShaderKeywords: 
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: 3000
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _MainTex:
        m_Texture: {{fileID: 2800000, guid: {guid(texturepath)}, type: 2}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    m_Floats: []
    m_Colors:
    - _Tint: {{r: {color[0]}, g: {color[1]}, b: {color[2]}, a: 1}}
''');meta(p,'NativeFormatImporter',2100000)
def mesh(p,polygons):
 vertices=[];indices=[]
 for poly in polygons:
  start=len(vertices)
  for x,y in poly:vertices.append((x,y,0,0,0,-1,1,0,0,1,.5,.5))
  remaining=list(range(len(poly)));area=sum(poly[i][0]*poly[(i+1)%len(poly)][1]-poly[(i+1)%len(poly)][0]*poly[i][1]for i in range(len(poly)));sign=1 if area>0 else -1
  def cross(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
  while len(remaining)>3:
   for j,cur in enumerate(remaining):
    prev=remaining[j-1];nxt=remaining[(j+1)%len(remaining)];a,b,c=poly[prev],poly[cur],poly[nxt]
    if cross(a,b,c)*sign<=1e-12:continue
    if any(all(v*sign>=-1e-12 for v in (cross(a,b,poly[k]),cross(b,c,poly[k]),cross(c,a,poly[k])))for k in remaining if k not in(prev,cur,nxt)):continue
    indices.extend([start+prev,start+cur,start+nxt]);remaining.pop(j);break
   else:raise ValueError('Invalid authored polygon: no ear')
  indices.extend(start+i for i in remaining)
 template=(A/'Shared/Models/Archer_Bow_Short_1.asset').read_text();template=setv(template,'m_Name',p.stem);template=re.sub(r'indexCount: \d+',f'indexCount: {len(indices)}',template);template=re.sub(r'vertexCount: \d+',f'vertexCount: {len(vertices)}',template);template=re.sub(r'm_VertexCount: \d+',f'm_VertexCount: {len(vertices)}',template);template=setv(template,'m_IndexBuffer',struct.pack('<'+'H'*len(indices),*indices).hex());data=struct.pack('<'+'f'*(len(vertices)*12),*(v for row in vertices for v in row));template=re.sub(r'm_DataSize: \d+',f'm_DataSize: {len(data)}',template);template=re.sub(r'_typelessdata: \w+', '_typelessdata: '+data.hex(),template)
 pts=np.array(vertices)[:,:3];center=(pts.min(0)+pts.max(0))/2;ext=(pts.max(0)-pts.min(0))/2;v=lambda x:'{'+', '.join(f'{k}: {n:.9g}'for k,n in zip('xyz',x))+'}'
 template=re.sub(r'm_Center: \{[^}]+\}','m_Center: '+v(center),template);template=re.sub(r'm_Extent: \{[^}]+\}','m_Extent: '+v(ext),template);p.write_text(template);meta(p,'NativeFormatImporter',4300000)
def addpiece(ds,parent,name,mp,mat,order=3):
 base=80000000+len(ds)*10;go,tr,mf,mr=base,base+1,base+2,base+3
 ds[go]=(1,f'''GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {tr}}}
  - component: {{fileID: {mf}}}
  - component: {{fileID: {mr}}}
  m_Layer: 0
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
''')
 ds[tr]=(4,f'''Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: -0.001}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_Children: []
  m_Father: {{fileID: {parent}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
''')
 ds[mf]=(33,f'''MeshFilter:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Mesh: {{fileID: 4300000, guid: {guid(mp)}, type: 2}}
''')
 template=next(s for k,s in docs((A/'Characters/English_Archer/Prefabs/English_Archer.prefab').read_text()).values()if k==23);template=setv(template,'m_GameObject',f'{{fileID: {go}}}');template=re.sub(r'(m_Materials:\n\s+- \{fileID: 2100000, guid: )\w+',r'\g<1>'+guid(mat),template);template=setv(template,'m_SortingOrder',order);ds[mr]=(23,template)
 k,s=ds[parent];s=re.sub(r'  m_Children:.*?\n(?=  m_Father:)',lambda m:('  m_Children:\n'if '[]'in m[0]else m[0])+f'  - {{fileID: {tr}}}\n',s,flags=re.S);ds[parent]=(k,s)
def marker(ds):
 rt=next(i for i,(k,s)in ds.items()if k==4 and ref(s,'m_Father')==0);go=ref(ds[rt][1],'m_GameObject');i=89950000;k,s=ds[go];ds[go]=(k,s.replace('  m_Layer:',f'  - component: {{fileID: {i}}}\n  m_Layer:'))
 ds[i]=(114,f'''MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 89950adbb46f5e709d2046c12f0dcaa8, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
  teamTintStrength: 0.12
''')
 return rt,go
def identity(pixels,offset,tiling):
 raw=np.rint(pixels*255).astype('uint8').tobytes();digest='-'.join(f'{b:02X}'for b in hashlib.sha256(raw).digest());s=f'|{pixels.shape[1]}x{pixels.shape[0]}|_PartTex'+''.join('|'+format(float(v),'.9g')for v in list(offset)+list(tiling)+[1,1,1])+'|'+digest;return hashlib.sha256(s.encode()).hexdigest().upper()[:20]
def recipe(row,name):
 r=json.loads((A/'GeneratedHeroes/Variants_Hero_Standard/Recipe.json').read_text());r.update(version=4,name=name,unitIndex=row['unitIndex'],helmet=row['helmet'],identity=int(row['helmet']>0),scaleMode=1 if row['helmet'] else 0,equipment=row.get('equipment',0),palette=[],authoredSource=f'Assets/BadNorthReusable/GeneratedHeroes/{name}/Source/Base.prefab');r.pop('bannerInvertMotif',None);return r
def create(row):
 name=f"Curated_{row['id']}_{row['name']}";out=A/'GeneratedHeroes'/name;folder(out);folder(out/'Source');folder(out/'Palette');folder(out/'Equipment');r=recipe(row,name)
 ds=docs((A/f"Characters/{row['unit']}/Prefabs/{row['unit']}.prefab").read_text());rt,go=marker(ds);ds[go]=(1,setv(ds[go][1],'m_Name','Base'));ds[rt]=(4,setv(setv(ds[rt][1],'m_LocalPosition','{x: 0, y: 0, z: 0}'),'m_LocalRotation','{x: 0, y: 0, z: 0, w: 1}'));pp=paths(ds)
 if row['id']in(1006,1012):
  white=out/'Equipment/Neutral.asset';texture(white,np.ones((1,1,4)))
  if row['id']==1012:
   parent=pp['BounceAnim/SpearAim/SpearAnim/Spear_0'];pieces=[('Pole',[.29,.25,.20],[[(-.19,-.012),(.66,-.012),(.66,.012),(-.19,.012)]]),('CrescentBlade',[.64,.65,.62],[[ (.53,-.012),(.68,-.065),(.82,-.035),(.88,.035),(.83,.14),(.72,.21),(.75,.10),(.69,.045),(.53,.028)]]),('BronzeCollar',[.47,.41,.28],[[ (.50,-.019),(.56,-.019),(.56,.025),(.50,.025)]])]
  else:
   parent=pp['Rig/BodyFeel/Body/ShoulderSocketRight/ShoulderRight/HandGrip/Staff'];pieces=[('StaffWood',[.27,.28,.30],[[(-.014,-.21),(.014,-.21),(.014,.30),(-.014,.30)]]),('Crystal',[.49,.60,.63],[[(-.065,.31),(0,.43),(.06,.32),(0,.25)]]),('CrystalShade',[.36,.45,.49],[[ (0,.25),(.06,.32),(0,.43)]]),('Socket',[.54,.54,.48],[[(-.025,.25),(.025,.25),(.025,.29),(-.025,.29)]])]
  if row['id']==1012:pieces += [('GripBack',[.28,.33,.27],[[(-.056,-.027),(-.008,-.035),(-.008,.032),(-.056,.029)]]),('GripFront',[.34,.39,.32],[[(-.008,-.035),(.044,-.027),(.044,.028),(-.008,.032)]])]
  for part,color,polys in pieces:
   if part=='CrescentBlade':polys=[[(.53+(x-.53)*.6,y*.6)for x,y in polygon]for polygon in polys]
   mp=out/f'Equipment/{part}.asset';mat=out/f'Equipment/{part}.mat';mesh(mp,polys);material(mat,color,white);addpiece(ds,parent,part,mp,mat,4 if part.startswith('Grip')else 3)
  for i,(k,s)in list(ds.items()):
   if k==212 and ref(s,'m_GameObject')==ref(ds[parent][1],'m_GameObject'):ds[i]=(k,setv(s,'m_Enabled',0))
   if row['id']==1006 and k==212 and fld(ds[ref(s,'m_GameObject')][1],'m_Name')in('StaffVisual','HealSigil'):ds[i]=(k,setv(s,'m_Enabled',0))
   if row['id']==1006 and k==114 and '  actions:'in s:
    s=re.sub(r'^  - (?:Base Layer\.)?Priest_Heal\n','',s,flags=re.M);s=setv(s,'actionLayers','00000000'*6);ds[i]=(k,s)
 if row['id']==1006:
  recolor_mage_atlas(out,ds)
 if row.get('equipment'):
  gear=json.loads((A/'Editor/CharacterEquipmentCatalog.json').read_text())['options'];family='shield'if row['unit']=='English_SwordShield'else row['unit'];choice=[e for e in gear if e['family']==family][r['equipment']-1];target=pp[choice['path']];g=ref(ds[target][1],'m_GameObject');asset=ROOT/'Client'/choice['asset'];ag=re.search(r'^guid: (\w+)',Path(str(asset)+'.meta').read_text(),re.M)[1]
  for i,(k,s)in list(ds.items()):
   if k==(33 if choice['kind']=='mesh' else 212)and ref(s,'m_GameObject')==g:ds[i]=(k,re.sub(r'(m_(?:Mesh|Sprite):.*guid: )\w+',r'\g<1>'+ag,s))
 base=out/'Source/Base.prefab';base.write_text(serialize(ds));meta(base,'PrefabImporter');text=serialize(ds).replace('m_Name: Base\n','m_Name: '+name+'_Animated\n')
 if row['id']!=1006:
  matpath=A/f"Characters/{row['unit']}/Prefabs/{row['unit']}_Body.mat";mat=matpath.read_text();pixels=M.image(M.texpath(mat,'_PartTex'));offset=M.vector(mat,'_PartOffset',[0,0,0,0]);tiling=M.vector(mat,'_PartTexTiling',[128,128,1,1]);
  if row['helmet']:
   x,y=map(int,offset[:2]);native=pixels[y:y+128,x:x+128];im,_=B.bake(['','Pointy','Kettle','Square'][row['helmet']],2,native,False,True);pixels=np.asarray(im,dtype=float)[::-1]/255;offset=np.zeros(4);im.save(out/'Parts.png');tm=(A/'GeneratedHeroes/Variants_Hero_Standard/Parts.png.meta').read_text();Path(str(out/'Parts.png')+'.meta').write_text(re.sub(r'^guid: \w+','guid: '+guid(out/'Parts.png'),tm,flags=re.M));mat=re.sub(r'_PartOffset: .*','_PartOffset: {r: 0, g: 0, b: 0, a: 0}',mat)
  inv=json.loads((M.OUT/'reviewer-body-frame-inventory.json').read_text())['bodies'];entry=next(e for e in inv if e['role']==row['unit']);sprites=[ROOT/p for p in entry['spriteAssets']];active=M.body_coverage(pixels.shape,sprites,offset,tiling);labels,slots=M.partition(pixels,active,np.ones(4));chosen={};largest=max(range(len(slots)),key=lambda i:len(slots[i]['members']))
  for i,s in enumerate(slots):
   c=s['original'];blue=c[2]>c[0]*1.1 and c[1]>c[0]*1.08
   if blue or (row['id']==1015 and i==largest):chosen[i]=np.clip(np.array(row['main'])*(float(c@np.array([.299,.587,.114]))/.40),0,.78)
  ident=identity(pixels,offset,tiling)
  for i,c in chosen.items():
   members=sorted(slots[i]['members']);h=2166136261
   for n in members:h=((h^int(n))*16777619)&0xffffffff
   r['palette'].append(dict(key=entry['bodyPath']+'|0|'+ident+'|'+str(members[0])+'|'+format(h,'08x'),color=dict(zip('rgba',list(map(float,c))+[1]))))
  colored,_=M.apply(pixels,np.ones(4),labels,slots,chosen);tp=out/'Palette/BodyLookup.asset';texture(tp,colored);mat=re.sub(r'(_PartTex:\n\s+m_Texture:) .*',r'\1 {fileID: 2800000, guid: '+guid(tp)+', type: 2}',mat);mat=setv(mat,'m_Name',name+'_Body');mp=out/'Palette/Body.mat';mp.write_text(mat);meta(mp,'NativeFormatImporter',2100000);oldguid=re.search(r'^guid: (\w+)',Path(str(matpath)+'.meta').read_text(),re.M)[1];text=text.replace(oldguid,guid(mp))
  ds=docs(text)
  if row['helmet']:ds[rt]=(4,setv(ds[rt][1],'m_LocalScale','{x: 1.12, y: 1.12, z: 1.12}'))
  text=serialize(ds)
 pf=out/(name+'_Animated.prefab');pf.write_text(text);meta(pf,'PrefabImporter');rp=out/'Recipe.json';rp.write_text(json.dumps(r,ensure_ascii=False,indent=2));meta(rp,'TextScriptImporter')
 return dict(id=row['id'],name=name,family=row['unit'],prefab=pf.relative_to(A).as_posix(),source=base.relative_to(ROOT/'Client').as_posix(),rootFileID=go,guid=guid(pf),paletteChoices=len(r['palette']))
def recolor_mage_atlas(out,ds):
 original=A/'Characters/Priest/Texture2D/PriestParts.png';pixels=M.image(original);rgb=pixels[:,:,:3];lum=rgb@np.array([.299,.587,.114]);result=pixels.copy()
 masks=[((rgb[:,:,2]>rgb[:,:,0]*1.1)&(rgb[:,:,1]>rgb[:,:,0]*1.04),[.30,.34,.41]),((rgb[:,:,0]>rgb[:,:,1]*1.2)&(rgb[:,:,1]<.52),[.34,.29,.25])]
 for mask,color in masks:
  c=np.array(color);neutral=lum/float(c@np.array([.299,.587,.114]));result[mask,:3]=c[None,:]*neutral[mask,None]
 result[:,:,:3]=np.clip(result[:,:,:3],0,1);path=out/'Source/MageParts.png';Image.fromarray(np.rint(result[::-1]*255).astype('uint8')).save(path);mt=Path(str(original)+'.meta').read_text();og=re.search(r'^guid: (\w+)',mt,re.M)[1];Path(str(path)+'.meta').write_text(re.sub(r'^guid: \w+','guid: '+guid(path),mt,flags=re.M))
 for i,(k,s)in list(ds.items()):
  if k==212:ds[i]=(k,s.replace(og,guid(path)))
 assert np.array_equal(np.asarray(Image.open(path))[:,:,3],np.asarray(Image.open(original))[:,:,3])
def mage_motion():
 out=A/'GeneratedHeroes/Curated_1006_Mage';folder(out/'Animations');src=A/'Characters/Priest';controller=(src/'Prefabs/Priest_Preview.controller').read_text();mapping={};staff='Rig/BodyFeel/Body/ShoulderSocketRight/ShoulderRight/HandGrip/Staff'
 for source in (src/'Animations').glob('*.anim'):
  s=source.read_text();floatsection=re.search(r'^  m_FloatCurves:\n(.*?)(?=^  m_PPtrCurves:)',s,re.M|re.S)[1];blocks=re.findall(r'^  - curve:\n.*?(?=^  - curve:|\Z)',floatsection,re.M|re.S);alpha=next(b for b in blocks if '    path: '+staff+'/StaffVisual\n'in b and 'attribute: m_Color.a'in b);added='';bindings=''
  for part in ['StaffWood','Crystal','CrystalShade','Socket']:
   path=staff+'/'+part;added+=alpha.replace('attribute: m_Color.a','attribute: material._Tint.a').replace('path: '+staff+'/StaffVisual','path: '+path).replace('classID: 212','classID: 23');bindings+=f'''    - serializedVersion: 2
      path: {zlib.crc32(path.encode())}
      attribute: {zlib.crc32(b'material._Tint.a')}
      script: {{fileID: 0}}
      typeID: 23
      customType: 0
      isPPtrCurve: 0
      isIntCurve: 0
      isSerializeReferenceCurve: 0
'''
  s=s.replace('  m_PPtrCurves:',added+'  m_PPtrCurves:',1);s=s.replace('    pptrCurveMapping:',bindings+'    pptrCurveMapping:',1)
  # Editor curves mirror the serialized runtime float bindings.
  s=s.replace('  m_EulerEditorCurves:',added+'  m_EulerEditorCurves:',1)
  dest=out/'Animations'/source.name;assert not dest.exists(),'Do not overwrite authored animation';dest.write_text(s);meta(dest,'NativeFormatImporter',7400000);old=re.search(r'^guid: (\w+)',Path(str(source)+'.meta').read_text(),re.M)[1];controller=controller.replace(old,guid(dest));mapping[source.stem]=guid(dest)
 cp=out/'Animations/Mage.controller';cp.write_text(controller);meta(cp,'NativeFormatImporter',9100000);old=re.search(r'^guid: (\w+)',(src/'Prefabs/Priest_Preview.controller.meta').read_text(),re.M)[1]
 for p in [out/'Source/Base.prefab',out/'Curated_1006_Mage_Animated.prefab']:p.write_text(p.read_text().replace(old,guid(cp)))
 (O/'mage-alpha-motion.json').write_text(json.dumps(dict(paths=[staff+'/'+p for p in ['StaffWood','Crystal','CrystalShade','Socket']],clips=mapping,note='Copies original StaffVisual alpha into four new mesh material alpha curves. Idle/Run/Cast restore original alpha; Death follows original fade. Original clips untouched.'),indent=2))
def caesar_shield():
 assert not (A/'GeneratedHeroes/Curated_1013_Caesar/Palette/ShieldLookup.asset').exists(),'Existing shield work protected'
 out=A/'GeneratedHeroes/Curated_1013_Caesar';ds=docs((out/'Source/Base.prefab').read_text());pp=paths(ds);path='BounceAnim/ShieldAimer/ShieldAnim/Shield';go=ref(ds[pp[path]][1],'m_GameObject');mr=next(s for k,s in ds.values()if k==23 and ref(s,'m_GameObject')==go);mf=next(s for k,s in ds.values()if k==33 and ref(s,'m_GameObject')==go);mg=re.search(r'fileID: 2100000, guid: (\w+)',mr)[1];meshguid=re.search(r'm_Mesh:.*guid: (\w+)',mf)[1];mat=M.INDEX[mg].read_text();texpath=M.texpath(mat,'_MainTex');pixels=M.image(texpath);active=np.zeros(pixels.shape[:2],bool);ms=M.INDEX[meshguid].read_text();raw=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',ms)[1]),dtype='<f4').reshape(-1,12);uv=raw[:,10:12]*[pixels.shape[1],pixels.shape[0]];tri=np.frombuffer(bytes.fromhex(fld(ms,'m_IndexBuffer')),dtype='<u2').reshape(-1,3)
 for a,b,c in tri:M.triangle(active,uv[a],uv[b],uv[c])
 labels,slots=M.partition(pixels,active,np.ones(4));chosen={i:np.array([.37,.26,.27])*(s['original']@np.array([.299,.587,.114]))/.32 for i,s in enumerate(slots)if s['original'][2]>s['original'][0]*1.15};assert chosen
 colored,_=M.apply(pixels,np.ones(4),labels,slots,chosen);tp=out/'Palette/ShieldLookup.asset';texture(tp,colored);mat=re.sub(r'(_MainTex:\n\s+m_Texture:) .*',r'\1 {fileID: 2800000, guid: '+guid(tp)+', type: 2}',mat);mp=out/'Palette/Shield.mat';mp.write_text(setv(mat,'m_Name','Curated_Caesar_Shield'));meta(mp,'NativeFormatImporter',2100000);pf=out/'Curated_1013_Caesar_Animated.prefab';text=pf.read_text();text=text.replace(mg,guid(mp));pf.write_text(text)
 tg=re.search(r'^guid: (\w+)',Path(str(texpath)+'.meta').read_text(),re.M)[1];digest='-'.join(f'{b:02X}'for b in hashlib.sha256(np.rint(pixels*255).astype('uint8').tobytes()).digest());it=f'{tg}|{pixels.shape[1]}x{pixels.shape[0]}|_MainTex|0|128|0|0|0|0|0|0|1|1|1|{meshguid}|'+digest;ident=hashlib.sha256(it.encode()).hexdigest().upper()[:20];rp=out/'Recipe.json';r=json.loads(rp.read_text())
 for i,c in chosen.items():
  members=sorted(slots[i]['members']);h=2166136261
  for n in members:h=((h^int(n))*16777619)&0xffffffff
  r['palette'].append(dict(key=path+'|0|'+ident+'|'+str(members[0])+'|'+format(h,'08x'),color=dict(zip('rgba',list(map(float,c))+[1]))))
 rp.write_text(json.dumps(r,ensure_ascii=False,indent=2));(O/'caesar-shield-palette.json').write_text(json.dumps(dict(identityText=it,identity=ident,regions=len(chosen),sourceTexture=str(texpath)),indent=2));return len(chosen)
def main():
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('--write',action='store_true');args=p.parse_args()
 if not args.write:print('Dry run: 5 new works; --write only when all five target folders are absent');return
 targets=[A/'GeneratedHeroes'/f"Curated_{r['id']}_{r['name']}"for r in ROWS];assert not any(p.exists()for p in targets),'Existing works protected'
 O.mkdir(exist_ok=True);rows=[]
 for row in ROWS:rows.append(create(row));print(rows[-1],flush=True)
 mage_motion()
 extra=caesar_shield();next(r for r in rows if r['id']==1013)['paletteChoices']+=extra
 catalog=dict(sources=[dict(path=r['source'],unit='Curated_Mage'if r['id']==1006 else r['family'],label=r['name'],lockedEquipment=r['id']in(1006,1012))for r in rows]);cp=A/'Editor/CuratedSourceCatalog.json';cp.write_text(json.dumps(catalog,ensure_ascii=False,indent=2));meta(cp,'TextScriptImporter');(O/'generated-works.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2))
 scene=A/'BadNorthPreview.unity';s=scene.read_text();start=s.index('  prefabs:\n');end=s.index('--- !u!',start);block=s[start:end]
 for r in rows:block+=f"  - {{fileID: {r['rootFileID']}, guid: {r['guid']}, type: 3}}\n"
 scene.write_text(s[:start]+block+s[end:]);print('Created five independent works and Preview entries')
if __name__=='__main__':main()
