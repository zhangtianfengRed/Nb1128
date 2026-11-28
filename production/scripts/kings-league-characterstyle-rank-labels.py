"""Fresh precise Chinese typography on generated title plate at existing rank sprite canvases."""
from pathlib import Path
import json,zipfile,hashlib,importlib.util,argparse,io
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';s=importlib.util.spec_from_file_location('process',ROOT/'production/scripts/kings-league-characterstyle-process.py');P=importlib.util.module_from_spec(s);s.loader.exec_module(P)
LABELS={'img_zjm_font_htde':'黑铁斥候','img_zjm_font_qtxe':'青铜新兵','img_zjm_font_byeb':'白银卫士','img_zjm_font_bjet':'黄金战士','img_zjm_font_bjez':'铂金骑士','img_zjm_font_zses':'钻石军师','img_zjm_font_fcbe':'翡翠游侠','img_zjm_font_dsew':'大师统帅','img_zjm_font_zsex':'宗师将军','img_zjm_font_wzxe':'王者校尉','img_zjm_font_zqwz':'最强王者','img_zjm_gqm':'天梯无双'}
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--write',action='store_true');args=ap.parse_args();plans=[(ROOT/('Client/Assets/RawAssets/MainUI/'+name+'.png'),text)for name,text in LABELS.items()];backup=OUT/'batch19-rank-labels-before.zip'
 if not backup.exists():
  assert args.write
  with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
   for p,_ in plans:
    for q in[p,Path(str(p)+'.meta')]:z.write(q,q.relative_to(ROOT).as_posix())
 source=OUT/'processed/title-plate-700x143.png';base=Image.open(source).convert('RGBA');rows=[];sheet=Image.new('RGB',(1200,4*170),(52,58,64));d=ImageDraw.Draw(sheet);fontlabel=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',16)
 with zipfile.ZipFile(backup)as z:
  for i,(p,text)in enumerate(plans):
   rel=p.relative_to(ROOT).as_posix();before=z.read(rel);size=Image.open(io.BytesIO(before)).size;w,h=size;scale=h/base.height;scaled=base.resize((round(base.width*scale),h),Image.Resampling.LANCZOS);bands=[min(round(h*.42),(w-1)//2),2,min(round(h*.42),(w-1)//2),2];out=P.sliced(scaled,size,bands);fsize=round(h*.66);font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',fsize)
   while font.getbbox(text)[2]>w*.85:fsize-=1;font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',fsize)
   draw=ImageDraw.Draw(out);draw.text((w/2,h*.5),text,font=font,anchor='mm',fill=(255,248,228,255),stroke_width=max(1,round(h*.012)),stroke_fill=(29,40,52,255));b=io.BytesIO();out.save(b,format='PNG');data=b.getvalue()
   if args.write:assert p.read_bytes()==before,rel;p.write_bytes(data)
   else:assert p.read_bytes()==data
   assert Path(str(p)+'.meta').read_bytes()==z.read(rel+'.meta');rows.append(dict(path=rel,beforeSHA256=hashlib.sha256(before).hexdigest(),afterSHA256=hashlib.sha256(data).hexdigest(),metadataSHA256=hashlib.sha256(z.read(rel+'.meta')).hexdigest(),source=source.relative_to(ROOT).as_posix(),sourceSHA256=P.sha(source),canvas=list(size),text=text,font='C:/Windows/Fonts/msyhbd.ttc',fontSize=fsize,method='New generated title plate middle9slice preserving native cap height, exact Chinese label freshly typeset; no old painted glyph pixels. Existing rank names/key/GUID/canvas/layout retained.'))
   thumb=out.copy();thumb.thumbnail((390,125));x=(i%3)*400;y=(i//3)*170;sheet.paste(thumb,(x,y+30),thumb);d.text((x,y+3),p.stem,font=fontlabel,fill='white')
 result=dict(batch=19,pixelChanges=rows,status='Installed12 proven config-selected rank labels, full UI coverage remains active')
 if args.write:
  (OUT/'batch19-rank-labels-installed-manifest.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8');sheet.save(OUT/'RANK_LABELS_NATIVE_QA.jpg',quality=96)
  with zipfile.ZipFile(OUT/'batch19-rank-labels-after.zip','w',zipfile.ZIP_DEFLATED)as z:
   for p,_ in plans:z.write(p,p.relative_to(ROOT).as_posix())
 else:assert json.loads((OUT/'batch19-rank-labels-installed-manifest.json').read_text())==result
 print({'rankLabels':len(rows),'metadataUnchanged':True})
if __name__=='__main__':main()
