"""New eleven family paintings plus explicit grade typography; preserve88 existing sprite keys."""
from pathlib import Path
import json,zipfile,hashlib,argparse,io
import numpy as np
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';GEMS=ROOT/'Client/Assets/AddressablesContent/GUI/Icon/Gems'
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 p=argparse.ArgumentParser();p.add_argument('--write',action='store_true');args=p.parse_args();families=json.loads((OUT/'generated-gems.json').read_text());assert len(families)==11;paths=[GEMS/(r['family']+str(i)+'.png')for r in families for i in range(1,9)];assert all(p.exists()for p in paths)
 backup=OUT/'batch15-gems-before.zip'
 if not backup.exists():
  assert args.write
  with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
   for p in paths:
    for q in[p,Path(str(p)+'.meta')]:z.write(q,q.relative_to(ROOT).as_posix())
 changes=[];sheet=Image.new('RGB',(1100,11*115),(51,58,65));d=ImageDraw.Draw(sheet);label=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',18)
 with zipfile.ZipFile(backup)as z:
  for row,r in enumerate(families):
   source=Path(r['savedFile']);raw=Image.open(source).convert('RGBA');a=np.asarray(raw)[:,:,3];box=Image.fromarray((a>=32).astype('uint8')*255).getbbox();crop=raw.crop(box);d.text((0,row*115+42),r['family'],font=label,fill='white')
   for grade in range(1,9):
    target=GEMS/(r['family']+str(grade)+'.png');rel=target.relative_to(ROOT).as_posix();before=z.read(rel);size=Image.open(io.BytesIO(before)).size;w,h=size;out=Image.new('RGBA',size);gem=crop.copy();gem.thumbnail((round(w*.84),round(h*.82)),Image.Resampling.LANCZOS);xy=(round(w*.06)+(round(w*.84)-gem.width)//2,round(h*.03)+(round(h*.82)-gem.height)//2);out.alpha_composite(gem,xy)
    draw=ImageDraw.Draw(out);font=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',max(12,round(h*.28)));anchor=(round(w*.94),round(h*.96));draw.text(anchor,str(grade),font=font,anchor='rs',fill=(255,248,228,255),stroke_width=max(1,round(h*.022)),stroke_fill=(27,38,50,255));buf=io.BytesIO();out.save(buf,format='PNG');data=buf.getvalue()
    if args.write:assert target.read_bytes()==before,rel;target.write_bytes(data)
    else:assert target.read_bytes()==data,rel
    assert Path(str(target)+'.meta').read_bytes()==z.read(rel+'.meta');changes.append(dict(path=rel,dynamicKey='GUI/Icon/Gems/'+r['family']+str(grade),family=r['family'],semantic=r['semantic'],grade=grade,configured=grade<=7,beforeSHA256=sha(before),afterSHA256=sha(data),metadataSHA256=sha(z.read(rel+'.meta')),source=source.relative_to(ROOT).as_posix(),sourceSHA256=sha(source.read_bytes()),sourceAlpha32Crop=list(box),canvas=list(size),gemFitSize=list(gem.size),gemDestination=list(xy),gradeFont='C:/Windows/Fonts/arialbd.ttf',gradeFontSize=max(12,round(h*.28)),method='New generated family painting alpha32 bbox proportional fit, no island deletion/recolor; fresh deterministic grade numeral at lower right. Intentionally replaces old grade silhouette coding with family color+explicit number. All old key/meta/canvas unchanged.'))
    thumb=out.copy();thumb.thumbnail((88,88));sheet.paste(thumb,(50+(grade-1)*125,row*115+5),thumb)
 result=dict(batch=15,pixelChanges=changes,configuredItems=77,physicalKeys=88,status='Installed11 families x8keys; configured11x7items preserved; full coverage active')
 if args.write:
  (OUT/'batch15-gems-installed-manifest.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8');sheet.save(OUT/'GEMS_GRADE_NATIVE_QA.jpg',quality=96)
  with zipfile.ZipFile(OUT/'batch15-gems-after.zip','w',zipfile.ZIP_DEFLATED)as z:
   for p in paths:z.write(p,p.relative_to(ROOT).as_posix())
 else:assert json.loads((OUT/'batch15-gems-installed-manifest.json').read_text())==result
 print({'physicalKeys':len(changes),'configured':77,'metadataUnchanged':True})
if __name__=='__main__':main()
