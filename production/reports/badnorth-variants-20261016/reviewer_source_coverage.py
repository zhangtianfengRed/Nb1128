from pathlib import Path
import json,re
R=Path('D:/Nb'); O=Path(__file__).parent; T=R/'Client/Assets/BadNorthReusable'
old=json.loads((O.parent/'badnorth-character-builder-20261016/reviewer-native-level-targets.json').read_text());options=json.loads((T/'Editor/CharacterEquipmentCatalog.json').read_text())['options']
count=0
for group in old:
 for i,r in enumerate(group['references'],1):
  rows=[x for x in options if x['unit']+'.prefab'==group['sourcePrefab']and x['sourceLevel']==i];assert len(rows)==1
  assert rows[0]['asset']==r['target'].removeprefix('Client/');count+=1
expected=json.loads((O.parent/'badnorth-variant-audit-20261016/random-mesh-evidence.json').read_text());actual=[x for x in options if x['unit']=='Viking_Berserker'];assert len(actual)==len(expected)==8
for x,r in zip(actual,expected):
 assert x['sourceGuid']==r['sourceGuid'];assert x['asset']=='Assets/BadNorthReusable/'+r['target'];assert x['family']=='Viking_Berserker'
 s=(T/'Characters/Viking_Berserker/Prefabs/Viking_Berserker.prefab').read_text();assert x['path'].split('/')[-1]in re.findall(r'^  m_Name: (.*)',s,re.M)
 for clip in (T/'Characters/Viking_Berserker/Animations').glob('*.anim'):
  data=clip.read_text();section=data.split('  m_PPtrCurves:',1)[1].split('  m_SampleRate:',1)[0];assert not re.search(r'path: '+re.escape(x['path'])+r'\n',section),(clip,x)
scales=json.loads((O/'reviewer-scale-bindings.json').read_text());assert not any(x['path']in ('','BounceAnim/Standard/Billboard')for x in scales)
res={'status':'PASS_OFFLINE_SOURCE_COVERAGE','originalLevelOptions':count,'berserkerRandomOptions':len(actual),'totalEquipmentOptions':len(options),'rootAndFlagPoleScaleCurves':0,'notes':'No C# or Unity execution. Berserker shield selections cannot be overwritten by recipient PPtr animation tracks.'}
(O/'reviewer-source-coverage-results.json').write_text(json.dumps(res,indent=2));print(json.dumps(res,indent=2))

