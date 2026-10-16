"""Recipe->serialized pixels consistency. Reuses reviewed offline partition model,
independently builds keys and reads outputs; does not execute C# or Unity."""
from pathlib import Path
import importlib.util,json,re,hashlib
import numpy as np
R=Path('D:/Nb');O=Path(__file__).parent;A=R/'Client/Assets/BadNorthReusable'
sp=importlib.util.spec_from_file_location('palette_model',R/'production/scripts/badnorth-palette-verify.py');m=importlib.util.module_from_spec(sp);sp.loader.exec_module(m)
def assetpixels(p):return np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',p.read_text())[1]),dtype='<f4')
def ident(pixels,prop,offset,tiling,textureguid='',meshguid=''):
 raw=np.rint(pixels*255).astype('uint8').tobytes();h='-'.join(f'{b:02X}'for b in hashlib.sha256(raw).digest());s=textureguid+'|'+str(pixels.shape[1])+'x'+str(pixels.shape[0])+'|'+prop
 for x in list(offset)+list(tiling)+[1,1,1]:s+='|'+format(float(x),'.9g')
 if meshguid:s+='|'+meshguid
 return hashlib.sha256((s+'|'+h).encode()).hexdigest().upper()[:20]
def verify(pixels,active,identity,path,choices,output):
 labels,slots=m.partition(pixels,active,np.ones(4));keys={}
 for i,slot in enumerate(slots):
  ns=sorted(slot['members']);h=2166136261
  for n in ns:h=((h^int(n))*16777619)&0xffffffff
  keys[f'{path}|0|{identity}|{ns[0]}|{h:08x}']=i
 selected={};matched=[]
 for c in choices:
  if c['key'].startswith(path+'|'):
   assert c['key']in keys,('unmatched recipe key',c['key']);selected[keys[c['key']]]=np.array([c['color'][k]for k in 'rgb']);matched.append(c['key'])
 expected,_=m.apply(pixels,np.ones(4),labels,slots,selected);actual=assetpixels(output).reshape(expected.shape);err=float(np.max(np.abs(expected-actual)));assert err<2e-6,(output,err);assert np.array_equal(np.float32(pixels[:,:,3]),actual[:,:,3]);return {'choices':len(matched),'maxChannelError':err,'alphaExactFloat32':True}
out=[];inv=json.loads((R/'production/reports/badnorth-palette-20261016/reviewer-body-frame-inventory.json').read_text())['bodies']
for row in json.loads((O/'generated-works.json').read_text()):
 if row['id']==1006:continue
 d=A/'GeneratedHeroes'/row['name'];recipe=json.loads((d/'Recipe.json').read_text());unit=row['family'];mat=(A/f'Characters/{unit}/Prefabs/{unit}_Body.mat').read_text();pixels=m.image(d/'Parts.png')if recipe['helmet'] else m.image(m.texpath(mat,'_PartTex'));offset=np.zeros(4)if recipe['helmet'] else m.vector(mat,'_PartOffset',[0,0,0,0]);tiling=np.array([128,128,1,1])if recipe['helmet']else m.vector(mat,'_PartTexTiling',[128,128,1,1]);body=next(x for x in inv if x['role']==unit);active=m.body_coverage(pixels.shape,[R/p for p in body['spriteAssets']],offset,tiling)
 result=verify(pixels,active,ident(pixels,'_PartTex',offset,tiling),body['bodyPath'],recipe['palette'],d/'Palette/BodyLookup.asset');result['role']=row['id'];out.append(result)
 if row['id']==1013:
  # Actual source still points to the original palette and selected elite mesh.
  ds={i:(int(k),s)for k,i,s in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',(d/'Source/Base.prefab').read_text(),re.M|re.S)};go=next(i for i,(k,s)in ds.items()if k==1 and re.search(r'^  m_Name: Shield$',s,re.M));mf=next(s for k,s in ds.values()if k==33 and 'm_GameObject: {fileID: '+go+'}'in s);mg=re.search(r'm_Mesh:.*guid: (\w+)',mf)[1];mesh=m.INDEX[mg].read_text();raw=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',mesh)[1]),dtype='<f4').reshape(-1,12);tg='65e522348c605d56bc80a0ef057e9e0e';pixels=m.image(m.INDEX[tg]);active=np.zeros(pixels.shape[:2],bool);uv=raw[:,10:12]*[pixels.shape[1],pixels.shape[0]];tri=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',mesh)[1]),dtype='<u2').reshape(-1,3)
  for a,b,c in tri:m.triangle(active,uv[a],uv[b],uv[c])
  shield=verify(pixels,active,ident(pixels,'_MainTex',[0,128,0,0],[0,0,0,0],tg,mg),'BounceAnim/ShieldAimer/ShieldAnim/Shield',recipe['palette'],d/'Palette/ShieldLookup.asset');shield['role']='1013 shield';out.append(shield)
(O/'reviewer-recipe-pixels-results.json').write_text(json.dumps({'status':'PASS_OFFLINE_MODEL_CONSISTENCY','results':out,'note':__doc__},indent=2));print(json.dumps(out,indent=2))
