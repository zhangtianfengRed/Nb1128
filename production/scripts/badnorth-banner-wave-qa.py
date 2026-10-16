"""Frontal CPU projection of the saved mesh and the actual portable mask shader."""
from pathlib import Path
import importlib.util,re,struct,json
import numpy as np
from PIL import Image
sp=importlib.util.spec_from_file_location('banner',Path(__file__).with_name('badnorth-banner-samples.py'));b=importlib.util.module_from_spec(sp);sp.loader.exec_module(b)
folder=b.OUT/'Rook_Giant';text=(folder/'FlagMesh.asset').read_text();data=bytes.fromhex(re.search(r'_typelessdata: (\w+)',text)[1]);vertices=np.array(struct.unpack('<416f',data)).reshape(26,16)
texture=np.array(Image.open(folder/'Flag.png').convert('RGBA')).astype(float)/255
def sample(time):
 v=vertices.copy();width=v[:,0].max();t=v[:,0]/width;wave=.012*t*t*np.sin(time*1.3*np.pi*2-t*5);v[:,0]+=wave*.5;v[:,2]+=wave
 assert np.max(np.abs(v[:2,:3]-vertices[:2,:3]))==0
 return v
def render(time):
 v=sample(time);w,h=600,380;ppu=600;xs=(np.arange(w)+.5-50)/ppu;ys=(55-np.arange(h)-.5)/ppu
 edges=v[::2,0];uvx=np.interp(xs,edges,vertices[::2,14]);uvy=(ys-vertices[0,1])/(vertices[1,1]-vertices[0,1]);inside=(xs[None,:]>=edges[0])&(xs[None,:]<=edges[-1])&(uvy[:,None]>=0)&(uvy[:,None]<=1)
 sh,sw=texture.shape[:2];x=np.clip(uvx*sw-.5,0,sw-1);y=np.clip((1-uvy)*sh-.5,0,sh-1);x0=x.astype(int);y0=y.astype(int);x1=np.minimum(x0+1,sw-1);y1=np.minimum(y0+1,sh-1);fx=(x-x0)[None,:,None];fy=(y-y0)[:,None,None]
 a=texture[y0[:,None],x0[None,:]]*(1-fx)+texture[y0[:,None],x1[None,:]]*fx;c=texture[y1[:,None],x0[None,:]]*(1-fx)+texture[y1[:,None],x1[None,:]]*fx;mask=a*(1-fy)+c*fy
 field=np.clip(mask[:,:,0:1]*2,0,1);tint=np.array([.32,.47,.63]);cloth=(1-field)+field*tint;emblem=tint*(1-field)+field;color=cloth*(1-mask[:,:,1:2])+emblem*mask[:,:,1:2];alpha=mask[:,:,3:4]*inside[:,:,None];bg=np.array([35,42,52])/255;rgb=color*alpha+bg*(1-alpha)
 return Image.fromarray(np.round(np.clip(rgb,0,1)*255).astype('uint8'))
first=render(0);second=render(.25);a=np.array(first);z=np.array(second);pixels=int(np.count_nonzero(np.any(a!=z,axis=2)));assert pixels>100
frames=[render(i/30)for i in range(60)];frames[0].save(b.REPORT/'banner-wave.gif',save_all=True,append_images=frames[1:],duration=33,loop=0)
sheet=Image.new('RGB',(1200,380));sheet.paste(first,(0,0));sheet.paste(second,(600,0));sheet.save(b.REPORT/'banner-wave-frame-difference.png')
result={'source':'saved 26vertex mesh, actual shader R/G/A decode, same frontal orthographic projection','t0':0,'t1':.25,'changedPixels':pixels,'maxVertexDelta':float(np.max(np.linalg.norm(sample(.25)[:,:3]-sample(0)[:,:3],axis=1))),'fixedPoleEdge':True,'frames':60,'unityValidation':False}
(b.REPORT/'banner-wave-qa.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result))
