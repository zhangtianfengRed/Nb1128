from pathlib import Path
import re,json
O=Path(__file__).parent;rows=[]
for folder in Path('Client/Assets/BadNorthReusable/GeneratedHeroes').glob('Variants_*Standard*'):
 if not folder.is_dir():continue
 recipe=json.loads((folder/'Recipe.json').read_text());s=next(folder.glob('*.prefab')).read_text();ds={int(i):(int(k),b)for k,i,b in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',s,re.M|re.S)}
 def ref(b,k):return int(re.search(r'^  '+k+r': \{fileID: (\d+)',b,re.M)[1])
 ts={i:b for i,(k,b)in ds.items()if k==4}
 def path(i):
  b=ts[i];dad=ref(b,'m_Father');name=re.search(r'^  m_Name: (.*)',ds[ref(b,'m_GameObject')][1],re.M)[1];return (path(dad)+'/'+name).strip('/')if dad else ''
 scales={path(i):{k:float(v)for k,v in re.findall(r'([xyz]): ([\d.eE+-]+)',re.search(r'^  m_LocalScale: (.*)',b,re.M)[1])}for i,b in ts.items()}
 normal=1+(recipe['squadLevel']-1)*.06;wanted=[1.2,1.225,1.245,1.255][recipe['squadLevel']]if recipe['scaleMode']==2 else normal
 assert all(abs(v-wanted)<1e-6 for v in scales[''].values());pole=scales['BounceAnim/Standard/Billboard'];expect=normal/wanted if recipe['scaleMode']==2 else 1
 assert all(abs(v-expect)<1e-6 for v in pole.values())
 rows.append({'example':folder.name,'rootScale':scales[''],'poleLocalScale':pole,'netPoleScale':wanted*expect})
(O/'reviewer-example-scale-results.json').write_text(json.dumps(rows,indent=2));print(json.dumps(rows,indent=2))
