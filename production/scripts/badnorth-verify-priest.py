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
    assert authoring['rigVersion'] == 2 and authoring['connectionRevision'] == 1 and len(rig.nodes) == 21
    static_paths=set(authoring['staticBindPaths'].values())
    assert len(static_paths)==2
    for path in static_paths:
        assert rig.nodes[path]['scale']==(1,1,1)
    for shoulder,socket in [('ShoulderLeft','ShoulderSocketLeft'),('ShoulderRight','ShoulderSocketRight')]:
        joint=authoring['bonePaths'][shoulder]
        assert rig.nodes[joint]['parent']==authoring['bonePaths'][socket]
        assert rig.nodes[joint]['position']==(0,0,0)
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
        assert clip.count('      isPPtrCurve: 0') == (len(rig.nodes)-len(static_paths)) * 3 + len(rig.visuals)
        assert '  m_Events: []' in clip and 'guid:' not in clip and 'path_0x' not in clip
        assert clip.count('    attribute: m_Color.a') == 16  # Runtime curves plus matching editor curves.
        assert P.guid(path) in controller
        native = rig.clip(action)
        assert len(native['curves']) == (len(rig.nodes)-len(static_paths)) * 3 + len(rig.visuals)
        assert not static_paths & {path for path,attr,keys in native['curves']},'Static socket offsets must never be keyed'
        for path,attr,keys in native['curves']:
            if path in (authoring['bonePaths']['ShoulderLeft'],authoring['bonePaths']['ShoulderRight']) and attr=='position':
                assert all(value==(0,0,0)for time,value,ins,outs in keys)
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
    pc_report = I.ROOT / 'production/reports/badnorth-pc-20261015'
    if (I.ASSETS / 'BadNorthReusable/PCCharacterCatalog.json').exists():
        # PC migration intentionally replaces 84 other visuals. Keep Priest strict;
        # all other consumers are verified by the dedicated PC migration validator.
        baseline = json.loads((pc_report / 'target-baseline-hashes.json').read_text())['files']
        prior = json.loads((pc_report / 'target-baseline/production/reports/badnorth-character-integration/prefab-manifest.json').read_text())
        priest_paths = {e['path'] for e in prior['replacedPrefabs'] if e['roleType'] == 1005}
        for entry in baseline:
            relative = entry['path']; path = I.ROOT / relative
            if '/Characters/Priest/' in relative or relative in priest_paths or '/Ref/' in relative or relative.endswith('.prefab.meta'):
                assert I.digest(path.read_bytes()) == entry['sha256'], relative + ': protected Priest/config/GUID changed'
        for entry in old['refs']:
            assert I.digest(Path(entry['Path']).read_bytes()) == entry['Hash'].lower(), entry['Path'] + ': configuration changed'
        scene = (I.ASSETS / 'BadNorthReusable/BadNorthPreview.unity').read_text()
        assert re.search(r'prefabs:\n  - \{fileID: 1001, guid: 1e79bd907acb582bab72429706339e70, type: 3}',scene)
    else:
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
    feel_spec=importlib.util.spec_from_file_location('feelqa',Path(__file__).with_name('badnorth-priest-feel-qa.py'))
    feel_qa=importlib.util.module_from_spec(feel_spec);feel_spec.loader.exec_module(feel_qa)
    feel_qa.run(render=False)
    print('PASS:21-node/8-sprite rig, common BodyFeel step tracks,2 unanimated sockets,65bindings/clip; original Priest art/material/GUID,6 wrappers/23JSON preserved; PC consumer scope verified separately when active.')


if __name__ == '__main__':
    main()
