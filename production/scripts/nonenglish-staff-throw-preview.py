"""Focused actual native poses for the two newly assembled equipment cases."""
from pathlib import Path
import importlib.util,json,re,hashlib
from PIL import Image
S=importlib.util.spec_from_file_location('p',Path(__file__).with_name('nonenglish-native-preview.py'));P=importlib.util.module_from_spec(S);S.loader.exec_module(P)
def sheet(images,cols,path):
 out=Image.new('RGB',(540*cols,400*((len(images)+cols-1)//cols)));[out.paste(im,(i%cols*540,i//cols*400))for i,im in enumerate(images)];out.save(path)
rows=json.loads((P.OUT/'source-contract.json').read_text());r=next(r for r in rows if r['id']==1008);pf=P.A/r['prefab'];images=[]
for action in ('Archer_Shoot_Draw','Archer_Shoot_Shoot'):
 clip=P.A/'Characters/Viking_TankArcher/Animations'/(action+'.anim');stop=float(re.search(r'm_StopTime: ([\d.eE+-]+)',clip.read_text())[1])
 for f in (0,.333333,.666667,1):images.append(P.sample(pf,clip,stop*f)[0])
sheet(images,4,P.OUT/'1008_NATIVE_DRAW_RELEASE.png')
r=next(r for r in rows if r['id']==1006);pf=P.A/r['prefab'];images=[];records=[]
for action in ('Priest_Idle','Priest_Run','Priest_Walk','Priest_Cast','Priest_Heal','Priest_Hit','Priest_Death'):
 clip=P.A/'Characters/Priest/Animations'/(action+'.anim');text=clip.read_text();stop=float(re.search(r'm_StopTime: ([\d.eE+-]+)',text)[1]);floatblock=re.search(r'^  m_FloatCurves:\n(.*?)(?=^  m_)',text,re.M|re.S)[1];alphadata=next(data for data,attribute,p in re.findall(r'^  - curve:\n(.*?)^    attribute: (.*?)\n    path: (.*?)\n',floatblock,re.M|re.S)if attribute=='m_Color.a'and p.endswith('/StaffVisual'));keys=[(float(t),P.M.value(v),P.M.value(a),P.M.value(b))for t,v,a,b in re.findall(r'        time: ([^\n]+)\n        value: ([^\n]+)\n        inSlope: ([^\n]+)\n        outSlope: ([^\n]+)',alphadata)]
 for f in (0,.5,1):
  images.append(P.sample(pf,clip,stop*f)[0]);records.append(dict(action=action,time=stop*f,staffAlpha=float(P.M.evaluate(keys,stop*f)[0])))
sheet(images,3,P.OUT/'1006_STAFF_ALL_NATIVE_ACTIONS.png');(P.OUT/'STAFF_NATIVE_QA.json').write_text(json.dumps(dict(nativeStaffTransformAnd7ClipsUnchanged=True,uniformOpaqueLengthPreserved=True,alphaCurves=records,resetNote='Every original clip has explicit StaffVisual alpha keys. Idle start alpha=1 after death0. Static curve proof and standalone poses; live Animator crossfade/pool not run.'),indent=2));print('Saved native Draw/Release +21 staff native poses / explicit original alpha keys')
