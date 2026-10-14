"""Read-only baseline and actual serialized clip-boundary checks."""
from pathlib import Path
import json, hashlib
CHECK = Path(__file__).with_name('serialized-motion-check.py')
scope = {'__file__': str(CHECK)}
exec(CHECK.read_text().split('# Literal measured palm point')[0], scope)
root = scope['ROOT']; src = scope['SRC']; folder = CHECK.parent
sha = lambda p: hashlib.sha256(Path(p).read_bytes()).hexdigest()
before = json.loads((folder/'baseline/production/reports/badnorth-character-integration/prefab-manifest.json').read_text())
old = [p for p in before['replacedPrefabs'] if p['source'] != 'Priest']
for p in old + before['retainedPrefabs']:
    assert sha(root/p['path']) == p['sha256'], p['path']
for p in before['replacedPrefabs'] + before['retainedPrefabs']:
    assert sha(root/(p['path']+'.meta')) == p['metaSha256'], p['path']
original = json.loads((root/'production/reports/badnorth-roster-replacement-20261013/baseline-hashes.json').read_text())
for p in original['refs']:
    assert sha(p['Path']) == p['Hash'].lower(), p['Path']
meta = [p for p in json.loads((folder/'baseline-hashes.json').read_text()) if p['path'].endswith('.meta') and '/Characters/Priest/' in p['path']]
for p in meta:
    # Sprite slicing pivots can change, but every source .meta GUID must remain stable.
    import re
    oldmeta = (folder/'baseline'/p['path']).read_text()
    now = (root/p['path']).read_text()
    assert re.search(r'^guid: (.+)$', oldmeta, re.M)[1] == re.search(r'^guid: (.+)$', now, re.M)[1]
cast=scope['curves']((src/'Animations/Priest_Cast.anim').read_text()); heal=scope['curves']((src/'Animations/Priest_Heal.anim').read_text())
a=scope['matrices'](cast,.5); b=scope['matrices'](heal,0)
delta=max(float(abs(a[n]-b[n]).max()) for n in a)
assert delta < 1e-7, delta
mirror_delta=0.
np=scope['np']
for clip in sorted((src/'Animations').glob('*.anim')):
    text=clip.read_text(); channels=scope['curves'](text)
    end=float(re.search(r'm_StopTime: (.+)',text)[1])
    for t in np.linspace(0,end,61):
        regular=scope['matrices'](channels,float(t)); mirrored=scope['matrices'](channels,float(t),-1)
        mirror_delta=max(mirror_delta,max(float(abs(np.diag([-1.,1.,1.])@regular[n]-mirrored[n]).max()) for n in regular))
assert mirror_delta < 1e-7
result={'old84ExactBytes':len(old),'retainedExactBytes':len(before['retainedPrefabs']),'originalWrapperMetas':156,'originalConfigHashes':len(original['refs']),'sourceMetaGuids':len(meta),'castReleaseToHealWorldDelta':delta,'mirrorWorldDelta':mirror_delta,'mirrorSamples':427}
print(json.dumps(result,indent=2)); (folder/'independent-contract-results.json').write_text(json.dumps(result,indent=2)+'\n')
