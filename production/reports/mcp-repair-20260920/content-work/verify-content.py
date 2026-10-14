from pathlib import Path
from zipfile import ZipFile
import json, hashlib, openpyxl
root=Path('E:/numberBattle'); report=root/'production/reports/mcp-repair-20260920'; base=report/'content-baseline'
results=[]
def check(label,condition):
 assert condition,label
 results.append({'check':label,'passed':True})
def rows(p):return json.loads(p.read_text(encoding='utf-8-sig'))['datas']
for table in ['guide','affix','sound']:
 rel=Path(f'Client/Assets/Resources/Ref/tb_{table}_ref.json')
 old={r['id']:r for r in rows(base/rel)}; new={r['id']:r for r in rows(root/rel)}
 expected=json.loads(json.dumps(old))
 expected={int(k):v for k,v in expected.items()}
 if table=='guide':expected[100050]['des']='战士们，开始战斗吧'
 if table=='affix':
  for i in [40030,30025]: expected[i]['effectPara1']=100
 if table=='sound':
  for i,n in [(1,'button'),(10005,'die1')]:expected[i]={'id':i,'type':0,'path':'Sound/'+n,'speed':1.0,'volume':0.3,'order':100,'superposition':'false'}
 check(table+' JSON exact scoped changes',new==expected)
booknames=['Guide','Affix','Sound']
for n in booknames:
 rel=Path(f'xls(1)/xls/{n}.xlsx')
 a=openpyxl.load_workbook(base/rel);b=openpyxl.load_workbook(root/rel)
 check(n+' workbook sheets preserved',a.sheetnames==b.sheetnames)
 with ZipFile(base/rel) as z1,ZipFile(root/rel) as z2:
  check(n+' unrelated XLSX parts byte identical',all(z1.read(p)==z2.read(p) for p in z1.namelist() if p!='xl/worksheets/sheet1.xml'))
 # Check every existing value/formula, allowing only authorized cells.
 allowed={'Guide':{'C9'},'Affix':{'P112','P177'},'Sound':{f'{c}{r}' for r in [29,30] for c in 'ABCDEFGH'}}[n]
 for sa,sb in zip(a,b):
  for row in sa:
   for ca in row:
    if sa==a.worksheets[0] and ca.coordinate in allowed:continue
    cb=sb[ca.coordinate]
    assert ca.value==cb.value,(n,sa.title,ca.coordinate)
    assert ca._style==cb._style,(n,'style',sa.title,ca.coordinate)
 check(n+' all unrelated cells and styles preserved',True)
 if n=='Guide':check('Guide source/runtime agreement',b.worksheets[0]['C9'].value=='战士们，开始战斗吧')
 if n=='Affix':check('Affix source/runtime agreement',b.worksheets[0]['P112'].value==100 and b.worksheets[0]['P177'].value==100)
 if n=='Sound':check('Sound source/runtime agreement',[b.worksheets[0].cell(29,c).value for c in range(1,9)]==[1,'按钮点击',0,'Sound/button',1,.3,100,False] and b.worksheets[0]['A30'].value==10005 and b.worksheets[0]['D30'].value=='Sound/die1')
for name,source in [('button','button.MP3'),('die1','spine/die1.MP3')]:
 external=Path('E:/多少兄弟/LitBro/assets/audio-assets/sounds')/source
 dest=root/f'Client/Assets/AddressablesContent/Audio/Sound/{name}.mp3'
 check(name+' binary identical to authorized source',dest.read_bytes()==external.read_bytes())
 results.append({'audio':name,'source':str(external),'bytes':dest.stat().st_size,'sha256':hashlib.sha256(dest.read_bytes()).hexdigest()})
(report/'content-static-verification.json').write_text(json.dumps(results,ensure_ascii=False,indent=2),encoding='utf-8')
print(f'{sum(r.get("passed",False) for r in results)} checks passed')
