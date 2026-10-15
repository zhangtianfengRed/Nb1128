"""Align only materials referenced by generated native characters to battle sorting.

Default is read-only inventory/verification; --write changes exactly the custom
queue scalar and records original/final byte hashes for independent audit.
"""
import argparse
import importlib.util
import json
import re
from pathlib import Path

SPEC = importlib.util.spec_from_file_location('integration', Path(__file__).with_name('badnorth-integrate-prefabs.py'))
integration = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(integration)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--write', action='store_true')
    args = parser.parse_args()
    manifest = json.loads(integration.MANIFEST.read_text(encoding='utf-8'))
    materials = integration.referenced_visual_materials(manifest['replacedPrefabs'], integration.asset_guid_paths())
    pc = integration.ASSETS / 'BadNorthReusable/PCCharacterCatalog.json'
    if pc.exists():
        assert not args.write, 'PC migration already supplies queue policy; do not rewrite historical repair manifest'
        for material, record in materials.items():
            assert int(re.search(rb'm_CustomRenderQueue: (-?\d+)', material.read_bytes())[1]) == 3000, str(material)
        print('PASS: PC material migration queues 3000; original 13-material repair history preserved; legacy ranks0/10/21 and authored Priest ranks verified by integration.')
        return
    report = integration.QUEUE_MANIFEST
    existing = json.loads(report.read_text(encoding='utf-8')) if report.exists() else None
    baseline = {e['path']: e for e in existing['materials']} if existing else {}
    if existing:
        # Newly authored transparent Priest materials have their own explicit
        # local-order policy; they are not part of the original 13 queue repairs.
        materials = {path: record for path, record in materials.items() if path.relative_to(integration.ROOT).as_posix() in baseline}
    records = []
    for material, record in sorted(materials.items()):
        before = material.read_bytes()
        # Preserve line endings, all other properties and GUID/meta bytes.
        after, count = re.subn(rb'(?m)^  m_CustomRenderQueue: -?\d+', b'  m_CustomRenderQueue: 3000', before)
        assert count == 1, str(material)
        relative = material.relative_to(integration.ROOT).as_posix()
        queue = int(re.search(rb'm_CustomRenderQueue: (-?\d+)', before)[1])
        old = baseline.get(relative)
        if old:
            assert integration.digest(before) in (old['beforeSha256'], old['afterSha256']), str(material) + ': changed outside queue repair'
            restored = re.sub(rb'(?m)^  m_CustomRenderQueue: -?\d+', ('  m_CustomRenderQueue: %s' % old['beforeQueue']).encode(), after)
            assert integration.digest(restored) == old['beforeSha256'], str(material) + ': repair must change exactly the queue scalar'
        meta_hash = integration.digest(material.with_suffix('.mat.meta').read_bytes())
        if old:
            assert old['metaSha256'] == meta_hash
        records.append({'path': relative, 'materialGuid': record['guid'], 'shader': record['shader'].relative_to(integration.ROOT).as_posix(), 'beforeQueue': old['beforeQueue'] if old else queue, 'afterQueue': 3000, 'beforeSha256': old['beforeSha256'] if old else integration.digest(before), 'afterSha256': integration.digest(after), 'metaSha256': meta_hash, 'prefabCount': len(record['prefabs'])})
        print('%s: %s -> 3000 (%s prefabs)' % (relative, old['beforeQueue'] if old else queue, len(record['prefabs'])))
        if args.write:
            material.write_bytes(after)
    if args.write:
        report.parent.mkdir(parents=True, exist_ok=True)
        report.write_text(json.dumps({'scope': '84 mapped native battle prefab material references; original wrapper and Decal shadows excluded', 'materials': records}, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    else:
        if existing:
            assert records == existing['materials']
            assert all(integration.digest((integration.ROOT / e['path']).read_bytes()) == e['afterSha256'] for e in records)
    print('%s: %d directly referenced materials.' % ('ALIGNED' if args.write else 'INVENTORY', len(records)))


if __name__ == '__main__':
    main()
