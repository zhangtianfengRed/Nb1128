"""Read-only source color encoding inventory; writes evidence, never Assets."""
from pathlib import Path
import json,re,collections,struct
from PIL import Image
ROOT=Path(__file__).resolve().parents[2];T=ROOT/'Client/Assets/BadNorthReusable';REPORT=ROOT/'production/reports/badnorth-palette-20261016';REPORT.mkdir(exist_ok=True)
index={}
for f in T.rglob('*.meta'):
 m=re.search(r'^guid: (\w+)',f.read_text(encoding='utf-8-sig'),re.M)
 if m:index[m[1]]=f.with_suffix('')
def field(s,k):
 m=re.search(r'^  '+re.escape(k)+r': (.*)',s,re.M);return m[1]if m else''
records=[]
for f in sorted((T/'Characters').glob('*/Prefabs/*.prefab')):
 text=f.read_text();docs={int(i):(int(k),d)for k,i,d in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',text,re.S|re.M)}
 gos={i:field(d,'m_Name')for i,(k,d)in docs.items()if k==1}
 for i,(kind,d)in docs.items():
  if kind not in(23,212):continue
  go=int(re.search(r'm_GameObject: \{fileID: (\d+)',d)[1]);name=gos[go]
  for g in re.findall(r'fileID: 2100000, guid: (\w+)',d):
   mat=index[g];ms=mat.read_text();sg=re.search(r'm_Shader: \{fileID: \d+, guid: (\w+)',ms)[1];shader=index.get(sg);source={"unit":f.stem,"renderer":name,"kind":kind,"material":mat.relative_to(T).as_posix(),"shader":str(shader.relative_to(T))if shader else sg,"tint":re.findall(r'_Tint: (.*)',ms)}
   texture=[]
   for prop,tg in re.findall(r'(_MainTex|_PartTex):\n\s+m_Texture: \{fileID: \d+, guid: (\w+)',ms):
    image=index.get(tg)
    if not image or image.suffix!='.png':continue
    im=Image.open(image).convert('RGBA');colors=collections.Counter(p[:3]for p in im.getdata()if p[3]>=128);texture.append({'property':prop,'path':image.relative_to(T).as_posix(),'size':list(im.size),'opaqueRgbCount':len(colors),'dominant':colors.most_common(8)})
   source['textures']=texture
   if kind==23:
    mf=next((x for k,x in docs.values()if k==33 and'm_GameObject: {fileID: '+str(go)+'}'in x),None)
    if mf:
     mg=re.search(r'm_Mesh: \{fileID: \d+, guid: (\w+)',mf)
     if mg:
      mesh=index[mg[1]];body=mesh.read_text();cs=re.search(r'm_Channels:\n(.*?)(?=    m_DataSize:)',body,re.S)[1];channels=re.findall(r'- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)',cs);source['vertexColorChannel']=list(map(int,channels[3]));source['mesh']=mesh.relative_to(T).as_posix()
   records.append(source)
(REPORT/'source-color-audit.json').write_text(json.dumps(records,indent=2)+'\n')
print('Render/material records',len(records));print('Mesh COLOR dimension distribution',dict(collections.Counter(r['vertexColorChannel'][3]for r in records if'vertexColorChannel'in r)))
print('Shaders',dict(collections.Counter(r['shader']for r in records)))
