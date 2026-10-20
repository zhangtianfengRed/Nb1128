from pathlib import Path
import uuid,json
root=Path('Client/Assets/KingsLeague/LegacySpine36')
for p in root.rglob('*.cs'):
 t=p.read_text(encoding='utf-8-sig').replace('namespace Spine {','namespace KingsLeague.Spine36 {');p.write_text(t,encoding='utf-8')
fixed={'Runtime/KingsLeagueCharacterAsset.cs':'1d72f85c9b514709b9285e6e36839a01','Runtime/KingsLeagueCharacter.cs':'1d72f85c9b514709b9285e6e36839a02','Shared/KingsLeaguePMA.mat':'1d72f85c9b514709b9285e6e36839a03','Shared/KingsLeaguePMA.shader':'1d72f85c9b514709b9285e6e36839a04','Editor/KingsLeagueBrowserWindow.cs':'1d72f85c9b514709b9285e6e36839a05'}
base=Path('Client/Assets/KingsLeague')
for p in list(root.rglob('*'))+[base/k for k in fixed]:
 if not p.is_file() or p.suffix=='.meta':continue
 key=p.relative_to(base).as_posix();guid=fixed.get(key,uuid.uuid5(uuid.NAMESPACE_URL,'kingsleague-legacy36/'+key).hex)
 importer={'.cs':'MonoImporter','.shader':'ShaderImporter','.mat':'NativeFormatImporter','.asmdef':'AssemblyDefinitionImporter'}.get(p.suffix,'TextScriptImporter')
 meta=f'fileFormatVersion: 2\nguid: {guid}\n{importer}:\n  externalObjects: {{}}\n'
 if p.suffix=='.cs':meta+='  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n'
 if p.suffix=='.mat':meta+='  mainObjectFileID: 2100000\n'
 meta+='  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
 Path(str(p)+'.meta').write_text(meta,encoding='utf-8')
