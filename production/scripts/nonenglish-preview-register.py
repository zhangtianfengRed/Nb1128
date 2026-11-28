"""Append frozen native works to the existing browser list, byte-preserving."""
from pathlib import Path
import re,json,hashlib
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/nonenglish-assembled-roster-20261019';scene=ROOT/'Client/Assets/BadNorthReusable/BadNorthPreview.unity';rows=json.loads((OUT/'source-contract.json').read_text());before=scene.read_bytes();block=re.search(rb'  prefabs:\r?\n((?:  - \{fileID: [^\r\n]+\}\r?\n)+)',before);assert block
assert len(rows)==16
newline=b'\r\n'if b'\r\n'in block[0]else b'\n';lines=[]
for r in rows:
 p=ROOT/'Client'/r['assetPath'];assert hashlib.sha256(p.read_bytes()).hexdigest()==r['sha256'];guid=re.search(r'^guid: (\w+)',Path(str(p)+'.meta').read_text(),re.M)[1];assert guid==r['guid'];assert guid.encode()not in before,'Already registered; refusing duplicate'
 lines.append(f"  - {{fileID: {r['rootFileID']}, guid: {guid}, type: 3}}".encode()+newline)
added=b''.join(lines);after=before[:block.end()]+added+before[block.end():];assert after[:block.end()]+after[block.end()+len(added):]==before
baseline=OUT/'preview-before-nonenglish.unity';assert not baseline.exists(),'Immutable baseline already exists';baseline.write_bytes(before);scene.write_bytes(after)
(OUT/'PREVIEW_REGISTER_VERIFY.json').write_text(json.dumps(dict(oldReferences=len(re.findall(rb'guid:',block[1])),newReferences=len(re.findall(rb'guid:',block[1]))+16,addedRoleIds=[r['id']for r in rows],appendOnly=True,priorEntriesAndAllOtherBytesExact=True,metaChanged=False,beforeSHA256=hashlib.sha256(before).hexdigest(),afterSHA256=hashlib.sha256(after).hexdigest()),indent=2));print('Appended16 native works; existing31entries and all other scene bytes preserved')
