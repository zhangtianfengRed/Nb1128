"""Explicit one-time correction of curated Mage to native PC Spear; no Unity."""
from pathlib import Path
import importlib.util,json,re,struct
import numpy as np
sp=importlib.util.spec_from_file_location('g',Path(__file__).with_name('badnorth-curated-wave1.py'));g=importlib.util.module_from_spec(sp);sp.loader.exec_module(g);M=g.M
O=g.ROOT/'production/reports/badnorth-native-mage-20261016';out=g.A/'GeneratedHeroes/Curated_1006_Mage';N=out/'NativePC'
def mesh3(name,verts,triangles):
 p=N/(name+'.asset');g.mesh(p,[[(-.01,-.01),(.01,-.01),(0,.01)]]);s=p.read_text();v=np.array(verts);rows=[(*vtx,0,0,-1,1,0,0,1,.5,.5)for vtx in verts];ind=np.array(triangles,dtype='<u2').flatten();data=np.array(rows,dtype='<f4').tobytes().hex();s=re.sub(r'indexCount: \d+',f'indexCount: {len(ind)}',s);s=re.sub(r'vertexCount: \d+',f'vertexCount: {len(v)}',s);s=re.sub(r'm_VertexCount: \d+',f'm_VertexCount: {len(v)}',s);s=g.setv(s,'m_IndexBuffer',ind.tobytes().hex());s=re.sub(r'm_DataSize: \d+',f'm_DataSize: {len(rows)*48}',s);s=re.sub(r'_typelessdata: \w+','_typelessdata: '+data,s)
 for prop,val in [('m_Center',(v.min(0)+v.max(0))/2),('m_Extent',(v.max(0)-v.min(0))/2)]:s=re.sub(prop+r': \{[^}]+\}',prop+': {'+', '.join(f'{k}: {n}'for k,n in zip('xyz',val))+'}',s)
 p.write_text(s);return p

def main():
 assert (O/'baseline.json').exists();assert not N.exists(),'One-time correction already generated';g.folder(N)
 ds=g.docs((g.A/'Characters/English_Spear/Prefabs/English_Spear.prefab').read_text());rt,go=g.marker(ds);k,s=ds.pop(go);ds[1001]=(k,s)
 for i,(k,s)in list(ds.items()):ds[i]=(k,s.replace('m_GameObject: {fileID: '+str(go)+'}','m_GameObject: {fileID: 1001}'))
 ds[1001]=(1,g.setv(ds[1001][1],'m_Name','Base'));ds[rt]=(4,g.setv(g.setv(ds[rt][1],'m_LocalPosition','{x: 0, y: 0, z: 0}'),'m_LocalRotation','{x: 0, y: 0, z: 0, w: 1}'));paths=g.paths(ds);parent=paths['BounceAnim/SpearAim/SpearAnim/Spear_0'];pg=g.ref(ds[parent][1],'m_GameObject')
 for i,(k,s)in list(ds.items()):
  if k==212 and g.ref(s,'m_GameObject')==pg:ds[i]=(k,g.setv(s,'m_Enabled',0))
 white=N/'Neutral.asset';g.texture(white,np.ones((1,1,4)))
 verts=[(x,y,z)for x in [-.18,.40]for y in [-.013,.013]for z in [-.013,.013]];faces=[(0,1,3),(0,3,2),(4,6,7),(4,7,5),(0,4,5),(0,5,1),(2,3,7),(2,7,6),(0,2,6),(0,6,4),(1,5,7),(1,7,3)]
 pieces=[('StaffWood',verts,faces,[.30,.28,.25]),('StaffStone',[(.38,0,0),(.49,0,0),(.435,.045,0),(.435,0,.045),(.435,-.045,0),(.435,0,-.045)],[(0,2,3),(0,3,4),(0,4,5),(0,5,2),(1,3,2),(1,4,3),(1,5,4),(1,2,5)],[.72,.72,.66])]
 for name,vertices,triangles,color in pieces:
  mp=mesh3(name,vertices,triangles);mat=N/(name+'.mat');g.material(mat,color,white);g.addpiece(ds,parent,name,mp,mat,3)
 for name,col,poly in [('GripBack',[.65,.64,.59],[(-.056,-.027),(-.008,-.035),(-.008,.032),(-.056,.029)]),('GripFront',[.76,.74,.68],[(-.008,-.035),(.044,-.027),(.044,.028),(-.008,.032)])]:
  mp=N/(name+'.asset');mat=N/(name+'.mat');g.mesh(mp,[poly]);g.material(mat,col,white);g.addpiece(ds,parent,name,mp,mat,4)
 (out/'Source/Base.prefab').write_text(g.serialize(ds))
 matpath=g.A/'Characters/English_Spear/Prefabs/English_Spear_Body.mat';mat=matpath.read_text();native=M.image(M.texpath(mat,'_PartTex'));off=M.vector(mat,'_PartOffset',[0,0,0,0]);x,y=map(int,off[:2]);im,_=g.B.bake('Beanie',0,native[y:y+128,x:x+128],False,False);im.save(N/'Parts.png');tm=(g.A/'GeneratedHeroes/Variants_Hero_Standard/Parts.png.meta').read_text();Path(str(N/'Parts.png')+'.meta').write_text(re.sub(r'^guid: \w+','guid: '+g.guid(N/'Parts.png'),tm,flags=re.M));pixels=np.asarray(im,dtype=float)[::-1]/255;off=np.zeros(4);tile=np.array([128,128,1,1]);entry=next(e for e in json.loads((M.OUT/'reviewer-body-frame-inventory.json').read_text())['bodies']if e['role']=='English_Spear');active=M.body_coverage(pixels.shape,[g.ROOT/p for p in entry['spriteAssets']],off,tile);labels,slots=M.partition(pixels,active,np.ones(4));choices={i:np.array([.82,.80,.73]if i==22 else [.30,.35,.40]if i==1 else [.75,.73,.67]if np.mean(np.array(s['members'])//128)>74 else [.44,.52,.59])for i,s in enumerate(slots)};colored,_=M.apply(pixels,np.ones(4),labels,slots,choices);tp=N/'BodyLookup.asset';g.texture(tp,colored);mat=re.sub(r'_PartOffset: .*','_PartOffset: {r: 0, g: 0, b: 0, a: 0}',mat);mat=re.sub(r'(_PartTex:\n\s+m_Texture:) .*',r'\1 {fileID: 2800000, guid: '+g.guid(tp)+', type: 2}',mat);mp=N/'Body.mat';mp.write_text(mat);g.meta(mp,'NativeFormatImporter',2100000)
 text=g.serialize(ds).replace('m_Name: Base\n','m_Name: Curated_1006_Mage_Animated\n');oldg=re.search(r'^guid: (\w+)',Path(str(matpath)+'.meta').read_text(),re.M)[1];text=text.replace(oldg,g.guid(mp));(out/'Curated_1006_Mage_Animated.prefab').write_text(text)
 r=g.recipe(dict(unitIndex=3,helmet=4), 'Curated_1006_Mage');r.update(level=0,identity=0,scaleMode=0,squadLevel=1);ident=g.identity(pixels,off,tile)
 for i,c in choices.items():
  members=sorted(slots[i]['members']);h=2166136261
  for n in members:h=((h^int(n))*16777619)&0xffffffff
  r['palette'].append(dict(key=entry['bodyPath']+'|0|'+ident+'|'+str(members[0])+'|'+format(h,'08x'),color=dict(zip('rgba',list(map(float,c))+[1]))))
 (out/'Recipe.json').write_text(json.dumps(r,indent=2));cp=g.A/'Editor/CuratedSourceCatalog.json';cat=json.loads(cp.read_text());e=next(e for e in cat['sources']if e['path']==r['authoredSource']);e['unit']='English_Spear';e['label']='PC Mage';cp.write_text(json.dumps(cat,ensure_ascii=False,indent=2));print('Native Mage generated',len(choices),'color blocks; root 1001 preserved')
if __name__=='__main__':
 import argparse
 parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--write',action='store_true');args=parser.parse_args()
 if args.write:main()
 else:print('Dry run only. --write requires pre-captured baseline and absent NativePC directory; existing correction protected.')
