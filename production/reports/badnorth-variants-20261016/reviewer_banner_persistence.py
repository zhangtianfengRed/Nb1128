from pathlib import Path
import re,json,struct,math
from PIL import Image
import numpy as np
O=Path(__file__).parent;T=Path('Client/Assets/BadNorthReusable');index={}
for p in T.rglob('*.meta'):
 m=re.search(r'^guid: (\w+)',p.read_text(encoding='utf-8-sig'),re.M)
 if m:index[m[1]]=p.with_suffix('')
p=T/'GeneratedHeroes/Variants_Hero_Standard_Giant/Variants_Hero_Standard_Giant_Animated.prefab';text=p.read_text();docs={int(i):(int(k),b)for k,i,b in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',text,re.M|re.S)}
go=next(i for i,(k,b)in docs.items()if k==1 and 'm_Name: GeneratedBanner\n'in b)
components=[(k,b)for k,b in docs.values()if re.search(r'm_GameObject: \{fileID: '+str(go)+r'\}',b)]
filter=next(b for k,b in components if k==33);wave=next(b for k,b in components if k==114);meshguid=re.search(r'm_Mesh: .*guid: (\w+)',filter)[1];assert re.search(r'baseMesh: .*guid: (\w+)',wave)[1]==meshguid
mesh=index[meshguid];m=mesh.read_text();count=int(re.search(r'm_VertexCount: (\d+)',m)[1]);assert count==26
hexdata=re.search(r'_typelessdata: ([0-9a-fA-F]+)',m)[1];raw=bytes.fromhex(hexdata);stride=len(raw)//count;vertices=np.array([struct.unpack_from('<3f',raw,i*stride)for i in range(count)]);width=vertices[:,0].max()-vertices[:,0].min();t=vertices[:,0]/width
frames=[]
for time in [0,.25]:
 offset=.012*t*t*np.sin(time*1.3*math.pi*2-t*5);v=vertices.copy();v[:,0]+=.5*offset;v[:,2]+=offset;frames.append(v)
assert np.array_equal(frames[0][:2],frames[1][:2]);assert np.max(abs(frames[1][:,0]-frames[0][:,0]))>.001
# Resolve persisted material, shader and mask from the actual generated renderer.
renderer=next(b for k,b in components if k==23);matguid=re.search(r'm_Materials:\n  - .*guid: (\w+)',renderer)[1];mat=index[matguid];mt=mat.read_text();shader=index[re.search(r'm_Shader: .*guid: (\w+)',mt)[1]];assert '/Runtime/'in shader.as_posix();maskguid=re.search(r'_MainTex:\n\s+m_Texture: .*guid: (\w+)',mt)[1];mask=index[maskguid];a=np.asarray(Image.open(mask).convert('RGBA'))/255
assert np.any(a[:,:,3]>0)and np.any(a[:,:,3]==0);assert np.any(a[:,:,1]>0)
result={'status':'PASS_OFFLINE_SERIALIZED','mesh':mesh.as_posix(),'material':mat.as_posix(),'shader':shader.as_posix(),'mask':mask.as_posix(),'meshVertices':count,'meshFilterEqualsPersistentWaveBase':True,'poleEdgeFixedAcrossSamples':True,'maxFrontalXDelta':float(np.max(abs(frames[1][:,0]-frames[0][:,0]))),'clothTransparentPixels':int((a[:,:,3]==0).sum()),'motifPixels':int((a[:,:,1]>0).sum()),'notExecuted':'Unity C# / import / runtime'}
(O/'reviewer-banner-persistence-results.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
