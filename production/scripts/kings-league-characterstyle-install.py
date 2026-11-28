"""Install approved generated family subset; exact fields only, no Unity invocation."""
from pathlib import Path
import argparse,importlib.util,re,json,uuid,hashlib,zipfile
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';DEST=ROOT/'Client/Assets/KingsLeague/UI/CharacterStyleV1'
NS=uuid.UUID('11f34680-c2af-4b0c-85af-9020c1c8ce53')
def guid(p):return uuid.uuid5(NS,p.relative_to(ROOT/'Client').as_posix()).hex
def sha(data):return hashlib.sha256(data).hexdigest()
def main():
 parser=argparse.ArgumentParser();parser.add_argument('--write',action='store_true');parser.add_argument('--batch',type=int,default=1);args=parser.parse_args()
 spec=importlib.util.spec_from_file_location('process',ROOT/'production/scripts/kings-league-characterstyle-process.py');process=importlib.util.module_from_spec(spec);spec.loader.exec_module(process)
 plans=json.loads((OUT/('integration-mapping-first-batch.json'if args.batch==1 else 'integration-mapping-batch'+str(args.batch)+'.json')).read_text())
 if args.batch==1:plans=[r for r in plans if Path(r['oldAsset']).stem not in ['Button01_s_Green','button_main_fight']and r['node']!='MainUnlockSoliderUI/ConfirmBtn']
 outputs=json.loads((OUT/'process-outputs.json').read_text());byid={r['id']:r for r in outputs};assets={};changes=[];textchanges=[]
 archive=OUT/('batch'+str(args.batch)+'-before.zip')
 if not archive.exists():
  assert args.write
  with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED)as z:
   for path in sorted({r['consumer']for r in plans}):
    for x in [ROOT/path,Path(str(ROOT/path)+'.meta')]:z.write(x,x.relative_to(ROOT).as_posix())
 with zipfile.ZipFile(archive)as before:
  original={path:before.read(path).decode('utf-8-sig')for path in sorted({r['consumer']for r in plans})};texts=dict(original)
  for r in plans:
   assert not r['mask'];info=byid[r['targetProcessedID']];im=Image.open(ROOT/info['output']).convert('RGBA');numbers=re.findall(r'[xy]: ([\d.eE+-]+)',r['rect']['sizeDelta']);size=tuple(round(float(x))for x in numbers);name=info['id']
   if min(size)<=0:
    trdocs={int(m[1]):m[0]for m in re.finditer(r'(?m)^--- !u!224 &(-?\d+)\r?\n.*?(?=^--- !u!|\Z)',original[r['consumer']],re.S)}
    component=int(r['recordID'].rsplit('#',1)[1]);cd=re.search(r'(?m)^--- !u!114 &'+str(component)+r'\r?\n.*?(?=^--- !u!|\Z)',original[r['consumer']],re.S)[0];go=re.search(r'm_GameObject: \{fileID: (-?\d+)',cd)[1];rid=next(i for i,t in trdocs.items()if 'm_GameObject: {fileID: '+go+'}'in t)
    def vec(t,k):return np.array([float(x)for x in re.search(k+r': \{x: ([\d.eE+-]+), y: ([\d.eE+-]+)',t).groups()])
    def wh(i):
     t=trdocs[i];father=int(re.search(r'm_Father: \{fileID: (-?\d+)',t)[1]);delta=vec(t,'m_SizeDelta');return delta+(wh(father)*(vec(t,'m_AnchorMax')-vec(t,'m_AnchorMin'))if father in trdocs else np.array([1080,1920])*(vec(t,'m_AnchorMax')-vec(t,'m_AnchorMin')))
    size=tuple(max(1,round(x))for x in wh(rid))
    if min(size)<=1:size=im.size # Layout-driven zero-sized template: retain approved native source.
   border=info['unitySpriteBorderLTRB'];method='approved native processed source'
   if info['variant']=='Simple'and size!=im.size:
    # Uniformly scale edge height then change middle widths; never stretch corners.
    scale=min(size[1]/im.height,size[0]/(info['nineSliceBandsLTRB'][0]+info['nineSliceBandsLTRB'][2]));base=im.resize((round(im.width*scale),size[1]),Image.Resampling.LANCZOS);bands=[round(x*scale)for x in info['nineSliceBandsLTRB']];im=process.sliced(base,size,bands);name=info['id']+'-native'+str(size[0])+'x'+str(size[1]);method='Uniform height resize then middle-band9slice to exact target; source paintings untouched'
   p=DEST/(name+'.png');assets[name]=dict(path=p,image=im,border=border,source=info,method=method)
   path=r['consumer'];ident=int(r['recordID'].rsplit('#',1)[1]);m=re.search(r'(?m)^--- !u!114 &'+str(ident)+r'\r?\n.*?(?=^--- !u!|\Z)',texts[path],re.S);doc=m[0];old=r['oldSpriteReference'];new='{fileID: 21300000, guid: '+guid(p)+', type: 3}';assert old in doc
   oldcolor=re.search(r'^  m_Color: (\{[^}]+\})',doc,re.M)[1];alpha=re.search(r'a: ([^}]+)',oldcolor)[1];newcolor='{r: 1, g: 1, b: 1, a: '+alpha+'}'
   updated=doc.replace(old,new).replace('  m_Color: '+oldcolor,'  m_Color: '+newcolor);texts[path]=texts[path].replace(doc,updated,1);changes.append(dict(r,newAsset=p.relative_to(ROOT).as_posix(),newSpriteReference=new,oldColor=oldcolor,newColor=newcolor,status='installed',componentID=ident))
  for path,text in list(texts.items()):
   # Nearest ancestor Image owns text contrast. An unchanged card/subpanel shields its text.
   ds={int(m[2]):(int(m[1]),m[0])for m in re.finditer(r'(?m)^--- !u!(\d+) &(-?\d+)\r?\n.*?(?=^--- !u!|\Z)',text,re.S)}
   def ref(doc,key):
    m=re.search(key+r': \{fileID: (-?\d+)',doc);return int(m[1])if m else 0
   trs={i:t for i,(k,t)in ds.items()if k in [224,4]};gotr={ref(t,'m_GameObject'):i for i,t in trs.items()};images={ref(t,'m_GameObject'):i for i,(k,t)in ds.items()if k==114 and '  m_Sprite:'in t};selected={r['componentID']:r for r in changes if r['consumer']==path}
   for ident,(kind,doc)in ds.items():
    if kind!=114 or not('  m_text:'in doc or '  m_Text:'in doc):continue
    rid=gotr.get(ref(doc,'m_GameObject'));owner=None
    while rid in trs:
     go=ref(trs[rid],'m_GameObject')
     if go in images:owner=images[go];break
     rid=ref(trs[rid],'m_Father')
    if owner not in selected:continue
    field='m_fontColor'if '  m_fontColor:'in doc else 'm_Color';cm=re.search(r'^  '+field+r': (\{[^}]+\})',doc,re.M)
    if not cm:continue
    rgba=[float(x)for x in re.findall(r'[rgba]: ([\d.eE+-]+)',cm[1])];rgb=rgba[:3];sample=re.search(r'^  m_[Tt]ext: (.*)$',doc,re.M);sample=sample[1]if sample else ''
    def lum(c):
     c=np.array(c);return float(np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)@np.array([.2126,.7152,.0722]))
    dark=selected[owner]['targetProcessedID'].startswith('secondary');bg=[.3,.4,.53]if dark else[.98,.95,.88]if selected[owner]['targetProcessedID'].startswith('ivory')else[.96,.69,.25];contrast=(max(lum(rgb),lum(bg))+.05)/(min(lum(rgb),lum(bg))+.05)
    if contrast>=4.5 or rgba[3]==0:continue
    newrgb=[.98,.95,.88]if dark else[.13,.19,.24]
    if '+'in sample and rgb[1]>max(rgb[0],rgb[2])*1.15:newrgb=[.56,.89,.42]if dark else[.15,.42,.22]
    elif '-'in sample and rgb[0]>max(rgb[1],rgb[2])*1.15:newrgb=[.96,.55,.59]if dark else[.65,.19,.16]
    replacement='{r: '+str(newrgb[0])+', g: '+str(newrgb[1])+', b: '+str(newrgb[2])+', a: '+re.search(r'a: ([^}]+)',cm[1])[1]+'}';newdoc=doc.replace('  '+field+': '+cm[1],'  '+field+': '+replacement);fields=[dict(field=field,old=cm[1],new=replacement)]
    packed=re.search(r'^  m_fontColor32:\s*\r?\n(?:    serializedVersion: \d+\r?\n)?    rgba: (\d+)',doc,re.M)
    if packed:
     value=sum(round(c*255)<<(i*8)for i,c in enumerate(newrgb))|(int(packed[1])&0xff000000);newdoc=newdoc.replace('    rgba: '+packed[1],'    rgba: '+str(value));fields.append(dict(field='m_fontColor32',old=int(packed[1]),new=value))
    text=text.replace(doc,newdoc,1);textchanges.append(dict(consumer=path,componentID=ident,text=sample,backgroundComponentID=owner,contrastBefore=contrast,fields=fields,policy='Nearest ancestor changed Image only; preserve alpha/string/font/outline/semantic signs'))
   texts[path]=text
  template=(ROOT/'Client/Assets/KingsLeague/UI/Cards/KLCardCommon.png.meta').read_text(encoding='utf-8-sig');provenance=[]
  for name,a in assets.items():
   p=a['path'];buf=__import__('io').BytesIO();a['image'].save(buf,format='PNG');data=buf.getvalue();meta=re.sub(r'^guid: \w+','guid: '+guid(p),template,flags=re.M);meta=re.sub(r'(spriteID:) \w+',r'\1 '+guid(p),meta);l,b,r,t=a['border'];meta=re.sub(r'spriteBorder: \{[^}]+\}',f'spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}',meta)
   if args.write:DEST.mkdir(parents=True,exist_ok=True);p.write_bytes(data);Path(str(p)+'.meta').write_text(meta,encoding='utf-8')
   else:assert p.read_bytes()==data and Path(str(p)+'.meta').read_text()==meta
   alpha=np.asarray(a['image'])[:,:,3];provenance.append(dict(asset=p.relative_to(ROOT).as_posix(),guid=guid(p),sha256=sha(data),size=list(a['image'].size),border=a['border'],alphaMin=int(alpha.min()),alphaMax=int(alpha.max()),transparentPixels=int((alpha==0).sum()),source=a['source'],method=a['method']))
  for path,text in texts.items():
   if args.write:
    assert (ROOT/path).read_text(encoding='utf-8-sig')==original[path],'Concurrent changes: '+path
    (ROOT/path).write_bytes(text.encode('utf-8'))
   else:assert (ROOT/path).read_text(encoding='utf-8-sig')==text,path
  folder=f'fileFormatVersion: 2\nguid: {guid(DEST)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
  if args.write:Path(str(DEST)+'.meta').write_text(folder,encoding='utf-8')
  else:assert Path(str(DEST)+'.meta').read_text()==folder
  result=dict(batch=args.batch,images=changes,textColors=textchanges,assets=provenance,afterHashes={path:sha((ROOT/path).read_bytes())for path in texts},status='installed subset; full coverage remains active')
  target=OUT/('batch'+str(args.batch)+'-installed-manifest.json')
  if args.write:target.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
  else:assert json.loads(target.read_text())==result
  print(dict(images=len(changes),textColors=len(textchanges),assets=len(assets),prefabs=len(texts)))
if __name__=='__main__':main()
