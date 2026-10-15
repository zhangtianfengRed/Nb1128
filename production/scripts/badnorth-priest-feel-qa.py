"""Read final native-feel curves, compare Editor/runtime step tracks, render QA."""
import importlib.util,json,math,re
from pathlib import Path
from PIL import Image,ImageDraw
S=importlib.util.spec_from_file_location('qa',Path(__file__).with_name('badnorth-priest-rig-qa.py'))
Q=importlib.util.module_from_spec(S);S.loader.exec_module(Q)
REPORT=Q.REPORT

def run(render=True):
    current=Q.ROOT
    Q.ROOT=REPORT/'baseline'/current.relative_to(Q.I.ROOT)
    before=Q.Rig();old={a:before.clip(a)for a in ['Idle','Run','Walk','Cast','Heal','Hit','Death']}
    Q.ROOT=current
    rig=Q.Rig();clips={a:rig.clip(a)for a in old};path=rig.policy['nativeIdleFeel']['path'];results={}
    for action,clip in clips.items():
        text=(current/('Animations/Priest_'+action+'.anim')).read_text();editor=text.split('  m_EditorCurves:',1)[1].split('  m_EulerEditorCurves:',1)[0]
        tracks=[(attr,keys)for p,attr,keys in clip['curves']if p==path];assert len(tracks)==3
        probes=[]
        for attr,keys in tracks:
            property_name={'position':'m_LocalPosition','rotation':'m_LocalRotation','scale':'m_LocalScale'}[attr]
            for i,c in enumerate('xyzw'[:len(keys[0][1])]):
                blocks=re.findall(r'^  - curve:\n(.*?)    attribute: '+re.escape(property_name+'.'+c)+r'\n    path: '+re.escape(path)+r'\n',editor,re.M|re.S)
                assert blocks,(action,property_name,c)
                data=blocks[-1].split('  - curve:\n')[-1]
                actual=[(float(t),float(v),float(a),float(b))for t,v,a,b in re.findall(r'        time: ([^\n]+)\n        value: ([^\n]+)\n        inSlope: ([^\n]+)\n        outSlope: ([^\n]+)',data)]
                assert actual==[(t,v[i],a[i],b[i])for t,v,a,b in keys],(action,property_name,c,'Editor/runtime mismatch')
            assert all(all(math.isinf(x)for x in a+b)for t,v,a,b in keys)
            for (t,v,a,b),(nt,nv,na,nb)in zip(keys,keys[1:]):
                for time,expected in [(t,v),((t+nt)/2,v),(nt-1e-8,v),(nt,nv),(min(clip['length'],nt+1e-8),nv)]:
                    state,_=rig.sample(clip,time);assert max(abs(x-y)for x,y in zip(state[path][attr],expected))<1e-7,(action,attr,time)
                    probes.append(time)
        state,mat=rig.sample(clip,clip['length']);start,_=rig.sample(clip,0)
        if clip['loop']:assert state[path]==start[path]
        if action=='Death':
            for n in range(121):
                s,_=rig.sample(clip,clip['length']*n/120);assert s[path]['position']==(0,0,0)and s[path]['scale']==(1,1,1)and s[path]['rotation']==(0,0,0,1)
        results[action]={'constantBoundaryProbes':len(probes),'duration':clip['length'],'feelKeyCount':len(tracks[0][1]),'editorRuntimeComponentsMatch':True}
    a,am=rig.sample(clips['Cast'],.5);b,bm=rig.sample(clips['Heal'],0)
    assert a[path]==b[path] and max(abs(x-y)for p in am for x,y in zip(am[p],bm[p]))<1e-7
    if render:
        camera=(480,175,335);frames=[]
        for n in range(134):
            time=n*.02
            images=[before.render(*before.sample(old['Idle'],time%old['Idle']['length']),camera),rig.render(*rig.sample(clips['Idle'],time%clips['Idle']['length']),camera)]
            sheet=Image.new('RGB',(720,425),(29,38,47));draw=ImageDraw.Draw(sheet)
            for k,image in enumerate(images):sheet.paste(image,(k*360,25));draw.text((k*360+8,8),('BEFORE'if k==0 else'AFTER')+' Idle t=%.2f'%time,fill='white')
            frames.append(sheet)
        frames[0].save(REPORT/'Priest-Idle-before-after-same-scale.gif',save_all=True,append_images=frames[1:],duration=20,loop=0,disposal=2)
        frames[0].save(REPORT/'Priest-Idle-before-after-first-frame.png')
        keys=next(keys for p,a,keys in clips['Idle']['curves']if p==path and a=='scale')
        sheet=Image.new('RGB',(1440,850),(29,38,47));draw=ImageDraw.Draw(sheet)
        for k,(time,values,ins,outs)in enumerate(keys[:4]):
            for row,model,clip in [(0,before,old['Idle']),(1,rig,clips['Idle'])]:
                image=model.render(*model.sample(clip,time),camera);sheet.paste(image,(k*360,row*425+25))
                draw.text((k*360+8,row*425+8),('BEFORE'if row==0 else'AFTER')+' %.8fs'%time,fill='white')
        sheet.save(REPORT/'Priest-Idle-four-poses-same-scale.png')
        combined=[]
        for n in range(40):
            action,t=('Cast',n*.02)if n<25 else('Heal',(n-25)*.02)
            image=rig.render(*rig.sample(clips[action],t),camera);ImageDraw.Draw(image).text((8,8),action+' %.2f'%t,fill='white');combined.append(image)
        combined[0].save(REPORT/'Priest-Feel-Cast-to-Heal.gif',save_all=True,append_images=combined[1:],duration=20,loop=0,disposal=2)
        (REPORT/'feel-step-validation.json').write_text(json.dumps(results,indent=2)+'\n')
    print('PASS: final BodyFeel Constant boundaries,10 Editor/runtime components,loop endpoints,Cast.5→Heal0 phase/world continuity,Death identity; same-scale2.68s Idle comparison rendered.'if render else'PASS: final BodyFeel Constant boundary/editor/runtime/loop/phase/Death checks.')
    return results

if __name__=='__main__':
    import argparse
    p=argparse.ArgumentParser();p.add_argument('--no-render',action='store_true');a=p.parse_args();run(not a.no_render)
