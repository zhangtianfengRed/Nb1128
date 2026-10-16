from pathlib import Path
import hashlib,json
R=Path('D:/Nb');O=Path(__file__).parent;b=json.loads((O/'reviewer-baseline.json').read_text())['files'];changed=[];missing=[]
for name,h in b.items():
 p=R/name
 if not p.exists():missing.append(name)
 elif hashlib.sha256(p.read_bytes()).hexdigest()!=h:changed.append(name)
result={'count':len(b),'changed':changed,'missing':missing,'note':'Exact changes require scope review; no automatically exempt directories.'}
(O/'reviewer-protection-results.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
