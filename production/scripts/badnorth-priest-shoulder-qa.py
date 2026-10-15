"""Shoulder-local before/after QA; reads final YAML, never edits source art."""
import importlib.util,json
import math
import numpy as np
from pathlib import Path
from PIL import Image,ImageDraw
S=importlib.util.spec_from_file_location('qa',Path(__file__).with_name('badnorth-priest-rig-qa.py'))
Q=importlib.util.module_from_spec(S);S.loader.exec_module(Q)
REPORT=Q.I.ROOT/'production/reports/badnorth-priest-20261015/shoulder-connection'

SEAM_SPEC=importlib.util.spec_from_file_location('seam',Path(__file__).with_name('badnorth-priest-seam.py'))
SEAM=importlib.util.module_from_spec(SEAM_SPEC);SEAM_SPEC.loader.exec_module(SEAM)
ROOT_PATCHES=SEAM.ROOT_PATCHES
CAP_PATCHES=SEAM.CAP_PATCHES
SeamMeasure=SEAM.SeamMeasure

def measure():
    before,bc,after,ac=rigs();results={}
    for label,rig,clips in [('before',before,bc),('after',after,ac)]:
        checker=SeamMeasure(rig);record={}
        for action,clip in clips.items():
            widths={p:[]for p in ROOT_PATCHES}
            for n in range(121):
                _,m=rig.sample(clip,clip['length']*n/120)
                for p in widths:widths[p].append(checker.sample(m,p))
            record[action]={p:{'minBroadWhiteRootWidth':min(v),'maxBroadWhiteRootWidth':max(v),'minimumTime':clip['length']*v.index(min(v))/120}for p,v in widths.items()}
        results[label]=record
    (REPORT/'shoulder-root-width-metrics.json').write_text(json.dumps({'patches':ROOT_PATCHES,'caps':CAP_PATCHES,'depthRows':12,'measure':'max across sleeve-root row windows of min contiguous cream-root/circular-cap overlap width; units world-local; excludes hand, blue cuff, torso robe','results':results},indent=2)+'\n')
    print(json.dumps(results,indent=2))
    return results

def rigs():
    current=Q.ROOT
    Q.ROOT=REPORT/'baseline'/current.relative_to(Q.I.ROOT)
    before=Q.Rig();bc={a:before.clip(a)for a in ['Idle','Run','Walk','Cast','Heal','Hit','Death']}
    Q.ROOT=current
    after=Q.Rig();ac={a:after.clip(a)for a in bc}
    return before,bc,after,ac

def render():
    before,bc,after,ac=rigs()
    for action,time in [('Idle',0),('Run',.166666675),('Cast',.48),('Heal',0)]:
        for label,camera in [('full',(480,175,335)),('shoulders',(1300,180,512))]:
            images=[rig.render(*rig.sample(clips[action],time),camera)for rig,clips in [(before,bc),(after,ac)]]
            sheet=Image.new('RGB',(720,425),(29,38,47));draw=ImageDraw.Draw(sheet)
            for n,image in enumerate(images):
                sheet.paste(image,(n*360,25));draw.text((n*360+8,8),('BEFORE'if n==0 else'AFTER')+' '+action+' %.3fs'%time,fill='white')
            sheet.save(REPORT/(action+'-'+label+'-before-after.png'))
    print('Rendered current candidate before/after Idle/Run/Cast/Heal full and shoulder closeups.')

if __name__=='__main__':render();measure()
