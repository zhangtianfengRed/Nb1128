"""Prepare generated blank track/toggle/title art, preserving painted caps at native geometry."""
from pathlib import Path
import importlib.util,json
import numpy as np
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
s=importlib.util.spec_from_file_location('process',ROOT/'production/scripts/kings-league-characterstyle-process.py');P=importlib.util.module_from_spec(s);s.loader.exec_module(P)
def main():
 rows=[];images=[]
 for name,sizes in [('progress-track',[(184,38),(207,56)]),('progress-fill',[(180,34)]),('toggle-off',[(194,56)]),('toggle-on',[(194,56)]),('title-plate',[(700,143),(571,113)])]:
  raw=OUT/'raw'/(name+'.png')
  try:im,source=P.clean(raw)
  except AssertionError:
   # Some generated caps include disconnected painted glints. Keep all pixels instead
   # of treating them as orphans; never weaken the alpha8 cleanup gate.
   full=Image.open(raw).convert('RGBA');a=np.asarray(full);box=Image.fromarray((a[:,:,3]>8).astype('uint8')*255).getbbox();inside=np.zeros(a.shape[:2],dtype=bool);inside[box[1]:box[3],box[0]:box[2]]=True;removed=(a[:,:,3]>0)&~inside;assert int(a[:,:,3][removed].max())<=8
   im=full.crop(box);source=dict(source=raw.relative_to(ROOT).as_posix(),sourceSHA256=P.sha(raw),sourceSize=list(full.size),mainComponentCrop=list(box),orphanPixelsRemoved=int(removed.sum()),orphanMaxAlpha=int(a[:,:,3][removed].max()),cleanup='All disconnected painted details inside alpha>8 bounding rectangle retained; discard only exterior alpha<=8 noise. No component removal')
  for w,h in sizes:
   scale=h/im.height;base=im.resize((round(im.width*scale),h),Image.Resampling.LANCZOS)
   cap=min(round(h*.45),(base.width-1)//2,(w-1)//2);b=[cap,2,cap,2]
   result=P.sliced(base,(w,h),b);ident=name+'-'+str(w)+'x'+str(h);path=OUT/'processed'/(ident+'.png');result.save(path)
   rows.append(dict(id=ident,**source,output=path.relative_to(ROOT).as_posix(),outputSHA256=P.sha(path),outputSize=[w,h],uniformHeightScale=scale,scaledSourceSize=list(base.size),nineSliceBandsLTRB=b,method='Inspected contiguous blank source alpha cleanup (max orphan alpha8), safe crop, uniform native-height scale then center-band adaptation. Painted corner/cap thickness preserved; no recolor/redraw/old-source use.'))
   images.append((ident,result))
 (OUT/'functional-process-outputs.json').write_text(json.dumps(rows,indent=2),encoding='utf-8')
 sheet=Image.new('RGB',(1000,780),(55,61,67));d=ImageDraw.Draw(sheet);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',18);y=15
 for ident,im in images:d.text((10,y),ident,font=font,fill='white');sheet.paste(im,(260,y),im);y+=im.height+24
 sheet.save(OUT/'FUNCTIONAL_NATIVE_FIT_QA.jpg',quality=96);print([(r['id'],r['orphanPixelsRemoved'],r['orphanMaxAlpha'])for r in rows])
if __name__=='__main__':main()
