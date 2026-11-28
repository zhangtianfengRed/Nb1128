"""Install root-reviewed transparent settlement effects; keep complete multipart rain/alpha/pivot."""
from pathlib import Path
import json,zipfile,hashlib,argparse
from PIL import Image
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 ap=argparse.ArgumentParser();ap.add_argument('--write',action='store_true');args=ap.parse_args();records=json.loads((OUT/'generated-effects.json').read_text());backup=OUT/'batch21-effects-before.zip';assert len(records)==3
 if not backup.exists():
  assert args.write
  with zipfile.ZipFile(backup,'w',zipfile.ZIP_DEFLATED)as z:
   for r in records:
    p=Path(r['oldSource'])
    for q in[p,Path(str(p)+'.meta')]:z.write(q,q.relative_to(ROOT).as_posix())
 changes=[]
 with zipfile.ZipFile(backup)as z:
  for r in records:
   target=Path(r['oldSource']);source=Path(r['nativeFile']);rel=target.relative_to(ROOT).as_posix();data=source.read_bytes();before=z.read(rel);assert sha(data)==r['nativeSha256'];im=Image.open(source);assert list(im.size)==r['nativeSize']
   if args.write:assert target.read_bytes()==before,rel;target.write_bytes(data)
   else:assert target.read_bytes()==data
   assert Path(str(target)+'.meta').read_bytes()==z.read(rel+'.meta');changes.append(dict(path=rel,beforeSHA256=sha(before),afterSHA256=sha(data),metadataSHA256=sha(z.read(rel+'.meta')),source=source.relative_to(ROOT).as_posix(),sourceSHA256=sha(data),provenance=r,alphaRange=list(im.getchannel('A').getextrema()),method='Copy exact root-approved native adaptation, no opacity/tint/shape change. All multipart cloud/rain preserved. Victory rays retain full canvas center and fading alpha for unchanged rotation animation. Original key/GUID/meta/pivot/animation/component unchanged.'))
 result=dict(batch=21,pixelChanges=changes,status='Installed3 reviewed effects; actual-role settlement figures and text continue separately')
 if args.write:
  (OUT/'batch21-effects-installed-manifest.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
  with zipfile.ZipFile(OUT/'batch21-effects-after.zip','w',zipfile.ZIP_DEFLATED)as z:
   for r in records:z.write(Path(r['oldSource']),Path(r['oldSource']).relative_to(ROOT).as_posix())
 else:assert json.loads((OUT/'batch21-effects-installed-manifest.json').read_text())==result
 print({'effects':len(changes),'metadataUnchanged':True})
if __name__=='__main__':main()
