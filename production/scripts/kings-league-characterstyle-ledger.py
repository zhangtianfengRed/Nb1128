"""Current UI production inventory. Report-only; never imports assets or runs Unity."""
from pathlib import Path
import json,re,hashlib,zipfile,collections
from PIL import Image
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
def read(p):return p.read_text(encoding='utf-8-sig',errors='replace')
def save(n,v):(OUT/n).write_text(json.dumps(v,ensure_ascii=False,indent=2),encoding='utf-8')
def docs(t):return {int(m[2]):(int(m[1]),m[0])for m in re.finditer(r'(?m)^--- !u!(\d+) &(-?\d+)\r?\n.*?(?=^--- !u!|\Z)',t,re.S)}
def field(t,k):
 m=re.search(r'^ +'+re.escape(k)+r': (.+)$',t,re.M);return m[1]if m else None
def ref(t,k):
 m=re.search(re.escape(k)+r': \{fileID: (-?\d+)',t);return int(m[1])if m else 0
def family(asset,node):
 s=(asset+' '+node).lower()
 for words,name in [(['card','solideritem','roundskill'],'card'),(['btn','button'],'button'),(['popup','bg','panel','dib','db.'],'panel'),(['coin','gold','money'],'currency'),(['guide','hand','finger'],'guide'),(['lock'],'lock'),(['skill','gem'],'gameplay-icon')]:
  if any(w in s for w in words):return name
 return 'semantic-review-required'
def main():
 usage=json.loads(read(OUT/'ui-sprite-usage.json'));route=json.loads(read(OUT/'ui-route-audit.json'));ledger=[];bycomp={(r['prefab'],r['componentID']):r for r in usage}
 # Config-selected main-level presentations are instantiated by a variable key.
 # They need the same consumer accounting as literal UI roots.
 leveldata=json.loads(read(ROOT/'Client/Assets/Resources/Ref/tb_level_ref.json'))
 def objects(v):
  if isinstance(v,dict):
   if 'iconLink'in v:yield v
   for x in v.values():yield from objects(x)
  elif isinstance(v,list):
   for x in v:yield from objects(x)
 paths={p['path']for p in route['prefabs']}
 for key in sorted({r['iconLink']for r in objects(leveldata)if r.get('iconLink')}):
  path='Client/Assets/Resources/'+key+'.prefab'
  if (ROOT/path).exists()and path not in paths:route['prefabs'].append(dict(path=path,reachabilityEvidence=['tb_level_ref.iconLink -> MainLevelView.AddPrefab, config-selected actual menu presentation']));paths.add(path)
 sourceindex={}
 for r in json.loads(read(OUT/'independent-386-source-classification.json')).get('sources',[]):
  p=ROOT/r['sourceAsset'];m=Path(str(p)+'.meta')
  if m.exists():sourceindex[re.search(r'^guid: (\w+)',read(m),re.M)[1]]=r['sourceAsset']
 # The independent inventory may name its entries differently; resolve the
 # small RawAssets metadata domain independently rather than trusting a label.
 for p in (ROOT/'Client/Assets/RawAssets').rglob('*.meta'):
  m=re.search(r'^guid: (\w+)',read(p),re.M)
  if m:sourceindex[m[1]]=str(p.relative_to(ROOT)).replace('\\','/')[:-5]
 for p in route['prefabs']:
  ds=docs(read(ROOT/p['path']));gos={i:t for i,(k,t)in ds.items()if k==1};trs={i:t for i,(k,t)in ds.items()if k in [4,224]};gotr={ref(t,'m_GameObject'):t for t in trs.values()}
  def fullnode(go):
   t=gotr.get(go,'');father=ref(t,'m_Father');parent=ref(trs[father],'m_GameObject')if father in trs else 0
   return(fullnode(parent)+'/'if parent else'')+(field(gos.get(go,''),'m_Name')or str(go))
  for ident,(kind,t)in ds.items():
   if kind!=114:continue
   go=ref(t,'m_GameObject');tr=gotr.get(go,'');base=bycomp.get((p['path'],ident),{});isimage='  m_Sprite:'in t;israw='  m_Texture:'in t;state='m_SpriteState:'in t;istmp='m_fontColor:'in t
   istext=istmp or '  m_Text:'in t
   if not(isimage or israw or state or istext):continue
   sg=re.search(r'm_Sprite: \{fileID: -?\d+, guid: (\w+)',t)
   asset=base.get('spriteAsset')or(sourceindex.get(sg[1],'')if sg else'');node=base.get('node')or fullnode(go)
   mask=any(ref(x,'m_GameObject')==go and ('m_ShowMaskGraphic:'in x or 'm_Softness:'in x)for _,x in ds.values());row=dict(base,recordID=p['path']+'#'+str(ident),consumer=p['path'],componentID=ident,node=node,kind='Image'if isimage else 'RawImage'if israw else 'Selectable'if state else 'TMP'if istmp else 'UGUI Text',existingAsset=asset,semantic='pending code/pixel inspection',targetGeneratedFamily=family(asset,node),status='needs semantic review'if asset else 'resolve existing reference or runtime assignment',reachabilityEvidence=p['reachabilityEvidence'],activeSelf=field(gos.get(go,''),'m_IsActive'),mask=mask,anchors=dict(min=field(tr,'m_AnchorMin'),max=field(tr,'m_AnchorMax'),pivot=field(tr,'m_Pivot')),rect=dict(sizeDelta=field(tr,'m_SizeDelta'),anchoredPosition=field(tr,'m_AnchoredPosition'),scale=field(tr,'m_LocalScale')),selectableStates={k:field(t,k)for k in ['m_HighlightedSprite','m_PressedSprite','m_SelectedSprite','m_DisabledSprite']},TMP=istmp,dynamicKey=None)
   if asset and (ROOT/asset).suffix.lower()=='.png':
    with Image.open(ROOT/asset)as im:row['textureDimensions']=list(im.size)
   row['text']=field(t,'m_text')or field(t,'m_Text')
   row['fontSize']=field(t,'m_fontSize')or field(t,'m_FontSize')
   row['spriteReference']=field(t,'m_Sprite');row['textureReference']=field(t,'m_Texture')
   if istext:
    row.update(status='protected live text layout/value consumer; generated background/icon ownership tracked separately',semantic='Live TMP/UGUI text; preserve original strings, font metrics and runtime updates')
   elif state:
    row.update(status='preserve Selectable behavior; nonempty state Sprite references require artwork mapping',semantic='Selectable targetGraphic/color/sprite state consumer; no separate art when all state references are empty')
   elif israw and node.endswith('/GuideBg')and row['textureReference']=='{fileID: 0}':
    row.update(status='excluded technical shader mask; no source bitmap',semantic='Guide hit-test/dimming hole, not artwork',exclusionEvidence=['BaseGuideItem.cs:54-58 captures RawImage.material/RectTransform/EventPenetrate','BaseGuideItem.cs:71 toggles mask for nonweak guide','Serialized m_Texture fileID0; preserve shader hole behavior'])
   ledger.append(row)
  for m in re.finditer(r'(?m)^    - target: \{fileID: (-?\d+), guid: (\w+), type: 3\}\r?\n      propertyPath: (m_Sprite|m_HighlightedSprite|m_PressedSprite|m_SelectedSprite|m_DisabledSprite)\r?\n      value: *\r?\n      objectReference: (\{fileID: (-?\d+), guid: (\w+), type: 3\})',read(ROOT/p['path'])):
   ledger.append(dict(recordID=p['path']+'#override:'+str(m.start()),consumer=p['path'],kind='PrefabInstance sprite override',componentID=int(m[1]),instanceSourceGUID=m[2],field=m[3],spriteReference=m[4],existingAsset=sourceindex.get(m[6],''),fileID=int(m[5]),reachabilityEvidence=p['reachabilityEvidence'],semantic='Explicit instance sprite overrides inherited template; native size/state must be resolved with source prefab and other modifications',targetGeneratedFamily=family(sourceindex.get(m[6],''),''),status='needs generated replacement or exact installed override evidence'))
 for r in json.loads(read(OUT/'dynamic-resolved-addresses.json')):
  ledger.append(dict(recordID='dynamic:'+r['source']+':'+r['key'],kind='Dynamic resolved key',existingAsset=r['asset'],consumer=r['source'],dynamicKey=r['key'],targetGeneratedFamily=family(r['asset'],r['key']),semantic='pending actual consumer inspection',status='needs generated replacement; preserve key/meta or exact bridge'))
 for r in json.loads(read(OUT/'dynamic-sprite-consumers.json')):
  ledger.append(dict(recordID='code:'+r['source']+':'+str(r['line']),kind=r['kind'],consumer=r['source'],sourceLine=r['line'],code=r['code'],targetGeneratedFamily='resolve-variable-domain',status='expand actual key domain; not covered by literal-key inventory'))
 config=OUT/'config-dynamic-key-domains.json'
 if config.exists():
  for r in json.loads(read(config)):ledger.append(dict(r,recordID='config:'+r['dynamicKey'],kind='Config selected key'))
 installed={x['recordID']:x for p in sorted(OUT.glob('batch*-installed-manifest.json'))for x in json.loads(read(p)).get('images',[])}
 for r in ledger:
  if r['recordID']in installed:
   x=installed[r['recordID']];r.update(status='installed subset; independent review pending',generatedAsset=x['newAsset'],generatedSpriteReference=x['newSpriteReference'])
 pixelfiles=sorted(OUT.glob('batch*-installed-manifest.json'))
 if pixelfiles:
  pixels={r.get('path',r.get('asset')):r for f in pixelfiles for r in json.loads(read(f)).get('pixelChanges',[])+json.loads(read(f)).get('pixelAssets',[])}
  for r in ledger:
   matches=[x for x in [r.get('existingAsset')]+r.get('assets',[])if x in pixels]
   if matches:r.update(status='installed generated icon pixels; independent review pending',generatedExistingCanvases=matches)
 overrides=[r for f in pixelfiles for r in json.loads(read(f)).get('overrides',[])]
 for row in ledger:
  if row['kind']=='PrefabInstance sprite override'and any(x['consumer']==row['consumer']and x['componentID']==row['componentID']and x['newGUID']in row['spriteReference']for x in overrides):row['status']='installed exact generated sprite override; independent review pending'
 save('master-coverage-ledger.json',ledger);save('ledger-summary.json',dict(records=len(ledger),kinds=dict(collections.Counter(r['kind']for r in ledger)),status='Inventory only; no completed coverage claim'))
 save('production-contract-first-batch.json',[r for r in ledger if r.get('targetGeneratedFamily')in ['panel','button','card','currency','lock']and r.get('kind')=='Image'])
 codes=[ROOT/'Client/Assets/Src/Game/Modules/Main/MainView.cs']+[ROOT/('Client/Assets/Src/Game/Modules/Main/View/'+n+'.cs')for n in ['MainViewMiddle','MainViewTop','MainViewBottom']]
 save('lifecycle-protection-current.json',{p.relative_to(ROOT).as_posix():hashlib.sha256(p.read_bytes()).hexdigest()for p in codes})
 print('ledger',len(ledger))
if __name__=='__main__':main()
