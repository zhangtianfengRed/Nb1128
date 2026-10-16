from pathlib import Path
import re,json
T=Path('D:/Nb/Client/Assets/BadNorthReusable');O=Path(__file__).parent
rows=[]
for r in json.loads((T/'PCCharacterCatalog.json').read_text())['characters']:
 if r['name'].startswith('Longship'):continue
 s=(T/r['prefab']).read_text();ds={int(i):(int(k),b)for k,i,b in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',s,re.M|re.S)}
 def f(b,k):return re.search(r'^  '+k+r': *(.*)',b,re.M)[1]
 def ref(b,k):return int(re.search(r'fileID: (\d+)',f(b,k))[1])
 ts={i:b for i,(k,b)in ds.items()if k==4};gt={ref(b,'m_GameObject'):i for i,b in ts.items()}
 def path(i):
  b=ts[i];dad=ref(b,'m_Father');return (path(dad)+'/'+f(ds[ref(b,'m_GameObject')][1],'m_Name')).strip('/')if dad else ''
 render=[]
 for i,(k,b)in ds.items():
  if k not in (23,212):continue
  p=path(gt[ref(b,'m_GameObject')]);row={'path':p,'rendererClass':k,'materials':re.findall(r'guid: (\w+)',re.search(r'^  m_Materials:.*?\n(.*?)(?=^  \w)',b,re.M|re.S)[1])}
  if k==212:row['sprite']=f(b,'m_Sprite')
  else:
   mf=next((d for c,d in ds.values()if c==33 and ref(d,'m_GameObject')==ref(b,'m_GameObject')),None);row['mesh']=f(mf,'m_Mesh')if mf else None
  render.append(row)
 rows.append({'role':r['name'],'renderers':render})
(O/'reviewer-equipment-renderers.json').write_text(json.dumps(rows,indent=2));print([(r['role'],[(x['path'],x['rendererClass'])for x in r['renderers']if x['path']!='ShadowAnim/Shadow'])for r in rows])
