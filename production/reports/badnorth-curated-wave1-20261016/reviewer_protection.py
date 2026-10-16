"""Create once / verify immutable starting hashes; no implementation writes."""
from pathlib import Path
import hashlib,json,sys
R=Path('D:/Nb');O=Path(__file__).parent;B=O/'reviewer-baseline.json'
roots=['Client/Assets/BadNorthReusable','Client/Assets/AddressablesContent/Prefab/Fight/Unit','Client/Assets/Resources/Ref','Client/Assets/AddressableAssetsData','Client/Assets/Scripts']
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
if '--capture' in sys.argv:
 if B.exists():raise SystemExit('Refusing baseline overwrite')
 files={str(p.relative_to(R)).replace('\\','/'):sha(p) for root in roots for p in (R/root).rglob('*') if p.is_file()}
 B.write_text(json.dumps({'roots':roots,'files':files},indent=2));print('Captured',len(files))
else:
 b=json.loads(B.read_text());supp=O/'reviewer-src-baseline.json'
 if supp.exists():b['files'].update(json.loads(supp.read_text()))
 changed=[];missing=[]
 for name,h in b['files'].items():
  p=R/name
  if not p.exists():missing.append(name)
  elif sha(p)!=h:changed.append(name)
 result={'changed':changed,'missing':missing,'count':len(b['files']),'note':'No automatic exception. Every changed path requires exact authorized scope and semantic review.'}
 (O/'reviewer-protection-results.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
