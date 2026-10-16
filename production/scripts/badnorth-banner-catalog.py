from pathlib import Path
import json,hashlib,re,uuid,importlib.util
R=Path('production/reports/badnorth-variants-20261016');R.mkdir(parents=True,exist_ok=True)
f=Path('Client/Assets/BadNorthReusable/Runtime/BadNorthPreview.cs');(R/'baseline').mkdir(exist_ok=True);(R/'baseline/BadNorthPreview.cs').write_bytes(f.read_bytes())
sp=importlib.util.spec_from_file_location('pc',Path('production/scripts/badnorth-pc-migrate.py'));p=importlib.util.module_from_spec(sp);sp.loader.exec_module(p);m=p.Migration(p.DEFAULT_SOURCE,p.DEFAULT_SPRITES)
raw=m.source/'GameObject/Banners2_Spriteshop.prefab';docs=p.blocks(p.read(raw));d={i:(k,x)for k,i,x in docs};gos={i:re.search(r'^  m_Name: (.*)',x,re.M)[1]for k,i,x in docs if k==1};trs={i:x for k,i,x in docs if k==4};bygo={int(re.search(r'm_GameObject: \{fileID: (\d+)',x)[1]):i for i,x in trs.items()};paths={}
def path(i):
 if i in paths:return paths[i]
 text=trs[i];par=int(re.search(r'm_Father: \{fileID: (\d+)',text)[1])
 if par==0:paths[i]=''
 else:
  children=[int(a)for a in re.findall(r'^  - \{fileID: (\d+)\}',trs[par],re.M)];paths[i]=(path(par)+'/'+str(children.index(i))).strip('/')
 return paths[i]
options=[]
for go,name in gos.items():
 if not name.startswith('Banner2 #'):continue
 ti=bygo[go];slotgo=next(g for g,n in gos.items()if n=='IconSlot2'and path(bygo[g]).startswith(path(ti)+'/'))
 slotdoc=next(x for k,i,x in docs if k==114 and 'm_GameObject: {fileID: '+str(slotgo)+'}'in x and 'innerRect:'in x)
 rect=re.search(r'innerRect:\n(.*?)(?=^  \w)',slotdoc,re.S|re.M)[1];wh=[float(re.search(r'^    '+v+r': (.*)',rect,re.M)[1])for v in('width','height')]
 options.append({'id':name.split('#')[1],'label':{'Rook':'城垛','Twin':'双尾','Triple':'三尾','Trident':'三叉','Arrow':'箭尾'}[name.split('#')[1]],'path':path(ti),'slotPath':path(bygo[slotgo])[len(path(ti))+1:],'slotSize':{'x':wh[0],'y':wh[1]}})
traits=[]
for f in sorted((m.source/'Resources/heroupgradedefinitions').glob('Hero_Trait*.asset')):
 q=re.search(r'infoSprite: \{fileID: (213\d+), guid: (\w+), type: \d+\}',p.read(f))
 if not q:continue
 sg,identity=m.sprite_refs[(q[2],q[1])];image=m.sprite_outputs[identity][0];traits.append({'id':f.stem,'label':f.stem.removeprefix('Hero_Trait_'),'sprite':image.relative_to(p.ROOT/'Client').as_posix(),'source':f.relative_to(m.source).as_posix()})
c={'schemaVersion':1,'library':'Assets/BadNorthReusable/CharacterParts/Banners2_Spriteshop/Prefabs/Banners2_Spriteshop.prefab','pixelsPerUnit':150,'paddingPixels':8,'options':options,'motifs':traits,'scaleMin':2**(-.4),'scaleMax':2**.4}
p.save(p.TARGET/'Editor/BannerCatalog.json',json.dumps(c,indent=2)+'\n');(R/'banner-source-contract.json').write_text(json.dumps(c,indent=2)+'\n')
print('banner catalog',len(options),'shapes',len(traits),'trait definitions');print(options)
