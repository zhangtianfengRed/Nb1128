"""Fixed360px/unit source weapon before/after; reports only."""
from pathlib import Path
import importlib.util,zipfile,re
from PIL import Image,ImageDraw
S=importlib.util.spec_from_file_location('preview',Path(__file__).with_name('badnorth-curated-preview.py'));P=importlib.util.module_from_spec(S);S.loader.exec_module(P)
O=P.w.ROOT/'production/reports/badnorth-native-mage-20261016';extract=O/'weapon-qa-before';extract.mkdir(exist_ok=True)
names=['Curated_1006_Mage','Curated_1011_Athena','Curated_1012_GuanYu'];images=[]
with zipfile.ZipFile(O/'short-weapons-before.zip')as z:
 for row in range(2):
  for name in names:
   pf=P.A/'GeneratedHeroes'/name/(name+'_Animated.prefab')
   if row==0 and name!='Curated_1006_Mage':
    key=pf.relative_to(P.w.ROOT).as_posix();copy=extract/pf.name;copy.write_bytes(z.read(key));pf=copy
   label=('REFERENCE Native Mage'if name=='Curated_1006_Mage'else('BEFORE 'if row==0 else'AFTER ')+name)
   image=P.render(pf,label);d=ImageDraw.Draw(image);d.line((20,image.height-22,200,image.height-22),fill='white',width=2)
   for x in range(20,201,36):d.line((x,image.height-27,x,image.height-17),fill='white')
   d.text((20,image.height-43),'0.5 units = 180px / fixed camera',fill='white');images.append(image)
w,h=images[0].size;sheet=Image.new('RGB',(w*3,h*2))
for n,im in enumerate(images):sheet.paste(im,(n%3*w,n//3*h))
sheet.save(O/'short-weapons-before-after-fixed-scale.png');print('Rendered same camera360px/unit six-panel weapon comparison')
