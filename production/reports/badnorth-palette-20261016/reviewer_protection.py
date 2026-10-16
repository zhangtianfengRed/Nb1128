"""Read-only preservation check. New files allowed; no blanket old asset exceptions."""
from pathlib import Path
import hashlib,json
O=Path(__file__).parent;R=Path('D:/Nb');results=[]
for file in ['reviewer-old-assets-baseline.json','reviewer-old-json-baseline.json']:
 baseline=json.loads((O/file).read_text());changed=[];missing=[]
 for path,digest in baseline.items():
  p=R/path
  if not p.exists():missing.append(path)
  elif hashlib.sha256(p.read_bytes()).hexdigest()!=digest:changed.append(path)
 results.append({'baseline':file,'count':len(baseline),'changed':changed,'missing':missing})
(O/'reviewer-protection-results.json').write_text(json.dumps({'status':'PASS'if not any(r['changed']or r['missing']for r in results)else 'REVIEW_CHANGES','groups':results},indent=2));print(json.dumps(results,indent=2))
