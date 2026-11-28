"""Read-only map native adaptation + real-pose proportional battle-layout QA, no Unity."""
from pathlib import Path
import json,hashlib
import numpy as np
from PIL import Image,ImageOps
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
def main():
 source=OUT/'raw-grounds/emerald_forest.png';im=Image.open(source).convert('RGB');native=im.resize((1404,3295),Image.Resampling.LANCZOS);target=OUT/'processed/ground-emerald-forest-1404x3295.jpg';native.save(target,quality=96,subsampling=0);proxy=native.convert('RGBA');posefile=OUT/'raw-role-ui/1001.png';pose=Image.open(posefile).convert('RGBA');a=np.array(pose)[:,:,3];ys,xs=np.where(a>=32);bounds=[int(xs.min()),int(ys.min()),int(xs.max()+1),int(ys.max()+1)];pose=pose.crop(bounds)
 worldW=14.040001*.5;worldH=31.152678*.5;heightWorld=2.5*.49*.5;pixelH=round(heightWorld/worldH*3295);pose=pose.resize((round(pose.width*pixelH/pose.height),pixelH),Image.Resampling.LANCZOS);placements=[]
 for camp,cy,rows in [('B',2.1,[1,2]),('A',-1.6,[1,2])]:
  for y in rows:
   for x in range(6):
    wx=x*.78-1.95;wy=y*.78-1.17+cy;px=(wx/worldW+.5)*1404;py=(.5-wy/worldH)*3295;art=ImageOps.mirror(pose)if camp=='B'else pose;proxy.alpha_composite(art,(round(px-art.width/2),round(py-art.height)));placements.append(dict(camp=camp,cell=[x,y],worldFoot=[wx,wy],nativeFoot=[px,py],source='raw-role-ui/1001.png',visiblePoseHeight=pixelH))
 proxy.save(OUT/'GROUND_EMERALD_NATIVE_LAYOUT_QA.png');preview=proxy.copy();preview.thumbnail((700,1645));preview.convert('RGB').save(OUT/'GROUND_EMERALD_LAYOUT_QA.jpg',quality=96)
 info=dict(raw=source.relative_to(ROOT).as_posix(),rawSHA256=hashlib.sha256(source.read_bytes()).hexdigest(),rawSize=list(im.size),output=target.relative_to(ROOT).as_posix(),outputSize=[1404,3295],outputSHA256=hashlib.sha256(target.read_bytes()).hexdigest(),method='Full opaque portrait uniform-near-aspect whole resize; no tile/repaint/UI/characters baked into production map',proxy=dict(sourcePose=posefile.relative_to(ROOT).as_posix(),sourcePoseSHA256=hashlib.sha256(posefile.read_bytes()).hexdigest(),sourceAlpha32Bounds=bounds,formula='normalizedHeight2.5 * battleVisual.49 * existing BlueSword root.5 =.6125 world height; original ground serialized size*.5 -> relative pixels',physicalHeight=heightWorld,pixelHeight=pixelH,groundWorldReference=[worldW,worldH],placements=placements,boundary='Offline representative unit cells from actual6x4/size.58/spacing.2, campy-1.6/+2.1. No live formation, animation/camera/shadow simulation; imported Sprite.bounds remains editor validation gate'),status='native QA pending; not imported')
 (OUT/'ground-emerald-native-process.json').write_text(json.dumps(info,ensure_ascii=False,indent=2),encoding='utf-8');print('ground native ready; representative role pixelheight',pixelH)
if __name__=='__main__':main()
