"""Export only observed PC hero authoring rules; no Unity/game executable required."""
import hashlib,json,re
from pathlib import Path
RAW=Path('D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets')
DEST=Path('D:/Nb/Client/Assets/BadNorthReusable/Editor/HeroComposerCatalog.json')
def documents(name):
    text=(RAW/'GameObject'/f'{name}.prefab').read_text(encoding='utf-8')
    return {int(i):(int(k),b) for k,i,b in re.findall(r'--- !u!(\d+) &(\d+)\n(.*?)(?=--- !u!|\Z)',text,re.S)}
def field(b,key,default=''):
    m=re.search(r'^  '+re.escape(key)+r': (.*)$',b,re.M)
    return m.group(1).strip("'\"") if m else default
def ref(b,key):
    return int(re.search(r'\{fileID: (\d+)',field(b,key)).group(1))
def vec(s): return {k:float(v) for k,v in re.findall(r'([xyzwrgba]): ([-+\d.eE]+)',s)}
scripts={re.search(r'^guid: (\w+)',p.read_text(),re.M).group(1):p.name[:-8] for p in (RAW/'Scripts').rglob('*.cs.meta')}
mapping=documents('HeroComponentMap'); tokens={}
for gid,(kind,b) in mapping.items():
    if kind!=1:continue
    rules=[]
    for cid in re.findall(r'component: \{fileID: (\d+)',b):
        ck,cb=mapping[int(cid)]
        if ck!=114: continue
        sg=re.search(r'guid: (\w+)',field(cb,'m_Script')).group(1)
        rules.append({'script':scripts[sg], 'color':field(cb,'key'), 'minLevel':int(field(cb,'minLevel','-1')), 'maxLevel':int(field(cb,'maxLevel','-1'))})
    tokens[field(b,'m_Name')]=rules
def export(name):
    ds=documents(name); gs={i:b for i,(k,b) in ds.items() if k==1}
    ts={i:b for i,(k,b) in ds.items() if k==4}; gt={ref(b,'m_GameObject'):i for i,b in ts.items()}
    children={i:[int(x) for x in re.findall(r'^  - \{fileID: (\d+)\}',b,re.M)] for i,b in ts.items()}
    root=next(i for i,b in ts.items() if ref(b,'m_Father')==0); paths={root:''}
    def walk(i):
        for n,c in enumerate(children[i]): paths[c]=(paths[i]+'/'+str(n)).strip('/'); walk(c)
    walk(root)
    result=[]
    for tid,b in ts.items():
        gid=ref(b,'m_GameObject'); gb=gs[gid]; nm=field(gb,'m_Name'); rules=[r for t in nm.split() for r in tokens.get(t,[])]
        node={'path':paths[tid], 'name':nm, 'tokens':nm.split(), 'group':False, 'color':'', 'colorTargets':[], 'minLevel':-1,'maxLevel':-1}
        for r in rules:
            if r['script']=='HeroColoredImage':node['color']=r['color']
            if r['script']=='HeroLevelDependent': node.update(minLevel=r['minLevel'],maxLevel=r['maxLevel'])
        for cid in re.findall(r'component: \{fileID: (\d+)',gb):
            ck,cb=ds[int(cid)]
            if ck==114 and scripts[re.search(r'guid: (\w+)',field(cb,'m_Script')).group(1)]=='PsdGroup':
                node['group']=True
                ids=re.search(r'  spriteRenderers:(.*?)(?=\n  splitName:)',cb,re.S).group(1)
                node['colorTargets']=[paths[gt[ref(ds[int(x)][1],'m_GameObject')]] for x in re.findall(r'fileID: (\d+)',ids)]
        result.append(node)
    return {'name':name, 'prefab':f'Assets/BadNorthReusable/CharacterParts/{name}/Prefabs/{name}.prefab','nodes':result}
mono=documents('MonoHero'); mb=next(b for k,b in mono.values() if k==114 and '  levelColors:' in b)
colors=[]
for key,body in re.findall(r'^  - key: (\w+)\n(.*?)(?=^  - key:|^  [A-Za-z]+:|\Z)',mb,re.M|re.S):
    value=re.search(r'    (?:color0|key0): (\{.*?\})',body)
    if not value: continue
    color=vec(value.group(1));color['a']=1
    colors.append({'key':key,'value':color})
result={'schemaVersion':1,'source':'PC MonoHero + HeroComponentMap + PsdGroup','libraries':[export('Heroes2_Spriteshop'),export('PartTex_Spriteshop')],'colors':colors,'partWidth':64,'partHeight':126,'partPixelsPerUnit':100,'partPivot':{'x':.5,'y':.5},'sourceHashes':[{ 'name':n,'sha256':hashlib.sha256((RAW/'GameObject'/f'{n}.prefab').read_bytes()).hexdigest()} for n in ['MonoHero','HeroComponentMap','Heroes2_Spriteshop','PartTex_Spriteshop']]}
DEST.parent.mkdir(parents=True,exist_ok=True);DEST.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps({'output':str(DEST),'nodes':[len(x['nodes']) for x in result['libraries']],'colors':len(colors)}))
