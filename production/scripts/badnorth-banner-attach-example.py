"""Attach the saved flag sample only to the newly generated Giant fixture."""
import importlib.util,re,json
from pathlib import Path
sp=importlib.util.spec_from_file_location('banner',Path(__file__).with_name('badnorth-banner-samples.py'));b=importlib.util.module_from_spec(sp);sp.loader.exec_module(b)
f=b.ROOT/'GeneratedHeroes/Variants_Hero_Standard_Giant/Variants_Hero_Standard_Giant_Animated.prefab'
text=f.read_text();docs=b.H.docs(f)
names={i:b.H.field(d,'m_Name')for i,(k,d)in docs.items()if k==1}
topgo=next(i for i,n in names.items()if n=='FlagTop')
topid=next(i for i,(k,d)in docs.items()if k==4 and b.H.ref(d,'m_GameObject')==topgo)
ids={1001:930000000000001,4001:930000000000004,33001:930000000000033,23001:930000000000023,114001:930000000000114}
for rid in ids.values():
 text=re.sub(r'^--- !u!\d+ &'+str(rid)+r'\n.*?(?=^--- !u!|\Z)','',text,flags=re.M|re.S)
text=re.sub(r'^  - \{fileID: 930000000000004\}\n','',text,flags=re.M)
source=(b.OUT/'Rook_Giant/Rook_Giant.prefab').read_text();source=source[source.index('--- !u!'):]
source=re.sub(r'(&|fileID: )(\d+)',lambda m:m[1]+str(ids.get(int(m[2]),int(m[2]))),source)
source=source.replace('m_Name: Rook_Giant\n','m_Name: GeneratedBanner\n').replace('  m_Father: {fileID: 0}','  m_Father: {fileID: '+str(topid)+'}')
source=source.replace('m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}','m_LocalRotation: {x: 0, y: 0, z: -0.7071068, w: 0.7071068}')
match=re.search(r'^--- !u!4 &'+str(topid)+r'\n.*?(?=^--- !u!|\Z)',text,re.M|re.S);doc=match[0]
doc=doc.replace('  m_Children: []','  m_Children:\n  - {fileID: 930000000000004}')if'm_Children: []'in doc else doc.replace('  m_Children:\n','  m_Children:\n  - {fileID: 930000000000004}\n')
text=text[:match.start()]+doc+text[match.end():]+source;f.write_text(text)
r=f.parent/'Recipe.json';recipe=json.loads(r.read_text());recipe.update(bannerIndex=1,bannerColor={'r':.32,'g':.47,'b':.63,'a':1},bannerMotif=9,bannerExtraTip=True,bannerFlipPattern=False,bannerWidthScale=1,bannerHeightScale=1)
recipe.pop('bannerInvertMotif',None);r.write_text(json.dumps(recipe,indent=2)+'\n')
print('Giant fixture banner saved; parent FlagTopID',topid)
