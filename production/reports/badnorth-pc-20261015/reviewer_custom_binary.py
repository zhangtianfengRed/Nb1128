from pathlib import Path
import sys,json,zlib,re
sys.path[:0]=['C:/Users/admin/Documents/Codex/2026-10-13/jian/work/latest','C:/Users/admin/Documents/Codex/2026-10-13/jian/work/python_libs']
import UnityPy
out=[]
env=UnityPy.load('D:/SteamLibrary/steamapps/common/BadNorth/BadNorth_Data')
for o in env.objects:
 if o.type.name!='AnimationClip':continue
 d=o.read()
 if d.m_Name not in ['Onehanded_Attack','Swordsman_Attack','Swordsman_Clash','Twohanded_Attack','Longship_Dragon_Land','Longship_Tiny_Land']:continue
 for b in d.m_ClipBindingConstant.genericBindings:
  if b.typeID!=114:continue
  p=b.script
  row={'clip':d.m_Name,'sourceFile':o.assets_file.name,'pathID':o.path_id,'attribute':hex(b.attribute),'scriptFileID':p.m_FileID,'scriptPathID':p.m_PathID}
  if p.m_PathID:
   script=p.read();row['scriptClass']=script.m_ClassName;row['scriptNamespace']=script.m_Namespace
  out.append(row)
Path('production/reports/badnorth-pc-20261015/reviewer-custom-binary.json').write_text(json.dumps(out,indent=2))
print(out)
