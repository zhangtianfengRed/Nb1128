"""Inventory source object identities and exported assets without filtering gameplay data."""
import argparse, collections, hashlib, json, pathlib, re, sys
WORK=pathlib.Path('C:/Users/admin/Documents/Codex/2026-10-13/jian/work')
sys.path[:0]=[str(WORK/'latest'),str(WORK/'python_libs')]
import UnityPy
parser=argparse.ArgumentParser()
parser.add_argument('--output',default='D:/Nb/production/reports/badnorth-pc-20261015')
parser.add_argument('--source',default='D:/SteamLibrary/steamapps/common/BadNorth/BadNorth_Data')
parser.add_argument('--staging',default='D:/BadNorth_PC_Extract')
args=parser.parse_args()
OUT=pathlib.Path(args.output)
SOURCE=pathlib.Path(args.source)
env=UnityPy.load(str(SOURCE))
counts=collections.Counter(); objects=[]; roots=[]; errors=[]
interesting={'GameObject','Transform','RectTransform','Animator','AnimatorController','AnimationClip','Mesh','Texture2D','Sprite','Material','Shader','MonoScript'}
def ptr(p): return {'fileID':p.m_FileID,'pathID':p.m_PathID}
for o in env.objects:
    typ=o.type.name; counts[typ]+=1
    if typ not in interesting: continue
    row={'file':o.assets_file.name,'pathID':o.path_id,'type':typ}
    try:
        d=o.read(); row['name']=getattr(d,'m_Name','')
        if typ=='GameObject': row['components']=[ptr(x.component) for x in d.m_Component]
        elif typ in ('Transform','RectTransform'):
            row.update(gameObject=ptr(d.m_GameObject),father=ptr(d.m_Father),children=[ptr(x) for x in d.m_Children])
            if d.m_Father.m_PathID==0: roots.append(row)
        elif typ=='Animator': row.update(gameObject=ptr(d.m_GameObject),controller=ptr(d.m_Controller))
        elif typ=='Sprite':
            row.update(rect={'x':d.m_Rect.x,'y':d.m_Rect.y,'width':d.m_Rect.width,'height':d.m_Rect.height},pivot={'x':d.m_Pivot.x,'y':d.m_Pivot.y},pixelsToUnits=d.m_PixelsToUnits,texture=ptr(d.m_RD.texture),textureRect={'x':d.m_RD.textureRect.x,'y':d.m_RD.textureRect.y,'width':d.m_RD.textureRect.width,'height':d.m_RD.textureRect.height},textureRectOffset={'x':d.m_RD.textureRectOffset.x,'y':d.m_RD.textureRectOffset.y})
            if d.m_RD.texture.m_PathID: row['textureName']=d.m_RD.texture.read().m_Name
        elif typ=='MonoScript': row.update(className=d.m_ClassName,namespace=d.m_Namespace,assembly=d.m_AssemblyName)
    except Exception as e: row['error']=str(e); errors.append(row)
    objects.append(row)
by_id={(x['file'],x['pathID']):x for x in objects}
for r in roots:
    r['rootName']=by_id.get((r['file'],r['gameObject']['pathID']),{}).get('name')
inventory={'source':str(SOURCE),'typeCounts':dict(counts),'objects':objects,'transformRoots':roots,'errors':errors}
(OUT/'source-object-inventory.json').write_text(json.dumps(inventory,ensure_ascii=False,indent=2),encoding='utf-8')
assets=pathlib.Path(args.staging)/'raw-export/ExportedProject/Assets'; files=[]; prefabs=[]
if not assets.is_dir(): raise SystemExit('Missing raw exported Assets: '+str(assets))
for f in sorted(assets.rglob('*')):
    if not f.is_file(): continue
    row={'path':f.relative_to(assets).as_posix(),'bytes':f.stat().st_size,'sha256':hashlib.sha256(f.read_bytes()).hexdigest()}
    if not f.name.endswith('.meta') and pathlib.Path(str(f)+'.meta').exists():
        match=re.search(r'^guid: (\w+)',pathlib.Path(str(f)+'.meta').read_text(encoding='utf-8'),re.M)
        if match: row['guid']=match[1]
    if f.suffix=='.prefab':
        text=f.read_text(encoding='utf-8'); cc=collections.Counter(re.findall(r'^--- !u!(\d+) ',text,re.M))
        prefabs.append({**row,'classes':dict(cc),'objectNames':re.findall(r'^  m_Name: (.*)',text,re.M),'references':sorted(set(re.findall(r'guid: ([0-9a-f]{32})',text)))})
    files.append(row)
(OUT/'export-inventory.json').write_text(json.dumps({'files':files,'prefabs':prefabs},ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps({'typeCounts':dict(counts),'readErrors':len(errors),'exportedFiles':len(files),'prefabs':len(prefabs),'transformRoots':len(roots)},indent=2))
