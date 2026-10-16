from pathlib import Path
from PIL import Image
import numpy as np,json
O=Path(__file__).parent;inventory=json.loads((O/'reviewer-body-frame-inventory.json').read_text())['bodies'];row=next(x for x in inventory if x['role']=='English_Standard');tex=np.array(Image.open('Client/Assets/BadNorthReusable/GeneratedHeroes/Variants_Hero_Standard/Parts.png').convert('RGBA'))[::-1]/255.;h,w=tex.shape[:2]
# Worst-case isolation probe: every positive-alpha source texel becomes neutral,
# zero-alpha RGB stays untouched as in the initial label-extension condition.
new=tex.copy();on=tex[:,:,3]>0;luma=tex[:,:,:3]@np.array([.299,.587,.114]);new[on,:3]=luma[on,None]
hits=[]
for path in row['spriteAssets']:
 a=np.array(Image.open(path).convert('RGBA'))[::-1]/255.;p=a[a[:,:,3]>.5];xy=p[:,:2]*128-.5;x=np.floor(xy[:,0]).astype(int);y=np.floor(xy[:,1]).astype(int);fx=xy[:,0]-x;fy=xy[:,1]-y;v=np.zeros((len(p),4));z=np.zeros(len(p),bool)
 for ox,oy,weight in [(0,0,(1-fx)*(1-fy)),(1,0,fx*(1-fy)),(0,1,(1-fx)*fy),(1,1,fx*fy)]:
  xx=np.clip(x+ox,0,w-1);yy=np.clip(y+oy,0,h-1);v+=new[yy,xx]*weight[:,None];z|=(tex[yy,xx,3]==0)&(weight>0)
 chroma=v[:,:3].max(axis=1)-v[:,:3].min(axis=1);bad=(v[:,3]>.5)&z&(chroma>1/255)
 if bad.any():hits.append({'frame':path,'pixels':int(bad.sum()),'maxResidualChroma':float(chroma[bad].max())})
res={'note':'Independent real-encoded-pixel-center probe, composed Standard lookup; all A>0 neutralized, A0 RGB retained. Conservative subset of bilinear runtime samples, not Unity execution.','frames':len(row['spriteAssets']),'framesWithVisibleResidualHue':len(hits),'hits':hits}
(O/'reviewer-zero-alpha-border-probe.json').write_text(json.dumps(res,indent=2));print(json.dumps({k:v for k,v in res.items()if k!='hits'},indent=2));print(hits[:3])
