"""Capture current pre-PC integration identities and protected authored work."""
from pathlib import Path
import json, hashlib, re
ROOT=Path(__file__).resolve().parents[3]
OUT=Path(__file__).resolve().parent
def row(path):
    data=path.read_bytes(); r={'path':path.relative_to(ROOT).as_posix(),'sha256':hashlib.sha256(data).hexdigest()}
    if path.suffix=='.meta':
        m=re.search(rb'^guid: ([a-f0-9]{32})',data,re.M)
        if m:r['guid']=m[1].decode()
    return r
assets=ROOT/'Client/Assets'
all_source=[row(p) for p in (assets/'BadNorthReusable').rglob('*') if p.is_file()]
protected={p for p in (assets/'BadNorthReusable/Characters/Priest').rglob('*') if p.is_file()}
protected.update((assets/'AddressablesContent/Prefab/Fight/Unit/2').glob('*_Priest*.prefab*'))
old=json.loads((ROOT/'production/reports/badnorth-roster-replacement-20261013/baseline-hashes.json').read_text(encoding='utf-8-sig'))
protected.update(Path(e['Path']) for e in old['refs'])
mats=json.loads((ROOT/'production/reports/badnorth-priest-20261015/shoulder-connection/reviewer-user-materials-before.json').read_text(encoding='utf-8-sig'))
protected.update(ROOT/e['path'] for e in mats)
result={'baseline':'Current final shoulder + native-idle-feel Priest, before PC integration','protected':[row(p) for p in sorted(protected)],'reusableSource':all_source,'unitPrefabMetas':[row(p) for p in (assets/'AddressablesContent/Prefab/Fight/Unit/2').glob('*.prefab.meta')]}
target=OUT/'reviewer-pre-pc-snapshot.json'
assert not target.exists(),'Do not overwrite the pre-PC baseline'
target.write_text(json.dumps(result,indent=2)+'\n')
print({k:len(v) for k,v in result.items() if isinstance(v,list)})
