"""Generated empty card geometric band adaptation + offline exact rect QA only."""
from pathlib import Path
import importlib.util,json,hashlib
import numpy as np
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
def process_card(id):
 spec=importlib.util.spec_from_file_location('p',ROOT/'production/scripts/kings-league-characterstyle-process.py');p=importlib.util.module_from_spec(spec);spec.loader.exec_module(p)
 im,source=p.clean(OUT/'raw'/(id+'.png'));a=np.array(im);line=a[:,im.width//3:im.width*2//3,:3].mean((1,2));header=[int(x+1)for x in np.where((line[:-1]<180)&(line[1:]>=180))[0]if x>im.height*.1 and x<im.height*.4][0];bottom=[int(x+1)for x in np.where((line[:-1]<228)&(line[1:]>=228))[0]if x>im.height*.6 and x<im.height*.9][0]
 sy=[0,32,header,bottom,im.height-26,im.height];ty=[0,10,101,335,406,414];result=Image.new('RGBA',(272,414))
 for i in range(len(sy)-1):result.paste(im.crop((0,sy[i],im.width,sy[i+1])).resize((272,ty[i+1]-ty[i]),Image.Resampling.LANCZOS),(0,ty[i]))
 output=OUT/'processed'/(id+'-272x414.png');result.save(output);info=dict(id=id+'-272x414',**source,sourceColorLineHeaderEnd=header,sourceColorLinePortraitEnd=bottom,sourceYBands=sy,destinationYBands=ty,output=output.relative_to(ROOT).as_posix(),outputSize=[272,414],outputSHA256=hashlib.sha256(output.read_bytes()).hexdigest(),method='Original generated color bands only; measured header and portrait line breaks, preserve10px top/8px bottom frame bands, vertical center-band resize; no repaint/recolor',titleRect=[31.8,44.8,200,50],headerEnd=101,portraitSafe=[31,100,210,235],progressRect=[74.3,336.5,183.6917,38],status='nativefit QA pending; not installed')
 proxy=result.copy();d=ImageDraw.Draw(proxy);font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',23);small=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',15);d.text((131.8,69.8),'剑士',font=font,fill='#fff7e5',anchor='mm')
 ledger=json.loads((OUT/'master-coverage-ledger.json').read_text());rects=json.loads((OUT/'card-content-rects.json').read_text())['MainSoliderItemUI.prefab']['rects'];rectmap={r['node']:r['rectTopOrigin']for r in rects}
 # Offline composition uses the actual existing prefab progress/badge only as layout context.
 # These pixels are never included in the produced empty background asset.
 for node in ['MainSoliderItemUI/Slider/FillArea','MainSoliderItemUI/Slider/FillArea/Fill','MainSoliderItemUI/Slider/LvBox']:
  row=next((r for r in ledger if r.get('node')==node and r['kind']=='Image'),None)
  if row and row.get('existingAsset'):
   x,y,w,h=rectmap[node];art=Image.open(ROOT/row['existingAsset']).convert('RGBA').resize((round(w),round(h)),Image.Resampling.LANCZOS);proxy.alpha_composite(art,(round(x),round(y)))
 d=ImageDraw.Draw(proxy);d.text((166,355),'3 / 6',font=small,fill='#fff7e5',anchor='mm');d.text((39.8,355.5),'3',font=small,fill='#fff7e5',anchor='mm')
 character=OUT/'reference/warrior-transparent.png'
 if character.exists():
  c=Image.open(character).convert('RGBA');c=c.crop(c.getbbox());c.thumbnail((194,218));proxy.alpha_composite(c,(round(136-c.width/2),335-c.height))
 else:d.rectangle((31,100,241,335),outline='#b8c1c9',width=1);d.text((136,220),'角色安全区域',font=small,fill='#304351',anchor='mm')
 name='MAIN_NORMAL_NATIVE_QA'if id=='main-card-normal'else'MAIN_HERO_NATIVE_QA';proxy.save(OUT/(name+'.png'));sheet=Image.new('RGB',(900,530),(68,72,76));sheet.paste(result,(20,50),result);sheet.paste(proxy,(320,50),proxy);dd=ImageDraw.Draw(sheet);dd.text((20,15),'Native272x414 / exact UI overlay proxy',font=small,fill='white');dd.text((20,480),'Title ends94.8; header ends101; progress begins336.5',font=small,fill='white');sheet.save(OUT/(name+'.jpg'),quality=96);print(id,'bands',sy,ty);return info
def main():
 records=[process_card(id)for id in ['main-card-normal','main-card-hero']if(OUT/'raw'/(id+'.png')).exists()]
 (OUT/'card-process-outputs.json').write_text(json.dumps(records,ensure_ascii=False,indent=2),encoding='utf-8')
if __name__=='__main__':main()
