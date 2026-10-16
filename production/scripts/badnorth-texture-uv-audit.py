"""Read actual PC equipment triangle UVs; report-only compatibility evidence."""
from pathlib import Path
import re,json,numpy as np
ROOT=Path(__file__).resolve().parents[2];A=ROOT/'Client/Assets/BadNorthReusable';O=ROOT/'production/reports/badnorth-existing-character-edit-20261016'
def inspect(path):
 s=path.read_text();channels=[tuple(map(int,m))for m in re.findall(r'- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)',s)];uv=channels[4];assert uv[2]==0 and uv[3]==2
 stride=max(o+d*4 for stream,o,fmt,d in channels if stream==uv[0]);raw=bytes.fromhex(re.search(r'_typelessdata: (\w+)',s)[1]);n=int(re.search(r'm_VertexCount: (\d+)',s)[1]);coords=np.ndarray((n,2),dtype='<f4',buffer=raw,offset=uv[1],strides=(stride,4)).astype(float);pos=np.ndarray((n,3),dtype='<f4',buffer=raw,offset=channels[0][1],strides=(stride,4)).astype(float);tri=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',s)[1]),dtype='<u2').reshape(-1,3);area=np.abs(np.cross(coords[tri[:,1]]-coords[tri[:,0]],coords[tri[:,2]]-coords[tri[:,0]]))*.5
 # A planar export can preserve topology when vertices are already face-split.
 axes=np.argsort(-np.ptp(pos,axis=0),kind='stable')[:2];project=(pos[:,axes]-pos[:,axes].min(0))/np.maximum(np.ptp(pos[:,axes],axis=0),1e-9);pa=np.abs(np.cross(project[tri[:,1]]-project[tri[:,0]],project[tri[:,2]]-project[tri[:,0]]))*.5
 return dict(asset=path.relative_to(ROOT).as_posix(),vertices=n,triangles=len(tri),uniqueUV=len(np.unique(coords,axis=0)),nonzeroUVTriangles=int((area>1e-10).sum()),uvAreaSum=float(area.sum()),planarAxes=axes.tolist(),planarNonzeroTriangles=int((pa>1e-10).sum()))
def main():
 catalog=json.loads((A/'Editor/CharacterEquipmentCatalog.json').read_text())['options'];rows=[]
 for entry in catalog:
  if entry['kind']!='mesh':continue
  path=ROOT/'Client'/entry['asset'];r=inspect(path);r.update(family=entry['family'],label=entry['label']);rows.append(r)
 O.mkdir(parents=True,exist_ok=True);(O/'equipment-uv-audit.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2));print(json.dumps(rows,ensure_ascii=False,indent=2))
if __name__=='__main__':main()
