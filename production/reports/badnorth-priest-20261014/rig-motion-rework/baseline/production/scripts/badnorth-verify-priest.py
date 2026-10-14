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
    assert set(P.PARTS) <= names.keys()
    for part in P.PARTS:
        transform = docs[I.transform(docs, names[part])][1]
        if part == 'HealSigil':
            assert '  m_LocalScale: {x: 0, y: 0, z: 0}' in transform
        renderer = next(doc for kind, doc in docs.values() if kind == 212 and I.reference(doc, 'm_GameObject') == names[part])
        assert int(I.scalar(renderer, 'm_SortingOrder')) == authoring['partSortingOrders'][part]
    controller = (root / 'Prefabs/Priest_Preview.controller').read_text(encoding='utf-8')
    assert controller.count('AnimatorState:') == 7
    for action, (length, looping) in P.ACTIONS.items():
        path = root / ('Animations/Priest_' + action + '.anim')
        clip = path.read_text(encoding='utf-8')
        assert '  m_Name: Priest_' + action + '\n' in clip
        assert float(re.search(r'm_StopTime: ([0-9.]+)', clip)[1]) == length
        assert int(re.search(r'm_LoopTime: (\d+)', clip)[1]) == int(looping)
        assert clip.count('      isPPtrCurve: 0') == 35  # 9 nodes x position/rotation/scale + 8 renderer alpha.
        assert '  m_Events: []' in clip and 'guid:' not in clip and 'path_0x' not in clip
        assert clip.count('    attribute: m_Color.a') == 16  # Runtime curves plus matching editor curves.
        assert P.guid(path) in controller
        frames = P.poses(action, authoring['partScales'])
        assert len(frames) >= 4 and frames[0][0] == 0 and frames[-1][0] == length
        if action != 'Heal':
            assert all(state['HealSigil']['alpha'] == 0 and state['HealSigil']['scale'] == 0 for _, state in frames)
    cast = dict(P.poses('Cast', authoring['partScales']))
    heal = dict(P.poses('Heal', authoring['partScales']))
    assert authoring['castDuration'] == .8 and authoring['castRelease'] == .5 and authoring['healDuration'] == .3
    for node in ['Rig'] + P.PARTS[:-1]:
        assert cast[.5][node] == heal[0][node], node + ': release pose discontinuity'
    assert heal[0]['HealSigil']['alpha'] == 0 and heal[.3]['HealSigil']['alpha'] == 0 and heal[.07]['HealSigil']['alpha'] > 0
    death = P.poses('Death', authoring['partScales'])
    assert all(death[-1][1][node]['alpha'] == 0 for node in P.PARTS)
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
    print('PASS: 8 custom-bound RGBA slices/IDs/pivots; original atlas SHA unchanged; 7 genuine clips/35 native bindings each; .8/.5/.3 cast-heal continuity, glow reset and death fade; 6 original Priest wrappers/GUIDs match backups and pre-task hashes.')


if __name__ == '__main__':
    main()
