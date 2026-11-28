"""Batch9: approved semantic icon family, exact legacy canvases and real toggle states."""
from pathlib import Path
import json,re,hashlib,uuid,io,zipfile,argparse
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';DEST=ROOT/'Client/Assets/KingsLeague/UI/CharacterStyleV1';NS=uuid.UUID('11f34680-c2af-4b0c-85af-9020c1c8ce53')
def sha(b):return hashlib.sha256(b).hexdigest()
def guid(p):return uuid.uuid5(NS,p.relative_to(ROOT/'Client').as_posix()).hex
def cropped(p):
 im=Image.open(p).convert('RGBA');a=np.array(im)[:,:,3];ys,xs=np.where(a>=32);box=[int(xs.min()),int(ys.min()),int(xs.max()+1),int(ys.max()+1)];return im.crop(box),dict(source=p.relative_to(ROOT).as_posix(),sourceSHA256=sha(p.read_bytes()),cropAlphaThreshold=32,crop=box,parts='All legal disconnected parts retained inside full-object bounds')
def fitted(im,size):
 factor=min(size[0]/im.width,size[1]/im.height);return im.resize((round(im.width*factor),round(im.height*factor)),Image.Resampling.LANCZOS)
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--write',action='store_true');args=ap.parse_args();registry={r['semantic']:r for r in json.loads((OUT/'generated-icons-batch2.json').read_text())};ledger=json.loads((OUT/'master-coverage-ledger.json').read_text());names={'img_zjm_icon_zjm':'battle','ItemIcon_Battle':'battle','xiny_comp14':'battle','img_zjm_icon_yx':'barracks','img_zjm_icon_sc':'shop','selected_deck_help':'help','img_icon_ad':'ad','img_sz_sy':'sound_on','img_sz_zd':'vibration'};plan={r['existingAsset']:names[Path(r.get('existingAsset','')).stem]for r in ledger if r['kind']=='Image'and Path(r.get('existingAsset','')).stem in names};stateRows=[r for r in ledger if r['kind']=='Image'and r.get('node','').startswith('SetUpUI/soundBox/')and re.search(r'/(soundBtn|vibrateBtn)/icon[12]$',r.get('node',''))];setuppath=stateRows[0]['consumer'];archive=OUT/'batch9-icons-before.zip'
 if not archive.exists():
  assert args.write
  with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED)as z:
   for path in sorted(set(plan)|{setuppath}):
    for p in [ROOT/path,Path(str(ROOT/path)+'.meta')]:z.write(p,p.relative_to(ROOT).as_posix())
 pixelChanges=[];images=[];assetRecords=[]
 with zipfile.ZipFile(archive)as before:
  for path,semantic in sorted(plan.items()):
   old=before.read(path);oldim=Image.open(io.BytesIO(old)).convert('RGBA');crop,source=cropped(Path(registry[semantic]['savedFile']));result=Image.new('RGBA',oldim.size);a=np.array(oldim)[:,:,3];ys,xs=np.where(a>=32);oldbox=[int(xs.min()),int(ys.min()),int(xs.max()+1),int(ys.max()+1)];size=(oldbox[2]-oldbox[0],oldbox[3]-oldbox[1]);center=((oldbox[0]+oldbox[2])/2,(oldbox[1]+oldbox[3])/2)
   if semantic=='help':
    disc,ds=cropped(OUT/'raw/hud-disc.png');art=fitted(disc,size);result.alpha_composite(art,(round(center[0]-art.width/2),round(center[1]-art.height/2)));art=fitted(crop,(size[0]*.58,size[1]*.58));result.alpha_composite(art,(round(center[0]-art.width/2),round(center[1]-art.height/2)));source['disc']=ds
   else:
    art=fitted(crop,size);result.paste(art,(round(center[0]-art.width/2),round(center[1]-art.height/2)))
   buf=io.BytesIO();result.save(buf,format='PNG');data=buf.getvalue();target=ROOT/path;meta=Path(str(target)+'.meta');assert meta.read_bytes()==before.read(path+'.meta')
   if args.write:assert target.read_bytes()in[old,data],'Concurrent icon edit: '+path;target.write_bytes(data)
   else:assert target.read_bytes()==data
   pixelChanges.append(dict(path=path,semantic=semantic,beforeSHA256=sha(old),afterSHA256=sha(data),metaSHA256=sha(meta.read_bytes()),canvas=list(oldim.size),oldVisibleAlpha32Box=oldbox,source=source,status='installed generated semantic family',policy='Preserve existing canvas/key/meta/TMP glyph metrics; same purpose, all new art, no old paint'))
  original=before.read(setuppath).decode('utf-8-sig');text=original;template=(ROOT/'Client/Assets/KingsLeague/UI/Cards/KLCardCommon.png.meta').read_text(encoding='utf-8-sig');stateAssets={}
  for row in stateRows:
   off=row['node'].endswith('icon1');semantic=('sound_off'if off else'sound_on')if'/soundBtn/'in row['node']else'vibration';name='toggle-'+semantic+'-86x80';path=DEST/(name+'.png')
   if name not in stateAssets:
    crop,source=cropped(Path(registry[semantic]['savedFile']));im=Image.new('RGBA',(86,80));art=fitted(crop,(76,70));im.paste(art,((86-art.width)//2,(80-art.height)//2));buf=io.BytesIO();im.save(buf,format='PNG');data=buf.getvalue();meta=re.sub(r'^guid: \w+','guid: '+guid(path),template,flags=re.M);meta=re.sub(r'(spriteID:) \w+',r'\1 '+guid(path),meta)
    if args.write:path.write_bytes(data);Path(str(path)+'.meta').write_text(meta,encoding='utf-8')
    else:assert path.read_bytes()==data and Path(str(path)+'.meta').read_text()==meta
    assetRecords.append(dict(asset=path.relative_to(ROOT).as_posix(),guid=guid(path),sha256=sha(data),source=source,size=[86,80]));stateAssets[name]=True
   ident=row['componentID'];doc=re.search(r'(?m)^--- !u!114 &'+str(ident)+r'\r?\n.*?(?=^--- !u!|\Z)',text,re.S)[0];oldSprite=re.search(r'^  m_Sprite: (\{[^}]+\})',doc,re.M)[1];newSprite='{fileID: 21300000, guid: '+guid(path)+', type: 3}';oldColor=re.search(r'^  m_Color: (\{[^}]+\})',doc,re.M)[1];alpha=re.search(r'a: ([^}]+)',oldColor)[1];newColor='{r: 0.48, g: 0.52, b: 0.58, a: '+alpha+'}'if semantic=='vibration'and off else'{r: 1, g: 1, b: 1, a: '+alpha+'}';updated=doc.replace('  m_Sprite: '+oldSprite,'  m_Sprite: '+newSprite).replace('  m_Color: '+oldColor,'  m_Color: '+newColor);text=text.replace(doc,updated,1);images.append(dict(recordID=row['recordID'],consumer=setuppath,componentID=ident,node=row['node'],oldSpriteReference=oldSprite,newSpriteReference=newSprite,oldColor=oldColor,newColor=newColor,newAsset=path.relative_to(ROOT).as_posix(),status='installed actual sound/vibration state',codeEvidence='SetUpView.OnChangeBtn: icon1=!isActive, icon2=isActive; existing bg activation retained'))
  if args.write:assert(ROOT/setuppath).read_text(encoding='utf-8-sig')in[original.replace('\r\n','\n'),text.replace('\r\n','\n')];(ROOT/setuppath).write_bytes(text.encode('utf-8'))
  else:assert(ROOT/setuppath).read_text(encoding='utf-8-sig')==text.replace('\r\n','\n')
 result=dict(batch=9,pixelChanges=pixelChanges,images=images,assets=assetRecords,afterHashes={setuppath:sha((ROOT/setuppath).read_bytes())},TMP='img_icon_ad same52x39 texture; TMP spriteSheet/material GUID/metrics/_Master unchanged',deferred='Player avatar img_zjm_tx_01/11 are identity portraits, not barracks helmet: use actual new role pose family later',status='subset installed; full coverage remains active');dest=OUT/'batch9-icons-installed-manifest.json'
 if args.write:dest.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
 else:assert json.loads(dest.read_text())==result
 print(dict(pixelFiles=len(pixelChanges),stateImages=len(images),assets=len(assetRecords)))
if __name__=='__main__':main()
