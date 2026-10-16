"""Independent serialized runtime/editor curve and CRC check; no Unity."""
from pathlib import Path
import re,json,zlib
R=Path('D:/Nb/Client/Assets/BadNorthReusable');O=Path(__file__).parent;stem='Rig/BodyFeel/Body/ShoulderSocketRight/ShoulderRight/HandGrip/Staff';rows=[]
def blocks(t,start,end):return re.findall(r'^  - curve:\n.*?(?=^  - curve:|\Z)',re.search(r'^  '+start+r':\n(.*?)(?=^  '+end+r':)',t,re.M|re.S)[1],re.M|re.S)
for src in sorted((R/'Characters/Priest/Animations').glob('*.anim')):
 old=src.read_text();new=(R/'GeneratedHeroes/Curated_1006_Mage/Animations'/src.name).read_text();ob=blocks(old,'m_FloatCurves','m_PPtrCurves');nb=blocks(new,'m_FloatCurves','m_PPtrCurves');eb=blocks(new,'m_EditorCurves','m_EulerEditorCurves')
 assert nb[:len(ob)]==ob
 alpha=next(b for b in ob if 'path: '+stem+'/StaffVisual\n'in b and 'attribute: m_Color.a\n'in b)
 for name in ['StaffWood','Crystal','CrystalShade','Socket']:
  path=stem+'/'+name;expected=alpha.replace('path: '+stem+'/StaffVisual','path: '+path).replace('attribute: m_Color.a','attribute: material._Tint.a').replace('classID: 212','classID: 23')
  assert nb.count(expected)==1 and eb.count(expected)==1,(src.name,name,'curve mismatch')
  binding=re.compile(r'path: '+str(zlib.crc32(path.encode()))+r'\n\s+attribute: '+str(zlib.crc32(b'material._Tint.a'))+r'\n\s+script: \{fileID: 0\}\n\s+typeID: 23\n\s+customType: 0\n\s+isPPtrCurve: 0')
  assert len(binding.findall(new))==1,(src.name,name,'CRC binding')
 keys=re.findall(r'time: ([^\n]+)\n\s+value: ([^\n]+)',alpha);rows.append({'clip':src.stem,'fourRuntimeAndEditorCurvesExact':True,'fourGenericBindingsMatchCrc':True,'lastTime':float(keys[-1][0]),'lastAlpha':float(keys[-1][1])})
assert len(rows)==7 and next(x for x in rows if x['clip']=='Priest_Death')['lastAlpha']==0
(O/'reviewer-mage-alpha-results.json').write_text(json.dumps({'status':'PASS_SERIALIZED','clips':rows,'note':'Original float curves preserved. Actual Unity material animation execution not run.'},indent=2));print('PASS 7 clips x 4 mesh alpha tracks, runtime/editor/CRC; Death ends alpha 0')
