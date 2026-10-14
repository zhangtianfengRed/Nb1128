"""Read final serialized hat tracks; test attachment against decoded opaque body pixels.
No authoring pose table is used. Parent body 3D transforms apply to both surfaces.
"""
from pathlib import Path
import re,json
import numpy as np
from PIL import Image
HERE=Path(__file__).parent
scope={'__file__':str(HERE/'independent-native-contract.py')}
exec((HERE/'independent-native-contract.py').read_text().split('maximum=0.;checks=0')[0],scope)
ROOT=scope['ROOT'];SRC=scope['SRC'];I=scope['I'];parse=scope['parse'];evaluate=scope['eval']
decoder={'__file__':str(HERE/'independent-native-decode.py')}
exec((HERE/'independent-native-decode.py').read_text().split('frames=sorted')[0],decoder)
docs=I.documents((SRC/'Prefabs/Priest.prefab').read_text());names=I.gameobjects(docs)
assert 'PriestMitre' in names,'Headwear not yet generated'
hatgo=names['PriestMitre'];hat_tr=I.transform(docs,hatgo);hat_doc=docs[hat_tr][1]
bodyrender=next(d for k,d in docs.values()if k==212 and 'guid: 6417aeee51895568ace8e52f64fa04c9' in d)
bodygo=I.reference(bodyrender,'m_GameObject');bodytr=I.transform(docs,bodygo)
assert I.reference(hat_doc,'m_Father')==bodytr,'Hat must inherit actual body renderer transform'
assert I.scalar(bodyrender,'m_FlipX')=='0' and I.scalar(bodyrender,'m_FlipY')=='0'
path='BodyAnim/BodySprite/BodySprite/PriestMitre'
hatimg=Image.open(SRC/'Texture2D/PriestNativeMitre.png').convert('RGBA');pixels=np.asarray(hatimg);ys,xs=np.where(pixels[:,:,3]>=128)
hm=(SRC/'Texture2D/PriestNativeMitre.png.meta').read_text();pivot=np.array([float(v)for v in re.search(r'spritePivot: \{x: (.*?), y: (.*?)\}',hm).groups()]);ppu=float(re.search(r'spritePixelsToUnits: (.*)',hm)[1])
hatcloud=np.array([(xs+.5-pivot[0]*hatimg.width)/ppu,(hatimg.height-ys-.5-pivot[1]*hatimg.height)/ppu,np.zeros(len(xs))])
index={re.search(r'^guid: (.+)$',m.read_text(),re.M)[1]:m.with_suffix('')for m in (ROOT/'Client/Assets/BadNorthReusable/Shared/RebuiltSprites').glob('*.png.meta')}
default=re.search(r'm_Sprite:.*guid: (\w+)',bodyrender)[1]
grid=1/840.;cache={};measurements=[];step_times=0
def rotation(q):
    q=q/np.linalg.norm(q);x,y,z,w=q
    return np.array([[1-2*y*y-2*z*z,2*x*y-2*z*w,2*x*z+2*y*w],[2*x*y+2*z*w,1-2*x*x-2*z*z,2*y*z-2*x*w],[2*x*z-2*y*w,2*y*z+2*x*w,1-2*x*x-2*y*y]])
def bodycloud(g):
    if g in cache:return cache[g]
    meta=index[g].with_suffix('.png.meta').read_text();im=Image.open(index[g]);assert im.size==(128,128)
    bp=np.array([float(v)for v in re.search(r'spritePivot: \{x: (.*?), y: (.*?)\}',meta).groups()]);bppu=float(re.search(r'spritePixelsToUnits: (.*)',meta)[1]);assert np.allclose(bp,[.5,.25]) and bppu==140
    rendered=np.asarray(decoder['decode'](index[g]));y,x=np.where(rendered[:,:,3]>=128)
    xy=np.array([(x+.5-bp[0]*768)/(bppu*6),(768-y-.5-bp[1]*768)/(bppu*6)])
    rgb=rendered[y,x,:3]/255.
    raw=np.asarray(im.convert('RGBA'),dtype=np.float32)/255.;uv=(np.arange(768)+.5)/768;uu,vv=np.meshgrid(uv,1-uv)
    encoded=decoder['bilinear'](raw,uu,vv);head=(encoded[y,x,1]>=148/255)&(encoded[y,x,0]<128/255)
    cache[g]=(xy,rgb,xy[:,head]);return cache[g]
for action in ['Idle','Run','Walk','Cast','Heal','Hit','Death']:
    text=(SRC/('Animations/Priest_'+action+'.anim')).read_text();curves,ptr=parse(text)
    keys=[(float(t),g)for t,g in re.findall(r'    - time: ([^\n]+)\n      value: \{fileID: 21300000, guid: (\w+)',ptr)] or [(0.,default)]
    tracks=[curves[s,path] for s in ['m_PositionCurves','m_RotationCurves','m_ScaleCurves']]
    for track in tracks:
        assert len(track)==len(keys) and np.allclose([k[0] for k in track],[k[0]for k in keys],atol=1e-8)
        assert all(np.isinf(k[2]).all() and np.isinf(k[3]).all()for k in track),'Attachment must step with PPtr'
    for n,(t,g) in enumerate(keys):
        times=[t]
        if n+1<len(keys):times += [(t+keys[n+1][0])/2,keys[n+1][0]-1e-7]
        for probe in times:
            for track in tracks:assert np.allclose(evaluate(track,probe),evaluate(track,t),atol=1e-6),'Hat interpolates between static body frames'
            step_times+=1
        p,q,s=[evaluate(track,t)for track in tracks];world=rotation(q)@(s[:,None]*hatcloud)+p[:,None]
        body,rgb,head=bodycloud(g);radius=.035
        nearhat=((world[:2]-p[:2,None])**2).sum(0)<=radius**2;nearbody=((body-p[:2,None])**2).sum(0)<=radius**2
        cells=lambda xy:set(map(tuple,np.rint(xy.T/grid).astype(int)))
        hatcells=cells(world[:2]);overlap=len(cells(world[:2,nearhat])&cells(body[:,nearbody]))
        up=rotation(q)[:2,1];rel=body-p[:2,None];below=up@rel
        eyes=(rgb[:,0]<.45)&(rgb[:,1]<.30)&(rgb[:,2]<.30)&(below<-.012)&(below>-.11)&(abs(rel[0])<.10)
        covered=len(cells(body[:,eyes])&hatcells)
        right=rotation(q)[:2,0];head_up=up@head;head_height=float(head_up.max()-head_up.min());head_width=float(np.ptp(right@head))
        central=abs(right@(world[:2]-p[:2,None]))<head_width*.25
        actual_brim_bottom=float((up@world[:2,central]).min())
        seated_fraction=float((head_up.max()-actual_brim_bottom)/head_height)
        measurements.append({'action':action,'time':t,'frame':index[g].name,'nearBaseOpaqueBodyOverlapCells':overlap,'eyeCandidateCellsCovered':covered,'actualOpaqueHeadBrimInsetFraction':seated_fraction})
        assert overlap>0,measurements[-1]
        assert covered==0,measurements[-1]
        assert seated_fraction>=.08,('Insufficient visible brim seat; tiny point contact is not enough',measurements[-1])
result={'method':'Actual serialized tracks/pivots/PPU and native bilinear-encoded then lookup/SDF body opacity. 0.00119 local-unit grid; attachment base ROI radius0.035. Minimum brim inset8% of actual opaque head height, measured against central brim actual alpha; eye color mask is diagnostic.','framePoseChecks':len(measurements),'betweenKeyStepProbes':step_times,'uniqueBodyFrames':len(cache),'minNearBaseOpaqueBodyOverlapCells':min(r['nearBaseOpaqueBodyOverlapCells']for r in measurements),'maxEyeCandidateCellsCovered':max(r['eyeCandidateCellsCovered']for r in measurements),'minActualOpaqueHeadBrimInsetFraction':min(r['actualOpaqueHeadBrimInsetFraction']for r in measurements),'maxActualOpaqueHeadBrimInsetFraction':max(r['actualOpaqueHeadBrimInsetFraction']for r in measurements),'actualBodyRendererParent':True,'actualSpriteMetaMatchesAuthoringAssumptions':True,'measurements':measurements}
(HERE/'independent-headwear-geometry.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({k:v for k,v in result.items()if k!='measurements'},indent=2))
