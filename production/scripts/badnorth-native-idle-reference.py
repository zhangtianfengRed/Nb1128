"""Read-only native idle frame/cadence diagnostics, no Unity and no asset edits."""
import json,re,math
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
ROOT=Path(__file__).resolve().parents[2]
BN=ROOT/'Client/Assets/BadNorthReusable'
REPORT=ROOT/'production/reports/badnorth-priest-20261015/native-idle-feel'

def sample(image,u,v):
    a=np.asarray(image,dtype=float)/255;x=np.clip(u*image.width-.5,0,image.width-1);y=np.clip((1-v)*image.height-.5,0,image.height-1)
    ix=x.astype(int);iy=y.astype(int);jx=np.minimum(ix+1,image.width-1);jy=np.minimum(iy+1,image.height-1);fx=(x-ix)[...,None];fy=(y-iy)[...,None]
    return a[iy,ix]*(1-fx)*(1-fy)+a[iy,jx]*fx*(1-fy)+a[jy,ix]*(1-fx)*fy+a[jy,jx]*fx*fy

def run():
    idx={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:p.with_suffix('')for p in(BN/'Shared/RebuiltSprites').glob('*.png.meta')}
    part=Image.open(BN/'Shared/Texture2D/PartTex_Median_BlurAlpha.png').convert('RGBA');records=[]
    for role,clip,offset in [('English_Spear','Spearman_Idle',0),('English_Archer','Archer_Idle',256),('English_SwordShield','Swordsman_Idle',0)]:
        text=(BN/'Characters'/role/'Animations'/(clip+'.anim')).read_text();p=text.split('  m_PPtrCurves:',1)[1].split('  m_SampleRate:',1)[0]
        keys=[(float(t),g)for t,g in re.findall(r'    - time: ([^\n]+)\n      value: \{fileID: 21300000, guid: (\w+)',p)if g in idx]
        frames=[];stats=[];masks=[]
        for t,g in keys[:4]:
            main=Image.open(idx[g]).convert('RGBA');s=512;yy,xx=np.mgrid[:s,:s];e=sample(main,(xx+.5)/s,1-(yy+.5)/s)
            lookup=sample(part,(offset+e[:,:,0]*128)/512,(128+e[:,:,1]*128)/256)
            mask=(e[:,:,3]>=.5)&(lookup[:,:,3]>=.5);ys,xs=np.where(mask)
            rgba=np.concatenate((np.clip(lookup[:,:,:3]*(1+e[:,:,2:3]),0,1),mask[:,:,None]),axis=2)
            image=Image.fromarray(np.uint8(rgba*255),'RGBA');canvas=Image.new('RGBA',(512,512),(30,39,49,255));canvas.alpha_composite(image);frames.append(canvas.convert('RGB'));masks.append(mask)
            stats.append({'time':t,'frame':idx[g].name,'sourcePixelBounds':[xs.min()/4,ys.min()/4,(xs.max()+1)/4,(ys.max()+1)/4],'sourcePixelCentroid':[xs.mean()/4,ys.mean()/4]})
        centers=np.array([e['sourcePixelCentroid']for e in stats]);bounds=np.array([e['sourcePixelBounds']for e in stats])
        diffs=[int(np.count_nonzero(a^b))for a,b in zip(masks,masks[1:]+masks[:1])]
        sheet=Image.new('RGB',(1024,550),(30,39,49));draw=ImageDraw.Draw(sheet)
        for n,image in enumerate(frames):sheet.paste(image.resize((256,256),Image.Resampling.LANCZOS),(n*256,30));draw.text((n*256+8,8),'%s %.3fs'%(stats[n]['frame'],stats[n]['time']),fill='white')
        sheet.save(REPORT/(clip+'-four-native-frames.png'))
        records.append({'role':role,'clip':clip,'loopDuration':float(re.search(r'm_StopTime: ([^\n]+)',text)[1]),'frameTimes':[t for t,g in keys],'poseUpdatesHzApprox':6,'frames':stats,'centroidPeakToPeakSourcePixels':np.ptp(centers,axis=0).tolist(),'edgeBoundsPeakToPeakSourcePixels':np.ptp(bounds,axis=0).tolist(),'adjacentChangedMaskPixelsAt4x':diffs,'spritePixelsPerUnit':140,'note':'Bilinear encoded before original SDF lookup; alpha0.5 diagnostic. Contour changes are not a global rigid-body translation; not Unity derivative-AA validation.'})
    (REPORT/'native-idle-reference-evidence.json').write_text(json.dumps(records,indent=2)+'\n')
    print(json.dumps([{k:r[k]for k in ('clip','frameTimes','centroidPeakToPeakSourcePixels','edgeBoundsPeakToPeakSourcePixels')}for r in records],indent=2))

if __name__=='__main__':run()
