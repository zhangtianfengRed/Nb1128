"""Read-only leader closeout checks; never invokes Unity or rewrites assets."""
from pathlib import Path
import hashlib
import json

out = Path(__file__).resolve().parent
root = out.parents[2]
scene_path = 'Client/Assets/BadNorthReusable/BadNorthPreview.unity'
baseline = json.loads((out / 'reviewer-old-assets-baseline.json').read_text())
baseline.update(json.loads((out / 'reviewer-old-json-baseline.json').read_text()))
changed = [p for p, h in baseline.items()
           if not (root / p).is_file() or hashlib.sha256((root / p).read_bytes()).hexdigest() != h]
assert changed == [scene_path], changed
before = (out / 'before-BadNorthPreview.unity.txt').read_bytes()
assert hashlib.sha256(before).hexdigest() == baseline[scene_path]
after = (root / scene_path).read_bytes()
new_guid = b'1e2dba8bc3025f9ab81d03dd2bb9b0b6'
lines = after.splitlines(keepends=True)
added = [line for line in lines if new_guid in line]
assert len(added) == 1 and b'1709254077376921' in added[0]
assert b''.join(line for line in lines if new_guid not in line) == before
cases = json.loads((out / 'palette-model-results.json').read_text())['results']
assert len(cases) == 48
for case in cases:
    assert case['defaultExact'] and case['alphaExact'], case['name']
    assert case['whiteMaxChroma'] == 0 and case['singleRegionUnaffectedMaxError'] == 0, case['name']
print(json.dumps({'status': 'PASS_OFFLINE', 'protectedAssetsAndJson': len(baseline),
                  'onlyExistingAssetChange': 'exact one-line Preview registration',
                  'paletteCases': len(cases), 'unityExecuted': False}, indent=2))
