"""Read-only audit of the leader's pre-task asset hashes; no Unity execution."""
from pathlib import Path
import hashlib
import json

root = Path(__file__).resolve().parents[3]
rows = json.loads(Path(__file__).with_name('protected-before.json').read_text(encoding='utf-8-sig'))
changes = []
for row in rows:
    path = root / row['path']
    if not path.is_file() or hashlib.sha256(path.read_bytes()).hexdigest() != row['sha256']:
        changes.append(row['path'])
print(json.dumps({'protectedFiles': len(rows), 'changedOrMissing': changes,
                  'status': 'PASS' if not changes else 'FAIL'}, indent=2))
raise SystemExit(bool(changes))
