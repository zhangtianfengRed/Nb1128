"""Read-only pending roster audit; writes reports only, no gameplay changes."""
from pathlib import Path
import json,re,hashlib
ROOT=Path(__file__).resolve().parents[2];A=ROOT/'Client/Assets';O=ROOT/'production/reports/badnorth-curated-wave1-20261016'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    manifest=json.loads((ROOT/'production/reports/badnorth-character-integration/prefab-manifest.json').read_text())
    mapped=set(map(int,manifest['mapping']));rows=json.loads((A/'Resources/Ref/tb_unit_ref.json').read_text(encoding='utf-8-sig'))['datas'];skills=json.loads((A/'Resources/Ref/tb_skill_ref.json').read_text(encoding='utf-8-sig'))['datas'];skillmap={r['id']:r for r in skills}
    pending=[]
    for role in sorted({r['soliderType']for r in rows}-mapped):
      rr=[r for r in rows if r['soliderType']==role];first=rr[0];links=sorted({r[k]for r in rr for k in ('link','link01')});assert len(links)==6
      ss=sorted({r[k]for r in rr for k in ('skill','skill2','skill3','skill4')if r[k]})
      wrappers=[]
      for link in links:
        p=A/'AddressablesContent'/(link+'.prefab');text=p.read_text(encoding='utf-8-sig');meta=p.with_name(p.name+'.meta');guids=set(re.findall(r'guid: ([a-f0-9]{32})',text))
        wrappers.append(dict(path=p.relative_to(ROOT).as_posix(),sha256=sha(p),metaSha256=sha(meta),guid=re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1],gameObjectNames=re.findall(r'^  m_Name: (.+)$',text,re.M),referencedGuids=sorted(guids)))
      pending.append(dict(roleType=role,names=sorted({r['name']for r in rr}),description=first['des'],targetTypes=sorted({r['targetType']for r in rr}),attackRange=sorted({r['attackRange']for r in rr}),bulletTypes=sorted({r['bulletType']for r in rr}),bulletLinks=sorted({r['bulletLink']for r in rr}),spinePaths=sorted({r['spinePath']for r in rr}),skillIds=ss,skills=[skillmap.get(s,dict(id=s,missing=True))for s in ss],wrappers=wrappers))
    O.mkdir(parents=True,exist_ok=True)
    for p in pending:
      print(p['roleType'],p['names'][0],p['description'],'skills',p['skillIds'],'spine',p['spinePaths'][0])
      skeleton=ROOT/'Client'/p['spinePaths'][0].replace('skeleton_SkeletonData.asset','skeleton.json')
      p['configuredSkeletonJsonExists']=skeleton.exists()
      if skeleton.exists():
        data=json.loads(skeleton.read_text(encoding='utf-8-sig'));p['skeletonSlots']=[dict(name=s['name'],attachment=s.get('attachment',''))for s in data.get('slots',[])];p['skeletonAnimations']=list(data.get('animations',{}))
    (O/'unmapped-roster.json').write_text(json.dumps(dict(mappedRoles=sorted(mapped),pendingRoles=pending,configHashes={p.name:sha(p)for p in(A/'Resources/Ref').glob('*.json')}),ensure_ascii=False,indent=2))
    print('pending',len(pending),'wrappers',sum(len(p['wrappers'])for p in pending))
if __name__=='__main__':main()
