"""Read-only banner assets, persisted dependencies and source coverage checks."""
from pathlib import Path
import json,re,struct,hashlib
from PIL import Image
ROOT=Path(__file__).resolve().parents[2];ASSETS=ROOT/'Client/Assets';T=ASSETS/'BadNorthReusable';REPORT=ROOT/'production/reports/badnorth-variants-20261016'
catalog=json.loads((T/'Editor/BannerCatalog.json').read_text());assert len(catalog['options'])==5 and len(catalog['motifs'])==13
index={}
for m in T.rglob('*.meta'):
 match=re.search(r'^guid: (\w+)',m.read_text(encoding='utf-8-sig'),re.M)
 if match:index[match[1]]=m.with_suffix('')
paths=list((T/'Environment/GeneratedBannerSamples').rglob('*'))+[T/'GeneratedHeroes/Variants_Hero_Standard_Giant/Variants_Hero_Standard_Giant_Animated.prefab']
references=0
for f in paths:
 if f.suffix not in('.prefab','.asset','.mat'):continue
 text=f.read_text()
 for g in re.findall(r'guid: (\w+)',text):
  if g.startswith('0000000000000000'):continue
  assert g in index,(f,g);references+=1
 if f.suffix=='.prefab':
  ids=re.findall(r'^--- !u!\d+ &(\d+)',text,re.M);assert len(ids)==len(set(ids))
  for v in re.findall(r'\{fileID: (\d+)\}',text):assert v=='0'or v in ids,(f,v)
 if f.name=='FlagMesh.asset':
  assert 'm_VertexCount: 26'in text and'indexCount: 72'in text
  raw=bytes.fromhex(re.search(r'_typelessdata: (\w+)',text)[1]);assert len(raw)==26*64
  values=struct.unpack('<416f',raw)
  for i in range(26):assert values[i*16+10:i*16+14]==(1,1,1,1)
for motif in catalog['motifs']:assert (ROOT/'Client'/motif['sprite']).exists()
for s in json.loads((REPORT/'banner-samples.json').read_text()):
 image=Image.open(T/Path(s['prefab']).parent/'Flag.png')
 assert image.size==tuple(s['texturePixels']) and image.getchannel('A').getbbox()
 assert 'sRGBTexture: 0'in (T/Path(s['prefab']).parent/'Flag.png.meta').read_text()
helper=(T/'Editor/BadNorthBannerComposer.cs').read_text();wave=(T/'Runtime/BadNorthBannerWave.cs').read_text();shader=(T/'Runtime/Shaders/BannerRGBA.shader').read_text()
assert 'Enumerable.Repeat(Color.white,26)'in helper
assert 'instance = Instantiate(baseMesh)'in wave and'filter.sharedMesh = baseMesh'in wave
assert 'vertices[i].x += wave * .5f'in wave and'public void PrepareForSave()'in wave
assert 'mask.r*2'in shader and'mask.g'in shader and'mask.a'in shader
assert 'HasToken(sr.transform,"Decal")'in helper and'old.g,old.b,old.a'in helper
result=json.loads((REPORT/'banner-wave-qa.json').read_text());assert result['changedPixels']>100 and result['fixedPoleEdge']
preview=(T/'Runtime/BadNorthPreview.cs').read_text();assert 'fixedScale'in preview and'WorldToScreenPoint'in preview and'bounds.size.y * .9f'in preview
print(json.dumps({'status':'PASS','shapes':5,'traitDefinitions':13,'persistentSamples':6,'resolvedReferences':references,'frontalChangedPixels':result['changedPixels'],'unityExecuted':False}))
