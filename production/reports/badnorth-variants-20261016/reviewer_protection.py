"""Read-only independent protection audit for variants. No Unity execution."""
from pathlib import Path
import json,hashlib
O=Path(__file__).parent;R=Path('D:/Nb')
before=json.loads((O/'reviewer-protection-baseline.json').read_text())
changed=[];missing=[];allowed=[]
for path,digest in before.items():
 p=R/path
 if not p.exists():missing.append(path)
 elif hashlib.sha256(p.read_bytes()).hexdigest()!=digest:
  if path=='Client/Assets/BadNorthReusable/GeneratedHeroes/README.md':allowed.append(path)
  else:changed.append(path)
result={'status':'PASS'if not changed and not missing else 'REVIEW_CHANGES','baselineFiles':len(before),'changed':changed,'missing':missing,'authorizedDocumentationChanges':allowed,'note':'Existing source and generated assets only; new output files allowed. This does not execute Unity.'}
(O/'reviewer-protection-results.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))

