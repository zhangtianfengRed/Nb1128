import importlib.util,json,re,hashlib
from pathlib import Path
sp=importlib.util.spec_from_file_location('p',Path('production/scripts/badnorth-pc-migrate.py'));p=importlib.util.module_from_spec(sp);sp.loader.exec_module(p);m=p.Migration(p.DEFAULT_SOURCE,p.DEFAULT_SPRITES);T=p.TARGET;R=p.REPORT
catalog=json.loads(p.read(T/'PCCharacterCatalog.json'));manifest=json.loads(p.read(R/'target-baseline/Client/Assets/BadNorthReusable/Manifest.json'))
manifest.update(source=str(m.source),destination=str(T),sourceEdition='PC Steam',sourceUnity='2018.3.11f1/2018.4.0f1',characters=[{'name':c['name'],'prefab':c['prefab'],'controllers':['Shared/'+v for v in c['sourceControllers']],'clips':['Shared/AnimationClip/'+a['name']+'.anim'for a in c['animations']]}for c in catalog['characters']],assetPaths={str(src.relative_to(m.source)):dst.relative_to(T).as_posix()for src,dst in m.paths.items()if dst.exists()})
p.save(T/'Manifest.json',json.dumps(manifest,indent=2)+'\n')
# Add deterministic importer metadata for newly introduced folders/text assets only.
for folder in sorted((v for v in T.rglob('*')if v.is_dir()),key=lambda v:len(v.parts)):
 meta=folder.with_suffix(folder.suffix+'.meta')
 if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+p.guid(folder)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
for file in T.rglob('*.json'):
 if not (R/'target-baseline'/file.relative_to(p.ROOT)).exists():
  meta=file.with_suffix('.json.meta');text=p.read(meta)if meta.exists()else'fileFormatVersion: 2\nguid: '+p.guid(file)+'\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n';meta.write_text(text.replace('DefaultImporter:','TextScriptImporter:'))
# Scene original refs stay intact; any generated animated hero is appended.
scene=T/'BadNorthPreview.unity';text=p.read(scene);added=[]
for f in sorted((T/'GeneratedHeroes').rglob('*_Animated.prefab'))if(T/'GeneratedHeroes').exists()else[]:
 g=p.guid(f)
 if g in text:continue
 docs=p.blocks(p.read(f));parents={int(re.search(r'm_GameObject: \{fileID: (\d+)',d)[1]):int(re.search(r'm_Father: \{fileID: (\d+)',d)[1])for k,i,d in docs if k==4};root=next(i for k,i,d in docs if k==1 and parents[i]==0)
 added.append('  - {fileID: '+str(root)+', guid: '+g+', type: 3}\n')
if added:text=re.sub(r'(  prefabs:\n(?:  - [^\n]+\n)*)',lambda q:q[0]+''.join(added),text);scene.write_text(text)
print('PC manifest/folder metadata ready; generated preview additions',len(added))
