"""Generate in-place Bad North visual replacements without opening/compiling Unity.

Run with --write to regenerate; default verifies committed generated resources.
Only presentation documents change; loading GUIDs, collider, root/body and gameplay
attachment transforms are preserved byte-for-byte (body child list is rewired).
"""
import argparse
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'Client/Assets'
SOURCES = ASSETS / 'BadNorthReusable/Characters'
REPORT = ROOT / 'production/reports/badnorth-character-integration'
MANIFEST = REPORT / 'prefab-manifest.json'
QUEUE_MANIFEST = ROOT / 'production/reports/badnorth-roster-replacement-20261013/battle-visibility/material-render-queue-repair.json'
ADAPTER = '1c7607e8160e4b39aa5bfefc31368a91'
CHARACTER = 'dfc9a3ef295ac73428753dc4b14ba83a'
PREVIEW = '62a61eee74cb1f04a82edd4a8abe9460'
MAPPING = {
    1001: 'English_SwordShield', 1002: 'English_Spear',
    1003: 'English_Archer', 1004: 'Viking_Tank',
    1005: 'Priest',
    1009: 'Viking_Twohanded', 1010: 'Viking_Berserker',
    1017: 'English_Militia', 1018: 'Viking_SwordShield',
    1019: 'English_Spear', 1020: 'Viking_Twohanded',
    1021: 'Viking_TankArcher', 1022: 'Viking_Archer',
    1023: 'English_Archer', 1024: 'Viking_Sword',
}
HEADER = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'


def native_material_ranks():
    # The pre-repair custom queues also encoded body/equipment ordering. Once
    # queues share the board's transparent pass, retain those differences as
    # local orders inside the existing per-unit SortingGroup.
    if not QUEUE_MANIFEST.exists():
        return {}
    return {entry['materialGuid']: entry['beforeQueue'] - 2040 for entry in json.loads(QUEUE_MANIFEST.read_text(encoding='utf-8'))['materials']}


def authored_material_orders():
    path = SOURCES / 'Priest/Source/PriestAuthoring.json'
    if not path.exists():
        return {}
    return {entry['guid']: set(entry['allowedRendererOrders']) for entry in json.loads(path.read_text(encoding='utf-8'))['materials']}


def renderer_material_guids(doc):
    materials = re.search(r'^  m_Materials:\n(.*?)(?=^  \w)', doc, re.M | re.S)
    assert materials
    return re.findall(r'guid: ([0-9a-f]{32})', materials[1])


def digest(data):
    return hashlib.sha256(data).hexdigest()


def documents(text):
    result = {}
    for match in re.finditer(r'^--- !u!(\d+) &(-?\d+)(?: stripped)?\n.*?(?=^--- !u!|\Z)', text, re.M | re.S):
        result[int(match[2])] = (int(match[1]), match[0])
    assert result, 'No Unity YAML documents'
    return result


def scalar(doc, name):
    match = re.search(r'^  ' + re.escape(name) + r': (.*)$', doc, re.M)
    assert match, name
    return match[1]


def reference(doc, name):
    return int(re.search(r'fileID: (-?\d+)', scalar(doc, name))[1])


def set_scalar(doc, name, value):
    doc, count = re.subn(r'^  ' + re.escape(name) + r': .*$', '  ' + name + ': ' + value, doc, flags=re.M)
    assert count == 1, name
    return doc


def children(doc, ids):
    replacement = '  m_Children:' + ('\n' + ''.join('  - {fileID: %s}\n' % i for i in ids) if ids else ' []\n')
    doc, count = re.subn(r'^  m_Children:.*?\n(?=  m_Father:)', replacement, doc, flags=re.M | re.S)
    assert count == 1
    return doc


def gameobjects(docs):
    return {scalar(doc, 'm_Name'): ident for ident, (kind, doc) in docs.items() if kind == 1 and ' stripped\n' not in doc.splitlines()[0] + '\n'}


def transform(docs, go):
    found = [i for i, (kind, doc) in docs.items() if kind == 4 and 'm_GameObject:' in doc and reference(doc, 'm_GameObject') == go]
    assert len(found) == 1
    return found[0]


def wrapper(docs):
    names = gameobjects(docs)
    root_transform = next(i for i, (kind, doc) in docs.items() if kind == 4 and 'm_Father: {fileID: 0}' in doc)
    root_go = reference(docs[root_transform][1], 'm_GameObject')
    gos = {root_go} | {names[name] for name in ('body', 'attPoint', 'hitPoint', 'hpPoint', 'shadow') if name in names}
    keep = {i: (kind, doc) for i, (kind, doc) in docs.items() if i in gos or ('m_GameObject:' in doc and reference(doc, 'm_GameObject') in gos)}
    body = transform(docs, names['body'])
    points = [transform(docs, names[name]) for name in ('attPoint', 'hitPoint')]
    # Hash preserved wrapper documents excluding only body child references.
    preserved = HEADER + ''.join(children(doc, points) if i == body else doc for i, (_, doc) in keep.items())
    return keep, body, points, digest(preserved.encode())


def source_visual(name, body, used, source_path=None):
    docs = documents((source_path or SOURCES / name / 'Prefabs' / (name + '.prefab')).read_text(encoding='utf-8-sig'))
    names = gameobjects(docs)
    root_go = names[name] if source_path is None else next(reference(doc, 'm_GameObject') for kind, doc in docs.values() if kind == 4 and reference(doc, 'm_Father') == 0)
    root_transform = transform(docs, root_go)
    remove = {i for i, (kind, doc) in docs.items() if kind == 114 and any('guid: ' + guid in doc for guid in (PREVIEW, ADAPTER))}
    docs = {i: pair for i, pair in docs.items() if i not in remove}
    for i, (kind, doc) in list(docs.items()):
        if kind == 1:
            for removed in remove:
                doc = doc.replace('  - component: {fileID: %s}\n' % removed, '')
        if i == root_go:
            doc = set_scalar(doc, 'm_Name', 'BadNorthVisual')
            doc = doc.replace('  m_Layer:', '  - component: {fileID: 7999999999999999999}\n  m_Layer:', 1)
        if i == root_transform:
            doc = set_scalar(doc, 'm_Father', '{fileID: %s}' % body)
            doc = set_scalar(doc, 'm_LocalPosition', '{x: 0, y: 0, z: 0}')
            doc = set_scalar(doc, 'm_LocalRotation', '{x: 0, y: 0, z: 0, w: 1}')
            if source_path is None:
                scale = '{x: 2.5, y: 2.5, z: 2.5}'
            else:
                values = dict(re.findall(r'([xyz]): ([\d.eE+-]+)', scalar(doc, 'm_LocalScale')))
                assert set(values) == {'x', 'y', 'z'}
                scale = '{' + ', '.join(axis + ': ' + format(float(values[axis]) * 2.5, '.9g') for axis in ('x', 'y', 'z')) + '}'
            doc = set_scalar(doc, 'm_LocalScale', scale)
            doc = set_scalar(doc, 'm_LocalEulerAnglesHint', '{x: 0, y: 0, z: 0}')
        if kind == 114 and 'guid: ' + CHARACTER in doc:
            doc = set_scalar(doc, 'playDefaultOnEnable', '0')
        # Static billboard parent is not animated by the extracted adapted clips.
        if kind == 4 and scalar(docs[reference(doc, 'm_GameObject')][1], 'm_Name') == 'BodySprite' and '  m_Children: []' not in doc:
            doc = set_scalar(doc, 'm_LocalRotation', '{x: 0, y: 0, z: 0, w: 1}')
            doc = set_scalar(doc, 'm_LocalEulerAnglesHint', '{x: 0, y: 0, z: 0}')
        if kind == 1 and scalar(doc, 'm_Name') == 'Shadow':
            # Keep ShadowAnim binding but use the project's existing shadow.
            doc = set_scalar(doc, 'm_IsActive', '0')
        docs[i] = kind, doc
    adapter_id = 7999999999999999999
    docs[adapter_id] = (114, f'''--- !u!114 &{adapter_id}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {root_go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {ADAPTER}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
''')
    if 'ArrowAnim' in names:
        nock = transform(docs, names['ArrowAnim'])
        arrow_docs = documents((ASSETS / 'BadNorthReusable/Environment/Arrow/Prefabs/Arrow.prefab').read_text(encoding='utf-8-sig'))
        # Extracted arrow is a visual-only SpriteRenderer hierarchy. Unlike the
        # standalone preview, the held arrow must never create flight or damage.
        assert {kind for kind, _ in arrow_docs.values()} <= {1, 4, 212}
        arrow_root = next(i for i, (kind, doc) in arrow_docs.items() if kind == 4 and reference(doc, 'm_Father') == 0)
        arrow_go = reference(arrow_docs[arrow_root][1], 'm_GameObject')
        temp_ids = {ident: 8100000000000000000 + n for n, ident in enumerate(arrow_docs, 1)}
        assert not (set(temp_ids.values()) & set(docs))
        for ident, (kind, doc) in arrow_docs.items():
            if ident == arrow_go:
                doc = set_scalar(doc, 'm_Name', 'BattleHeldArrow')
                doc = set_scalar(doc, 'm_IsActive', '0')
            if ident == arrow_root:
                doc = set_scalar(doc, 'm_LocalPosition', '{x: 0, y: 0, z: 0}')
                doc = set_scalar(doc, 'm_LocalRotation', '{x: 0, y: 0, z: 0, w: 1}')
                doc = set_scalar(doc, 'm_LocalScale', '{x: 1, y: 1, z: 1}')
                doc = set_scalar(doc, 'm_Father', '{fileID: %s}' % nock)
            doc = re.sub(r'^(--- !u!\d+ &)-?\d+', lambda m: m[1] + str(temp_ids[ident]), doc, count=1)
            doc = re.sub(r'\{fileID: (-?\d+)\}', lambda m: '{fileID: %s}' % temp_ids.get(int(m[1]), int(m[1])), doc)
            docs[temp_ids[ident]] = kind, doc
        docs[nock] = 4, children(docs[nock][1], [temp_ids[arrow_root]])
    # Deterministic local IDs; external GUID/fileID pairs remain unchanged.
    remap = {ident: 7000000000000000000 + n for n, ident in enumerate(docs, 1)}
    assert not (set(remap.values()) & used)
    output = []
    ranks = native_material_ranks()
    for ident, (kind, doc) in docs.items():
        if kind in (23, 212) and name != 'Priest':
            renderer_ranks = {ranks[guid] for guid in renderer_material_guids(doc) if guid in ranks}
            assert len(renderer_ranks) <= 1
            if renderer_ranks:
                rank = renderer_ranks.pop()
                assert rank in (0, 10, 21), rank
                doc = set_scalar(doc, 'm_SortingOrder', str(rank))
        doc = re.sub(r'^(--- !u!\d+ &)-?\d+', lambda m: m[1] + str(remap[ident]), doc, count=1)
        doc = re.sub(r'\{fileID: (-?\d+)\}', lambda m: '{fileID: %s}' % remap.get(int(m[1]), int(m[1])), doc)
        output.append(doc)
    return ''.join(output), remap[root_transform]


def check_local_refs(text):
    docs = documents(text)
    ids = set(docs)
    assert len(ids) == len(re.findall(r'^--- !u!', text, re.M)), 'Duplicate IDs'
    missing = {int(n) for n in re.findall(r'\{fileID: (-?\d+)\}', text)} - ids - {0}
    assert not missing, 'Dangling local IDs: %s' % missing
    assert 'SpineAnima' not in text and '\nPrefabInstance:' not in text
    assert text.count('guid: ' + ADAPTER) == 1
    assert text.count('guid: ' + CHARACTER) == 1
    assert 'guid: ' + PREVIEW not in text
    assert text.count('  m_Name: BattleHeldArrow\n') == int('Archer_Shoot_Draw' in text)
    if 'Archer_Shoot_Draw' in text:
        names = gameobjects(docs)
        assert 'BattleHeldArrow' in names, 'Native bow draw requires a held arrow visual'
        held_go = names['BattleHeldArrow']
        held_transform = transform(docs, held_go)
        assert scalar(docs[held_go][1], 'm_IsActive') == '0'
        assert reference(docs[held_transform][1], 'm_Father') == transform(docs, names['ArrowAnim'])
        visual_gos = {held_go}
        changed = True
        while changed:
            changed = False
            for _, (kind, doc) in docs.items():
                if kind == 4 and reference(doc, 'm_GameObject') not in visual_gos:
                    father = reference(doc, 'm_Father')
                    if father and reference(docs[father][1], 'm_GameObject') in visual_gos:
                        visual_gos.add(reference(doc, 'm_GameObject'))
                        changed = True
        assert all(kind in (1, 4, 212) for kind, doc in docs.values() if 'm_GameObject:' in doc and reference(doc, 'm_GameObject') in visual_gos)
    return len(docs)


def asset_guid_paths():
    guid_paths = {}
    for meta in ASSETS.rglob('*.meta'):
        match = re.search(r'^guid: ([0-9a-f]{32})$', meta.read_text(encoding='utf-8-sig'), re.M)
        if match:
            guid_paths[match[1]] = meta.with_suffix('')
    return guid_paths


def referenced_visual_materials(entries, guid_paths):
    """Actual generated native body/equipment/held-arrow material closure.

    Original wrapper shadows and native Decal shadows do not participate in the
    character queue contract. Include inactive held arrows because draw enables
    them, but exclude the deliberately disabled native Shadow renderer.
    """
    result = {}
    for entry in entries:
        prefab = ROOT / entry['path']
        docs = documents(prefab.read_text(encoding='utf-8-sig'))
        names = gameobjects(docs)
        native_root = transform(docs, names['BadNorthVisual'])
        transforms_by_go = {reference(doc, 'm_GameObject'): ident for ident, (kind, doc) in docs.items() if kind == 4}
        for _, (kind, doc) in docs.items():
            if kind not in (23, 212) or scalar(doc, 'm_Enabled') != '1':
                continue
            go = reference(doc, 'm_GameObject')
            ident = transforms_by_go[go]
            ancestry = []
            while ident:
                ancestry.append(ident)
                ident = reference(docs[ident][1], 'm_Father')
            if native_root not in ancestry or scalar(docs[go][1], 'm_Name') == 'Shadow':
                continue
            for guid in renderer_material_guids(doc):
                material = guid_paths[guid]
                material_text = material.read_text(encoding='utf-8-sig')
                shader_guid = re.search(r'm_Shader:.*?guid: ([0-9a-f]{32})', material_text)[1]
                shader = guid_paths[shader_guid]
                if shader.stem == 'Unlit_Decal':
                    continue
                assert shader.stem in ('Unlit_ColoredCharacter', 'Unlit_Billboard', 'Unlit_FlatVoxel', 'PriestSprite'), str(shader)
                assert material.is_relative_to(ASSETS / 'BadNorthReusable'), str(material)
                record = result.setdefault(material, {'shader': shader, 'prefabs': set(), 'guid': guid, 'rendererOrders': set()})
                record['prefabs'].add(entry['path'])
                record['rendererOrders'].add(int(scalar(doc, 'm_SortingOrder')))
    return result


def verify_dependencies(entries):
    """Check actual serialized references, clip bindings and executable scripts."""
    guid_paths = asset_guid_paths()
    materials = referenced_visual_materials(entries, guid_paths)
    ranks = native_material_ranks()
    authored_orders = authored_material_orders()
    for material, record in materials.items():
        text = material.read_text(encoding='utf-8-sig')
        assert re.search(r'^  m_CustomRenderQueue: 3000$', text, re.M), str(material) + ': battle character queue must match transparent board/Spine sorting'
        shader_text = record['shader'].read_text(encoding='utf-8-sig')
        assert re.search(r'ZWrite\s+Off\b', shader_text), str(record['shader']) + ': battle character must not write depth'
        assert not re.search(r'ZWrite\s+On\b', shader_text), str(record['shader'])
        expected_orders = authored_orders.get(record['guid'], {ranks.get(record['guid'])})
        assert record['rendererOrders'] == expected_orders, str(material) + ': native renderer must retain original body/equipment order inside SortingGroup'
        if record['shader'].stem == 'PriestSprite':
            assert 'tex2D(_MainTex,i.uv)*i.color*_Tint' in shader_text and 'tint.a=1' not in shader_text
        if record['shader'].stem == 'Unlit_ColoredCharacter':
            assert '"Queue"="Transparent"' in shader_text and '"RenderType"="Transparent"' in shader_text
    print('PASS: %d referenced materials use transparent queue 3000 and ZWrite Off; extracted roles retain local ranks 0/10/21, authored Priest parts retain the explicit layers declared in PriestAuthoring.json.' % len(materials))
    visited, clip_count, binding_count = set(), 0, 0
    source_paths = {}
    for name in set(MAPPING.values()):
        docs = documents((SOURCES / name / 'Prefabs' / (name + '.prefab')).read_text(encoding='utf-8-sig'))
        transforms = {i: doc for i, (kind, doc) in docs.items() if kind == 4}
        def full_path(ident):
            doc = transforms[ident]
            father = reference(doc, 'm_Father')
            own = scalar(docs[reference(doc, 'm_GameObject')][1], 'm_Name')
            return (full_path(father) + '/' + own).strip('/') if father else ''
        source_paths[name] = {full_path(i) for i in transforms}
        # Every adapted animation on the referenced controller uses this same
        # visual hierarchy. Verify actual textual binding paths (not CRC hashes).
        controller_guid = re.search(r'm_Controller:.*?guid: ([0-9a-f]{32})', ''.join(doc for _, doc in docs.values()))[1]
        controller = guid_paths[controller_guid]
        controller_text = controller.read_text(encoding='utf-8-sig')
        for clip_guid in set(re.findall(r'm_Motion:.*?guid: ([0-9a-f]{32})', controller_text)):
            clip = guid_paths[clip_guid]
            assert clip.suffix == '.anim', str(clip)
            clip_text = clip.read_text(encoding='utf-8-sig')
            paths = set(re.findall(r'^    path: (.*)$', clip_text, re.M))
            paths = {p.strip() for p in paths if p.strip() and not p.strip().isdigit()}
            missing = paths - source_paths[name]
            assert not missing, '%s: missing animated nodes %s' % (clip, sorted(missing))
            clip_count += 1
            binding_count += len(paths)
    pending = [ROOT / e['path'] for e in entries]
    while pending:
        path = pending.pop()
        if path in visited:
            continue
        visited.add(path)
        assert path.exists(), str(path)
        if path.suffix not in ('.prefab', '.controller', '.anim', '.mat', '.shader'):
            continue
        text = path.read_text(encoding='utf-8-sig')
        for guid in set(re.findall(r'guid: ([0-9a-f]{32})', text)):
            if guid.startswith('0000000000000000'):
                continue  # Unity built-in assets.
            assert guid in guid_paths, '%s: missing external GUID %s' % (path, guid)
            pending.append(guid_paths[guid])
    assert guid_paths[ADAPTER].is_file() and guid_paths[CHARACTER].is_file()
    print('PASS: %d reachable resources, %d controller clip references, %d animation binding paths, adapter scripts exist.' % (len(visited), clip_count, binding_count))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--write', action='store_true')
    parser.add_argument('--migrate-priest', action='store_true', help='One-time 84/72 to 90/66 migration; write only the 6 original Priest prefabs after checking their previous retained hashes')
    parser.add_argument('--only-role', type=int, choices=sorted(MAPPING), help='With --write, regenerate only one mapped role and require all other mapped prefab bytes to match their source')
    args = parser.parse_args()
    rows_path = ASSETS / 'Resources/Ref/tb_unit_ref.json'
    rows = json.loads(rows_path.read_text(encoding='utf-8-sig'))['datas']
    old = json.loads(MANIFEST.read_text(encoding='utf-8')) if MANIFEST.exists() else None
    if args.migrate_priest:
        assert args.write and old and len(old['replacedPrefabs']) == 84 and len(old['retainedPrefabs']) == 72 and '1005' not in old['mapping'], 'Priest migration only applies once to the verified previous manifest'
    entries, retained = [], []
    held_arrow_count = 0
    links = {}
    for row in rows:
        for key in ('link', 'link01'):
            links[row[key]] = row['soliderType']
    assert len(links) == 156, len(links)
    old_entries = {e['path']: e for e in old['replacedPrefabs']} if old else {}
    old_retained = {e['path']: e for e in old['retainedPrefabs']} if old else {}
    migrated = set()
    for link, role in sorted(links.items()):
        path = ASSETS / 'AddressablesContent' / (link + '.prefab')
        relative = path.relative_to(ROOT).as_posix()
        original = path.read_bytes()
        meta_hash = digest(path.with_suffix('.prefab.meta').read_bytes())
        if role not in MAPPING:
            retained.append({'path': relative, 'sha256': digest(original), 'metaSha256': meta_hash})
            continue
        text = original.decode('utf-8-sig').replace('\r\n', '\n')
        docs = documents(text)
        kept, body, points, wrapper_hash = wrapper(docs)
        visual, visual_root = source_visual(MAPPING[role], body, set(kept))
        generated = HEADER + ''.join(children(doc, points + [visual_root]) if i == body else doc for i, (_, doc) in kept.items()) + visual
        doc_count = check_local_refs(generated)
        held_arrow_count += generated.count('  m_Name: BattleHeldArrow\n')
        baseline = old_entries.get(relative)
        if args.migrate_priest and role == 1005:
            previous = old_retained[relative]
            assert previous['sha256'] == digest(original) and previous['metaSha256'] == meta_hash, relative + ': original retained Priest changed before migration'
            backup = ROOT / 'production/reports/badnorth-priest-20261014/baseline-prefabs' / path.name
            backup.parent.mkdir(parents=True, exist_ok=True)
            backup.write_bytes(original)
            backup.with_suffix('.prefab.meta').write_bytes(path.with_suffix('.prefab.meta').read_bytes())
            migrated.add(relative)
        if baseline:
            assert baseline['wrapperSha256'] == wrapper_hash, relative + ' wrapper changed'
            assert baseline['metaSha256'] == meta_hash, relative + ' GUID changed'
        if args.write and (not args.migrate_priest or role == 1005) and (args.only_role is None or role == args.only_role):
            path.write_bytes(generated.encode('utf-8'))
        else:
            assert text == generated, relative + ' differs from deterministic generated visual'
        entries.append({'path': relative, 'roleType': role, 'source': MAPPING[role], 'sha256': digest(generated.encode()), 'metaSha256': meta_hash, 'wrapperSha256': wrapper_hash, 'documentCount': doc_count})
    assert len(entries) == 90 and len(retained) == 66 and held_arrow_count == 24
    manifest = {'mapping': {str(k): v for k, v in MAPPING.items()}, 'normalization': {'position': [0, 0, 0], 'scale': 2.5, 'staticBodySpriteYaw': 0}, 'unitConfigSha256': digest(rows_path.read_bytes()), 'replacedPrefabs': entries, 'retainedPrefabs': retained}
    if old:
        assert manifest['unitConfigSha256'] == old['unitConfigSha256'], 'Unit stats/config modified'
        expected_retained = [entry for entry in old['retainedPrefabs'] if entry['path'] not in migrated]
        assert retained == expected_retained, 'Unmapped prefab changed'
    if args.migrate_priest:
        assert len(migrated) == 6
    if args.write:
        REPORT.mkdir(parents=True, exist_ok=True)
        MANIFEST.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    else:
        assert manifest == old, 'Manifest mismatch'
        verify_dependencies(entries)
    print('PASS: 90 mapped prefabs (24 visual-only held arrows, 66 without), 66 retained prefabs, 156 GUIDs, gameplay wrappers and unit config; local YAML references closed.')


if __name__ == '__main__':
    main()
