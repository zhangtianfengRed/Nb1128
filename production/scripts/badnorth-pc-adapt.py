"""Ready-to-load PC recipient adaptation; no Unity invocation."""
import importlib.util,re,json,zlib,hashlib,struct
from pathlib import Path
spec=importlib.util.spec_from_file_location('pc',Path(__file__).with_name('badnorth-pc-migrate.py'));p=importlib.util.module_from_spec(spec);spec.loader.exec_module(p)
m=p.Migration(p.DEFAULT_SOURCE,p.DEFAULT_SPRITES);T=p.TARGET;R=p.REPORT;B=R/'target-baseline/Client/Assets/BadNorthReusable'
def field(d,k):
 x=re.search(r'^  '+k+r': (.*)$',d,re.M);return x[1]if x else ''
def setf(d,k,v):return re.sub(r'^  '+re.escape(k)+r': .*','  '+k+': '+str(v),d,flags=re.M)
def fid(s):return int(re.search(r'fileID: (-?\d+)',s)[1])
def hierarchy(docs):
 names={i:field(d,'m_Name')for k,i,d in docs if k==1};trs={i:d for k,i,d in docs if k==4};paths={};gopath={}
 def one(i):
  if i in paths:return paths[i]
  d=trs[i];parent=fid(field(d,'m_Father'));name=names[fid(field(d,'m_GameObject'))]
  paths[i]=(one(parent)+'/'+name).strip('/')if parent else '';return paths[i]
 for i in trs:gopath[fid(field(trs[i],'m_GameObject'))]=one(i)
 return gopath,paths
excluded=[]
def adapt(raw,paths,name):
 bad=set()
 def curve(item):
  mm=re.search(r'^    path: *(.*)$',item,re.M)
  if not mm:return item
  path=mm[1];resolved='BodyAnim/BodySprite/Head'if path.startswith('path_0x5C70FD5_')else path
  if resolved not in paths:
   assert not path.startswith('path_0x')or resolved!=path,('unknown hash',name,path)
   bad.add(zlib.crc32(resolved.encode()));excluded.append({'recipient':name,'path':resolved,'reason':'binding absent from actual recipient hierarchy','original':path});return ''
  return item.replace('path: '+path,'path: '+resolved)
 for key in ['m_RotationCurves','m_CompressedRotationCurves','m_EulerCurves','m_PositionCurves','m_ScaleCurves','m_FloatCurves','m_PPtrCurves','m_EditorCurves','m_EulerEditorCurves']:raw=p.array_transform(raw,key,curve)
 raw=p.array_transform(raw,'genericBindings',lambda item:''if int(re.search(r'path: (\d+)',item)[1])in bad else item,4)
 return raw

def state_id(text):return int.from_bytes(hashlib.sha256(text.encode()).digest()[:7],'little')+100000

def controller(source,clips,target):
 docs=p.blocks(source);lookup={i:d for k,i,d in docs};ctrl=next(d for k,i,d in docs if k==91)
 layers=[];p.array_transform(ctrl,'m_AnimatorLayers',lambda x:layers.append(x)or x)
 def collect(i,seen=None):
  seen=set()if seen is None else seen
  if i in seen:return set()
  seen.add(i);d=lookup.get(i,'');out=set(re.findall(r'fileID: 7400000, guid: (\w+)',d))
  for q in re.findall(r'fileID: (-?\d+)',d):
   if int(q)in lookup:out|=collect(int(q),seen)
  return out
 template=next(d for k,i,d in p.blocks(p.read(B/'Characters/English_Spear/Prefabs/English_Spear_Preview.controller'))if k==1102)
 out=[];newlayers=[];mapping={};weights=[]
 for li,layer in enumerate(layers):
  lname=re.search(r'm_Name: (.*)',layer)[1];sm=fid(re.search(r'm_StateMachine: (.*)',layer)[1]);ids=collect(sm)
  selected=[(n,path)for n,path,sg in clips if sg in ids]
  assert selected,(lname,clips)
  states=[]
  for n,path in selected:
   si=state_id(target.as_posix()+lname+n);d=re.sub(r'^--- !u!1102 &-?\d+','--- !u!1102 &'+str(si),template)
   d=setf(d,'m_Name',n);d=setf(d,'m_Motion','{fileID: 7400000, guid: '+p.guid(path)+', type: 2}');out.append(d);states.append((n,si));mapping.setdefault(n,(li,lname+'.'+n))
  default=next((v for n,v in states if n.endswith('_Idle')),states[0][1])
  if all(n.startswith('Longship_Ui_')for n,si in states):
   # Native UI defaults are zero-speed Off states. Keep a neutral default;
   # the public action state remains speed1 and can be played explicitly.
   n,path=selected[0];default=state_id(target.as_posix()+lname+'Neutral')
   neutral=re.sub(r'^--- !u!1102 &-?\d+','--- !u!1102 &'+str(default),template)
   neutral=setf(neutral,'m_Name','Source_UI_Off');neutral=setf(neutral,'m_Speed',0)
   neutral=setf(neutral,'m_Motion','{fileID: 7400000, guid: '+p.guid(path)+', type: 2}');out.append(neutral);states.append(('Source_UI_Off',default))
  smid=state_id(target.as_posix()+lname)
  out.append('--- !u!1107 &'+str(smid)+'\nAnimatorStateMachine:\n  serializedVersion: 6\n  m_ObjectHideFlags: 1\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_Name: '+lname+'\n  m_ChildStates:\n'+''.join('  - serializedVersion: 1\n    m_State: {fileID: '+str(si)+'}\n    m_Position: {x: 200, y: 100, z: 0}\n'for n,si in states)+'  m_ChildStateMachines: []\n  m_AnyStateTransitions: []\n  m_EntryTransitions: []\n  m_StateMachineTransitions: {}\n  m_StateMachineBehaviours: []\n  m_AnyStatePosition: {x: 50, y: 20, z: 0}\n  m_EntryPosition: {x: 50, y: 120, z: 0}\n  m_ExitPosition: {x: 800, y: 120, z: 0}\n  m_ParentStateMachinePosition: {x: 800, y: 20, z: 0}\n  m_DefaultState: {fileID: '+str(default)+'}\n')
  layer=re.sub(r'm_StateMachine: .*','m_StateMachine: {fileID: '+str(smid)+'}',layer);newlayers.append(layer)
  weights.append(1 if li==0 else float(re.search(r'm_DefaultWeight: (.*)',layer)[1]))
 assert set(mapping)=={n for n,path,sg in clips},('unassigned',set(n for n,path,sg in clips)-set(mapping))
 ctrl=setf(ctrl,'m_Name',target.stem);ctrl=p.array_transform(ctrl,'m_AnimatorLayers',lambda x:newlayers.pop(0));out.insert(0,ctrl)
 p.save(target,'%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'+''.join(out));return mapping,weights

# PC material properties with existing portable shader implementations and render policy.
material_records=[]
for src in sorted((m.source/'Material').glob('*.mat')):
 dst=m.paths[src]
 if src.stem in ('CampaignDescriptionText','NameText'):
  assert not (B/dst.relative_to(T)).exists()
  if dst.exists():dst.unlink()
  if dst.with_suffix('.mat.meta').exists():dst.with_suffix('.mat.meta').unlink()
  material_records.append({'source':src.relative_to(m.source).as_posix(),'classification':'source-only UI font material; no character consumer; raw retained'})
  continue
 data=m.rewrite(p.read(src));old=p.read(B/dst.relative_to(T))if (B/dst.relative_to(T)).exists()else None
 if old:
  data=setf(data,'m_Shader',field(old,'m_Shader'))
  data=setf(data,'m_CustomRenderQueue',field(old,'m_CustomRenderQueue'))
 else:
  data=setf(data,'m_Shader','{fileID: 10754, guid: 0000000000000000f000000000000000, type: 0}')
  data=setf(data,'m_CustomRenderQueue',3000)
 p.save(dst,data,src.with_suffix('.mat.meta'))
 material_records.append({'source':src.relative_to(m.source).as_posix(),'target':dst.relative_to(T).as_posix(),'shader':field(data,'m_Shader'),'queue':field(data,'m_CustomRenderQueue'),'sourceSha256':p.sha(src),'targetSha256':p.sha(dst),'guid':p.guid(dst)})
# Per-role PartOffset variants keep GUID and role-specific source lookup selection.
for dst in sorted((T/'Characters').glob('*/Prefabs/*_Body.mat')):
 if 'Priest'in dst.parts:continue
 old=p.read(B/dst.relative_to(T));data=p.read(T/'Shared/Material/Colored.mat')
 data=setf(data,'m_Name',dst.stem)
 for prop in ('_PartOffset','_PartTexTiling'):
  match=re.search(r'^    - '+prop+r': .*$',old,re.M)
  if match:
   value=match[0].split(': ',1)[1]
   pattern=r'^      '+prop+r': .*$'
   if re.search(pattern,data,re.M):data=re.sub(pattern,'      '+prop+': '+value,data,flags=re.M)
   else:data=data.replace('    m_Colors:\n','    m_Colors:\n      '+prop+': '+value+'\n')
 data=setf(data,'m_CustomRenderQueue',3000);p.save(dst,data)
 material_records.append({'target':dst.relative_to(T).as_posix(),'classification':'PC Colored material + preserved recipient PartOffset variant','guid':p.guid(dst),'priorSha256':p.sha(B/dst.relative_to(T)),'targetSha256':p.sha(dst)})
(R/'material-import.json').write_text(json.dumps({'records':material_records},indent=2))
catalog=[]
coverage=json.loads(p.read(R/'reviewer-controller-coverage.json'))['roster']
old_sources=json.loads(p.read(B/'Editor/AnimationSources.json'))['characters']
coverage += [{'prefab':'GameObject/'+e['name']+'.prefab','controllers':[v.removeprefix('Shared/')for v in e['controllers']],'clips':[Path(v).name for v in e['clips']]}for e in old_sources if e['name'].startswith('Longship_')]
for entry in coverage:
 source=m.source/entry['prefab'];name=source.stem;target=m.paths[source];old=p.read(B/target.relative_to(T));raw=p.read(source);docs=p.blocks(raw);gopath,trpaths=hierarchy(docs);valid=set(trpaths.values());clips=[]
 for filename in entry['clips']:
  src=m.source/'AnimationClip'/filename;dst=target.parent.parent/'Animations'/filename
  data=p.read(m.paths[src])
  if name.startswith('Longship_')and src.stem.startswith('Longship_Ui_'):
   child=next(gopath[fid(field(d,'m_GameObject'))]for k,i,d in docs if k==95 and gopath[fid(field(d,'m_GameObject'))])
   changes={}
   def prefix(item):
    q=re.search(r'^    path: *(.*)$',item,re.M)
    if q:
     before=q[1];after=child+'/'+before;changes[zlib.crc32(before.encode())]=zlib.crc32(after.encode());item=item.replace('path: '+before,'path: '+after)
    return item
   for key in ['m_FloatCurves','m_EditorCurves']:data=p.array_transform(data,key,prefix)
   data=p.array_transform(data,'genericBindings',lambda item:re.sub(r'path: (\d+)',lambda q:'path: '+str(changes.get(int(q[1]),int(q[1]))),item),4)
  data=adapt(data,valid,name+'/'+src.stem);p.save(dst,data);clips.append((src.stem,dst,m.remap[m.orig_guid[src]]))
 cs=m.paths[m.source/entry['controllers'][0]];cp=target.with_name(name+'_Preview.controller');controller_data=p.read(cs)
 if name.startswith('Longship_'):
  ui=p.read(m.paths[m.source/entry['controllers'][1]]);ui_ids={i:state_id('shipui'+str(i))for k,i,d in p.blocks(ui)if k!=91}
  ui=re.sub(r'(fileID: |&)(-?\d+)',lambda q:q[1]+str(ui_ids.get(int(q[2]),int(q[2]))),ui);uilayers=[]
  p.array_transform(next(d for k,i,d in p.blocks(ui)if k==91),'m_AnimatorLayers',lambda x:uilayers.append(x.replace('m_Name: Base Layer','m_Name: Ship UI'))or x)
  cd=p.blocks(controller_data);cc=next(d for k,i,d in cd if k==91);mark=re.search(r'^  m_AnimatorLayers:.*\n',cc,re.M);stop=len(cc)
  cc=cc[:stop]+''.join(uilayers) if cc.rstrip().endswith('m_Controller: {fileID: 9100000}')else cc
  controller_data=controller_data.replace(next(d for k,i,d in cd if k==91),cc)+''.join(d for k,i,d in p.blocks(ui)if k!=91)
 mapping,weights=controller(controller_data,clips,cp)
 keep={i for k,i,d in docs if k in p.KEEP and not(k==95 and name.startswith('Longship_')and gopath[fid(field(d,'m_GameObject'))])};out=[];old_docs=p.blocks(old);helpers=[(i,d)for k,i,d in old_docs if k==114 and re.search(r'guid: (dfc9a3ef295ac73428753dc4b14ba83a|62a61eee74cb1f04a82edd4a8abe9460)',d)]
 root=next(i for k,i,d in docs if k==1 and gopath.get(i)=='' )
 if name in ('English_Archer','Viking_Archer','Viking_TankArcher'):
  hi=733333333333333331
  hd='--- !u!114 &'+str(hi)+'\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: '+str(root)+'}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {fileID: 11500000, guid: '+p.AIM_TARGET+', type: 3}\n  m_Name: \n  m_EditorClassIdentifier: \n  aimInterpolator: 0\n'
  helpers.append((hi,hd))
 anim=next(i for k,i,d in docs if k==95 and fid(field(d,'m_GameObject'))==root)
 old_by_go={fid(field(d,'m_GameObject')):d for k,i,d in old_docs if k==212}
 for k,i,d in docs:
  if i not in keep:continue
  if k==1:
   d=re.sub(r'^  - component: \{fileID: (-?\d+)\}\n',lambda q:q[0]if int(q[1])in keep else'',d,flags=re.M)
   d=setf(d,'m_Layer',0);d=setf(d,'m_TagString','Untagged')
   if i==root:d=d.replace('  m_Layer:', ''.join('  - component: {fileID: '+str(hi)+'}\n'for hi,hd in helpers)+'  m_Layer:',1)
  if k==95:d=setf(d,'m_Controller','{fileID: 9100000, guid: '+p.guid(cp)+', type: 2}');d=setf(d,'m_ApplyRootMotion',0);d=setf(d,'m_CullingMode',0)
  if k==212:
   prior=old_by_go.get(fid(field(d,'m_GameObject')))
   if prior:
    mat=re.search(r'  m_Materials:\n(?:  - .*\n)+',prior);d=re.sub(r'  m_Materials:\n(?:  - .*\n)+',mat[0],d)
    d=setf(d,'m_SortingOrder',field(prior,'m_SortingOrder'))
  # Portable billboards have no native script to remove random static body yaw.
  if k==4 and trpaths[i]=='BodyAnim/BodySprite':d=setf(d,'m_LocalRotation','{x: 0, y: 0, z: 0, w: 1}')
  out.append(m.rewrite(d))
 names=sorted(mapping);default=next((n for n in names if n.endswith('_Idle')and mapping[n][0]==0),next((n for n in names if n.endswith('_Wave')),names[0]))
 for hi,d in helpers:
  if 'dfc9a3ef295ac73428753dc4b14ba83a'in d:
   for key,vals in [('actions',names),('actionStatePaths',[mapping[n][1]for n in names]),('defaultLayerWeights',weights)]:
    d=re.sub(r'^  '+key+r':[^\n]*\n(?:  - [^\n]*\n)*','  '+key+':\n'+''.join('  - '+str(v)+'\n'for v in vals),d,flags=re.M)
   d=setf(d,'actionLayers',''.join(struct.pack('<i',mapping[n][0]).hex()for n in names));d=setf(d,'defaultAction',default);d=setf(d,'animator','{fileID: '+str(anim)+'}')
  out.append(d)
 p.save(target,raw[:raw.index('--- !u!')]+''.join(out),source.with_suffix('.prefab.meta'))
 catalog.append({'name':name,'prefab':target.relative_to(T).as_posix(),'previewController':cp.relative_to(T).as_posix(),'animations':[{'name':n,'path':path.relative_to(T).as_posix(),'layer':mapping[n][0],'state':mapping[n][1]}for n,path,sg in clips],'sourceControllers':entry['controllers']})
 print(name,len(clips),'actions',len(weights),'layers')
p.save(T/'Editor/AnimationSources.json',json.dumps({'characters':[{'name':c['name'],'clips':['Shared/AnimationClip/'+a['name']+'.anim'for a in c['animations']],'controllers':['Shared/'+v for v in c['sourceControllers']]}for c in catalog]},indent=2)+'\n')
p.save(T/'PCCharacterCatalog.json',json.dumps({'schemaVersion':1,'source':str(m.source),'characters':catalog},indent=2)+'\n')
(R/'recipient-binding-exclusions.json').write_text(json.dumps({'exclusions':excluded},indent=2))
print('PC RECIPIENTS COMPLETE',len(catalog),sum(len(c['animations'])for c in catalog))
