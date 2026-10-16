"""Read-only v3 source/recipe/lookup/reference checks. Never launches Unity."""
from pathlib import Path
import re,json,hashlib
import numpy as np
from PIL import Image
R=Path('D:/Nb');A=R/'Client/Assets/BadNorthReusable';O=R/'production/reports/badnorth-variants-20261016'
protected=json.loads((O/'reviewer-protection-baseline.json').read_text())
allowed_documents={'Client/Assets/BadNorthReusable/GeneratedHeroes/README.md'}
for p,h in protected.items():
 if p.replace('\\','/') in allowed_documents:continue
 assert (R/p).exists() and hashlib.sha256((R/p).read_bytes()).hexdigest()==h,p
catalog=json.loads((A/'Editor/CharacterEquipmentCatalog.json').read_text())['options'];assert len(catalog)==23
berserk=[x for x in catalog if x['family']=='Viking_Berserker'];assert len(berserk)==8
source=json.loads((O.parent/'badnorth-variant-audit-20261016/random-mesh-evidence.json').read_text());assert {x['asset'].split('BadNorthReusable/')[1] for x in berserk}=={x['target'] for x in source}
for x in catalog:assert (R/'Client'/x['asset']).exists(),x
diffs=[]
for identity in ['minion','hero']:
 for helmet in ['Pointy','Kettle','Square','Beanie','Round']:
  for level in range(3):
   actual=np.asarray(Image.open(O/f'cpu-{identity}/{helmet}_{level}.png'))[2:,:64].astype(int);expected=np.asarray(Image.open(O/f'reference-{identity}/reference-{helmet}-{level}.png')).astype(int);d=int(np.max(np.abs(actual-expected)));assert d<=1,(identity,helmet,level,d);diffs.append(d)
examples=json.loads((O/'variant-examples.json').read_text())['examples'];scene=(A/'BadNorthPreview.unity').read_text();index={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1] for p in A.rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(),re.M)}
for row in examples:
 p=A/row['prefab'];recipe=json.loads((p.parent/'Recipe.json').read_text());assert recipe['version']==3
 assert scene.count('guid: '+row['guid'])==1,row['name']
 for q in [p,*p.parent.rglob('*.mat'),*p.parent.rglob('*.asset')]:
  for g in re.findall(r'guid: (\w+)',q.read_text()):assert g in index or g.startswith('0000000000000000'),(q,g)
 if row['recipe']['scaleMode']==2:
  text=p.read_text();assert 'x: 1.255, y: 1.255, z: 1.255' in text;assert abs(row['flagCompensation']*row['scale']-1.12)<1e-6
rules=(A/'Editor/BadNorthCharacterVariantRules.cs').read_text();assert '1.2f,1.225f,1.245f,1.255f' in rules and 'max==0' in rules and 'hero?min-1:min' in rules
creator=(A/'Editor/BadNorthHeroCreator.cs').read_text();assert 'PrepareForSave()' in creator and 'flag.Sample((float)now)' in creator and 'cam.orthographicSize=viewSize' in creator and 'loaded.scaleMode=0' in creator
render=json.loads((O/'fixed-scale-bodies.json').read_text())['samples'];assert render[2]['height']>render[1]['height']>0
print(json.dumps(dict(status='PASS_OFFLINE',baselineFiles=len(protected),allowedDocumentChanges=sorted(allowed_documents),equipment=23,randomShields=8,identityFixtures=30,maxChannelError=max(diffs),examples=len(examples),fixedScaleHeights=[r['height'] for r in render],unityRun=False),indent=2))
