"""Deterministic generated-art crop/resize/nine-slice only. Report outputs, no Unity."""
from pathlib import Path
import json,hashlib,io
import numpy as np
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';DEST=OUT/'processed';DEST.mkdir(exist_ok=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def clean(p):
 im=Image.open(p).convert('RGBA');a=np.asarray(im).copy();binary=Image.fromarray(np.where(a[:,:,3]>0,1,0).astype('uint8')).copy();seed=(im.width//2,im.height//2)
 assert binary.getpixel(seed)==1,'Main face center must be opaque; inspect new source'
 ImageDraw.floodfill(binary,seed,255);main=np.asarray(binary)==255;removed=(a[:,:,3]>0)&~main;before=a[:,:,3].copy()
 assert not removed.any()or int(before[removed].max())<=8,'Opaque disconnected detail: requires visual review, never discard automatically'
 a[~main]=0;cleaned=Image.fromarray(a);box=cleaned.getbbox();crop=cleaned.crop(box)
 return crop,dict(source=p.relative_to(ROOT).as_posix(),sourceSHA256=sha(p),sourceSize=list(im.size),alphaRange=[int(before.min()),int(before.max())],opaquePixels=int((before==255).sum()),transparentPixels=int((before==0).sum()),mainComponentCrop=list(box),mainComponentSize=list(crop.size),orphanPixelsRemoved=int(removed.sum()),orphanMaxAlpha=int(before[removed].max())if removed.any()else 0,cleanup='Keep center-face alpha>0 4-connected component; discard only disconnected orphan pixels; original connected RGBA untouched')
def sliced(im,size,b):
 w,h=im.size;tw,th=size;l,bot,r,t=b;assert tw>=l+r and th>=t+bot
 sx=[0,l,w-r,w];sy=[0,t,h-bot,h];tx=[0,l,tw-r,tw];ty=[0,t,th-bot,th];out=Image.new('RGBA',size)
 for x in range(3):
  for y in range(3):
   piece=im.crop((sx[x],sy[y],sx[x+1],sy[y+1]));piece=piece.resize((tx[x+1]-tx[x],ty[y+1]-ty[y]),Image.Resampling.LANCZOS);out.paste(piece,(tx[x],ty[y]))
 return out
def main():
 records=[];images=[]
 for id in ['primary-action','ivory-panel']+(['secondary-action']if(OUT/'raw/secondary-action.png').exists()else[]):
  im,source=clean(OUT/'raw'/(id+'.png'));im.save(DEST/(id+'-clean-crop.png'))
  button=id.endswith('-action');scale=152/im.height if button else 1020/im.width;base=im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.LANCZOS);border=[48,20,48,20]if button else[32,32,32,32]
  sizes=[(368,152)]if button else[(1020,606),(894,165)]
  for size in sizes:
   result=sliced(base,size,border)
   for variant in ['Simple','Sliced']:
    name=id+'-'+str(size[0])+'x'+str(size[1])+'-'+variant;p=DEST/(name+'.png');result.save(p)
    records.append(dict(id=name,**source,output=p.relative_to(ROOT).as_posix(),outputSHA256=sha(p),outputSize=list(size),uniformPreScale=scale,scaledSourceSize=list(base.size),nineSliceBandsLTRB=border,unitySpriteBorderLTRB=border if variant=='Sliced'else[0,0,0,0],variant=variant,method='Alpha-component cleanup + safe crop + one uniform resize + middle-band nine-slice; no repaint, recolor or old-source composition',status='native QA pending; not imported'));images.append((name,result))
 (OUT/'process-outputs.json').write_text(json.dumps(records,ensure_ascii=False,indent=2),encoding='utf-8')
 sheet=Image.new('RGB',(1600,1400),(71,74,77));draw=ImageDraw.Draw(sheet);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',20);y=10
 for name,im in images[::2]:
  draw.text((20,y),name+' actual pixels',fill='white',font=font);y+=30;sheet.paste(im,(20,y),im);y+=im.height+25
 character=ROOT/'production/reports/kings-league-role-match-20261021/visual/natural/warrior--default-idle.png'
 if character.exists():
  im=Image.open(character).convert('RGBA');im.thumbnail((400,550));sheet.paste(im,(1150,100),im);draw.text((1150,50),'Actual current character',font=font,fill='white')
 sheet.save(OUT/'NATIVE_FIT_QA.jpg',quality=96);print([(r['id'],r['mainComponentSize'],r['orphanPixelsRemoved'])for r in records])
if __name__=='__main__':main()
