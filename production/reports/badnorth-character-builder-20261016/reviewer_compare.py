from pathlib import Path
from PIL import Image
import numpy as np,json,re,hashlib
R=Path('D:/Nb');O=Path(__file__).parent;T=R/'Client/Assets/BadNorthReusable';rows=[]
for ref in json.loads((O/'reviewer-15-reference.json').read_text())['combinations']:
 a=np.array(Image.open(O/ref['image']).convert('RGBA'));im=Image.open(O/'cpu-reference'/f"{ref['helmet']}_{ref['level']}.png").convert('RGBA');b=np.array(im)[2:,:64]if im.size==(128,128)else np.array(im);d=abs(a.astype(int)-b.astype(int));assert d.max()<=1,(ref['helmet'],ref['level'],d.max());rows.append({'helmet':ref['helmet'],'level':ref['level'],'maxChannelDelta':int(d.max()),'differentPixels':int(np.any(d,axis=2).sum())})
options=json.loads((T/'Editor/CharacterEquipmentCatalog.json').read_text())['options'];expected=json.loads((O/'reviewer-native-level-targets.json').read_text());checked=[]
for row in expected:
 for i,r in enumerate(row['references'],1):
  found=[x for x in options if x['unit']+'.prefab'==row['sourcePrefab']and x['sourceLevel']==i];assert len(found)==1
  x=found[0];assert x['asset']==r['target'].removeprefix('Client/');assert x['source']['guid']==r['guid']and x['source']['fileID']==r['fileID'];assert (R/'Client'/x['asset']).exists();checked.append({'unit':x['unit'],'level':i,'asset':x['asset'],'path':x['path']})
for option in options:
 # Only the declared recipient's valid leaf can establish a source option.
 p=T/'Characters'/option['unit']/'Prefabs'/(option['unit']+'.prefab');s=p.read_text();assert option['path'].split('/')[-1]in re.findall(r'^  m_Name: (.*)',s,re.M)
recipe=json.loads((T/'GeneratedHeroes/MyHero_Repaired/Recipe.json').read_text());saved=np.array(Image.open(T/'GeneratedHeroes/MyHero_Repaired/Parts.png').convert('RGBA'));ref=np.array(Image.open(O/'reference-Beanie-0.png').convert('RGBA'));assert np.array_equal(saved[2:,:64],ref)
source=Image.open(T/'Shared/Texture2D/PartTex_Median_BlurAlpha.png').convert('RGBA');tile=np.array(source.crop((0,source.height-128-128,128,source.height-128)));assert np.array_equal(saved[:,64:],tile[:,64:])
result={'status':'PASS_OFFLINE_REFERENCE','notExecuted':'C# EditorWindow, Unity importer, shader/runtime; implementation Python fixtures are compared independently, not treated as C# output','combinations':rows,'nativeLevelOptionsChecked':checked,'catalogOptionCount':len(options),'repairedExampleLeftLookupExact':True,'sourceRightHalfPreserved':True}
(O/'reviewer-comparison-results.json').write_text(json.dumps(result,indent=2));print('PASS independent pixel agreement <=1/255 rounding 15/15; 12 native selectors; example; right half')
