"""Eleven fixed real-role profile portraits plus generated admission-voucher glyph at old keys."""
from pathlib import Path
import json,zipfile,hashlib,argparse,io
import numpy as np
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';COM=ROOT/'Client/Assets/AddressablesContent/GUI/Icon/Com';ROLES=[1001,1002,1005,1006,1008,1009,1011,1012,1013,1014,1015]
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--write',action='store_true');args=ap.parse_args();poses={r['roleType']:r for r in json.loads((OUT/'role-icon-production-outputs.json').read_text())};plans=[(COM/('img_zjm_tx_'+str(i+1).zfill(2)+'.png'),role)for i,role in enumerate(ROLES)]+[(COM/'img_icon_gyj.png','ticket')];backup=OUT/'batch24-profile-ticket-before.zip'
 if not backup.exists():
  assert args.write
  with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
   for p,_ in plans:
    for q in[p,Path(str(p)+'.meta')]:z.write(q,q.relative_to(ROOT).as_posix())
 changes=[];sheet=Image.new('RGB',(1050,3*215),(52,58,64));d=ImageDraw.Draw(sheet);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',16)
 with zipfile.ZipFile(backup)as z:
  for i,(p,role)in enumerate(plans):
   rel=p.relative_to(ROOT).as_posix();before=z.read(rel);size=Image.open(io.BytesIO(before)).size
   if role=='ticket':
    source=OUT/'raw-icons-batch3/ticket.png';raw=Image.open(source).convert('RGBA');a=np.asarray(raw)[:,:,3];box=Image.fromarray((a>=32).astype('uint8')*255).getbbox();im=raw.crop(box);im.thumbnail((round(size[0]*.9),round(size[1]*.9)),Image.Resampling.LANCZOS);out=Image.new('RGBA',size);out.alpha_composite(im,((size[0]-im.width)//2,(size[1]-im.height)//2));provenance=dict(source=source.relative_to(ROOT).as_posix(),sourceSHA256=sha(source.read_bytes()),alpha32Crop=list(box),method='New generated ticket exact semantic item4 admission voucher; no old ad logo/paint, preserve canvas/key/meta')
   else:
    info=poses[role];source=ROOT/info['output'];out=Image.open(source).convert('RGBA').resize(size,Image.Resampling.LANCZOS);provenance=dict(roleType=role,sourceFrame=source.relative_to(ROOT).as_posix(),sourceFrameSHA256=sha(source.read_bytes()),realRolePoseAndFrame=info,method='Fixed distinct real current role/skin portrait composed from newly generated UI frame, adapted to same legacy avatar canvas; random nickname config and selection logic unchanged')
   b=io.BytesIO();out.save(b,format='PNG');data=b.getvalue()
   if args.write:assert p.read_bytes()==before,rel;p.write_bytes(data)
   else:assert p.read_bytes()==data
   assert Path(str(p)+'.meta').read_bytes()==z.read(rel+'.meta');changes.append(dict(path=rel,dynamicKey='GUI/Icon/Com/'+p.stem,beforeSHA256=sha(before),afterSHA256=sha(data),metadataSHA256=sha(z.read(rel+'.meta')),canvas=list(size),provenance=provenance));thumb=out.copy();thumb.thumbnail((163,163));x=(i%6)*175;y=(i//6)*215;sheet.paste(thumb,(x+5,y+30),thumb);d.text((x+5,y+5),p.stem,font=font,fill='white')
 result=dict(batch=24,pixelChanges=changes,status='Installed11 actual player/random AI profiles and real item4 voucher; no config or runtime source change')
 if args.write:
  (OUT/'batch24-profile-ticket-installed-manifest.json').write_text(json.dumps(result,indent=2),encoding='utf-8');sheet.save(OUT/'PROFILE_TICKET_NATIVE_QA.jpg',quality=95)
  with zipfile.ZipFile(OUT/'batch24-profile-ticket-after.zip','w',zipfile.ZIP_DEFLATED)as z:
   for p,_ in plans:z.write(p,p.relative_to(ROOT).as_posix())
 else:assert json.loads((OUT/'batch24-profile-ticket-installed-manifest.json').read_text())==result
 print({'profilePortraits':11,'ticket':1,'metadataUnchanged':True})
if __name__=='__main__':main()
