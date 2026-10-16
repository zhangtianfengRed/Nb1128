"""Report-only mirror of actual Helmet contribution raster + override mask contract.
No Unity execution and no Assets writes. Python runtime requires NumPy/Pillow.
"""
from pathlib import Path
import importlib.util,json,hashlib,re
import numpy as np
from PIL import Image,ImageDraw
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'production/reports/badnorth-existing-character-edit-20261016'
spec=importlib.util.spec_from_file_location('compose',Path(__file__).with_name('badnorth-character-repaired.py'))
B=importlib.util.module_from_spec(spec);spec.loader.exec_module(B)

def crop(mask):
 y,x=np.where(mask);return [int(x.min()),int(y.min()),int(x.max()-x.min()+1),int(y.max()-y.min()+1)]

def main():
 results=[];tiles=[]
 for helmet in ['Pointy','Kettle','Square','Beanie','Round']:
  rows,*_=B.legacy.prepare(1,helmet,2,True,False)
  lib=B.legacy.CAT['libraries'][1]
  hp=next(n['path'] for n in lib['nodes'] if 'Helmet' in n['tokens'] and '#'+helmet in n['tokens'])
  canvas=np.zeros((126,64,4));contrib=np.zeros((126,64))
  yy,xx=np.mgrid[:126,:64];points=np.stack([(xx+.5)/100-.32,(yy+.5)/100-.63,np.ones_like(xx)],-1)
  head_rows=0
  for row in sorted(rows,key=lambda r:r['z'],reverse=True):
   sp=row['sprite'];target=B.TARGET[row['sourceRenderer']][1]
   sg=re.search(r'm_Sprite: .*guid: (\w+)',target)[1]
   data=np.asarray(Image.open(B.SPRITEPATHS[sg]).convert('RGBA'),dtype=float)[::-1]/255
   local=points@np.linalg.inv(row['matrix']).T;w,h=sp['canvas'];px,py=sp['pivot']
   sx=local[:,:,0]*sp['pixelsToUnits']+px*w;sy=local[:,:,1]*sp['pixelsToUnits']+py*h
   rgba=B.sample(data,sx,sy)*np.array([row['color'][c] for c in 'rgba'])
   rgba*=((sx>=0)&(sy>=0)&(sx<w)&(sy<h))[...,None]
   a=rgba[:,:,3];ishead=B.legacy.under(row['path'],hp);head_rows+=int(ishead)
   contrib=(a if ishead else 0)+contrib*(1-a)
   canvas[:,:,:3]=rgba[:,:,:3]*a[...,None]+canvas[:,:,:3]*(1-a[...,None])
   canvas[:,:,3]=a+canvas[:,:,3]*(1-a)
  canvas[:,:,:3]=np.divide(canvas[:,:,:3],canvas[:,:,3:4],out=np.zeros_like(canvas[:,:,:3]),where=canvas[:,:,3:4]>0)
  original=np.zeros((128,128,4));original[:126,:64]=canvas
  head=np.zeros((128,128),bool);head[:126,:64]=contrib>1e-5;body=~head
  assert head_rows>0 and head.any() and (head & body).sum()==0
  variants=[]
  for name,masks in [('head',[head]),('body',[body]),('both',[head,body])]:
   output=original.copy();selected=np.zeros_like(head)
   for mask in masks:
    selected|=mask;output[mask,:3]=[.15,.6,.85] if mask is head else [.8,.25,.12]
   assert np.array_equal(output[:,:,3],original[:,:,3])
   assert np.array_equal(output[~selected],original[~selected])
   variants.append(output)
  # Both crop inputs can be saved/reloaded independently, then merged into one output.
  merged=original.copy();rects=[]
  for mask,color in [(head,[.15,.6,.85]),(body,[.8,.25,.12])]:
   x,y,w,h=crop(mask);rects.append([x,y,w,h]);private=np.empty((h,w,4));private[:,:,:3]=color;private[:,:,3]=original[y:y+h,x:x+w,3]
   roi=merged[y:y+h,x:x+w];localmask=mask[y:y+h,x:x+w];roi[localmask,:3]=private[localmask,:3]
  assert np.array_equal(merged,variants[-1])
  results.append(dict(helmet=helmet,actualHelmetPath=hp,contributingRenderers=head_rows,headPixels=int(head.sum()),bodyPixels=int(body.sum()),cropRects=rects,alphaExact=True,unselectedExact=True,privateCropReloadExact=True,maskSha256=hashlib.sha256(head.tobytes()).hexdigest()))
  images=[]
  for title,array in zip(['Base','Head only','Body only','Both'],[original]+variants):
   # Report view only: bottom-left lookup shown upright; mask RGB in transparent areas hidden.
   rgb=array[:,:,:3]*array[:,:,3:4]+np.array([.14,.18,.23])*(1-array[:,:,3:4])
   im=Image.fromarray(np.rint(np.clip(rgb[::-1],0,1)*255).astype('uint8')).resize((256,256),Image.Resampling.NEAREST)
   ImageDraw.Draw(im).text((130,8),title,fill='white');images.append(im)
  rowimage=Image.new('RGB',(1024,280));[rowimage.paste(im,(i*256,24))for i,im in enumerate(images)]
  ImageDraw.Draw(rowimage).text((5,5),helmet+' - actual Helmet alpha contribution mask',fill='white');tiles.append(rowimage)
 sheet=Image.new('RGB',(1024,280*len(tiles)));[sheet.paste(im,(0,i*280))for i,im in enumerate(tiles)];sheet.save(OUT/'texture-head-body-mask-fixture.png')
 (OUT/'texture-head-body-mask-results.json').write_text(json.dumps(dict(scope='CPU mirror; no Unity import/save execution',cases=results,allPassed=True),indent=2),encoding='utf-8')
 print('PASS: 5 real Helmet masks; head/body/both alpha + isolation + private crop reload exact')
if __name__=='__main__':main()
