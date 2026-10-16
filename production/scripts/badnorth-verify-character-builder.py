"""Read-only final builder integrity checks; no Unity, no writes."""
from pathlib import Path
import json,re,hashlib
from PIL import Image
import numpy as np
R=Path('D:/Nb');A=R/'Client/Assets/BadNorthReusable';O=R/'production/reports/badnorth-character-builder-20261016'
protected=json.loads((O/'reviewer-user-baseline.json').read_text())
for row in protected:assert hashlib.sha256((R/row['path']).read_bytes()).hexdigest()==row['sha256'],row['path']
gear=json.loads((A/'Editor/CharacterEquipmentCatalog.json').read_text())['options'];assert len(gear)==15
for row in gear:assert (R/'Client'/row['asset']).exists(),row
assert sum(r['sourceLevel']>0 for r in gear)==12
scene=(A/'BadNorthPreview.unity').read_text();assert scene.count('guid: 305f0d77d6b6786bb474c3061f7bf172')==1
prefab=A/'GeneratedHeroes/MyHero_Repaired/MyHero_Repaired_Animated.prefab';text=prefab.read_text();assert 'm_ObjectHideFlags: 61' not in text
assert 'm_Sprite: {fileID: 21300000, guid: dc491e673dc55e81b2452d616a27079f, type: 3}' in text
index={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1] for p in A.rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(),re.M)}
for p in [prefab,*prefab.parent.rglob('*.mat')]:
 for g in re.findall(r'guid: (\w+)',p.read_text()):assert g in index or g.startswith('0000000000000000'),(p,g)
parts=np.asarray(Image.open(prefab.parent/'Parts.png'));fixture=np.asarray(Image.open(O/'cpu-reference/Beanie_0.png'));assert np.array_equal(parts,fixture)
metrics=json.loads((O/'repaired-full-idle.json').read_text())['frames'];assert len(metrics)==4 and all(x['bodyPixels']>1000 and x['shieldTrianglePixels']>100 for x in metrics)
source=(A/'Editor/BadNorthHeroCreator.cs').read_text();assert 'GL.GetGPUProjectionMatrix' not in source and 'BakeLookup' in source and 'SaveAsPrefabAsset' in source
print(json.dumps(dict(status='PASS_OFFLINE',protectedFiles=len(protected),equipmentOptions=len(gear),nativeLevelOptions=12,fullIdleFrames=4,previewRegistered=True,unityRun=False),indent=2))
