"""Read every actual body sprite reference and all candidate native source frames."""
from pathlib import Path
import json,re
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[4]
ASSETS=ROOT/'Client/Assets/BadNorthReusable'
indexed={}
for meta in (ASSETS/'Shared/RebuiltSprites').glob('*.png.meta'):
    guid=re.search(r'^guid: (.+)$',meta.read_text(),re.M)[1]
    indexed[guid]=meta.with_suffix('')
records=[]; families={}
def measure(path):
    image=np.asarray(Image.open(path).convert('RGBA')); groups={}
    for name,mask in [('A_ge128',image[:,:,3]>=128),('A_gt0',image[:,:,3]>0)]:
        pixels=image[mask]
        groups[name]={'count':len(pixels),'minRGBA':pixels.min(0).tolist(),'maxRGBA':pixels.max(0).tolist(),'r_ge128':int((pixels[:,0]>=128).sum()),'r_gt128':int((pixels[:,0]>128).sum()),'r_ge192':int((pixels[:,0]>=192).sum())}
    return groups
for role in ['English_Archer','English_Spear','English_Militia']:
    refs={}
    for clip in sorted((ASSETS/'Characters'/role/'Animations').glob('*.anim')):
        text=clip.read_text().split('  m_PPtrCurves:',1)[1].split('  m_SampleRate:',1)[0]
        for block in text.split('  - serializedVersion: 2')[1:]:
            if 'path: BodyAnim/BodySprite/BodySprite' not in block:continue
            for guid in re.findall(r'guid: ([0-9a-f]{32})',block):
                refs.setdefault(guid,set()).add(clip.stem)
    local=[]
    for guid,clips in sorted(refs.items()):
        assert guid in indexed,guid
        entry={'role':role,'frame':indexed[guid].name,'guid':guid,'clips':sorted(clips),**measure(indexed[guid])};records.append(entry);local.append(entry)
    families[role]={'uniqueBodyFrames':len(local),'R_max_Age128':max(v['A_ge128']['maxRGBA'][0] for v in local),'R_ge128_pixels':sum(v['A_ge128']['r_ge128'] for v in local),'R_gt128_pixels':sum(v['A_ge128']['r_gt128'] for v in local),'highRFrames':[{'frame':v['frame'],**v['A_ge128']} for v in local if v['A_ge128']['r_ge128']]}
allframes={}
for family in ['Archer','Onehanded','Swordsman']:
    candidates=[p for p in (ASSETS/'Shared/RebuiltSprites').glob(family+'*.png') if re.fullmatch(family+r'\d+',p.stem)]
    entries=[{'frame':p.name,**measure(p)} for p in candidates]
    allframes[family]={'frameCount':len(entries),'R_max_Age128':max(v['A_ge128']['maxRGBA'][0] for v in entries),'R_gt128_pixels':sum(v['A_ge128']['r_gt128'] for v in entries),'allHighRFrames':[v for v in entries if v['A_ge128']['r_ge128']]}
out={'scope':'All BodyAnim/BodySprite/BodySprite PPtr refs in every candidate role clip, plus all candidate family source frames; mirrored rendering does not change encoded channel lookup values.','roles':families,'allFamilyFrames':allframes,'frameRecords':records}
Path(__file__).with_name('independent-native-uv-scan.json').write_text(json.dumps(out,indent=2)+'\n')
print(json.dumps({'roles':families,'allFamilyFrames':allframes},indent=2))
