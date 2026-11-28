"""Read-only UI route/sprite audit plus a one-time exact before archive. No Unity."""
from pathlib import Path
import csv,hashlib,importlib.util,io,json,re,zipfile,subprocess
from collections import defaultdict,Counter
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];A=ROOT/'Client/Assets';OUT=ROOT/'production/reports/kings-league-ui-unify-20261021'
sp=importlib.util.spec_from_file_location('yaml_legacy',ROOT/'production/scripts/badnorth-integrate-prefabs.py');L=importlib.util.module_from_spec(sp);sp.loader.exec_module(L)

def rel(p):return p.relative_to(ROOT).as_posix()
def read(p):return p.read_text(encoding='utf-8-sig',errors='replace')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def jsonout(name,value):(OUT/name).write_text(json.dumps(value,ensure_ascii=False,indent=2),encoding='utf-8')
def group(path):
    p=str(path).lower()
    for k,v in [('main','Main / barracks / detail'),('round','Recruitment'),('fight','Battle HUD / results'),('threechoice','Battle upgrades'),('gem','Gems / equipment'),('bag','Inventory'),('shop','Shop'),('loading','Loading'),('com','Common / popup'),('setup','Settings'),('gm','Debug only')]:
        if k in p:return v
    return 'Other registered UI'

def main():
    OUT.mkdir(parents=True,exist_ok=True);index={};meta_index={}
    files=[ROOT/x for x in subprocess.check_output(['rg','--files','Client/Assets'],cwd=ROOT,text=True).splitlines()]
    print('Scanning',len(files),'asset paths',flush=True)
    meta_lines=subprocess.check_output(['rg','--no-heading','--line-number','^guid: [a-f0-9]{32}','Client/Assets','-g','*.meta'],cwd=ROOT,text=True)
    for line in meta_lines.splitlines():
        match=re.match(r'(.+?):\d+:guid: ([a-f0-9]{32})',line)
        if match:
            p=ROOT/match[1];index[match[2]]=Path(str(p)[:-5]);meta_index[match[2]]=p
    print('Indexed',len(index),'GUIDs',flush=True)
    address={};address_source={}
    for p in (A/'AddressableAssetsData/AssetGroups').glob('*.asset'):
        for m in re.finditer(r'- m_GUID: ([0-9a-f]{32})\s+.*?m_Address: ([^\r\n]+)',read(p),re.S):
            if m[1]in index:address[m[2].strip()]=index[m[1]];address_source[m[2].strip()]=rel(p)
    for folder in ['AddressablesContent','Resources']:
        for p in files:
            if not p.is_relative_to(A/folder):continue
            if p.is_file()and p.suffix in ['.png','.prefab','.asset']:
                key=p.relative_to(A/folder).with_suffix('').as_posix();address.setdefault(key,p)
    print('Resolved',len(address),'addresses',flush=True)
    source_files=[p for p in files if p.suffix=='.cs' and p.is_relative_to(A/'Src')];texts={p:read(p)for p in source_files}
    url_prefix=re.search(r'URL_UI\s*=\s*"([^"]+)"',texts[A/'Src/Managers/UIMgr.cs'])[1]
    routes=[];seeds=set();evidence=defaultdict(list);dynamic=[];rich=[];protected_sources=set()
    for p,raw in texts.items():
        # Strip comment-only lines so historical dead routes do not count as evidence.
        text='\n'.join(line for line in raw.splitlines()if not line.lstrip().startswith('//'))
        for m in re.finditer(r'InitView(?:Async)?<([^>]+)>\(\s*"([^"]+)"',text):
            key=url_prefix+m[2];target=address.get(key);routes.append(dict(source=rel(p),view=m[1],address=key,prefab=rel(target)if target else None))
            if target and target.suffix=='.prefab':seeds.add(target);evidence[target].append('Panel InitView: '+rel(p))
        for line_no,line in enumerate(raw.splitlines(),1):
            if line.lstrip().startswith('//'):continue
            if any(word in line for word in ['SetSprite','LoadSprite','GetSprite','<Sprite>','GUI/','sprite name=']):
                kind='TMP rich-text atlas'if '<sprite 'in line or 'sprite name='in line else 'Dynamic Sprite API/key'
                record=dict(source=rel(p),line=line_no,kind=kind,code=line.strip());dynamic.append(record);protected_sources.add(p)
                if kind.startswith('TMP'):rich.append(record)
            for literal in re.findall(r'"([^"\r\n]+/[^"\r\n]+)"',line):
                for key in [literal,url_prefix+literal]:
                    target=address.get(key)
                    if target and target.suffix=='.prefab'and(key.startswith('UI/')or key.startswith('Prefab/Main')or key.startswith('Prefab/Com')or target.stem.endswith('UI')):
                        seeds.add(target);evidence[target].append('Code path: '+rel(p)+':'+str(line_no))
    # Registered UI prefabs include lists instantiated by variable/constant addresses.
    for key,p in address.items():
        if p.suffix=='.prefab'and(key.startswith('UI/')or key.startswith('Prefab/Main')or key.startswith('Prefab/Com')or p.stem.endswith('UI')):
            seeds.add(p);evidence[p].append('Registered UI address: '+key)
    print('Found',len(routes),'panel routes /',len(seeds),'UI roots',flush=True)
    visited=set();pending=list(seeds);prefab_text={}
    while pending:
        p=pending.pop()
        if p in visited or not p.exists():continue
        visited.add(p);t=read(p);prefab_text[p]=t
        for g in set(re.findall(r'guid: ([0-9a-f]{32})',t)):
            target=index.get(g)
            if target and target.suffix=='.prefab':pending.append(target);evidence[target].append('Nested prefab: '+rel(p))
    print('Reached',len(visited),'prefabs',flush=True)
    usage=[];controls=[];before_paths=set(visited)|protected_sources;by_guid=defaultdict(list)
    for p,text in prefab_text.items():
        docs=L.documents(text);names={i:L.scalar(t,'m_Name')for i,(k,t)in docs.items()if k==1 and'm_Name:'in t}
        transforms={i:t for i,(k,t)in docs.items()if k in(4,224)and'm_GameObject:'in t}
        go_trans={L.reference(t,'m_GameObject'):i for i,t in transforms.items()}
        def node(go,seen=None):
            if go not in go_trans:return names.get(go,'stripped:'+str(go))
            tr=transforms[go_trans[go]];parent=L.reference(tr,'m_Father');parent_go=L.reference(transforms[parent],'m_GameObject')if parent in transforms else None
            return (node(parent_go)+'/'if parent_go else '')+names.get(go,str(go))
        for ident,(kind,doc)in docs.items():
            if kind!=114:continue
            script=re.search(r'm_Script:.*guid: ([a-f0-9]{32})',doc);script_path=index.get(script[1])if script else None
            if any(x in doc for x in ['m_Interactable:','m_FillRect:','m_IsOn:']):
                controls.append(dict(prefab=rel(p),componentID=ident,type=script_path.stem if script_path else 'package UI control',spriteStateGuids=re.findall(r'fileID: 213\d+, guid: ([a-f0-9]{32})',doc)))
            m=re.search(r'm_Sprite: \{fileID: (-?\d+), guid: ([a-f0-9]{32})',doc)
            if not m:continue
            g=m[2];target=index.get(g);go=L.reference(doc,'m_GameObject');transform=transforms.get(go_trans.get(go));tp=meta_index.get(g);meta=read(tp)if tp else ''
            def value(key):
                mm=re.search(r'^  '+key+': (.+)$',doc,re.M);return mm[1]if mm else None
            row=dict(prefab=rel(p),group=group(p),componentID=ident,node=node(go),spriteGuid=g,spriteFileID=int(m[1]),spriteAsset=rel(target)if target else None,imageType=value('m_Type'),fillMethod=value('m_FillMethod'),fillOrigin=value('m_FillOrigin'),fillClockwise=value('m_FillClockwise'),fillAmount=value('m_FillAmount'),color=value('m_Color'),rectSize=L.scalar(transform,'m_SizeDelta')if transform and'm_SizeDelta:'in transform else None,spriteMode=re.search(r'spriteMode: (\d+)',meta)[1]if'spriteMode:'in meta else None,spriteBorder=re.search(r'spriteBorder: (.+)',meta)[1]if'spriteBorder:'in meta else None)
            usage.append(row);by_guid[g].append(row)
            if target and target.is_file():before_paths.add(target)
            if tp:before_paths.add(tp)
    print('Read',len(usage),'Image sprite references',flush=True)
    dynamic_resolved=[]
    for p,raw in texts.items():
        for key in set(re.findall(r'"(GUI/[^"\r\n]+)"',raw)):
            target=address.get(key)
            if target and target.suffix in ['.png','.asset']:
                dynamic_resolved.append(dict(source=rel(p),key=key,asset=rel(target),strategy='Needs semantic match; preserve address if migrated; TMP atlas excluded from image-only substitution'))
                before_paths.add(target);mp=Path(str(target)+'.meta')
                if mp.exists():before_paths.add(mp)
    for p in list(before_paths):
        mp=Path(str(p)+'.meta')
        if mp.exists():before_paths.add(mp)
    # Explicitly protect accepted character/card work and battle visual scale.
    protected=[]
    for base in [A/'KingsLeague',A/'AddressablesContent/Prefab/Fight/Unit']:
        protected.extend(p for p in base.rglob('*')if p.is_file())
    protected += [A/'Src/Game/Modules/Fight/Scene/Living/Monster/BaseMonster.cs',A/'Src/Game/Modules/Main/Tab/Solider/BadNorthUIPreview.cs',A/'Resources/Ref/tb_unit_ref.json',A/'Resources/Ref/tb_skill_ref.json']
    print('Backing up',len(before_paths),'UI dependency files',flush=True)
    archive=OUT/'ui-implementation-before.zip'
    if not archive.exists():
        with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED)as z:
            for p in sorted(before_paths):z.write(p,rel(p))
        jsonout('ui-implementation-before-hashes.json',{rel(p):digest(p)for p in sorted(before_paths)})
        jsonout('accepted-work-protection-hashes.json',{rel(p):digest(p)for p in sorted(set(protected))})
    jsonout('ui-route-audit.json',dict(panelRoutes=routes,prefabs=[dict(path=rel(p),group=group(p),reachabilityEvidence=sorted(set(evidence[p])))for p in sorted(visited)],boundary='Registered/literal/nested reachability is static candidate coverage, not proof every node is shown at runtime. Debug-only retained for explicit exclusion.'))
    jsonout('ui-sprite-usage.json',usage);jsonout('ui-control-usage.json',controls);jsonout('dynamic-sprite-consumers.json',dynamic);jsonout('dynamic-resolved-addresses.json',dynamic_resolved);jsonout('tmp-rich-text-consumers.json',rich)
    ranked=sorted(by_guid.items(),key=lambda v:-len(v[1]));summary=[dict(guid=g,asset=rows[0]['spriteAsset'],usageCount=len(rows),imageTypes=sorted(set(str(r['imageType'])for r in rows)),groups=sorted(set(r['group']for r in rows)),spriteMode=rows[0]['spriteMode'],border=rows[0]['spriteBorder'])for g,rows in ranked];jsonout('ranked-old-sprites.json',summary)
    # Contacts are actual old sprite textures; multisprite atlases are marked, not cropped blindly.
    font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',12)
    for start in range(0,min(180,len(summary)),30):
        sheet=Image.new('RGB',(1000,900),(74,78,82));d=ImageDraw.Draw(sheet)
        for j,r in enumerate(summary[start:start+30]):
            x=(j%5)*200;y=(j//5)*150;p=ROOT/r['asset']if r['asset']else None
            if p and p.suffix.lower()=='.png':
                img=Image.open(p).convert('RGBA');img.thumbnail((180,108));sheet.paste(img,(x+(200-img.width)//2,y),img)
            label=f'{start+j:03d} x{r["usageCount"]} '+(p.stem if p else 'missing')
            d.text((x+3,y+110),label[:29],font=font,fill='white');d.text((x+3,y+126),'type '+','.join(r['imageTypes'])+' mode '+str(r['spriteMode']),font=font,fill='white')
        sheet.save(OUT/f'old-ui-contact-{start//30+1}.jpg',quality=91)
    print(json.dumps(dict(panelRoutes=len(routes),prefabs=len(visited),spriteUses=len(usage),uniqueSpriteGuids=len(by_guid),controls=len(controls),dynamicConsumers=len(dynamic),resolvedDynamicKeys=len(dynamic_resolved),TMPConsumers=len(rich),backupFiles=len(before_paths)),ensure_ascii=False))

if __name__=='__main__':main()
