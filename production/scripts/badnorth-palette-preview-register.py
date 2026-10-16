"""Append only Palette_Demo to the existing preview list; preserve all bytes."""
from pathlib import Path
import re,json,hashlib
ROOT=Path(__file__).resolve().parents[2]
A=ROOT/'Client/Assets/BadNorthReusable';OUT=ROOT/'production/reports/badnorth-palette-20261016'
scene=A/'BadNorthPreview.unity';prefab=A/'GeneratedHeroes/Palette_Demo/Palette_Demo_Animated.prefab'
before=scene.read_bytes();text=prefab.read_text()
docs={int(i):(int(k),body)for k,i,body in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',text,re.M|re.S)}
roottransform=next(b for k,b in docs.values()if k==4 and re.search(r'm_Father: \{fileID: 0\}',b))
rootid=int(re.search(r'm_GameObject: \{fileID: (\d+)\}',roottransform)[1])
guid=re.search(r'^guid: (\w+)',prefab.with_name(prefab.name+'.meta').read_text(),re.M)[1]
assert guid.encode() not in before,'Already registered; refusing repeat'
block=re.search(rb'  prefabs:\r?\n((?:  - \{fileID: [^\r\n]+\}\r?\n)+)',before)
assert block,'Missing serialized prefab list'
newline=b'\r\n'if b'\r\n'in block[0]else b'\n'
line=('  - {fileID: '+str(rootid)+', guid: '+guid+', type: 3}').encode()+newline
baseline=OUT/'preview-before-palette-demo.unity';assert not baseline.exists(),'Baseline exists'
baseline.write_bytes(before)
after=before[:block.end()]+line+before[block.end():];assert after.replace(line,b'',1)==before
scene.write_bytes(after)
report=dict(rootFileID=rootid,guid=guid,oldReferences=len(re.findall(rb'guid:',block[1])),newReferences=len(re.findall(rb'guid:',block[1]))+1,appendOnly=True,beforeSHA256=hashlib.sha256(before).hexdigest(),afterSHA256=hashlib.sha256(after).hexdigest())
(OUT/'preview-palette-demo-validation.json').write_text(json.dumps(report,indent=2));print(report)
