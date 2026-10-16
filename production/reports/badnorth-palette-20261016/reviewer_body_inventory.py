from pathlib import Path
import re,json
from PIL import Image
import numpy as np
T=Path('Client/Assets/BadNorthReusable');O=Path(__file__).parent;idx={}
for p in T.rglob('*.meta'):
 m=re.search(r'^guid: (\w+)',p.read_text(encoding='utf-8-sig'),re.M)
 if m:idx[m[1]]=p.with_suffix('')
def docs(s):return {int(i):(int(k),b)for k,i,b in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',s,re.M|re.S)}
def ref(b,k):return int(re.search(r'^  '+k+r': \{fileID: (\d+)',b,re.M)[1])
rows=[]
for role in sorted((T/'Characters').iterdir()):
 if not role.is_dir()or role.name=='Priest':continue
 p=role/'Prefabs'/(role.name+'.prefab')
 if not p.exists():continue
 ds=docs(p.read_text());ts={i:b for i,(k,b)in ds.items()if k==4};got={ref(b,'m_GameObject'):i for i,b in ts.items()}
 def path(i):
  b=ts[i];dad=ref(b,'m_Father');name=re.search(r'^  m_Name: (.*)',ds[ref(b,'m_GameObject')][1],re.M)[1];return (path(dad)+'/'+name).strip('/')if dad else ''
 for k,b in ds.values():
  if k!=212:continue
  mats=re.search(r'm_Materials:\n(.*?)(?=^  \w)',b,re.M|re.S)
  if not mats:continue
  guids=re.findall(r'guid: (\w+)',mats[1]);isbody=False
  for g in guids:
   mat=idx[g].read_text();sg=re.search(r'm_Shader: .*guid: (\w+)',mat)
   if sg and sg[1]in idx and 'Shader "BadNorthReusable/Unlit/ColoredCharacter"'in idx[sg[1]].read_text():isbody=True
  if not isbody:continue
  bp=path(got[ref(b,'m_GameObject')]);sg=re.search(r'm_Sprite: .*guid: (\w+)',b);sprites=set([sg[1]]if sg else [])
  for clip in (role/'Animations').glob('*.anim'):
   s=clip.read_text().split('  m_PPtrCurves:',1)[1].split('  m_SampleRate:',1)[0]
   for block in re.split(r'^  - curve:',s,flags=re.M)[1:]:
    m=re.search(r'^    path: *(.*)',block,re.M)
    if m and m[1]==bp and 'attribute: m_Sprite'in block:sprites.update(re.findall(r'value: .*guid: (\w+)',block))
  mins=np.array([255,255]);maxs=np.array([0,0]);visible=0
  for g in sprites:
   a=np.array(Image.open(idx[g]).convert('RGBA'));pixels=a[a[:,:,3]>100];visible+=len(pixels)
   if len(pixels):mins=np.minimum(mins,pixels[:,:2].min(axis=0));maxs=np.maximum(maxs,pixels[:,:2].max(axis=0))
  rows.append({'role':role.name,'bodyPath':bp,'spriteCountAcrossClipsAndStatic':len(sprites),'spriteAssets':sorted(idx[g].as_posix()for g in sprites),'encodedRgByteRangeAlphaAbove100':[mins.tolist(),maxs.tolist()],'visibleEncodedPixelCount':visible})
(O/'reviewer-body-frame-inventory.json').write_text(json.dumps({'note':'Independent frame inventory only. RG min/max is diagnostic, not a claimed full bilinear reachability mask.','bodies':rows},indent=2));print([(r['role'],r['bodyPath'],r['spriteCountAcrossClipsAndStatic'])for r in rows])
