"""One native-body attachment; UV Jacobian per PPtr frame, step tracks only."""
import importlib.util,json,math,re,zlib
from pathlib import Path
import numpy as np
from PIL import Image

BODY='BodyAnim/BodySprite/BodySprite'
PATH=BODY+'/PriestMitre'

def curve(keys):
    out='      serializedVersion: 2\n      m_Curve:\n'
    for t,v in keys:
        value='{'+', '.join('%s: %.9g'%(c,x)for c,x in zip('xyzw',v))+'}'
        step='{'+', '.join(c+': Infinity'for c in 'xyzw'[:len(v)])+'}'
        weight='{'+', '.join(c+': 0.33333334'for c in 'xyzw'[:len(v)])+'}'
        out+='      - serializedVersion: 3\n        time: %.9g\n        value: %s\n        inSlope: %s\n        outSlope: %s\n        tangentMode: 0\n        weightedMode: 0\n        inWeight: %s\n        outWeight: %s\n'%(t,value,step,step,weight,weight)
    return out+'      m_PreInfinity: 2\n      m_PostInfinity: 2\n      m_RotationOrder: 4\n'

def build(N):
    P=N.P;I=N.I;root=N.DEST;texture=root/'Texture2D/PriestNativeMitre.png'
    if not texture.exists():return None
    original=texture.read_bytes();hat=Image.open(texture).convert('RGBA');bbox=hat.getchannel('A').point(lambda a:255 if a>=128 else 0).getbbox();assert bbox
    l,t,r,b=bbox;px=(l+r)/2/hat.width
    alpha=np.asarray(hat)[:,:,3];center=round(px*hat.width);half=max(1,round((r-l)*.1))
    central=np.argwhere(alpha[:,center-half:center+half]>=128)
    brim_bottom=int(central[:,0].max())+1
    py=(hat.height-brim_bottom)/hat.height;ppu=(r-l)/.14
    meta=(root/'Texture2D/PriestNativeStaff.png.meta').read_text()
    meta=meta.replace(P.guid(root/'Texture2D/PriestNativeStaff.png'),P.guid(texture))
    meta=re.sub(r'spritePivot: .*','spritePivot: {x: %.9g, y: %.9g}'%(px,py),meta)
    meta=re.sub(r'spritePixelsToUnits: .*','spritePixelsToUnits: %.9g'%ppu,meta)
    texture.with_suffix('.png.meta').write_text(meta)
    index={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:p.with_suffix('')for p in (I.ASSETS/'BadNorthReusable/Shared/RebuiltSprites').glob('*.png.meta')}
    shape=np.asarray(Image.open(I.ASSETS/'BadNorthReusable/Shared/Texture2D/PartTex_Median_BlurAlpha.png').convert('RGBA'))
    default='a25b55992df756d3bed3c2077c2a1f02';poses={}
    def pose(guid):
        if guid in poses:return poses[guid]
        image=np.asarray(Image.open(index[guid]).convert('RGBA'));yy,xx=np.mgrid[:image.shape[0],:image.shape[1]]
        uv=image[:,:,:2]/255.;sx=np.clip((256+uv[:,:,0]*128).astype(int),0,511);sy=np.clip((256-(128+uv[:,:,1]*128)).astype(int),0,255)
        mask=(image[:,:,3]>=128)&(shape[sy,sx,3]>=128)&(image[:,:,0]<128)&(image[:,:,1]>=148)
        assert mask.sum()>=12,(index[guid],mask.sum())
        design=np.column_stack((uv[mask],np.ones(mask.sum())));target=np.column_stack(((xx[mask]+.5-64)/140,(128-yy[mask]-.5-32)/140))
        affine=np.linalg.lstsq(design,target,rcond=None)[0]
        up=affine[1];right=affine[0]
        # Actual visible head cloud, not a nominated UV point: seat the center
        # brim into the top 14% of the head, beneath its narrow SDF apex.
        up_unit=up/np.linalg.norm(up);right_unit=np.array([up_unit[1],-up_unit[0]])
        heights=target@up_unit;lateral=target@right_unit
        anchor=up_unit*(heights.max()-.14*np.ptp(heights))+right_unit*((lateral.min()+lateral.max())*.5)
        angle=math.atan2(-up[0],up[1]);q=[0,0,math.sin(angle/2),math.cos(angle/2)]
        width=np.linalg.norm(right)*.46*1.1;height=np.linalg.norm(up)*.42*.8
        scale=[width/.14,height/((b-t)/ppu),1]
        rms=float(np.sqrt(np.mean((design@affine-target)**2)))
        poses[guid]={'frame':index[guid].name,'position':[float(anchor[0]),float(anchor[1]),-.002],'rotation':q,'scale':scale,'headUVFitRms':rms,'headMaskPixels':int(mask.sum()),'opaqueHeadUpBounds':[float(heights.min()),float(heights.max())],'headUVJacobian':affine.tolist()}
        return poses[guid]
    for action in P.ACTIONS:
        path=root/('Animations/Priest_'+action+'.anim');text=path.read_text()
        pptr=text.split('  m_PPtrCurves:',1)[1].split('  m_SampleRate:',1)[0]
        keys=[(float(t),g)for t,g in re.findall(r'    - time: ([^\n]+)\n      value: \{fileID: 21300000, guid: (\w+)',pptr)if g in index]or [(0,default)]
        for section,attr,field in [('m_PositionCurves',1,'position'),('m_RotationCurves',2,'rotation'),('m_ScaleCurves',3,'scale')]:
            track='  - curve:\n'+curve([(t,pose(g)[field])for t,g in keys])+'    path: '+PATH+'\n'
            m=re.search(r'^  '+section+r':(.*?)(?=^  m_)',text,re.M|re.S);content='\n'if m[1].strip()=='[]'else m[1]
            text=text[:m.start(1)]+content+track+text[m.end(1):]
            binding='    - serializedVersion: 2\n      path: %s\n      attribute: %s\n      script: {fileID: 0}\n      typeID: 4\n      customType: 0\n      isPPtrCurve: 0\n      isIntCurve: 0\n      isSerializeReferenceCurve: 0\n'%(zlib.crc32(PATH.encode()),attr)
            text=text.replace('    pptrCurveMapping:',binding+'    pptrCurveMapping:',1)
        P.save(path,text)
    source=root/'Prefabs/Priest.prefab';docs=I.documents(source.read_text());names=I.gameobjects(docs)
    bodyrenderer=next(d for k,d in docs.values()if k==212 and 'guid: '+P.guid(root/'Material/Priest_Body.mat')in d)
    bodygo=I.reference(bodyrenderer,'m_GameObject');bodytransform=I.transform(docs,bodygo)
    go=docs[bodygo][1];transform=docs[bodytransform][1];renderer=bodyrenderer;initial=pose(default)
    go=re.sub(r'^--- !u!1 &\d+','--- !u!1 &11003',go);go=I.set_scalar(go,'m_Name','PriestMitre')
    go=re.sub(r'^  m_Component:.*?(?=^  m_Layer:)','  m_Component:\n  - component: {fileID: 44003}\n  - component: {fileID: 21203}\n',go,flags=re.M|re.S)
    transform=re.sub(r'^--- !u!4 &\d+','--- !u!4 &44003',transform)
    for field,value in [('m_GameObject','{fileID: 11003}'),('m_Father','{fileID: %s}'%bodytransform)]:transform=I.set_scalar(transform,field,value)
    for field,key in [('m_LocalPosition','position'),('m_LocalRotation','rotation'),('m_LocalScale','scale')]:transform=I.set_scalar(transform,field,'{'+', '.join('%s: %.9g'%(c,x)for c,x in zip('xyzw',initial[key]))+'}')
    transform=I.children(transform,[])
    renderer=re.sub(r'^--- !u!212 &\d+','--- !u!212 &21203',renderer)
    for field,value in [('m_GameObject','{fileID: 11003}'),('m_Sprite','{fileID: 21300000, guid: %s, type: 3}'%P.guid(texture)),('m_SortingOrder','5')]:renderer=I.set_scalar(renderer,field,value)
    renderer=re.sub(r'^  m_Materials:.*?(?=^  m_StaticBatchInfo:)','  m_Materials:\n  - {fileID: 2100000, guid: %s, type: 2}\n'%P.guid(root/'Material/Priest_Staff.mat'),renderer,flags=re.M|re.S)
    docs[bodytransform]=(4,I.children(docs[bodytransform][1],[44003]));docs[11003]=(1,go);docs[44003]=(4,transform);docs[21203]=(212,renderer)
    P.save(source,I.HEADER+''.join(d for k,d in docs.values()),'PrefabImporter')
    assert texture.read_bytes()==original
    return {'path':PATH,'sha256':I.digest(original),'opaqueBBoxTopOrigin':bbox,'brimCentralBottomPixel':brim_bottom,'pivot':[px,py],'pixelsPerUnit':ppu,'anchorPolicy':'actual opaque head up-projection top inset14% head height; lateral midpoint; fitted UV Jacobian up direction','headRelativeWidth':1.1,'headRelativeHeight':.8,'frameAttachmentPoses':poses,'trackPolicy':'step Position/Rotation/Scale at final body PPtr times; inherit actual body renderer 3D transforms; no independent head/limb bones'}
