from pathlib import Path
import json,re,hashlib
from PIL import Image
ROOT=Path('D:/Nb');T=ROOT/'Client/Assets/BadNorthReusable';O=Path(__file__).parent
assets={}
for p in T.rglob('*.meta'):
 m=re.search(r'^guid: (\w+)',p.read_text(encoding='utf-8-sig'),re.M)
 if m:assets[m[1]]=p.with_suffix('')
rows=[]
for r in json.loads((T/'PCCharacterCatalog.json').read_text())['characters']:
 if r['name'].startswith('Longship'):continue
 mat=T/'Characters'/r['name']/'Prefabs'/(r['name']+'_Body.mat')
 if not mat.exists():raise AssertionError(str(mat))
 s=mat.read_text();g=re.search(r'_PartTex:\n\s+m_Texture: \{fileID: \d+, guid: (\w+)',s)[1]
 def vector(k):return tuple(float(x)for x in re.search(k+r': \{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}]+)',s).groups())
 offset=vector('_PartOffset');scale=vector('_PartTexTiling');im=Image.open(assets[g]).convert('RGBA');x,y=map(round,offset[:2]);w,h=map(round,scale[:2]);tile=im.crop((x,im.height-y-h,x+w,im.height-y))
 right=tile.crop((64,0,128,128))
 assert tile.size==(128,128),(r['name'],tile.size)
 rows.append({'role':r['name'],'palette':str(assets[g].relative_to(ROOT)).replace('\\','/'),'material':str(mat.relative_to(ROOT)).replace('\\','/'),'offset':offset,'scale':scale,'sourceCanvas':im.size,'tileRGBAsha256':hashlib.sha256(tile.tobytes()).hexdigest(),'rightHalfRGBAsha256':hashlib.sha256(right.tobytes()).hexdigest(),'rightHalfNonzeroAlphaPixels':sum(a>0 for *_,a in right.getdata())})
protected=json.loads((O/'reviewer-user-baseline.json').read_text());changed=[r['path']for r in protected if not(ROOT/r['path']).exists()or hashlib.sha256((ROOT/r['path']).read_bytes()).hexdigest()!=r['sha256']]
result={'roles':rows,'protectedCount':len(protected),'changedProtected':changed,'assumption':'RGBA right half x64..127 is preserved byte-for-byte when body/helmet composition replaces left 64 columns; palette source y offset converted from Unity bottom-left to image top-left.'}
(O/'reviewer-lookup-baseline.json').write_text(json.dumps(result,indent=2));print([(r['role'],r['offset'][:2],r['rightHalfNonzeroAlphaPixels'])for r in rows]);print('changedProtected',changed)
