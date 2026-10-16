"""Record implementer-owned flag assets and the shared preview change."""
from pathlib import Path
import hashlib,json,uuid
ROOT=Path(__file__).resolve().parents[2];T=ROOT/'Client/Assets/BadNorthReusable';R=ROOT/'production/reports/badnorth-variants-20261016'
readme=T/'Environment/GeneratedBannerSamples/README.md';meta=Path(str(readme)+'.meta')
if not meta.exists():meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid5(uuid.NAMESPACE_URL,'BadNorthVariants:'+str(readme)).hex+'\nDefaultImporter:\n  externalObjects: {}\n')
paths=[p for p in (T/'Environment/GeneratedBannerSamples').rglob('*')if p.is_file()]
paths+=[T/v for v in ['Runtime/BadNorthBannerWave.cs','Runtime/BadNorthBannerWave.cs.meta','Runtime/Shaders/BannerRGBA.shader','Runtime/Shaders/BannerRGBA.shader.meta','Editor/BadNorthBannerComposer.cs','Editor/BadNorthBannerComposer.cs.meta','Editor/BannerCatalog.json','Editor/BannerCatalog.json.meta','Runtime/BadNorthPreview.cs','GeneratedHeroes/Variants_Hero_Standard_Giant/Variants_Hero_Standard_Giant_Animated.prefab','GeneratedHeroes/Variants_Hero_Standard_Giant/Recipe.json']]
paths+=list((ROOT/'production/scripts').glob('badnorth-banner-*.py'))
(R/'banner-frozen-hashes.json').write_text(json.dumps([{'path':p.relative_to(ROOT).as_posix(),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}for p in sorted(set(paths))],indent=2)+'\n')
print('Frozen',len(set(paths)),'files')
