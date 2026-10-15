"""Independent final-file checks; no Unity or asset writes."""
import importlib.util
import json
import hashlib
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
REPORT = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location('final_rig', ROOT / 'production/scripts/badnorth-priest-rig-qa.py')
Q = importlib.util.module_from_spec(spec)
spec.loader.exec_module(Q)
rig = Q.Rig()
summary = {}
for name in ('ShoulderSocketLeft', 'ShoulderSocketRight'):
    assert rig.policy['bonePaths'][name] in rig.nodes, name
for action in ('Idle', 'Run', 'Walk', 'Cast', 'Heal', 'Hit', 'Death'):
    clip = rig.clip(action)
    bindings = [(p, attr) for p, attr, keys in clip['curves']]
    assert len(bindings) == len(set(bindings)), (action, 'duplicate binding')
    for path in rig.nodes:
        if path.split('/')[-1] in ('ShoulderSocketLeft', 'ShoulderSocketRight'):
            assert not any(p == path for p, _ in bindings), (action, 'socket animated', path)
            continue
        for attr in ('position', 'rotation', 'scale'):
            assert (path, attr) in bindings, (action, path, attr)
    # These attachment offsets must not jump back to the old prefab position
    # when Unity starts evaluating a clip. Rotation remains animated normally.
    for name in ('ShoulderLeft', 'ShoulderRight', 'ArmLeft', 'ArmRight', 'HandGrip'):
        path = rig.policy['bonePaths'][name]
        keys = next(keys for p, attr, keys in clip['curves'] if p == path and attr == 'position')
        assert all(max(abs(a-b) for a,b in zip(values, rig.nodes[path]['position'])) < 1e-7 for _,values,_,_ in keys), (action, name, 'rest offset overwritten')
    error = 0
    for n in range(121):
        state, matrices = rig.sample(clip, clip['length'] * n / 120)
        palm = rig.sprite_point(matrices, 'ArmRight', *rig.policy['semanticAnchors']['rightHandAtlasPixel'])
        hand = Q.point(matrices[rig.policy['semanticAnchors']['handGripPath']])
        staff = Q.point(matrices[rig.policy['semanticAnchors']['staffGripPath']])
        error = max(error, math.dist(palm, hand), math.dist(hand, staff))
    assert error < 1e-7, (action, 'grip', error)
    summary[action] = {'bindings': len(bindings), 'samples': 121, 'gripMaxError': error}
for row in json.loads((REPORT / 'reviewer-user-materials-before.json').read_text(encoding='utf-8-sig')):
    assert hashlib.sha256((ROOT / row['path']).read_bytes()).hexdigest() == row['sha256'], row['path']
summary['preExistingModifiedMaterialsPreserved'] = 111
wrappers = [row['path'] for row in json.loads((REPORT / 'baseline-hashes.json').read_text(encoding='utf-8-sig')) if '/AddressablesContent/' in row['path'] and row['path'].endswith('.prefab')]
assert len(wrappers) == 6
for relative in wrappers:
    docs = Q.I.documents((ROOT / relative).read_text(encoding='utf-8-sig'))
    names = Q.I.gameobjects(docs)
    for socket, shoulder in [('ShoulderSocketLeft', 'ShoulderLeft'), ('ShoulderSocketRight', 'ShoulderRight')]:
        tid = Q.I.transform(docs, names[socket])
        transform = docs[tid][1]
        source = rig.nodes[rig.policy['bonePaths'][socket]]
        assert Q.vec(Q.I.scalar(transform, 'm_LocalPosition')) == source['position'], (relative, socket)
        child = docs[Q.I.transform(docs, names[shoulder])][1]
        assert Q.I.reference(child, 'm_Father') == tid, (relative, shoulder)
summary['wrappersWithMatchingStaticSockets'] = len(wrappers)
summary['scope'] = 'Serialized binding/rest-offset/grip checks only; visual quality is separate.'
(REPORT / 'reviewer-serialized-results.json').write_text(json.dumps(summary, indent=2) + '\n', encoding='utf-8')
print(json.dumps(summary, indent=2))
