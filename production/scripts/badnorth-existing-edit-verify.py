"""Read-only static contracts and protected-file checks. Does not execute/compile Unity."""
from pathlib import Path
import hashlib,json,re,argparse
R=Path(__file__).resolve().parents[2];O=R/'production/reports/badnorth-existing-character-edit-20261016';A=R/'Client/Assets/BadNorthReusable';C=(A/'Editor/BadNorthHeroCreator.cs').read_text(encoding='utf-8-sig');S=(A/'Editor/BadNorthGeneratedWorkStore.cs').read_text(encoding='utf-8-sig');T=(A/'Editor/BadNorthTextureOverrides.cs').read_text(encoding='utf-8-sig');checks=[]
def check(name,value):
 assert value,name
 checks.append(name)
works=[]
for p in sorted((A/'GeneratedHeroes').rglob('*_Animated.prefab')):
 rp=p.parent/'Recipe.json';check(str(p.relative_to(A))+' recipe',rp.exists());r=json.loads(rp.read_text(encoding='utf-8-sig'));safe=''.join(c for c in r.get('name','')if c.isalnum()or c in '_-');check('unique paired output '+safe,p.name==safe+'_Animated.prefab'and len(list(p.parent.glob('*_Animated.prefab')))==1)
 if r.get('authoredSource'):check('custom source exists '+safe,(R/'Client'/r['authoredSource']).exists())
 works.append(dict(name=safe,version=r['version'],mode='update/copy'if r['version']==4 else 'legacy/copy',paletteEntries=len(r.get('palette',[]))))
check('existing thirteen works',len(works)==13)
for method in ['Build','Apply','Preview','Export','SavedChoices']:
 check('helper API '+method,bool(re.search(r'public static [^\n]+\b'+method+r'\(',T))and 'BadNorthTextureOverrides.'+method+'('in C)
check('old color widgets removed','palettePanel.Draw('not in C and '转为分区调色'not in C and '身体整体染色（旧版）'not in C)
check('legacy palette data retained','public List<BadNorthColorBlocks.Choice> palette'in C and 'BadNorthColorBlocks.Apply(paletteSession,recipe.palette)'in C)
check('override follows palette',C.index('BadNorthTextureOverrides.Apply(textureSession')>C.index('BadNorthColorBlocks.Apply(paletteSession'))
check('sample compatible UI','EditorGUILayout.Popup("角色样本"'in C and 'if(CanCompose)recipe.helmet'in C and 'if(equipment.Length>0 && !(CurrentAuthored?.lockedEquipment??false))'in C)
check('single part UI','EditorGUILayout.Popup("部件"'in C and '导出此部件图片'in C and '小部件'in C)
check('separate explicit update/copy','Save(true)'in C and 'Save(false)'in C and 'loadedWork.prefabPath' in C)
check('update requires current v4','canUpdateLoaded=loadedWork.recipeVersion==4'in C and 'originalVersion==4'in C)
check('name change uses copy','Path.GetFileName(loadedWork.prefabPath)!=safe+"_Animated.prefab"'in C)
check('stable reference guard','saved.guid!=work.guid || saved.rootFileId!=work.rootFileId'in S)
check('backup and rollback','backupFolder+"/"+i+".bytes"'in S and 'File.WriteAllBytes(paths[i],before[i])'in S)
check('external edit guard','current.prefabHash!=work.prefabHash || current.recipeHash!=work.recipeHash'in S)
check('persistent dependencies before commit',C.index('CheckPersistentVisual(battle)')<C.index('BadNorthGeneratedWorkStore.Commit(') and 'EditorUtility.IsPersistent(o)'in S)
check('head mask from actual selected subtree','helmetTransform=src;'in C and 'sr.transform.IsChildOf(helmet)'in C and 'headContribution[i]*(1-c.a)'in C and 'headContribution[y*64+x]>.00001f'in C)
check('body encoded frames not override target','string property = body ? "_PartTex"'in T)
check('head/body masks split from evidence','composedHeadMask.Select(v => !v)'in T)
check('recipe stores private per-slot snapshot','session.savedInputs' in T and 'AssetDatabase.AssetPathToGUID(path)'in T and 'savedRecipe.textureOverrides=BadNorthTextureOverrides.SavedChoices'in C)
check('recipe replaces in-memory only after commit','committed=true;recipe=savedRecipe'in C)
check('selected image snapshot/export current','effectivePixels' in T and 'source.effectivePixels = pixels' in T)
check('constant UV authored weapon gets cloned mesh','source.projectedUV = Project(source.mesh)'in T and 'mesh.uv = source.projectedUV'in T and 'session.owned.Add(mesh)'in T)
b=json.loads((O/'reviewer-baseline.json').read_text(encoding='utf-8-sig'));b.update(json.loads((O/'reviewer-external-baseline.json').read_text(encoding='utf-8-sig')));allowed={'Client/Assets/BadNorthReusable/Editor/BadNorthHeroCreator.cs','Client/Assets/BadNorthReusable/GeneratedHeroes/README.md'};changed=[]
for path,sha in b.items():
 p=R/path;check('protected exists '+path,p.exists())
 if hashlib.sha256(p.read_bytes()).hexdigest()!=sha:changed.append(path)
check('only authorized original source/document changed',set(changed)<=allowed)
result=dict(status='PASS',checks=len(checks),works=works,originalFiles=len(b),authorizedChanges=changed,scope='Static source/data inspection only. No Unity compilation, Editor Save/Load, filesystem rollback execution or runtime validation.')
parser=argparse.ArgumentParser();parser.add_argument('--report',action='store_true');args=parser.parse_args()
if args.report:(O/'implementation-static-results.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(result,ensure_ascii=False,indent=2))
