from pathlib import Path
from PIL import Image
import numpy as np,json
O=Path(__file__).parent;rows=[]
for identity in ['minion','hero']:
 for r in json.loads((O/('reference-'+identity)/'reviewer-15-reference.json').read_text())['combinations']:
  a=np.array(Image.open(O/('reference-'+identity)/r['image']).convert('RGBA'));b=np.array(Image.open(O/('cpu-'+identity)/(r['helmet']+'_'+str(r['level'])+'.png')).convert('RGBA'))
  if b.shape[:2]==(128,128):b=b[2:,:64]
  d=abs(a.astype(int)-b.astype(int));rows.append({'identity':identity,'helmet':r['helmet'],'tier':r['level'],'maxDelta':int(d.max()),'differentPixels':int(np.any(d,axis=2).sum())});assert d.max()<=1,rows[-1]
(O/'reviewer-30-pixel-results.json').write_text(json.dumps({'status':'PASS_OFFLINE_REFERENCE','note':'Independent source-space math vs implementer Python fixtures, not C# execution','rows':rows},indent=2));print('PASS all30 max channel delta <=1/255')
