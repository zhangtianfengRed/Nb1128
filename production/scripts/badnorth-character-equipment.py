"""Import missing PC LevelMesh assets and index actual compatible equipment."""
from pathlib import Path
import json,re,hashlib,shutil
ROOT=Path('D:/Nb/Client/Assets/BadNorthReusable');RAW=Path('D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets')
REPORT=Path('D:/Nb/production/reports/badnorth-character-builder-20261016')
levels=json.loads((REPORT/'reviewer-native-levels.json').read_text())
staged=json.loads(Path('D:/BadNorth_PC_Extract/portable-sprites/manifest.json').read_text())['sprites']
paths={'English_Archer':'BounceAnim/BowAimer/BowAnim/Bow','English_SwordShield':'BounceAnim/ShieldAimer/ShieldAnim/Shield','English_Spear':'BounceAnim/SpearAim/SpearAnim/Spear_0','English_Standard':'BounceAnim/Standard/Billboard/Flagpole'}
rawmesh={re.search(r'guid: (\w+)',p.read_text())[1]:Path(str(p)[:-5]) for p in (RAW/'Mesh').glob('*.meta')}
options=[];imported=[]
for entry in levels:
 unit=entry['sourcePrefab'][:-7]
 for tier,ref in enumerate(entry['references']):
  if entry['component']=='LevelMesh':
   source=rawmesh[ref['guid']];dest=ROOT/'Shared/Models'/source.name
   if not dest.exists():
    dest=ROOT/'CharacterParts/Equipment/Models'/source.name;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(source,dest)
    guid=hashlib.md5(('BadNorthPC:Equipment:'+source.name).encode()).hexdigest();Path(str(dest)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {guid}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 4300000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n');imported.append(dest.relative_to(ROOT).as_posix())
  else:
   sprite=next(s for s in staged if any(r['guid']==ref['guid'] and r['fileID']==ref['fileID'] for r in s['rawReferences']));dest=ROOT/'Shared/RebuiltSprites'/(sprite['name']+'.png');assert dest.exists()
  options.append(dict(unit=unit,label=['初级','老兵','精英'][tier],path=paths[unit],asset='Assets/BadNorthReusable/'+dest.relative_to(ROOT).as_posix(),kind='mesh' if entry['component']=='LevelMesh' else 'sprite',source=ref,sourceLevel=tier+1))
# Keep the original full variant assets for cross-family compatible bow / round shield leaves.
for unit,group in [('Viking_Archer','bow'),('Viking_TankArcher','bow'),('Viking_SwordShield','shield')]:
 p=ROOT/'Characters'/unit/'Prefabs'/(unit+'.prefab');s=p.read_text();g=re.search(r'm_Mesh: \{fileID: 4300000, guid: (\w+)',s)[1]
 dest=next(Path(str(m)[:-5]) for m in (ROOT/'Shared/Models').glob('*.meta') if 'guid: '+g in m.read_text())
 path=paths['English_Archer' if group=='bow' else 'English_SwordShield']
 options.append(dict(unit=unit,label={'Viking_Archer':'维京弓','Viking_TankArcher':'维京重弓','Viking_SwordShield':'维京圆盾'}[unit],path=path,asset='Assets/BadNorthReusable/'+dest.relative_to(ROOT).as_posix(),kind='mesh',sourceLevel=0))
for o in options:o['family']='bow' if 'Archer' in o['unit'] else 'shield' if 'SwordShield' in o['unit'] else o['unit']
random=json.loads(Path('D:/Nb/production/reports/badnorth-variant-audit-20261016/random-mesh-evidence.json').read_text())
for entry in random:
 dest=ROOT/entry['target'];assert dest.exists()
 options.append(dict(unit='Viking_Berserker',family='Viking_Berserker',label='狂战士盾 '+re.search(r'_(\d+)\.asset$',dest.name)[1],path='BounceAnim/ShieldAimer/ShieldAnim/Shield',asset='Assets/BadNorthReusable/'+entry['target'],kind='mesh',sourceLevel=0,sourceGuid=entry['sourceGuid']))
dest=ROOT/'Editor/CharacterEquipmentCatalog.json';dest.write_text(json.dumps(dict(options=options),ensure_ascii=False,indent=2));Path(str(dest)+'.meta').write_text('fileFormatVersion: 2\nguid: 35fef216b1f854ca88bd29ea1f533bba\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
(REPORT/'equipment-import.json').write_text(json.dumps(dict(imported=imported,options=options),ensure_ascii=False,indent=2));print(json.dumps(dict(imported=imported,options=len(options))))
