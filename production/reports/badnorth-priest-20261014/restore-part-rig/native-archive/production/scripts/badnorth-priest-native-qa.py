"""Final YAML native QA (Pillow/NumPy); fixed SDF AA approximates Unity derivatives."""
import importlib.util,json,math,re
from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
S=importlib.util.spec_from_file_location('native',Path(__file__).with_name('badnorth-priest-native.py'))
N=importlib.util.module_from_spec(S);S.loader.exec_module(N)
I=N.I;ROOT=N.DEST;REPORT=N.REPORT

def hermite(keys,t):
    if t<=keys[0][0]:return keys[0][1]
    if t>=keys[-1][0]:return keys[-1][1]
    a,b=next((a,b)for a,b in zip(keys,keys[1:])if a[0]<=t<b[0]);span=b[0]-a[0];u=(t-a[0])/span
    return tuple(x if math.isinf(m)or math.isinf(n) else (2*u**3-3*u*u+1)*x+(u**3-2*u*u+u)*span*m+(-2*u**3+3*u*u)*y+(u**3-u*u)*span*n for x,m,y,n in zip(a[1],a[3],b[1],b[2]))

def trs(p,q,s):
    q=np.array(q);q=q/np.linalg.norm(q);x,y,z,w=q
    r=np.array([[1-2*y*y-2*z*z,2*x*y-2*z*w,2*x*z+2*y*w],[2*x*y+2*z*w,1-2*x*x-2*z*z,2*y*z-2*x*w],[2*x*z-2*y*w,2*y*z+2*x*w,1-2*x*x-2*y*y]])
    m=np.eye(4);m[:3,:3]=r@np.diag(s);m[:3,3]=p;return m

def bilinear(image,u,v):
    a=np.asarray(image,dtype=float)/255
    x=np.clip(u*image.width-.5,0,image.width-1);y=np.clip((1-v)*image.height-.5,0,image.height-1)
    ix=x.astype(int);iy=y.astype(int);jx=np.minimum(ix+1,image.width-1);jy=np.minimum(iy+1,image.height-1)
    fx=(x-ix)[...,None];fy=(y-iy)[...,None]
    return a[iy,ix]*(1-fx)*(1-fy)+a[iy,jx]*fx*(1-fy)+a[jy,ix]*(1-fx)*fy+a[jy,jx]*fx*fy

class Rig:
    def __init__(self):
        self.policy=json.loads((ROOT/'Source/PriestAuthoring.json').read_text())
        docs=I.documents((ROOT/'Prefabs/Priest.prefab').read_text());ts={i:d for i,(k,d)in docs.items()if k==4}
        def path(i):
            d=ts[i];f=I.reference(d,'m_Father')
            return (path(f)+'/'+I.scalar(docs[I.reference(d,'m_GameObject')][1],'m_Name')).strip('/')if f else ''
        self.nodes={path(i):{'parent':path(I.reference(d,'m_Father'))if I.reference(d,'m_Father')else None,'position':N.values(I.scalar(d,'m_LocalPosition')),'rotation':N.values(I.scalar(d,'m_LocalRotation')),'scale':N.values(I.scalar(d,'m_LocalScale'))}for i,d in ts.items()}
        self.index={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:p.with_suffix('')for p in (I.ASSETS/'BadNorthReusable/Shared/RebuiltSprites').glob('*.png.meta')}
        self.default=re.search(r'm_Sprite:.*guid: (\w+)',next(d for k,d in docs.values()if k==212 and 'guid: '+N.P.guid(ROOT/'Material/Priest_Body.mat')in d))[1]
        self.shape=Image.open(I.ASSETS/'BadNorthReusable/Shared/Texture2D/PartTex_Median_BlurAlpha.png').convert('RGBA')
        self.color=Image.open(ROOT/'Texture2D/PriestNativeColor.png').convert('RGBA');self.staff=Image.open(ROOT/'Texture2D/PriestNativeStaff.png').convert('RGBA');self.cache={}
        atlas=Image.open(ROOT/'Texture2D/PriestParts.png').convert('RGBA')
        self.sigil=atlas.crop((1256,atlas.height-145-199,1456,atlas.height-145))
        self.hat=Image.open(ROOT/'Texture2D/PriestNativeMitre.png').convert('RGBA') if 'headwear' in self.policy else None

    def clip(self,action):
        text=(ROOT/('Animations/Priest_'+action+'.anim')).read_text();curves=[]
        for section,attr in [('m_PositionCurves','position'),('m_RotationCurves','rotation'),('m_ScaleCurves','scale'),('m_FloatCurves','alpha')]:
            content=re.search(r'^  '+section+r':(.*?)(?=^  m_)',text,re.M|re.S)[1]
            for data,path in re.findall(r'^  - curve:\n(.*?)^    path: (.*?)\n',content,re.M|re.S):
                keys=[(float(t),N.values(v),N.values(a),N.values(b))for t,v,a,b in re.findall(r'        time: ([^\n]+)\n        value: ([^\n]+)\n        inSlope: ([^\n]+)\n        outSlope: ([^\n]+)',data)]
                if keys:curves.append((path,attr,keys))
        content=text.split('  m_PPtrCurves:',1)[1].split('  m_SampleRate:',1)[0]
        pptr=[(float(t),g)for t,g in re.findall(r'    - time: ([^\n]+)\n      value: \{fileID: 21300000, guid: (\w+)',content)if g in self.index]
        return {'action':action,'length':float(re.search(r'm_StopTime: ([^\n]+)',text)[1]),'loop':int(re.search(r'm_LoopTime: (\d+)',text)[1]),'curves':curves,'pptr':pptr}

    def sample(self,clip,t,left=False,direction=(1,0)):
        state={p:{k:v for k,v in n.items()if k!='parent'}for p,n in self.nodes.items()}
        for p,attr,keys in clip['curves']:
            assert p in state,p
            state[p][attr]=hermite(keys,t)
        # Actual runtime LateUpdate owns Aim, while animation owns SpearAnim.
        state['BounceAnim/SpearAim']['rotation']=(0,math.sqrt(.5),0,math.sqrt(.5))
        mats={}
        for p in sorted(state,key=lambda p:(p.count('/'),len(p))):
            d=state[p];parent=self.nodes[p]['parent'];local=trs(d['position'],d['rotation'],d['scale'])
            if p=='BounceAnim/SpearAim':
                dx,dy=direction;norm=math.hypot(dx,dy);dx/=norm;dy/=norm
                # Priest-specific planar up contract in runtime adapter. Mirror
                # local X exactly as adapter does before parent-local aiming.
                if left:dx=-dx
                local[:3,:3]=np.array([[0,-dy,dx],[0,dx,dy],[-1,0,0]])@np.diag(d['scale'])
            mats[p]=(np.diag([-1,1,1,1])@local if left else local)if parent is None else mats[parent]@local
        frame=self.default
        for kt,g in clip['pptr']:
            if kt<=t:frame=g
        return frame,mats

    def decoded(self,guid):
        if guid in self.cache:return self.cache[guid]
        main=Image.open(self.index[guid]).convert('RGBA');size=512;yy,xx=np.mgrid[:size,:size]
        # Interpolate ENCODED channels at screen resolution BEFORE lookup/SDF.
        e=bilinear(main,(xx+.5)/size,1-(yy+.5)/size)
        part=bilinear(self.shape,(256+e[:,:,0]*128)/512,(128+e[:,:,1]*128)/256)
        rgb=bilinear(self.color,e[:,:,0],e[:,:,1])[:,:,:3]*(1+e[:,:,2:3]);cov=lambda x:np.clip((x-.42)/.12,0,1)
        a=cov(e[:,:,3])*cov(part[:,:,3]);out=np.concatenate((np.clip(rgb,0,1),a[:,:,None]),axis=2)
        image=Image.fromarray(np.uint8(np.rint(out*255)),'RGBA');self.cache[guid]=image;return image

    def headwear_contact(self,frame,relative):
        h=self.policy['headwear']
        def mask(image,m,pivot,ppu):
            w,hh=image.size
            a=np.array([[m[0,0]/ppu,-m[0,1]/ppu,m[0,3]-m[0,0]*pivot[0]*w/ppu+m[0,1]*(1-pivot[1])*hh/ppu],[m[1,0]/ppu,-m[1,1]/ppu,m[1,3]-m[1,0]*pivot[0]*w/ppu+m[1,1]*(1-pivot[1])*hh/ppu],[0,0,1]])
            a=np.array([[1500,0,350],[0,-1500,700],[0,0,1]])@a
            return np.asarray(image.getchannel('A').transform((700,700),Image.Transform.AFFINE,tuple(np.linalg.inv(a)[:2].ravel()),Image.Resampling.BILINEAR))>=128
        body=mask(self.decoded(frame),np.eye(4),(.5,.25),560)
        hat=mask(self.hat,relative,h['pivot'],h['pixelsPerUnit'])
        return int(np.count_nonzero(body&hat))

    def render(self,clip,t,left=False):
        frame,mats=self.sample(clip,t,left);canvas=Image.new('RGBA',(400,400),(28,38,47,255));scale=340;ox=170;oy=290
        visuals=[(N.BODY_PATH,self.decoded(frame),(.5,.25),560),(N.WEAPON_PATH,self.staff,tuple(self.policy['staffPivot']),self.policy['staffPixelsPerUnit'])]
        if self.hat:
            h=self.policy['headwear']
            visuals.insert(1,(h['path'],self.hat,tuple(h['pivot']),h['pixelsPerUnit']))
        for p,attr,keys in clip['curves']:
            if p=='HealSigil' and attr=='alpha':
                alpha=hermite(keys,t)[0]
                if alpha>0:
                    glow=self.sigil.copy();glow.putalpha(glow.getchannel('A').point(lambda a:round(a*alpha)))
                    visuals.append(('HealSigil',glow,(.5,.5),1024))
        for p,image,pivot,ppu in visuals:
            m=mats[p];w,h=image.size
            a=np.array([[m[0,0]/ppu,-m[0,1]/ppu,m[0,3]-m[0,0]*pivot[0]*w/ppu+m[0,1]*(1-pivot[1])*h/ppu],[m[1,0]/ppu,-m[1,1]/ppu,m[1,3]-m[1,0]*pivot[0]*w/ppu+m[1,1]*(1-pivot[1])*h/ppu],[0,0,1]])
            a=np.array([[scale,0,ox],[0,-scale,oy],[0,0,1]])@a
            if abs(np.linalg.det(a))<1e-10:continue
            inv=np.linalg.inv(a);canvas.alpha_composite(image.transform(canvas.size,Image.Transform.AFFINE,tuple(inv[:2].ravel()),Image.Resampling.BICUBIC))
        ImageDraw.Draw(canvas).text((8,8),'%s %.3fs %s'%(clip['action'],t,'left'if left else'right'),fill=(245,245,245));return canvas.convert('RGB')

def run(render=True):
    rig=Rig();metrics={};contacts={}
    for action in N.P.ACTIONS:
        clip=rig.clip(action);areas=[]
        directions=[(math.cos(n*math.pi/4),math.sin(n*math.pi/4))for n in range(8)]+[(.001,1),(-.001,-1)]
        for left in (False,True):
            for direction in directions:
                for n in range(61):
                    frame,mats=rig.sample(clip,clip['length']*n/60,left,direction);assert frame in rig.index
                    assert all(np.isfinite(m).all()for m in mats.values())
                    area=abs(np.linalg.det(mats[N.WEAPON_PATH][:2,:2]));assert area>.01,(action,n,direction,area);areas.append(area)
                    if 'headwear' in rig.policy:
                        h=rig.policy['headwear'];pose=h['frameAttachmentPoses'][frame]
                        expected=mats[N.BODY_PATH]@trs(pose['position'],pose['rotation'],pose['scale'])
                        assert np.allclose(mats[h['path']],expected,atol=2e-7),(action,n,frame,'hat differs from stepped native frame')
                        if frame not in contacts:
                            relative=np.linalg.inv(mats[N.BODY_PATH])@mats[h['path']]
                            contacts[frame]=rig.headwear_contact(frame,relative)
                            assert contacts[frame]>=64,(action,frame,'insufficient actual hat/head opaque intersection',contacts[frame])
        metrics[action]={'duration':clip['length'],'samples10DirectionsBothMirrors':1220,'transformBindings':len(clip['curves']),'bodyFrameKeys':len(clip['pptr']),'minStaffProjectedArea':min(areas)}
        if render:
            count=max(2,round(clip['length']*50))
            frames=[rig.render(clip,clip['length']*n/count)for n in range(count)]
            frames[0].save(REPORT/('Native-Priest-'+action+'.gif'),save_all=True,append_images=frames[1:],duration=20,loop=0)
            sheet=Image.new('RGB',(1600,1600))
            for n in range(16):sheet.paste(rig.render(clip,clip['length']*n/15),(n%4*400,n//4*400))
            sheet.save(REPORT/('Native-Priest-'+action+'-16samples.png'))
    cast=rig.clip('Cast');heal=rig.clip('Heal');_,a=rig.sample(cast,.5);_,b=rig.sample(heal,0)
    assert all(np.allclose(a[p],b[p],atol=1e-6)for p in a),'Cast release -> Heal world discontinuity'
    fa,a=rig.sample(rig.clip('Hit'),.3);fb,b=rig.sample(rig.clip('Idle'),0)
    assert fa==fb and all(np.allclose(a[p],b[p],atol=1e-6)for p in a),'Hit recovery differs from Idle default'
    if render:
        frames=[rig.render(cast,.02*n)for n in range(25)]+[rig.render(heal,.02*n)for n in range(15)]
        frames[0].save(REPORT/'Native-Priest-Cast-to-Heal.gif',save_all=True,append_images=frames[1:],duration=20,loop=0)
        rig.render(rig.clip('Idle'),0).save(REPORT/'Native-Priest-Idle-final.png')
        (REPORT/'native-serialized-sampling.json').write_text(json.dumps(metrics,indent=2)+'\n')
        if contacts:(REPORT/'native-headwear-opaque-contact.json').write_text(json.dumps({'resolutionPerLocalUnit':1500,'minOverlapPixels':min(contacts.values()),'frameOverlaps':contacts,'note':'CPU original-SDF AA approximation, serialized local hat matrix; does not replace Unity visual acceptance'},indent=2)+'\n')
    print('PASS: final YAML 7 actions x61 samples x10 directions x2 mirrors; native PPtr/Hermite, post-LateAim 3D staff plane, Cast.5 -> Heal0 world continuity.');return metrics

if __name__=='__main__':
    import argparse
    p=argparse.ArgumentParser();p.add_argument('--no-render',action='store_true');a=p.parse_args();run(not a.no_render)
