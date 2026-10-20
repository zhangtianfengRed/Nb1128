"""Read-only data/reference validation. Does not invoke Unity or a compiler."""
import pathlib,json,re,hashlib,collections
ROOT=pathlib.Path(r'D:\Nb'); PROJECT=ROOT/'Client'; ASSETS=PROJECT/'Assets'; DEST=ASSETS/'KingsLeague'
REPORT=ROOT/'production/reports/kings-league-editor-browser-20261020'
manifest=json.loads((REPORT/'import-manifest.json').read_text())
failures=[]; checked=0; bytes_checked=0
for entry in manifest:
    for f in entry['files']:
        p=PROJECT/f['path'];b=p.read_bytes();checked+=1;bytes_checked+=len(b)
        if hashlib.sha256(b).hexdigest()!=f['sha256']:failures.append('Imported data hash differs: '+str(p))
    asset=PROJECT/entry['definition_path']
    if not asset.is_file():failures.append('Missing definition '+str(asset))
    else:
        text=asset.read_text();ref=set(re.findall(r'guid: ([0-9a-f]{32})',text))
        for f in entry['files']:
            if f['guid'] not in ref:failures.append('Missing data reference '+f['path'])
guid_map=collections.defaultdict(list)
for p in ASSETS.rglob('*.meta'):
    try:
        match=re.search(r'^guid: ([0-9a-f]{32})',p.read_text(encoding='utf-8-sig'),re.M)
        if match:guid_map[match[1]].append(p)
    except UnicodeError:continue
new_guids=set()
for p in DEST.rglob('*'):
    if p.suffix=='.meta':continue
    meta=p.with_name(p.name+'.meta')
    if not meta.is_file():failures.append('Missing meta '+str(p));continue
    match=re.search(r'^guid: ([0-9a-f]{32})',meta.read_text(),re.M)
    if not match:failures.append('Missing GUID '+str(meta));continue
    g=match[1];new_guids.add(g)
    if len(guid_map[g])>1:failures.append('Duplicate GUID '+g+': '+str(guid_map[g]))
    if p.is_file() and p.suffix in ['.asset','.prefab','.mat']:
        for ref in re.findall(r'guid: ([0-9a-f]{32})',p.read_text()):
            if ref not in guid_map:failures.append('Unresolved reference '+str(p)+' -> '+ref)
meta_bad=[]
for p in (DEST/'Library').rglob('*.png.meta'):
    t=p.read_text()
    if 'alphaIsTransparency: 0' not in t or 'enableMipMap: 0' not in t:meta_bad.append(str(p))
failures.extend(meta_bad)
baseline=json.loads((REPORT/'baseline-before.json').read_text())
basefiles=baseline['files']
if isinstance(basefiles,dict):basefiles=[dict(path=p,**x) for p,x in basefiles.items()]
protected=[f for f in basefiles if f['path'].startswith(('Client/Assets/Spine/','Client/Assets/Resources/Ref/','Client/Packages/','Client/ProjectSettings/','xls(1)/xls/'))]
for f in protected:
    p=ROOT/f['path']
    if not p.is_file() or hashlib.sha256(p.read_bytes()).hexdigest()!=f['sha256']:failures.append('Protected input changed '+f['path'])
summary={'groups':len(manifest),'source_data_files_checked':checked,'source_data_bytes_checked':bytes_checked,'new_unique_guids':len(new_guids),'protected_files_checked':len(protected),'failures':failures,'no_compile':True,'no_unity_launch_or_refresh':True,'evidence_limit':'Static data/reference hashes only. No Unity import, shader render, compilation, or play tests.'}
(REPORT/'import-static-validation.json').write_text(json.dumps(summary,indent=2),encoding='utf-8')
print(json.dumps(summary,indent=2))
raise SystemExit(bool(failures))
