"""Production adaptation: generated disc+glyph composition and exact Chinese typography."""
from pathlib import Path
import json,hashlib,io,zipfile,argparse
import numpy as np
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
def sha(b):return hashlib.sha256(b).hexdigest()
def crop(p):
 im=Image.open(p).convert('RGBA');a=np.array(im)[:,:,3];ys,xs=np.where(a>=32);box=[int(xs.min()),int(ys.min()),int(xs.max()+1),int(ys.max()+1)];return im.crop(box),dict(source=p.relative_to(ROOT).as_posix(),sourceSHA256=sha(p.read_bytes()),alpha32Crop=box,method='Whole-object crop; keep every component; no connected-part deletion/repaint/recolor')
def fit(im,size):
 scale=min(size[0]/im.width,size[1]/im.height);return im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.LANCZOS)
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--write',action='store_true');args=ap.parse_args();icons={r['semantic']:Path(r['savedFile'])for r in json.loads((OUT/'generated-icons.json').read_text())};disc,discsource=crop(OUT/'raw/hud-disc.png');plan={
 'Client/Assets/RawAssets/Battle/img_zd_btn_zt.png':'pause',
 'Client/Assets/RawAssets/Battle/img_zd_y.png':'speed-disc-only',
 'Client/Assets/RawAssets/Soldier/xiny_btn5.png':'back',
 'Client/Assets/RawAssets/MainSoliderInfoUI/img_tc_gb.png':'close',
 'Client/Assets/RawAssets/MainUI/icon_Setting.png':'settings-label',
 'Client/Assets/Resources/GUI/Icon/Com/FightCounter/img_btn_ch.png':'back'}
 archive=OUT/'batch5-hud-before.zip'
 if not archive.exists():
  assert args.write
  with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED)as z:
   for path in plan:
    for p in [ROOT/path,Path(str(ROOT/path)+'.meta')]:z.write(p,p.relative_to(ROOT).as_posix())
 records=[];contact=Image.new('RGB',(900,360),(68,72,76));draw=ImageDraw.Draw(contact);small=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',16)
 with zipfile.ZipFile(archive)as z:
  for i,(path,kind)in enumerate(plan.items()):
   old=z.read(path);size=Image.open(io.BytesIO(old)).size;result=Image.new('RGBA',size);parts=[]
   if kind=='settings-label':
    gear,source=crop(icons['settings']);art=fit(gear,(104,104));result.alpha_composite(art,((size[0]-art.width)//2,0));parts.append(source);font=ImageFont.truetype('C:/Windows/Fonts/msyhbd.ttc',26);d=ImageDraw.Draw(result);d.text((69,123),'设置',font=font,fill='#fff7e5',stroke_width=2,stroke_fill='#1d2834',anchor='mm');parts.append(dict(text='设置',font='C:/Windows/Fonts/msyhbd.ttc',fontSHA256=sha(Path('C:/Windows/Fonts/msyhbd.ttc').read_bytes()),fontSize=26,anchor='mm',center=[69,123],fill='#fff7e5',stroke='#1d2834',strokeWidth=2,policy='New deterministic typography; no old baked-word pixels'))
   else:
    art=fit(disc,size);result.alpha_composite(art,((size[0]-art.width)//2,(size[1]-art.height)//2));parts.append(discsource)
    if kind!='speed-disc-only':
     glyph,source=crop(icons[kind]);edge=min(size)*(.53 if kind=='pause'else .58);art=fit(glyph,(edge,edge));result.alpha_composite(art,((size[0]-art.width)//2,(size[1]-art.height)//2));parts.append(source)
   buf=io.BytesIO();result.save(buf,format='PNG');data=buf.getvalue();target=ROOT/path;meta=Path(str(target)+'.meta');assert meta.read_bytes()==z.read(path+'.meta')
   if args.write:assert target.read_bytes()==old,'Concurrent HUD edit: '+path;target.write_bytes(data)
   else:assert target.read_bytes()==data,path
   records.append(dict(path=path,semantic=kind,canvasSize=list(size),beforeSHA256=sha(old),afterSHA256=sha(data),metaSHA256=sha(meta.read_bytes()),parts=parts,presentation='Existing canvas/key/GUID/fileID/Image rect/state maintained',status='installed generated family composition'))
   x=i*150;contact.paste(result,(x+(150-size[0])//2,60),result);draw.text((x+5,210),kind,font=small,fill='white');draw.text((x+5,240),str(size),font=small,fill='white')
 result=dict(batch=5,pixelChanges=records,prefabChanges=[],codeChanges=[],speedTrace=dict(source='FightViewTop.cs:353-365',control='FightUI/top/speedBtn/Text TMP',values=['x1','x2'],action='Generated disc replaces only img_zd_y background; TMP digits/code untouched, speed arrows not substituted for numbers'),status='subset installed; full goal active')
 dest=OUT/'batch5-hud-installed-manifest.json'
 if args.write:dest.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
 else:assert json.loads(dest.read_text())==result
 contact.save(OUT/'HUD_NATIVE_COMPOSITION_QA.jpg',quality=96);print('hud compositions',len(records))
if __name__=='__main__':main()
