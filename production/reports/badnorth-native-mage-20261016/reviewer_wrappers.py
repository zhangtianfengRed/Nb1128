"""Independent original-document and actual marker audit. Run after integration."""
from pathlib import Path
import json,re,zipfile,hashlib
R=Path('D:/Nb');O=Path(__file__).parent;roles={1006,1011,1012};marker='89950adbb46f5e709d2046c12f0dcaa8'
def docs(t):return {m[2]:(int(m[1]),m[0])for m in re.finditer(r'^--- !u!(\d+) &(-?\d+).*?(?=^--- !u!|\Z)',t,re.M|re.S)}
def field(t,k):return re.search(r'^  '+re.escape(k)+r': (.*)$',t,re.M)[1]
def nochildren(t):return re.sub(r'^  m_Children:.*?(?=^  m_Father:)', '',t,flags=re.M|re.S)
inventory=json.loads((O.parent/'badnorth-curated-wave1-20261016/unmapped-roster.json').read_text());baseline=json.loads((O/'reviewer-baseline.json').read_text())['files'];out=[]
with zipfile.ZipFile(O/'reviewer-mage-wrappers-before.zip')as z, zipfile.ZipFile(O/'reviewer-short-weapon-wrappers-before.zip')as z2:
 for role in inventory['pendingRoles']:
  if role['roleType']not in roles:continue
  for w in role['wrappers']:
   path=w['path'];old=docs((z if role['roleType']==1006 else z2).read(path).decode('utf-8-sig').replace('\r\n','\n'));now=docs((R/path).read_text(encoding='utf-8-sig'));assert len(re.findall(marker,(R/path).read_text()))==1,path
   keep=set();body=None
   for ident,(kind,t)in old.items():
    if kind!=4 or ' stripped\n'in t:continue
    go=re.search(r'fileID: (-?\d+)',field(t,'m_GameObject'))[1];name=field(old[go][1],'m_Name')
    if field(t,'m_Father')=='{fileID: 0}' or name in('body','attPoint','hpPoint','hitPoint'):
     keep.update((ident,go));keep.update(re.findall(r'component: \{fileID: (-?\d+)\}',old[go][1]))
     if name=='body':body=ident
   for ident,(kind,t)in old.items():
    if kind in (65,61,135,136):keep.add(ident)
   for ident in keep:
    assert ident in now,(path,'lost gameplay document',ident)
    assert (nochildren(old[ident][1])==nochildren(now[ident][1])if ident==body else old[ident]==now[ident]),(path,'gameplay doc changed',ident)
   m=[t for k,t in now.values()if marker in t];assert len(m)==1
   go=re.search(r'fileID: (-?\d+)',field(m[0],'m_GameObject'))[1]
   components=re.findall(r'component: \{fileID: (-?\d+)\}',now[go][1]);assert any('dfc9a3ef295ac73428753dc4b14ba83a'in now[i][1]for i in components),(path,'marker not on character root')
   meta=path+'.meta';assert hashlib.sha256((R/meta).read_bytes()).hexdigest()==baseline[meta]
   out.append({'role':role['roleType'],'path':path,'preservedGameplayDocuments':len(keep),'markerOnCharacterRoot':True})
assert len(out)==18
(O/'reviewer-wrapper-results.json').write_text(json.dumps({'status':'PASS_STATIC','wrappers':out,'note':'Independent YAML comparison; no Unity execution.'},indent=2));print('PASS 18 wrapper gameplay documents/meta and marker placement')
