"""Compose exact current roster poses onto newly generated UI plate, no identity redrawing."""
from pathlib import Path
import importlib.util,json,hashlib
from PIL import Image,ImageDraw,ImageFont
import numpy as np
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
s=importlib.util.spec_from_file_location('process',ROOT/'production/scripts/kings-league-characterstyle-process.py');P=importlib.util.module_from_spec(s);s.loader.exec_module(P)
def main():
 roles=json.loads((OUT/'raw-role-ui-manifest.json').read_text())['roles'];rows=[]
 plate=Image.open(OUT/'processed/ivory-panel-1020x606-Simple.png').convert('RGBA');plate=plate.resize((337,200),Image.Resampling.LANCZOS);plate=P.sliced(plate,(163,163),[10,10,10,10])
 sheet=Image.new('RGB',(1050,((len(roles)+5)//6)*220),(56,62,68));d=ImageDraw.Draw(sheet);f=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',16)
 for i,role in enumerate(roles):
  source=Path(role['roleOutput']);im=Image.open(source).convert('RGBA');a=np.asarray(im)[:,:,3];box=Image.fromarray((a>=32).astype('uint8')*255).getbbox();crop=im.crop(box);crop.thumbnail((141,141),Image.Resampling.LANCZOS);out=plate.copy();out.alpha_composite(crop,((163-crop.width)//2,153-crop.height));path=OUT/'processed'/('role-icon-'+str(role['roleType'])+'-163x163.png');out.save(path)
  rows.append(dict(roleType=role['roleType'],roleName=role['roleName'],sourcePose=role,poseCrop=list(box),poseFitSize=list(crop.size),poseDestination=[(163-crop.width)//2,153-crop.height],newFrame='production/reports/kings-league-characterstyle-ui-20261021/processed/ivory-panel-1020x606-Simple.png',newFrameSHA256=P.sha(OUT/'processed/ivory-panel-1020x606-Simple.png'),output=path.relative_to(ROOT).as_posix(),outputSHA256=P.sha(path),method='Real current contract skin/idle pose, alpha32 visible crop, proportional fit atop newly generated ivory plate (uniform downscale then center9slice). No old UI art, no AI character redrawing.'))
  x=(i%6)*175;y=(i//6)*220;sheet.paste(out,(x+5,y+30),out);d.text((x+5,y+3),str(role['roleType'])+' '+role['roleName'],font=f,fill='white')
 (OUT/'role-icon-production-outputs.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2),encoding='utf-8');sheet.save(OUT/'ROLE_ICONS_NATIVE_QA.jpg',quality=96);print('roles',len(rows))
if __name__=='__main__':main()
