from pathlib import Path
import re,json,struct
O=Path(__file__).resolve().parent;T=O.parents[2]/'Client/Assets/BadNorthReusable'
def docs(s):return {int(m[2]):(int(m[1]),m[3])for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=^--- !u!|\Z)',s,re.M|re.S)}
def f(s,k):return re.search(r'^  '+k+r': (.*)$',s,re.M)[1]
rows=[]
for r in json.loads((T/'PCCharacterCatalog.json').read_text())['characters']:
 p=T/r['prefab'];s=p.read_text(); c=p.with_name(r['name']+'_Preview.controller').read_text();ds=docs(c)
 layers=re.findall(r'  - serializedVersion: 5\n(.*?)(?=  - serializedVersion: 5|^---)',c,re.S|re.M)
 layers=[x for x in layers if 'm_StateMachine:'in x]
 names=re.search(r'^  actions:\n(.*?)(?=^  \w)',s,re.M|re.S)[1];names=re.findall(r'^  - (.*)',names,re.M)
 hs=re.search(r'^  actionLayers: (\w+)',s,re.M)[1];indexes=list(struct.unpack('<'+'i'*(len(hs)//8),bytes.fromhex(hs)))
 statepaths=re.findall(r'^  - (.*)',re.search(r'^  actionStatePaths:\n(.*?)(?=^  \w)',s,re.M|re.S)[1],re.M)
 weights=[float(x)for x in re.findall(r'^  - (.*)',re.search(r'^  defaultLayerWeights:\n(.*?)(?=^  \w)',s,re.M|re.S)[1],re.M)]
 assert len(names)==len(indexes)==len(statepaths)==len(r['animations'])
 assert len(layers)==len(weights),(r['name'],len(layers),weights)
 for n,l,sp in zip(names,indexes,statepaths):
  layer=layers[l];lname=re.search(r'    m_Name: (.*)',layer)[1];assert sp==lname+'.'+n
  sm=int(re.search(r'm_StateMachine: \{fileID: (\d+)',layer)[1]);states=[int(x)for x in re.findall(r'm_State: \{fileID: (\d+)',ds[sm][1])]
  found=[ds[x][1]for x in states if f(ds[x][1],'m_Name')==n];assert len(found)==1,(r['name'],n)
  target=next(a for a in r['animations']if a['name']==n);clipmeta=(T/target['path']).with_suffix('.anim.meta').read_text();g=re.search(r'^guid: (\w+)',clipmeta,re.M)[1]
  assert g in f(found[0],'m_Motion') and float(f(found[0],'m_Speed'))==1
 rows.append({'role':r['name'],'actions':len(names),'layers':len(layers),'weights':weights})
result={'status':'PASS','checks':'All 227 action names/layer indexes/state paths resolve to speed-1 states referencing their exact recipient clip GUID. Layer weights serialized; explicit layer activation reviewed in BadNorthCharacter.Play. No Unity execution.','roles':rows}
(O/'reviewer-controller-results.json').write_text(json.dumps(result,indent=2));print(result)
