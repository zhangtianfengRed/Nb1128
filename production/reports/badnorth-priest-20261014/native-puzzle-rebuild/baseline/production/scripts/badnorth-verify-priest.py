"""Read-only authored Priest sprite/animation/migration checks (requires Pillow)."""
import importlib.util
import json
import re
from pathlib import Path
from PIL import Image

SPEC = importlib.util.spec_from_file_location('priest', Path(__file__).with_name('badnorth-create-priest.py'))
P = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(P)
I = P.I
QA_SPEC = importlib.util.spec_from_file_location('rigqa', Path(__file__).with_name('badnorth-priest-rig-qa.py'))
Q = importlib.util.module_from_spec(QA_SPEC)
QA_SPEC.loader.exec_module(Q)


def main():
    root = P.DEST
    authoring = json.loads((root / 'Source/PriestAuthoring.json').read_text(encoding='utf-8'))
    atlas = root / 'Texture2D/PriestParts.png'
    image = Image.open(atlas).convert('RGBA')
    assert image.size == (1536, 1024)
    assert I.digest(atlas.read_bytes()) == authoring['atlasSha256'] == '85d857bddcb5701bc237ab1081636f8a38b0e49447b3d868ace8518514a2975e'
    meta = atlas.with_suffix('.png.meta').read_text(encoding='utf-8')
    assert '  spriteMode: 2' in meta and '    sRGBTexture: 1' in meta and '  alphaIsTransparency: 1' in meta
    assert meta.count('      spriteID: ') == 8
    for n, name in enumerate(P.PARTS):
        sprite = re.search(r'      name: ' + name + r'\n(.*?)(?=^    - serializedVersion|^    outline: \[\])', meta, re.S | re.M)[1]
        actual = [int(re.search(r'^        ' + axis + r': (\d+)$', sprite, re.M)[1]) for axis in ('x', 'y', 'width', 'height')]
        assert actual == authoring['spriteRectsBottomOrigin'][name]
        assert '      internalID: %s' % (21300000 + n) in sprite
        pivot = re.search(r'      pivot: \{x: ([0-9.]+), y: ([0-9.]+)\}', sprite)
        assert tuple(float(value) for value in pivot.groups()) == P.PIVOTS[name]
        x, y, w, h = actual
        pixels = image.crop((x, image.height - y - h, x + w, image.height - y))
        assert pixels.getchannel('A').getextrema()[1] >= 240
        row, col = n // 4, n % 4
        bounds = authoring['grid']['topBoundaries' if row == 0 else 'bottomBoundaries']
        assert bounds[col] <= x < x + w <= bounds[col + 1]
        assert row * 512 <= image.height - y - h < image.height - y <= (row + 1) * 512
    assert authoring['spriteRectsBottomOrigin']['Torso'][0] + authoring['spriteRectsBottomOrigin']['Torso'][2] > 768
    prefab = (root / 'Prefabs/Priest.prefab').read_text(encoding='utf-8')
    docs = I.documents(prefab)
    assert prefab.count('SpriteRenderer:') == 8 and 'Collider:' not in prefab
    assert prefab.count('guid: ' + I.ADAPTER) == 1 and prefab.count('guid: ' + I.CHARACTER) == 1
    ids = set(docs)
    assert {int(n) for n in re.findall(r'\{fileID: (-?\d+)\}', prefab)} - ids - {0} == set()
    names = I.gameobjects(docs)
    rig = Q.Rig()
    assert authoring['rigVersion'] == 2 and len(rig.nodes) == 18
    assert rig.nodes[authoring['bonePaths']['Staff']]['parent'] == authoring['bonePaths']['HandGrip']
    assert rig.nodes[authoring['bonePaths']['HandGrip']]['parent'] == authoring['bonePaths']['ShoulderRight']
    for path, node in rig.nodes.items():
        if path not in rig.visuals:
            assert node['scale'] == (1, 1, 1), path + ': joints must have unit scale'
    for part in P.PARTS:
        visual_name = authoring['partVisualPaths'][part].split('/')[-1]
        transform = docs[I.transform(docs, names[visual_name])][1]
        if part == 'HealSigil':
            assert '  m_LocalScale: {x: 0, y: 0, z: 0}' in transform
        renderer = next(doc for kind, doc in docs.values() if kind == 212 and I.reference(doc, 'm_GameObject') == names[visual_name])
        assert int(I.scalar(renderer, 'm_SortingOrder')) == authoring['partSortingOrders'][part]
    controller = (root / 'Prefabs/Priest_Preview.controller').read_text(encoding='utf-8')
    assert controller.count('AnimatorState:') == 7
    for action, (length, looping) in P.ACTIONS.items():
        path = root / ('Animations/Priest_' + action + '.anim')
        clip = path.read_text(encoding='utf-8')
        assert '  m_Name: Priest_' + action + '\n' in clip
        assert float(re.search(r'm_StopTime: ([0-9.]+)', clip)[1]) == length
        assert int(re.search(r'm_LoopTime: (\d+)', clip)[1]) == int(looping)
        assert clip.count('      isPPtrCurve: 0') == len(rig.nodes) * 3 + len(rig.visuals)
        assert '  m_Events: []' in clip and 'guid:' not in clip and 'path_0x' not in clip
        assert clip.count('    attribute: m_Color.a') == 16  # Runtime curves plus matching editor curves.
        assert P.guid(path) in controller
        native = rig.clip(action)
        assert len(native['curves']) == len(rig.nodes) * 3 + len(rig.visuals)
        if action != 'Heal':
            for n in range(17):
                state, _ = rig.sample(native, length * n / 16)
                sigil = state[authoring['partVisualPaths']['HealSigil']]
                assert sigil['alpha'] == 0 and sigil['scale'] == (0, 0, 0)
    assert authoring['castDuration'] == .8 and authoring['castRelease'] == .5 and authoring['healDuration'] == .3
    for t in (0, .3):
        state, _ = rig.sample(rig.clip('Heal'), t)
        assert state[authoring['partVisualPaths']['HealSigil']]['alpha'] == 0
    state, _ = rig.sample(rig.clip('Heal'), .07)
    assert state[authoring['partVisualPaths']['HealSigil']]['alpha'] > 0
    state, _ = rig.sample(rig.clip('Death'), .8)
    assert all(state[path]['alpha'] == 0 for path in rig.visuals)
    old = json.loads((I.ROOT / 'production/reports/badnorth-roster-replacement-20261013/baseline-hashes.json').read_text(encoding='utf-8'))
    old_hashes = {Path(entry['Path']).resolve(): entry['Hash'].lower() for entry in old['prefabs']}
    backups = I.ROOT / 'production/reports/badnorth-priest-20261014/baseline-prefabs'
    originals = sorted(backups.glob('*.prefab'))
    assert len(originals) == 6
    for before in originals:
        current = I.ASSETS / 'AddressablesContent/Prefab/Fight/Unit/2' / before.name
        assert I.digest(before.read_bytes()) == old_hashes[current.resolve()]
        assert before.with_suffix('.prefab.meta').read_bytes() == current.with_suffix('.prefab.meta').read_bytes()
        prior_wrapper = I.wrapper(I.documents(before.read_text(encoding='utf-8-sig')))[3]
        current_wrapper = I.wrapper(I.documents(current.read_text(encoding='utf-8-sig')))[3]
        assert prior_wrapper == current_wrapper
    rework = I.ROOT / 'production/reports/badnorth-priest-20261014/rig-motion-rework'
    prior_manifest = json.loads((rework / 'baseline/production/reports/badnorth-character-integration/prefab-manifest.json').read_text())
    unchanged = [entry for entry in prior_manifest['replacedPrefabs'] if entry['roleType'] != 1005] + prior_manifest['retainedPrefabs']
    assert len(unchanged) == 150
    for entry in unchanged:
        assert I.digest((I.ROOT / entry['path']).read_bytes()) == entry['sha256'], entry['path'] + ': unrelated prefab changed'
    for entry in old['refs']:
        assert I.digest(Path(entry['Path']).read_bytes()) == entry['Hash'].lower(), entry['Path'] + ': configuration changed'
    baseline = json.loads((rework / 'baseline-hashes.json').read_text())
    for entry in baseline:
        path = I.ROOT / entry['path']
        if path.suffix == '.meta':
            old_meta = (rework / 'baseline' / entry['path']).read_text()
            assert re.search(r'^guid: (\w+)', path.read_text(), re.M)[1] == re.search(r'^guid: (\w+)', old_meta, re.M)[1]
        if path.suffix in ('.png', '.mat', '.shader'):
            assert I.digest(path.read_bytes()) == entry['sha256'], str(path) + ': image/material changed'
    scene = I.ASSETS / 'BadNorthReusable/BadNorthPreview.unity'
    addendum = (I.ROOT / 'production/reports/badnorth-priest-20261014/preview-scene-addendum.md').read_text()
    assert I.digest(scene.read_bytes()) == re.search(r'After SHA256: `([0-9a-f]+)`', addendum)[1]
    Q.run(render=False)
    print('PASS: connected 18-node/8-sprite rig, 62 native bindings per clip, 8 slice pivots, original PNG/material/GUID/preview unchanged; six Priest wrappers preserved, other 150 prefabs and all 23 configuration JSON unchanged.')


if __name__ == '__main__':
    main()
