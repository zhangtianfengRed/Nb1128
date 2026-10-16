"""Read-only curated body recipe keys and baked-pixel verification; no Unity execution."""
import importlib.util,json,re
from pathlib import Path
import numpy as np
P=Path(__file__).resolve().parent/'badnorth-curated-wave1.py';sp=importlib.util.spec_from_file_location('g',P);g=importlib.util.module_from_spec(sp);sp.loader.exec_module(g);M=g.M
results=[]
for row in g.ROWS:
 out=g.A/'GeneratedHeroes'/f"Curated_{row['id']}_{row['name']}";r=json.loads((out/'Recipe.json').read_text());assert r['version']==4
 assert (g.ROOT/'Client'/r['authoredSource']).exists()
 assert len({c['key']for c in r['palette']})==len(r['palette'])
 if row['id']==1006:
  for p in [out/'Source/Base.prefab',out/'Curated_1006_Mage_Animated.prefab']:
   s=p.read_text();action=re.search(r'  actions:\n(.*?)  actionLayers:',s,re.S)[1];assert 'Priest_Heal'not in action and action.count('  - ')==6
  results.append(dict(id=1006,actions=6,sourceExists=True));continue
 mat=(g.A/f"Characters/{row['unit']}/Prefabs/{row['unit']}_Body.mat").read_text();pixels=M.image(out/'Parts.png')if(out/'Parts.png').exists()else M.image(M.texpath(mat,'_PartTex'));offset=np.zeros(4)if(out/'Parts.png').exists()else M.vector(mat,'_PartOffset',[0,0,0,0]);tiling=M.vector(mat,'_PartTexTiling',[128,128,1,1]);ident=g.identity(pixels,offset,tiling)
 entry=next(e for e in json.loads((M.OUT/'reviewer-body-frame-inventory.json').read_text())['bodies']if e['role']==row['unit']);active=M.body_coverage(pixels.shape,[g.ROOT/p for p in entry['spriteAssets']],offset,tiling);labels,slots=M.partition(pixels,active,np.ones(4));keys={}
 for i,s in enumerate(slots):
  members=sorted(s['members']);h=2166136261
  for n in members:h=((h^int(n))*16777619)&0xffffffff
  keys[entry['bodyPath']+'|0|'+ident+'|'+str(members[0])+'|'+format(h,'08x')]=i
 choices=[c for c in r['palette']if c['key'].startswith(entry['bodyPath']+'|')];assert all(c['key']in keys for c in choices)
 colored,_=M.apply(pixels,np.ones(4),labels,slots,{keys[c['key']]:np.array([c['color'][v]for v in 'rgb'])for c in choices});saved=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',(out/'Palette/BodyLookup.asset').read_text())[1]),dtype='<f4').reshape(colored.shape);assert np.max(np.abs(colored-saved))<1e-6
 results.append(dict(id=row['id'],bodyChoices=len(choices),bodyPixelsMatch=True))
print(json.dumps(results,indent=2))
