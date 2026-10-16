from pathlib import Path
import re,json
S=Path('D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets');O=Path(__file__).parent
kinds={'760f0d92c5ae9f22479a88d37efddb4c':'LevelMesh','4c766affd81da59f0c60399961d13108':'LevelSprite'};rows=[]
for p in (S/'GameObject').glob('*.prefab'):
 ds={int(i):(int(k),b)for k,i,b in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',p.read_text(),re.M|re.S)}
 for i,(kind,b)in ds.items():
  if kind!=114:continue
  g=re.search(r'm_Script:.*guid: (\w+)',b)
  if not g or g[1]not in kinds:continue
  go=int(re.search(r'm_GameObject: \{fileID: (\d+)',b)[1]);name=re.search(r'^  m_Name: (.*)',ds[go][1],re.M)[1]
  refs=re.findall(r'^  - \{fileID: (\d+), guid: (\w+), type: (\d+)\}',b,re.M)
  rows.append({'sourcePrefab':p.name,'sourceComponentID':i,'gameObject':name,'component':kinds[g[1]],'selectionRule':'max(0,level-1)','references':[{'fileID':int(fid),'guid':guid,'type':int(t)}for fid,guid,t in refs]})
(O/'reviewer-native-levels.json').write_text(json.dumps(rows,indent=2));print(rows)
