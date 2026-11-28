"""Approved icon geometry adaptation into existing UI-only texture/key canvases."""
from pathlib import Path
import json,hashlib,io,zipfile,argparse
import numpy as np
from PIL import Image
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--write',action='store_true');args=ap.parse_args();raw={r['semantic']:r for r in json.loads((OUT/'generated-icons.json').read_text())};ledger=json.loads((OUT/'master-coverage-ledger.json').read_text());plan={}
 coins=json.loads((ROOT/'production/reports/kings-league-ui-unify-20261021/currency-implementation.json').read_text())['files']
 for r in coins:plan[r['path']]='coin'
 for r in ledger:
  asset=r.get('existingAsset','');name=Path(asset).stem
  if name in ['img_bs_suo','img_yx_suo','img_zjm_suo']:plan[asset]='lock'
  if name in ['up','Slider_Level02_Icon_Up_Green']:plan[asset]='upgrade'
 archive=OUT/'batch3-icons-before.zip'
 if not archive.exists():
  assert args.write
  with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED)as z:
   for path in plan:
    for p in [ROOT/path,Path(str(ROOT/path)+'.meta')]:z.write(p,p.relative_to(ROOT).as_posix())
 records=[]
 with zipfile.ZipFile(archive)as z:
  for path,semantic in sorted(plan.items()):
   target=ROOT/path;before=z.read(path);old=Image.open(io.BytesIO(before));source=Path(raw[semantic]['savedFile']);data=source.read_bytes();assert sha(data)==raw[semantic]['sha256'];im=Image.open(source).convert('RGBA');a=np.array(im)[:,:,3];ys,xs=np.where(a>=32);box=[int(xs.min()),int(ys.min()),int(xs.max()+1),int(ys.max()+1)];crop=im.crop(box);scale=min(old.width/crop.width,old.height/crop.height);size=(round(crop.width*scale),round(crop.height*scale));piece=crop.resize(size,Image.Resampling.LANCZOS);result=Image.new('RGBA',old.size);offset=((old.width-size[0])//2,(old.height-size[1])//2);result.paste(piece,offset);buf=io.BytesIO();result.save(buf,format='PNG');output=buf.getvalue();meta=Path(str(target)+'.meta');assert meta.read_bytes()==z.read(path+'.meta')
   if args.write:assert target.read_bytes()==before,'Concurrent icon edit: '+path;target.write_bytes(output)
   else:assert target.read_bytes()==output,path
   records.append(dict(path=path,semantic=semantic,beforeSHA256=sha(before),afterSHA256=sha(output),metaSHA256=sha(meta.read_bytes()),canvasSize=list(old.size),source=source.relative_to(ROOT).as_posix(),sourceSHA256=sha(data),cropAlphaThreshold=32,cropRect=box,uniformScale=scale,fitSize=list(size),offset=list(offset),method='Retain all parts inside inspected full-object alpha32 bounds; no connected-component cleanup/repaint/recolor; proportional resize into exact existing canvas; original key/GUID/fileID/meta preserved',consumers=[r['recordID']for r in ledger if r.get('existingAsset')==path or path in r.get('assets',[])],status='installed generated icon; full coverage active'))
 result=dict(batch=3,pixelChanges=records,prefabChanges=[],codeChanges=[],TMP='Gold.asset, _Master.asset and metadata unchanged; same Gold texture dimensions/key/glyph rect',status='subset only; settings/bakedlabel/close/back/pause/disc and speed numeric states pending semantic composition')
 dest=OUT/'batch3-icons-installed-manifest.json'
 if args.write:dest.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
 else:assert json.loads(dest.read_text())==result
 print('installed icons',len(records))
if __name__=='__main__':main()
