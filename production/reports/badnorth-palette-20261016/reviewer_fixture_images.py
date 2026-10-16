from pathlib import Path
from PIL import Image
import numpy as np,json
O=Path(__file__).parent;rows=[];model=json.loads((O/'palette-model-results.json').read_text())
for row in model['results']:
 p=O/(row['name']+'.png')
 if not p.exists():continue
 a=np.asarray(Image.open(p).convert('RGB'));parts=[a[30:235,i*240+40:i*240+200]for i in range(3)];bg=np.array([36,46,59]);white=parts[1];visible=np.any(white!=bg,axis=2);chroma=np.ptp(white[visible].astype(int),axis=1);assert len(chroma)>0 and chroma.max()==0,(row['name'],chroma.max())
 changed=np.any(parts[0]!=parts[2],axis=2);reds=parts[2][changed];assert len(reds)>0;assert np.all(reds[:,1:]==0),(row['name'],'replacement retains hue')
 rows.append({'case':row['name'],'whiteVisiblePixels':int(visible.sum()),'whiteMaxRgbChroma':int(chroma.max()),'changedPixels':int(changed.sum()),'replacementGreenBlueMax':int(reds[:,1:].max())})
(O/'reviewer-rendered-fixture-colors.json').write_text(json.dumps({'status':'PASS_OFFLINE_IMAGE_CHECK','note':'Independent pixel inspection of saved CPU sheets only; not C# or Unity execution. Crops exclude titles. Full-model region isolation is reviewed separately.','cases':rows},indent=2));print('PASS',len(rows),'actual saved decoded sheets neutral-white and pure-red replacements')
