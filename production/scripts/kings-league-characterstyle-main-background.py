"""Whole generated main-menu background into original exact canvas/key; no prefab edits."""
from pathlib import Path
import json,zipfile,hashlib,argparse,io
from PIL import Image
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--write',action='store_true');args=ap.parse_args();target=ROOT/'Client/Assets/RawAssets/MainUI/img_zjm_bg.jpg';source=OUT/'raw/main-background.png';backup=OUT/'batch20-main-background-before.zip';rel=target.relative_to(ROOT).as_posix()
 if not backup.exists():
  assert args.write
  with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
   for p in[target,Path(str(target)+'.meta')]:z.write(p,p.relative_to(ROOT).as_posix())
 with zipfile.ZipFile(backup)as z:
  before=z.read(rel);assert Image.open(io.BytesIO(before)).size==(1080,2419);im=Image.open(source).convert('RGBA');assert im.getchannel('A').getextrema()==(255,255);out=im.convert('RGB').resize((1080,2419),Image.Resampling.LANCZOS);b=io.BytesIO();out.save(b,format='JPEG',quality=96,subsampling=0);data=b.getvalue()
  if args.write:assert target.read_bytes()==before;target.write_bytes(data)
  else:assert target.read_bytes()==data
  assert Path(str(target)+'.meta').read_bytes()==z.read(rel+'.meta');row=dict(path=rel,beforeSHA256=sha(before),afterSHA256=sha(data),metadataSHA256=sha(z.read(rel+'.meta')),source=source.relative_to(ROOT).as_posix(),sourceSHA256=sha(source.read_bytes()),sourceSize=list(im.size),outputSize=[1080,2419],method='Entire approved generated scene adapted full bleed to original1080x2419. No crop/tiling/UI/characters/oldsource; original GUID/meta/consumer RectTransform unchanged.')
 result=dict(batch=20,pixelChanges=[row],status='Installed unique MainLevelUI background; full UI coverage active')
 if args.write:
  (OUT/'batch20-main-background-installed-manifest.json').write_text(json.dumps(result,indent=2),encoding='utf-8');out.thumbnail((540,1210));out.save(OUT/'MAIN_BACKGROUND_NATIVE_QA.jpg',quality=95)
  with zipfile.ZipFile(OUT/'batch20-main-background-after.zip','w',zipfile.ZIP_DEFLATED)as z:z.write(target,rel)
 else:assert json.loads((OUT/'batch20-main-background-installed-manifest.json').read_text())==result
 print({'background':1,'canvas':[1080,2419],'metadataUnchanged':True})
if __name__=='__main__':main()
