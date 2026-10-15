"""Read-only PC source/recipient/consumer closure and protected baseline audit."""
import importlib.util,json,re,hashlib,collections
from pathlib import Path
sp=importlib.util.spec_from_file_location('pc',Path(__file__).with_name('badnorth-pc-migrate.py'));p=importlib.util.module_from_spec(sp);sp.loader.exec_module(p)
T=p.TARGET;R=p.REPORT;B=R/'target-baseline';cat=json.loads(p.read(T/'PCCharacterCatalog.json'));errors=[]
def check(ok,message):
 if not ok:errors.append(message)
index={};duplicates=[]
for meta in (p.ROOT/'Client/Assets').rglob('*.meta'):
 q=p.GUID.search(p.read(meta))
 if q:
  if q[1]in index and index[q[1]]!=meta:duplicates.append([str(index[q[1]]),str(meta)])
  index[q[1]]=meta.with_suffix('')
refs=0;docschecked=0
for f in T.rglob('*'):
 if f.suffix not in ('.prefab','.anim','.controller','.mat','.asset'):continue
 text=p.read(f)
 for g in p.GUID.findall(text):
  if g.startswith('0000000000000000'):continue
  refs+=1;check(g in index,f'{f}: missing GUID {g}')
 if f.suffix in('.prefab','.controller'):
  docs=p.blocks(text);ids={i for k,i,d in docs};check(len(ids)==len(docs),str(f)+': duplicate local fileID')
  for value in re.findall(r'\{fileID: (-?\d+)\}',text):check(int(value)==0 or int(value)in ids,str(f)+': missing localID '+value)
  docschecked+=len(docs)
 check('a262348fd3ac312499ba3ea82fd6a446'not in text,str(f)+': raw SpriteAnimator script retained')
check(len(cat['characters'])==17,'17 PC visual actors/ships')
check(sum(len(c['animations'])for c in cat['characters'])==227,'227 per-recipient actions')
for c in cat['characters']:
 source=p.read(T/c['prefab']);ctrl=p.read(T/c['previewController']);names=re.findall(r'^  m_Name: (.*)$',ctrl,re.M)
 # Every serialized animation binding must target an actual preserved node.
 docs=p.blocks(source);gn={i:re.search(r'^  m_Name: (.*)$',d,re.M)[1]for k,i,d in docs if k==1};trs={i:d for k,i,d in docs if k==4};paths={}
 def path(i):
  if i in paths:return paths[i]
  d=trs[i];parent=int(re.search(r'm_Father: \{fileID: (-?\d+)',d)[1]);go=int(re.search(r'm_GameObject: \{fileID: (-?\d+)',d)[1]);paths[i]=(path(parent)+'/'+gn[go]).strip('/')if parent else'';return paths[i]
 for i in trs:path(i)
 for a in c['animations']:
  clip=p.read(T/a['path']);check(a['name']in names,c['name']+': missing state '+a['name']);check(p.guid(T/a['path'])in ctrl,c['name']+': state clip GUID missing')
  for binding in re.findall(r'^    path: *(.*)$',clip,re.M):check(binding in set(paths.values()),c['name']+'/'+a['name']+': invalid binding '+binding)
  check('path_0x'not in clip,c['name']+': unresolved path')
# PC materials use legacy dictionary serialization; role lookup offset must be explicit.
for c in cat['characters']:
 if c['name'].startswith('Longship_'):continue
 f=T/Path(c['prefab']).with_name(c['name']+'_Body.mat');before=p.read(B/'Client/Assets/BadNorthReusable'/f.relative_to(T))
 current=p.read(f)
 expected=re.search(r'_PartOffset: (.*)',before)[1];actual=re.search(r'_PartOffset: (.*)',current)[1]
 check(actual==expected,c['name']+': native role PartOffset changed')
for name in ('Archer_Shoot_Draw','Archer_Shoot_Idle','Archer_Shoot_Shoot'):
 f=T/'Shared/AnimationClip'/(name+'.anim');text=p.read(f)
 check('attribute: aimInterpolator'in text and p.AIM_TARGET in text,name+': visual aim binding missing')
for name in ('English_Archer','Viking_Archer','Viking_TankArcher'):
 check(p.AIM_TARGET in p.read(T/'Characters'/name/'Prefabs'/(name+'.prefab')),name+': visual aim component missing')
base=json.loads(p.read(R/'target-baseline-hashes.json'))['files'];prior=json.loads(p.read(B/'production/reports/badnorth-character-integration/prefab-manifest.json'))
priest={e['path']for e in prior['replacedPrefabs']if e['roleType']==1005};retained={e['path']for e in prior['retainedPrefabs']};protected=0;guids=0
for e in base:
 f=p.ROOT/e['path'];old=B/e['path'];relative=e['path']
 if f.suffix=='.meta':
  check(f.exists(),relative+': original meta removed')
  if f.exists():check(p.GUID.search(p.read(f))[1]==p.GUID.search(p.read(old))[1],relative+': GUID changed');guids+=1
 approved={
 'Client/Assets/BadNorthReusable/Shared/Shader/Unlit_Longship.shader',
 'Client/Assets/BadNorthReusable/Runtime/BadNorthAttackPreview.cs',
 'Client/Assets/BadNorthReusable/Runtime/BadNorthBattleAnimator.cs',
 'Client/Assets/BadNorthReusable/Runtime/BadNorthCharacter.cs'}
 if (('/Characters/Priest/'in relative or relative in priest or relative in retained or '/Ref/'in relative or '/Shared/Shader/'in relative or '/Runtime/'in relative)and relative not in approved):
  check(f.exists()and p.sha(f)==e['sha256'],relative+': protected baseline changed');protected+=1
users=json.loads(p.read(R/'user-materials-before.json'))
if isinstance(users,dict):users=users.get('files',users.get('materials',users))
for e in users:check(p.sha(p.ROOT/e['path'])==e['sha256'],e['path']+': existing user material changed')
check(len(users)==111,'111 pre-existing user materials audited')
scene=p.read(T/'BadNorthPreview.unity');check('prefabs:\n  - {fileID: 1001, guid: 1e79bd907acb582bab72429706339e70, type: 3}'in scene,'Priest preview first')
for c in cat['characters']:check(p.guid(T/c['prefab'])in scene,c['name']+': preview not registered')
source_manifest=json.loads(p.read(T/'PCImportSourceManifest.json'))
for e in source_manifest['records']:
 f=T/e['target'];check(p.sha(f)==e.get('targetSha256',e['sourceSha256']),e['target']+': imported source SHA mismatch')
result={'status':'PASS'if not errors else'FAIL','charactersAndShips':17,'recipientActions':227,'referenceOccurrences':refs,'localDocuments':docschecked,'preservedExistingGuids':guids,'protectedFiles':protected,'userMaterialsPreserved':len(users),'errors':errors,'projectDuplicateGuids':duplicates}
(R/'core-validation.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2));assert not errors
