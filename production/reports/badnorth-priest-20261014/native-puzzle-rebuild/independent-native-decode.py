"""Offline shader approximation: interpolate encoded channels BEFORE native UV lookup.
Does not edit source assets or represent Unity render verification. Gamma project.
"""
from pathlib import Path
import json
import numpy as np
from PIL import Image,ImageDraw
ROOT=Path(__file__).resolve().parents[4];ASSETS=ROOT/'Client/Assets/BadNorthReusable';OUT=Path(__file__).parent
shape=np.asarray(Image.open(ASSETS/'Shared/Texture2D/PartTex_Median_BlurAlpha.png').convert('RGBA'),dtype=np.float32)/255
color=np.asarray(Image.open(ASSETS/'Characters/Priest/Texture2D/PriestNativeColor.png').convert('RGBA'),dtype=np.float32)/255
def bilinear(texture,u,v):
    h,w=texture.shape[:2];x=u*w-.5;y=(1-v)*h-.5;x=np.clip(x,0,w-1);y=np.clip(y,0,h-1)
    x0=np.floor(x).astype(int);y0=np.floor(y).astype(int);x1=np.minimum(x0+1,w-1);y1=np.minimum(y0+1,h-1);wx=(x-x0)[...,None];wy=(y-y0)[...,None]
    return (texture[y0,x0]*(1-wx)+texture[y0,x1]*wx)*(1-wy)+(texture[y1,x0]*(1-wx)+texture[y1,x1]*wx)*wy
def sdf(distance,width):
    edge=np.clip(.5-width*.5,0,1);low=np.maximum(0,edge*(1-width));high=np.minimum(1,edge+width*(1-edge))
    return np.clip((distance-low)/np.maximum(high-low,.00001),0,1)
def decode(path,size=768):
    source=np.asarray(Image.open(path).convert('RGBA'),dtype=np.float32)/255;h,w=source.shape[:2]
    uv=(np.arange(size)+.5)/size;u,v=np.meshgrid(uv,1-uv)
    encoded=bilinear(source,u,v) # no alpha-premultiplication of encoded coordinates
    partuvx=(256+encoded[:,:,0]*128)/512;partuvy=(128+encoded[:,:,1]*128)/256
    native=bilinear(shape,partuvx,partuvy);paint=bilinear(color,encoded[:,:,0],encoded[:,:,1])
    # Finite differences approximate fragment derivatives; main sprite covers full frame.
    main_derivative=w/size
    px=partuvx*512;dy,dx=np.gradient(px);part_derivative=abs(dx)+abs(dy)
    main_width=max(.01,main_derivative*.1);part_width=np.maximum(.01,np.maximum(part_derivative*.1,main_derivative*.001))
    alpha=sdf(encoded[:,:,3],main_width)*sdf(native[:,:,3],part_width);alpha[alpha<.01]=0
    rgb=np.clip(paint[:,:,:3]*(1+encoded[:,:,2,None]),0,1)
    rgba=np.concatenate((rgb,alpha[:,:,None]),2);image=Image.fromarray((rgba*255+.5).astype(np.uint8))
    return image
frames=sorted((ASSETS/'Shared/RebuiltSprites').glob('Archer*.png'))
sheet=Image.new('RGB',(6*256,7*300),(30,39,46));draw=ImageDraw.Draw(sheet)
for i,path in enumerate(frames):
    rendered=decode(path);bbox=rendered.getbbox();cropped=rendered.crop(bbox);cropped.thumbnail((240,270),Image.Resampling.LANCZOS)
    x=(i%6)*256+(256-cropped.width)//2;y=(i//6)*300+25
    sheet.paste(cropped,(x,y),cropped);draw.text(((i%6)*256+7,(i//6)*300+5),path.stem,fill='white')
    if path.stem=='Archer0002':rendered.save(OUT/'independent-Archer0002-native-screen-decode.png')
sheet.save(OUT/'independent-all37-native-screen-decode.png')
print('Read-only diagnostic: 37 Archer body frames, 768px bilinear encoded sampling then PartTex/ColorTex lookup and native SDF approximation; no Unity execution.')
