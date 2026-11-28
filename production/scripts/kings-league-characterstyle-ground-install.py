"""Install independently generated full-portrait maps at original keys/canvas, no scene changes."""
from pathlib import Path
import json,hashlib,zipfile,argparse,io
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 p=argparse.ArgumentParser();p.add_argument('--write',action='store_true');p.add_argument('--batch',type=int,default=11);args=p.parse_args();raws=sorted((OUT/'raw-grounds').glob('*.png'));plans=[]
 for raw in raws:
  target=ROOT/('Client/Assets/Resources1/GUI/Fight/Img/background.jpg'if raw.stem=='fallback_arena'else'Client/Assets/AddressablesContent/GUI/Icon/Maps/battle_map_'+raw.stem+'.jpg')
  if target.exists():plans.append((raw,target))
 backup=OUT/('batch'+str(args.batch)+'-grounds-before.zip')
 if backup.exists():
  with zipfile.ZipFile(backup)as z:names=set(z.namelist())
  plans=[(r,t)for r,t in plans if t.relative_to(ROOT).as_posix()in names]
 elif args.batch!=11:
  done={r['asset']for f in OUT.glob('batch*-grounds-installed-manifest.json')for r in json.loads(f.read_text())['pixelAssets']};plans=[(r,t)for r,t in plans if t.relative_to(ROOT).as_posix()not in done]
 if not backup.exists():
  assert args.write
  with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
   for _,t in plans:
    for q in[t,Path(str(t)+'.meta')]:z.write(q,q.relative_to(ROOT).as_posix())
 records=[];contact=Image.new('RGB',(1000,((len(plans)+4)//5)*540),(44,48,54));d=ImageDraw.Draw(contact);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',16)
 with zipfile.ZipFile(backup)as z:
  for i,(raw,t)in enumerate(plans):
   rel=t.relative_to(ROOT).as_posix();old=z.read(rel);size=(1404,3115)if raw.stem=='fallback_arena'else(1404,3295);assert Image.open(io.BytesIO(old)).size==size
   im=Image.open(raw).convert('RGBA');assert im.getchannel('A').getextrema()==(255,255),'Ground must be opaque, no generated UI overlays'
   result=im.convert('RGB').resize(size,Image.Resampling.LANCZOS);b=io.BytesIO();result.save(b,format='JPEG',quality=96,subsampling=0);data=b.getvalue()
   if args.write:
    assert t.read_bytes()==old,'Concurrent ground edit: '+rel
    t.write_bytes(data)
   else:assert t.read_bytes()==data,rel
   assert Path(str(t)+'.meta').read_bytes()==z.read(rel+'.meta')
   records.append(dict(asset=rel,source=raw.relative_to(ROOT).as_posix(),sourceSHA256=sha(raw.read_bytes()),oldSHA256=sha(old),newSHA256=sha(data),metadataSHA256=sha(z.read(rel+'.meta')),sourceSize=list(im.size),outputSize=list(size),method='Opaque whole full-portrait generated image resampled to original canvas; no tiling/crop/repaint, no UI/characters baked in; original key/GUID/sprite metadata/scene/material/code unchanged'))
   thumb=result.copy();thumb.thumbnail((190,500));x=(i%5)*200;y=(i//5)*540;contact.paste(thumb,(x,y+30));d.text((x+2,y+5),raw.stem,font=font,fill='white')
 manifest=dict(batch=args.batch,pixelAssets=records,status='Installed exact available generated themes; full UI goal remains active')
 if args.write:
  (OUT/('batch'+str(args.batch)+'-grounds-installed-manifest.json')).write_text(json.dumps(manifest,indent=2),encoding='utf-8');contact.save(OUT/('GROUNDS_BATCH'+str(args.batch)+'_NATIVE_CONTACT.jpg'),quality=95)
  with zipfile.ZipFile(OUT/('batch'+str(args.batch)+'-grounds-after.zip'),'w',zipfile.ZIP_DEFLATED)as z:
   for _,t in plans:z.write(t,t.relative_to(ROOT).as_posix())
 else:
  previous=json.loads((OUT/('batch'+str(args.batch)+'-grounds-installed-manifest.json')).read_text());assert previous['pixelAssets']==records
 print({'maps':len(records),'metadataUnchanged':True})
if __name__=='__main__':main()
