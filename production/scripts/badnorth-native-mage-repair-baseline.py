"""One-time repair of the snapshot variable-shadowing metadata defect."""
from pathlib import Path
import json,zipfile,hashlib
ROOT=Path(__file__).resolve().parents[2];O=ROOT/'production/reports/badnorth-native-mage-20261016'
key='Client/Assets/BadNorthReusable/GeneratedHeroes/Curated_1006_Mage/Source/MageParts.png.meta';target=ROOT/key
with zipfile.ZipFile(O/'mage-before.zip')as z:original=z.read(key)
independent=json.loads((O/'reviewer-baseline.json').read_text())['files'];independent={k.replace('\\','/'):v for k,v in independent.items()}
digest=lambda data:hashlib.sha256(data).hexdigest()
assert digest(original)==independent[key]
current=target.read_bytes()
if current==original:print('Already restored to independent baseline')
else:
    records=json.loads(current);assert len(records)==7923 and records[key]==digest(original),'Unexpected current bytes; refuse repair'
    recovery=O/'recovered-miswritten-integration-baseline.json';assert not recovery.exists(),'Recovery already exists'
    recovery.write_bytes(current);target.write_bytes(original)
assert target.read_bytes()==original
(O/'metadata-repair-proof.json').write_text(json.dumps(dict(cause='snapshot baseline_path overwritten by loop variable p; fixed with dedicated baseline_path/entry_path',asset=key,restoredSHA256=digest(original),matchesIndependentBaseline=True,matchesFrozenArchive=True,activeIntegrationBaseline='reviewer-baseline.json',recoveredManifest='recovered-miswritten-integration-baseline.json'),indent=2))
print('Restored metadata exact SHA',digest(original))
