"""Read final Unity YAML curves and hierarchy, interpolate, measure and render QA.

Independent of the authoring poses() function. This is offline asset QA, never
evidence of Unity import, shader compilation or in-game visual acceptance.
"""
import argparse
import importlib.util
import json
import math
import re
from pathlib import Path
from PIL import Image, ImageDraw, ImageChops

SPEC = importlib.util.spec_from_file_location('integration', Path(__file__).with_name('badnorth-integrate-prefabs.py'))
I = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(I)
ROOT = I.SOURCES / 'Priest'
REPORT = I.ROOT / 'production/reports/badnorth-priest-20261015/native-idle-feel'
SEAM_SPEC=importlib.util.spec_from_file_location('seam',Path(__file__).with_name('badnorth-priest-seam.py'))
SEAM=importlib.util.module_from_spec(SEAM_SPEC);SEAM_SPEC.loader.exec_module(SEAM)


def vec(text):
    return tuple(float(value) for value in re.findall(r'[xyzw]: ([-+]?Infinity|[-+0-9.eE]+)', text))


def compose(a, b):
    return (a[0]*b[0]+a[1]*b[3], a[0]*b[1]+a[1]*b[4], a[0]*b[2]+a[1]*b[5]+a[2],
            a[3]*b[0]+a[4]*b[3], a[3]*b[1]+a[4]*b[4], a[3]*b[2]+a[4]*b[5]+a[5])


def point(matrix, x=0, y=0):
    return matrix[0]*x+matrix[1]*y+matrix[2], matrix[3]*x+matrix[4]*y+matrix[5]


def inverse(m):
    determinant=m[0]*m[4]-m[1]*m[3]
    if abs(determinant)<1e-12:
        return None
    return (m[4]/determinant,-m[1]/determinant,(m[1]*m[5]-m[4]*m[2])/determinant,
            -m[3]/determinant,m[0]/determinant,(m[3]*m[2]-m[0]*m[5])/determinant)


class Rig:
    def __init__(self):
        self.policy=json.loads((ROOT/'Source/PriestAuthoring.json').read_text(encoding='utf-8'))
        self.atlas=Image.open(ROOT/'Texture2D/PriestParts.png').convert('RGBA')
        text=(ROOT/'Prefabs/Priest.prefab').read_text(encoding='utf-8')
        docs=I.documents(text)
        transforms={ident:doc for ident,(kind,doc) in docs.items() if kind==4}
        self.nodes={}
        def path(ident):
            doc=transforms[ident]; father=I.reference(doc,'m_Father')
            return ((path(father)+'/'+I.scalar(docs[I.reference(doc,'m_GameObject')][1],'m_Name')).strip('/')) if father else ''
        for ident,doc in transforms.items():
            name=path(ident)
            if not name:continue
            father=I.reference(doc,'m_Father')
            self.nodes[name]={'parent':path(father),'position':vec(I.scalar(doc,'m_LocalPosition')),'rotation':vec(I.scalar(doc,'m_LocalRotation')),'scale':vec(I.scalar(doc,'m_LocalScale'))}
        self.visuals={}
        for part, name in self.policy['partVisualPaths'].items():
            x,y,w,h=self.policy['spriteRectsBottomOrigin'][part]
            image=self.atlas.crop((x,self.atlas.height-y-h,x+w,self.atlas.height-y))
            # Read pivots from actual texture .meta, not generator constants.
            meta=(ROOT/'Texture2D/PriestParts.png.meta').read_text(encoding='utf-8')
            pivot=re.search(r'      name: '+part+r'\n.*?      pivot: \{x: ([0-9.]+), y: ([0-9.]+)\}',meta,re.S)
            px,py=map(float,pivot.groups())
            self.visuals[name]={'part':part,'image':image,'pivot':(px,py),'rect':(x,y,w,h),'opaque':image.getchannel('A').point(lambda alpha:255 if alpha>=128 else 0).getbbox(),'order':self.policy['partSortingOrders'][part]}

    def clip(self, action):
        text=(ROOT/('Animations/Priest_'+action+'.anim')).read_text(encoding='utf-8')
        length=float(re.search(r'm_StopTime: ([0-9.]+)',text)[1])
        curves=[]
        for section,property_name in [('m_PositionCurves','position'),('m_RotationCurves','rotation'),('m_ScaleCurves','scale'),('m_FloatCurves','alpha')]:
            content=re.search(r'^  '+section+r':\n(.*?)(?=^  m_)',text,re.M|re.S)[1]
            for data,path in re.findall(r'^  - curve:\n(.*?)^    path: (.*?)\n',content,re.M|re.S):
                keys=[]
                for t,value,ins,outs in re.findall(r'        time: ([0-9.eE+-]+)\n        value: ([^\n]+)\n        inSlope: ([^\n]+)\n        outSlope: ([^\n]+)',data):
                    parse=(lambda value:(float(value),)) if property_name=='alpha' else vec
                    keys.append((float(t),parse(value),parse(ins),parse(outs)))
                assert keys and path in self.nodes,(action,path)
                curves.append((path,property_name,keys))
        return {'action':action,'length':length,'loop':int(re.search(r'm_LoopTime: (\d+)',text)[1]),'curves':curves}

    def sample(self, clip, time):
        state={path:{key:value for key,value in definition.items() if key!='parent'} for path,definition in self.nodes.items()}
        for path in state:state[path]['alpha']=0 if path.endswith('/HealSigil') else 1
        for path,attribute,keys in clip['curves']:
            if time<=keys[0][0]:values=keys[0][1]
            elif time>=keys[-1][0]:values=keys[-1][1]
            else:
                left,right=next((left,right) for left,right in zip(keys,keys[1:]) if left[0]<=time<right[0])
                span=right[0]-left[0];u=(time-left[0])/span
                h00=2*u*u*u-3*u*u+1;h10=u*u*u-2*u*u+u;h01=-2*u*u*u+3*u*u;h11=u*u*u-u*u
                values=tuple(a if math.isinf(m) or math.isinf(n) else h00*a+h10*span*m+h01*b+h11*span*n for a,m,b,n in zip(left[1],left[3],right[1],right[2]))
            if attribute=='rotation':
                norm=math.sqrt(sum(value*value for value in values));values=tuple(value/norm for value in values)
            state[path][attribute]=values[0] if attribute=='alpha' else values
        matrices={'':(1,0,0,0,1,0)}
        for path in sorted(state,key=lambda path:path.count('/')):
            local=state[path];x,y,_=local['position'];_,_,z,w=local['rotation'];sx,sy,_=local['scale']
            c=1-2*z*z;s=2*z*w
            matrices[path]=compose(matrices[self.nodes[path]['parent']],(c*sx,-s*sy,x,s*sx,c*sy,y))
        return state,matrices

    def sprite_point(self, matrices, part, atlas_x, atlas_y):
        path=self.policy['partVisualPaths'][part];visual=self.visuals[path];x,y,w,h=visual['rect'];px,py=visual['pivot']
        return point(matrices[path],(atlas_x-x-px*w)/1024,((self.atlas.height-atlas_y)-y-py*h)/1024)

    def bounds(self, state, matrices, part=None, opaque=True, visible=False):
        points=[]
        for path,visual in self.visuals.items():
            if part and part!=visual['part']:continue
            if visible and state[path]['alpha']<=.001:continue
            if max(abs(v)for v in state[path]['scale'])<1e-10:continue
            _,_,w,h=visual['rect'];px,py=visual['pivot']
            left,top,right,bottom=visual['opaque'] if opaque else (0,0,w,h)
            for x in (left,right):
                for y in (top,bottom):
                    points.append(point(matrices[path],(x-px*w)/1024,((h-y)-py*h)/1024))
        return points

    def render(self, state, matrices, camera):
        scale,ox,oy=camera
        canvas=Image.new('RGBA',(360,400),(29,38,47,255))
        draw=ImageDraw.Draw(canvas);floor=oy-self.policy['semanticAnchors']['floorY']*scale
        draw.line((0,floor,360,floor),fill=(67,81,89))
        for path,visual in sorted(self.visuals.items(),key=lambda row:row[1]['order']):
            alpha=state[path]['alpha']
            if alpha<=.001:continue
            matrix=matrices[path]
            if abs(matrix[0]*matrix[4]-matrix[1]*matrix[3])<1e-12:continue
            image=visual['image'];_,_,w,h=visual['rect'];px,py=visual['pivot']
            # Sprite pixel (downward Y) -> native local coordinates -> world -> QA camera.
            local=(1/1024,0,-px*w/1024,0,-1/1024,(1-py)*h/1024)
            camera_matrix=(scale,0,ox,0,-scale,oy)
            forward=compose(camera_matrix,compose(matrix,local))
            inv=inverse(forward)
            if alpha<.999:
                image=image.copy();image.putalpha(image.getchannel('A').point(lambda value:round(value*max(0,min(1,alpha)))))
            canvas.alpha_composite(image.transform(canvas.size,Image.Transform.AFFINE,inv,resample=Image.Resampling.BICUBIC))
        return canvas.convert('RGB')

    def joint_mask(self, matrices, part, center, resolution=256, span=.14):
        path=self.policy['partVisualPaths'][part];visual=self.visuals[path];_,_,w,h=visual['rect'];px,py=visual['pivot']
        scale=resolution/span;ox=resolution/2-center[0]*scale;oy=resolution/2+center[1]*scale
        pixel_to_local=(1/1024,0,-px*w/1024,0,-1/1024,(1-py)*h/1024)
        forward=compose((scale,0,ox,0,-scale,oy),compose(matrices[path],pixel_to_local))
        source=visual['image'].getchannel('A').point(lambda alpha:255 if alpha>=128 else 0)
        return source.transform((resolution,resolution),Image.Transform.AFFINE,inverse(forward),resample=Image.Resampling.NEAREST)


def run(render=True):
    rig=Rig();actions=['Idle','Run','Walk','Cast','Heal','Hit','Death'];samples={};all_bounds=[];metrics={}
    seam=SEAM.SeamMeasure(rig)
    hand=rig.policy['semanticAnchors']['handGripPath'];staff=rig.policy['semanticAnchors']['staffGripPath']
    floor=rig.policy['semanticAnchors']['floorY']
    for action in actions:
        clip=rig.clip(action);sampled=[rig.sample(clip,clip['length']*n/120)for n in range(121)];samples[action]=(clip,sampled)
        grips=[];shaft_grips=[];feet=[];lowest=[];face_hits=0;joint_overlaps={'leftShoulder':[],'rightShoulder':[],'neck':[]}
        root_widths={part:[]for part in SEAM.ROOT_PATCHES}
        for state,matrices in sampled:
            for part in root_widths:root_widths[part].append(seam.sample(matrices,part))
            all_bounds+=rig.bounds(state,matrices,opaque=False,visible=True)
            actual_hand=rig.sprite_point(matrices,'ArmRight',*rig.policy['semanticAnchors']['rightHandAtlasPixel'])
            actual_grip=point(matrices[hand]);grips.append(math.dist(actual_hand,actual_grip))
            visual=rig.visuals[rig.policy['partVisualPaths']['Staff']];_,y,_,h=visual['rect'];_,py=visual['pivot']
            actual_shaft=rig.sprite_point(matrices,'Staff',959,rig.atlas.height-y-py*h)
            shaft_grips.append(math.dist(actual_shaft,actual_hand))
            assert math.dist(point(matrices[staff]),actual_grip)<1e-8
            for label,anchor,part in [('leftShoulder','shoulderLeftPath','ArmLeft'),('rightShoulder','shoulderRightPath','ArmRight'),('neck','neckPath','Head')]:
                center=point(matrices[rig.policy['semanticAnchors'][anchor]])
                torso=rig.joint_mask(matrices,'Torso',center);limb=rig.joint_mask(matrices,part,center)
                overlap=ImageChops.multiply(torso,limb)
                joint_overlaps[label].append(sum(overlap.histogram()[1:]))
            feet.append(min(y for part in ('FootLeft','FootRight')for _,y in rig.bounds(state,matrices,part=part)))
            lowest.append(min(y for _,y in rig.bounds(state,matrices,visible=False)))
            # Test the actual wooden shaft pixels against the face region in the
            # head sprite's own coordinates, including parent rotations.
            head_path=rig.policy['partVisualPaths']['Head'];inv_head=inverse(matrices[head_path]);hv=rig.visuals[head_path];hx,hy,hw,hh=hv['rect'];hpx,hpy=hv['pivot']
            for shaft_y in range(662,984,12):
                world=rig.sprite_point(matrices,'Staff',959,shaft_y);local=point(inv_head,*world)
                atlas_x=hx+hpx*hw+local[0]*1024;atlas_y=rig.atlas.height-(hy+hpy*hh+local[1]*1024)
                if 172<=atlas_x<=320 and 280<=atlas_y<=422:face_hits+=1
        loop_delta=max(abs(a-b)for path in rig.nodes for key in ('position','rotation','scale')for a,b in zip(sampled[0][0][path][key],sampled[-1][0][path][key]))
        metrics[action]={'sampleCount':121,'duration':clip['length'],'nativeCurveCount':len(clip['curves']),'actualHandToGripMax':max(grips),'actualShaftToHandMax':max(shaft_grips),'supportFootMinY':min(feet),'supportFootMaxY':max(feet),'fullSilhouetteMinY':min(lowest),'faceShaftIntersections':face_hits,'jointOpaqueOverlapMinPixels':{joint:min(values)for joint,values in joint_overlaps.items()},'broadCreamSleeveRootWidthMin':{part:min(v)for part,v in root_widths.items()},'loopEndpointMaxDelta':loop_delta if clip['loop']else None}
        assert max(grips)<1e-7 and max(shaft_grips)<.012,(action,'hand grip',metrics[action])
        assert face_hits==0,(action,'shaft crosses face')
        assert all(min(values)>0 for values in joint_overlaps.values()),(action,'opaque joint separation',metrics[action])
        assert all(min(values)>=.022 for values in root_widths.values()),(action,'sleeve root must overlap round shoulder as a broad face across12rows',metrics[action])
        if action in ('Idle','Run','Walk','Cast','Heal','Hit'):
            assert min(feet)>=floor-.003 and max(feet)<=floor+.004,(action,'support foot',metrics[action])
        if clip['loop']:assert loop_delta<1e-6,(action,'loop mismatch',loop_delta)
        if action=='Death':assert min(lowest)>=floor-.004,metrics[action]
    cast=rig.sample(samples['Cast'][0],.5);heal=rig.sample(samples['Heal'][0],0)
    continuity=max(abs(a-b)for path in rig.nodes for a,b in zip(cast[1][path],heal[1][path]))
    assert continuity<1e-7,('Cast/Heal world continuity',continuity)
    metrics['castHealWorldMatrixMaxDelta']=continuity
    if render:
        REPORT.mkdir(parents=True,exist_ok=True)
        (REPORT/'serialized-motion-metrics.json').write_text(json.dumps(metrics,indent=2)+'\n',encoding='utf-8')
        minx,maxx=min(p[0]for p in all_bounds),max(p[0]for p in all_bounds);miny,maxy=min(p[1]for p in all_bounds),max(p[1]for p in all_bounds)
        scale=min(320/(maxx-minx),340/(maxy-miny));camera=(scale,20-minx*scale,35+maxy*scale)
        for action,(clip,frames)in samples.items():
            images=[rig.render(state,matrices,camera)for state,matrices in frames]
            gif_count=min(61,round(clip['length']/.02)+1)
            gif_images=[rig.render(*rig.sample(clip,clip['length']*n/(gif_count-1)),camera)for n in range(gif_count)]
            gif_images[0].save(REPORT/('Priest_'+action+'.gif'),save_all=True,append_images=gif_images[1:],duration=20,loop=0,disposal=2)
            sheet=Image.new('RGB',(360*4,400*4),(29,38,47))
            for n in range(16):
                index=round(n*120/15);image=images[index].copy();ImageDraw.Draw(image).text((10,10),'%s %.3fs'%(action,index*clip['length']/120),fill='white');sheet.paste(image,(n%4*360,n//4*400))
            sheet.save(REPORT/('Priest_'+action+'-16-samples.png'))
        images=[]
        for action,count in [('Cast',26),('Heal',16)]:
            length=.5 if action=='Cast'else .3
            for n in range(count):images.append(rig.render(*rig.sample(samples[action][0],length*n/(count-1)),camera))
        images[0].save(REPORT/'Priest_CastThenHeal.gif',save_all=True,append_images=images[1:],duration=20,loop=0,disposal=2)
    print('PASS: 7 final clips x121 serialized Hermite/quaternion samples; broad cream sleeve root >=.022 across12rows on each round shoulder; grip/soles/face/loops/Cast->Heal world continuity. Offline QA is not Unity validation.')
    return metrics


if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--no-render',action='store_true');args=parser.parse_args();run(not args.no_render)
