from pathlib import Path
import hashlib,json,uuid
root=Path('Client/Assets/KingsLeague/LegacySpine36')
for p in root.rglob('*.cs'):
 t=p.read_text(encoding='utf-8-sig')
 if '\n\nnamespace' in t and '\n\nusing' in t and '\n\n *' in t:t=t.replace('\n\n','\n')
 p.write_text(t,encoding='utf-8',newline='\n')
files={p.relative_to(root).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(root.rglob('*.cs'))}
(root/'SOURCE_HASHES.json').write_text(json.dumps({'upstreamCommit':'654c20e5b0e523040b6366bbd1042510d2645134','sha256':files},indent=2),encoding='utf-8')
for p in [root/'LICENSE.txt',root/'UPSTREAM.md',root/'SOURCE_HASHES.json']:
 guid=uuid.uuid5(uuid.NAMESPACE_URL,'kingsleague-legacy36/'+p.relative_to(root.parent).as_posix()).hex
 Path(str(p)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n',encoding='utf-8')
print('Official source files:',len(files))
print('Legacy namespaces:',[str(p) for p in root.rglob('*.cs') if 'namespace Spine' in p.read_text()])
