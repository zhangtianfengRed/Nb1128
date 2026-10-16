"""Read-only native Mage composition, keys, lookup and mesh-volume checks."""
import importlib.util,json,re
from pathlib import Path
import numpy as np
sp=importlib.util.spec_from_file_location('g',Path(__file__).with_name('badnorth-curated-wave1.py'));g=importlib.util.module_from_spec(sp);sp.loader.exec_module(g);M=g.M;o=g.A/'GeneratedHeroes/Curated_1006_Mage';r=json.loads((o/'Recipe.json').read_text());assert r['unitIndex']==3 and r['squadLevel']==1 and r['identity']==0 and r['helmet']==4
mat=(g.A/'Characters/English_Spear/Prefabs/English_Spear_Body.mat').read_text();native=M.image(M.texpath(mat,'_PartTex'));x,y=map(int,M.vector(mat,'_PartOffset',[0,0,0,0])[:2]);im,_=g.B.bake('Beanie',max(0,r['squadLevel']-1),native[y:y+128,x:x+128],False,r['identity']==1);p=np.asarray(im,dtype=float)[::-1]/255;assert np.array_equal(p,M.image(o/'NativePC/Parts.png'))
e=next(e for e in json.loads((M.OUT/'reviewer-body-frame-inventory.json').read_text())['bodies']if e['role']=='English_Spear');off=np.zeros(4);tile=np.array([128,128,1,1]);active=M.body_coverage(p.shape,[g.ROOT/f for f in e['spriteAssets']],off,tile);labels,slots=M.partition(p,active,np.ones(4));ident=g.identity(p,off,tile);keys={}
for i,s in enumerate(slots):
 members=sorted(s['members']);h=2166136261
 for n in members:h=((h^int(n))*16777619)&0xffffffff
 keys[e['bodyPath']+'|0|'+ident+'|'+str(members[0])+'|'+format(h,'08x')]=i
assert all(c['key']in keys for c in r['palette']);colored,_=M.apply(p,np.ones(4),labels,slots,{keys[c['key']]:np.array([c['color'][v]for v in 'rgb'])for c in r['palette']});saved=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',(o/'NativePC/BodyLookup.asset').read_text())[1]),dtype='<f4').reshape(colored.shape);assert np.max(np.abs(saved-colored))<1e-6
for name in ['StaffWood','StaffStone']:
 s=(o/f'NativePC/{name}.asset').read_text();v=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',s)[1]),dtype='<f4').reshape(-1,12)[:,:3];assert np.all(v.max(0)-v.min(0)>.02)
for p in [o/'Source/Base.prefab',o/'Curated_1006_Mage_Animated.prefab']:
 s=p.read_text();assert 'Priest_'not in s and 'Spearman_Attack'in s and '--- !u!1 &1001\n'in s
print(json.dumps(dict(composition='matches recipe squadLevel1/minion0/Beanie',paletteChoices=len(r['palette']),allKeysMatch=True,floatLookupMatch=True,volumetricStaff=True,rootFileID=1001),indent=2))
