"""Measured generated Round card bands; exact4 rarity refs and one contrast field."""
from pathlib import Path
import importlib.util,json,re,uuid,hashlib,zipfile,io
import numpy as np
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';DEST=ROOT/'Client/Assets/KingsLeague/UI/CharacterStyleV1';NS=uuid.UUID('11f34680-c2af-4b0c-85af-9020c1c8ce53')
def sha(b):return hashlib.sha256(b).hexdigest()
def guid(p):return uuid.uuid5(NS,p.relative_to(ROOT/'Client').as_posix()).hex
def main():
 spec=importlib.util.spec_from_file_location('p',ROOT/'production/scripts/kings-league-characterstyle-process.py');p=importlib.util.module_from_spec(spec);spec.loader.exec_module(p);assets={};provenance=[]
 for tier in ['common','rare','epic','legendary']:
  id='round-card-'+tier;im,source=p.clean(OUT/'raw'/(id+'.png'));a=np.array(im);line=a[:,im.width//3:im.width*2//3,:3].mean((1,2));down=[int(x+1)for x in np.where((line[:-1]>=180)&(line[1:]<180))[0]if im.height*.25<x<im.height*.6][0];up=[int(x+1)for x in np.where((line[:-1]<180)&(line[1:]>=180))[0]if down<x<im.height*.7][0];sy=[0,32,down,up,im.height-26,im.height];ty=[0,12,300,375,733,743];result=Image.new('RGBA',(322,743))
  for i in range(len(sy)-1):result.paste(im.crop((0,sy[i],im.width,sy[i+1])).resize((322,ty[i+1]-ty[i]),Image.Resampling.LANCZOS),(0,ty[i]))
  descAlpha=np.array(result)[391:696,35:284,3];assert descAlpha.min()>=250
  path=DEST/(id+'-322x743.png');assets[tier]=(path,result);provenance.append(dict(id=id+'-322x743',asset=path.relative_to(ROOT).as_posix(),source=source,sourceYBands=sy,destinationYBands=ty,titleRect=[51.0547,310.5,219.8906,50],DescRect=[35.0725,391.2,248.8541,304.6411],DescMinAlpha=int(descAlpha.min()),method='Measured generated portrait/title/ivory bands; preserve12px top10px bottom frame; exact native322x743, no repaint/recolor'))
 template=(ROOT/'Client/Assets/KingsLeague/UI/Cards/KLCardCommon.png.meta').read_text(encoding='utf-8-sig');ledger=json.loads((OUT/'master-coverage-ledger.json').read_text());rows=[r for r in ledger if r['kind']=='Image'and r.get('node','').startswith('RoundSkillOptionItem/Bg/Bg (')];path=rows[0]['consumer'];archive=OUT/'batch7-round-before.zip'
 if not archive.exists():
  with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED)as z:
   for f in [ROOT/path,Path(str(ROOT/path)+'.meta')]:z.write(f,f.relative_to(ROOT).as_posix())
 with zipfile.ZipFile(archive)as z:original=z.read(path).decode('utf-8-sig')
 text=original;changes=[]
 for row in rows:
  tier=['common','rare','epic','legendary'][int(re.search(r'\((\d)\)',row['node'])[1])-1];target,im=assets[tier];ident=row['componentID'];doc=re.search(r'(?m)^--- !u!114 &'+str(ident)+r'\r?\n.*?(?=^--- !u!|\Z)',text,re.S)[0];old=re.search(r'^  m_Sprite: (\{[^}]+\})',doc,re.M)[1];new='{fileID: 21300000, guid: '+guid(target)+', type: 3}';text=text.replace(doc,doc.replace('  m_Sprite: '+old,'  m_Sprite: '+new),1);changes.append(dict(recordID=row['recordID'],consumer=path,componentID=ident,node=row['node'],oldSpriteReference=old,newSpriteReference=new,newAsset=target.relative_to(ROOT).as_posix(),imageType=row['imageType'],rect=row['rect']))
 desc=next(r for r in ledger if r.get('node')=='RoundSkillOptionItem/Desc'and r['kind']=='TMP');doc=re.search(r'(?m)^--- !u!114 &'+str(desc['componentID'])+r'\r?\n.*?(?=^--- !u!|\Z)',text,re.S)[0];old=re.search(r'^  m_fontColor: (\{[^}]+\})',doc,re.M)[1];alpha=re.search(r'a: ([^}]+)',old)[1];new='{r: 0.13, g: 0.19, b: 0.24, a: '+alpha+'}';packed=re.search(r'm_fontColor32:\s*\r?\n(?:    serializedVersion: \d+\r?\n)?    rgba: (\d+)',doc);newpacked=(int(packed[1])&0xff000000)|33|(48<<8)|(61<<16);newdoc=doc.replace('  m_fontColor: '+old,'  m_fontColor: '+new).replace('    rgba: '+packed[1],'    rgba: '+str(newpacked));text=text.replace(doc,newdoc,1)
 assert(ROOT/path).read_text(encoding='utf-8-sig')in[original.replace('\r\n','\n'),text.replace('\r\n','\n')],'Concurrent Round edit'
 for tier,(target,im)in assets.items():
  buf=io.BytesIO();im.save(buf,format='PNG');data=buf.getvalue();meta=re.sub(r'^guid: \w+','guid: '+guid(target),template,flags=re.M);meta=re.sub(r'(spriteID:) \w+',r'\1 '+guid(target),meta);target.write_bytes(data);Path(str(target)+'.meta').write_text(meta,encoding='utf-8');record=next(x for x in provenance if x['id']=='round-card-'+tier+'-322x743');record.update(guid=guid(target),sha256=sha(data))
 (ROOT/path).write_bytes(text.encode('utf-8'));result=dict(batch=7,images=changes,assets=provenance,textChanges=[dict(consumer=path,componentID=desc['componentID'],fields=[dict(field='m_fontColor',old=old,new=new),dict(field='m_fontColor32',old=int(packed[1]),new=newpacked)],policy='Only Desc typography color: dark slate on new ivory; alpha/value/rich text/font metrics unchanged')],afterHashes={path:sha((ROOT/path).read_bytes())},status='4rarity generated Round cards installed; full UI goal active');(OUT/'batch7-round-installed-manifest.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
 sheet=Image.new('RGB',(1400,820),(68,72,76));font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',22);small=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',15)
 for i,(tier,(_,im))in enumerate(assets.items()):
  proxy=im.copy();c=Image.open(OUT/'reference/warrior-transparent.png').convert('RGBA');c=c.crop(c.getbbox());c.thumbnail((210,210));proxy.alpha_composite(c,(round(161-c.width/2),round(117.5-c.height/2)));d=ImageDraw.Draw(proxy);d.text((161,335.5),'召唤剑士',font=font,fill='#fff7e5',anchor='mm')
  wrapped=[]
  for sentence in ['召唤一组剑士加入战斗。','对刺客类敌人造成额外伤害。','人数、等级与技能说明保持原值。']:
   line=''
   for char in sentence:
    if d.textlength(line+char,font=font)>248:wrapped.append(line);line=char
    else:line+=char
   if line:wrapped.append(line)
  for j,s in enumerate(wrapped):d.text((35,400+j*34),s,font=font,fill='#21303d')
  sheet.paste(proxy,(i*350+12,45),proxy);ImageDraw.Draw(sheet).text((i*350+12,10),tier,font=small,fill='white')
 sheet.save(OUT/'ROUND_ALL_RARITIES_NATIVE_QA.jpg',quality=96);print('Round4 installed; Desc alpha>=250')
if __name__=='__main__':main()
