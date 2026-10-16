from pathlib import Path
import json,re
R=Path('D:/Nb');T=R/'Client/Assets/BadNorthReusable';O=Path(__file__).parent;S=Path('D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets')
cat=json.loads((T/'Editor/BannerCatalog.json').read_text());portable=json.loads(Path('D:/BadNorth_PC_Extract/portable-sprites/manifest.json').read_text());raw={(x['guid'],x['fileID']):s['identity']for s in portable['sprites']for x in s['rawReferences']};records=json.loads((T/'PCImportSourceManifest.json').read_text())['records'];targets={r['sourceIdentity']:r['target']for r in records if r['kind']=='rebuiltSprite'};rows=[]
for m in cat['motifs']:
 text=(S/m['source']).read_text();ref=re.search(r'infoSprite: \{fileID: (\d+), guid: (\w+)',text);identity=raw[(ref[2],int(ref[1]))];expected='Assets/BadNorthReusable/'+targets[identity];assert expected==m['sprite'],(expected,m)
 rows.append({'motif':m['id'],'source':m['source'],'sourceSpriteIdentity':identity,'target':expected})
assert len(rows)==13
(O/'reviewer-banner-motif-sources.json').write_text(json.dumps({'status':'PASS_SOURCE_MAPPING','motifs':rows},indent=2));print('PASS 13 raw infoSprite references exactly match portable catalog targets')
