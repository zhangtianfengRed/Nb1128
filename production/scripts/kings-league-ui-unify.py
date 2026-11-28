"""Source-derived UI theme; changes only reviewed Sprite refs/RGB and UI-only art.
No Unity invocation. Run --write once, then without flags for read-only verification.
"""
from pathlib import Path
import argparse,hashlib,json,re,uuid,zipfile,io
from collections import Counter
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageOps
ROOT=Path(__file__).resolve().parents[2];A=ROOT/'Client/Assets';OUT=ROOT/'production/reports/kings-league-ui-unify-20261021';DEST=A/'KingsLeague/UI/Theme'
NS=uuid.UUID('11f34680-c2af-4b0c-85af-9020c1c8ce53')
SOURCE=json.loads((OUT/'source-catalog-all-candidates.json').read_text(encoding='utf-8'))
SOURCE += [r for r in json.loads((ROOT/'production/reports/kings-league-role-match-20261021/ui-candidates/all-ui-sprites.json').read_text(encoding='utf-8')) if r['bundle']=='general_4k.asset' and r['name'] in ['icon_lock','ui_training_icon_chest']]
USAGE=json.loads((OUT/'ui-sprite-usage.json').read_text(encoding='utf-8'))
PURPLE=(49,22,57);EDGE=(113,40,122);GOLD=(255,220,0);CYAN=(34,184,208)
def rel(p):return p.relative_to(ROOT).as_posix()
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def guid(p):return uuid.uuid5(NS,p.relative_to(ROOT/'Client').as_posix()).hex
def crop(bundle,name):
 r=next(x for x in SOURCE if x['bundle']==bundle+'.asset'and x['name']==name);p=Path(r['texture']);im=Image.open(p).convert('RGBA');x,y,w,h=[r[k]for k in ['x','y','width','height']];im=im.crop((x,y,x+w,y+h))
 return im,dict(bundle=r['bundle'],sprite=name,sourceTexture=str(p),sourceSHA256=sha(p),cropTopLeft=[x,y,w,h],rotation=0,alpha='Original straight alpha, no unpremultiply'),[r[k]for k in ['borderLeft','borderBottom','borderRight','borderTop']]
def tint(im,color):
 a=np.asarray(im).copy();a[:,:,:3]=np.rint(a[:,:,:3].astype(float)*np.array(color)/255).astype('uint8');a[a[:,:,3]==0,:3]=0;return Image.fromarray(a)
def slice_image(im,size,border):
 w,h=im.size;tw,th=size;l,b,r,t=map(int,border);dx=min(1,tw/max(1,l+r));dy=min(1,th/max(1,t+b));dl,dr=round(l*dx),round(r*dx);dt,db=round(t*dy),round(b*dy)
 sx=[0,l,w-r,w];sy=[0,t,h-b,h];tx=[0,dl,tw-dr,tw];ty=[0,dt,th-db,th];result=Image.new('RGBA',size)
 for ix in range(3):
  for iy in range(3):
   sw,sh=sx[ix+1]-sx[ix],sy[iy+1]-sy[iy];dw,dh=tx[ix+1]-tx[ix],ty[iy+1]-ty[iy]
   if min(sw,sh,dw,dh)<=0:continue
   piece=im.crop((sx[ix],sy[iy],sx[ix+1],sy[iy+1])).resize((dw,dh),Image.Resampling.LANCZOS);result.alpha_composite(piece,(tx[ix],ty[iy]))
 return result
def sources_pair(base,border,fill=PURPLE,edge=EDGE,bundle='general_4k'):
 bg,bgsrc,_=crop(bundle,base);fr,frsrc,bd=crop(bundle,border);result=Image.new('RGBA',fr.size);result.alpha_composite(tint(bg,fill),((fr.width-bg.width)//2,(fr.height-bg.height)//2));result.alpha_composite(tint(fr,edge));return result,[bgsrc,frsrc],bd
def prototypes():
 assets={}
 def add(name,im,sources,border,method):
  a=np.asarray(im).copy();a[a[:,:,3]==0,:3]=0;assets[name]=(Image.fromarray(a),dict(sources=sources,border=border,method=method))
 for name,edge in [('Panel',EDGE),('PanelCyan',CYAN),('PanelRose',(180,54,95))]:
  im,src,b=sources_pair('ui_popup_icloud_base','ui_popup_icloud_border',edge=edge);add(name,im,src,b,'Source base and border, original overlap; multiply RGB by KL palette, preserve alpha')
  small=im.resize((64,64),Image.Resampling.LANCZOS);sb=[round(x*64/im.width)for x in b]
  add(name+'Simple',slice_image(small,(1024,512),sb),src,sb,'Source base/border reduced to64px then nine-slice preadapted1024x512 for existing Simple background; restrained fixed corners without control type/layout changes')
 im,src,b=crop('general_4k','tooltips_bg');add('Tooltip',im,[src],b,'Original tooltip, no pixel color changes')
 for name,edge in [('ButtonGold',GOLD),('ButtonCyan',CYAN),('ButtonPurple',EDGE)]:
  im,src,b=sources_pair('ui_equip_btn_bg','ui_equip_btn_border',edge=edge);add(name+'Sliced',im,src,b,'Source button base/border composed with KL palette')
  add(name+'Simple',slice_image(im,(512,160),b),src,[60,60,60,60],'Source nine-slice pre-adapted to512x160 for existing Simple images')
 for name,edge in [('Plate',EDGE),('PlateGold',GOLD)]:
  im,src,b=sources_pair('ui_training_plate_bg','ui_training_plate_border',edge=edge);add(name,im,src,b,'Source horizontal plate base/border composed with KL palette')
 for name,bundle,sprite,flip in [('Close','general_4k','close_btn',False),('Cross','general_4k','ui_close_icon_btn',False),('Back','general_4k','back_btn_icon',True),('Forward','general_4k','arrow_btn',False),('Battle','upgrade_facility_4k','upgrade_category_title_icon_battle',False),('Recruit','lobby_4k','top_nav_recruitment_armor',False),('Upgrade','lobby_4k','top_nav_unit_upgrade_arrow',False),('Settings','lobby_4k','top_nav_setting',False),('SoundOn','lobby_4k','ui_setting_icon_sfx_on',False),('SoundOff','lobby_4k','ui_setting_icon_sfx_off',False),('Enabled','lobby_4k','ui_setting_icon_enabled',False),('Shop','general_4k','ui_training_icon_chest',False),('Lock','general_4k','icon_lock',False)]:
  im,src,b=crop(bundle,sprite)
  if flip:im=ImageOps.mirror(im)
  add(name,im,[src],b,'Original source icon'+('; horizontal reflection for leftward back semantics'if flip else ''))
 # Keep the baked Chinese settings word while replacing the old illustrated gear.
 old=A/'RawAssets/MainUI/icon_Setting.png';label=Image.open(old).convert('RGBA');gear=assets['Settings'][0];canvas=Image.new('RGBA',label.size);gear=gear.resize((104,104),Image.Resampling.LANCZOS);canvas.alpha_composite(gear,(17,0));canvas.alpha_composite(label.crop((0,109,138,138)),(0,109));add('SettingsLabel',canvas,assets['Settings'][1]['sources']+[dict(preservedTextSource=rel(old),sha256=sha(old),cropTopLeft=[0,109,138,29])],[0,0,0,0],'APK gear plus unchanged original baked 设置 word crop')
 return assets

NAMES={
 'img_com_btn_huang':'ButtonGold','img_sc_btn':'ButtonGold','img_tc_an':'ButtonGold','xiny_btn4':'ButtonGold','button_main_fight':'ButtonGold','Button01_s_Green':'ButtonGold',
 'img_com_btn_lan':'ButtonCyan','Button_SkillBtn_Blue':'ButtonCyan','Button01_s_Sky':'ButtonCyan','Button_Round02_Blue':'ButtonCyan',
 'img_tc_db':'Panel','xiny_bg19':'Panel','Popup01_Basic_Single':'Panel','img_com_dbtm':'Panel','img_tc_tmd01':'Panel','img_tc_tmd':'Panel','img_com_tipdi002':'Panel','img_gjgx_db':'Panel','img_bs_bg':'Panel','xiny_bg2':'Panel','img_tc_bslb':'Panel',
 'xiny_bg20':'Tooltip','img_tc_tmd02':'Tooltip','img_zjm_zyt':'Tooltip','img_bs_xldib':'Tooltip','img_bs_xldib1':'Tooltip',
 'img_sc_bt':'Plate','img_zjm_dl':'Plate','xiny_bg3':'Plate','img_zjm_icon_xz':'Plate','img_shtj_di':'Plate','img_bs_di':'Plate','img_zd_jnxz01':'PlateGold','Title_Ribbon01_Red':'PlateGold',
 'img_js_db':'Panel','img_shtj_di':'Panel','img_tc_gb':'Close','xiny_btn5':'Back','img_bs_btn_fl':'Back','choose_level_arrow':'Forward',
 'img_zjm_icon_zjm':'Battle','ItemIcon_Battle':'Battle','xiny_comp14':'Battle','img_zjm_tx_01':'Recruit','img_zjm_icon_yx':'Recruit','img_zjm_tx_11':'Recruit','img_zjm_icon_sc':'Shop',
 'up':'Upgrade','Slider_Level02_Icon_Up_Green':'Upgrade','icon_Setting':'SettingsLabel','img_sz_an01':'ButtonPurple','img_sz_an02':'ButtonCyan','img_sz_sy':'SoundOn',
 'img_zd_ppdb':'PanelRose','img_zd_ppdb01':'PanelCyan','img_bs_suo':'Lock','img_yx_suo':'Lock'}
def choose(row):
 if not row.get('spriteAsset')or row['group']=='Debug only'or row['imageType']in['2','3']:return None
 stem=Path(row['spriteAsset']).stem;name=NAMES.get(stem)
 if stem=='img_sz_kg_01':
  if '/soundBtn/icon1'in row['node']:return 'SoundOff'
  if '/soundBtn/icon2'in row['node']:return 'SoundOn'
  if '/vibrateBtn/icon1'in row['node']:return 'Cross'
  if '/vibrateBtn/icon2'in row['node']:return 'Enabled'
 if stem=='img_bs_yq':return 'Plate'
 if name and name.startswith('Button'):name+='Sliced'if row['imageType']=='1'else 'Simple'
 if name in ['Panel','PanelCyan','PanelRose']and row['imageType']=='0':name+='Simple'
 if name=='Panel'and row['prefab'].endswith('/GemSelectItemUI.prefab'):name='PanelSimple'
 return name

def text_adjustments(original,text,rows):
 """Associate dark text with the changed background's actual rect, not global text."""
 chunks={int(m[2]):(int(m[1]),m[0])for m in re.finditer(r'(?m)^--- !u!(\d+) &(\d+)\r?\n.*?(?=^--- !u!|\Z)',original,re.S)}
 rects={i:t for i,(kind,t)in chunks.items()if kind==224 and'm_GameObject:'in t};go_to_rect={int(re.search(r'm_GameObject: \{fileID: (\d+)',t)[1]):i for i,t in rects.items()};cache={}
 def vec(t,key,default=(0,0)):
  m=re.search(r'^  '+key+r': \{x: ([\d.eE+-]+), y: ([\d.eE+-]+)',t,re.M);return np.array([float(m[1]),float(m[2])])if m else np.array(default,dtype=float)
 def geometry(rid):
  if rid in cache:return cache[rid]
  t=rects[rid];father=int(re.search(r'm_Father: \{fileID: (\d+)',t)[1]);pivot=vec(t,'m_Pivot',(.5,.5));delta=vec(t,'m_SizeDelta');pos=vec(t,'m_AnchoredPosition');scale=vec(t,'m_LocalScale',(1,1))
  if father in rects:
   pp,ps,ppivot,pScale=geometry(father);amin=vec(t,'m_AnchorMin',(.5,.5));amax=vec(t,'m_AnchorMax',(.5,.5));size=ps*(amax-amin)+delta;p=pp+((-ppivot*ps)+ps*(amin+(amax-amin)*pivot)+pos)*pScale;scale=scale*pScale
  else:size=np.where(delta>0,delta,[1080,1920]);p=np.zeros(2)
  cache[rid]=(p,size,pivot,scale);return cache[rid]
 def box(go):
  if go not in go_to_rect:return None
  p,size,pivot,scale=geometry(go_to_rect[go]);return p+(np.array([.5,.5])-pivot)*size*scale,np.abs(size*scale)
 backgrounds=[]
 for row in rows:
  if row['kind']!='Image Sprite/RGB'or not any(x in row['newAsset']for x in ['Panel','Tooltip','Plate','Button']):continue
  doc=chunks[row['componentID']][1];go=int(re.search(r'm_GameObject: \{fileID: (\d+)',doc)[1]);bounds=box(go)
  if bounds:backgrounds.append((row,bounds))
 changes=[];candidates=[]
 for ident,(kind,doc)in chunks.items():
  if kind!=114 or not('  m_text:'in doc or '  m_Text:'in doc):continue
  go=int(re.search(r'm_GameObject: \{fileID: (\d+)',doc)[1]);tb=box(go)
  if tb is None:continue
  center,size=tb;covered=[]
  for row,(bc,bs)in backgrounds:
   if np.all(np.abs(center-bc)<=bs*.5+1):covered.append(row)
  if not covered:continue
  field='m_fontColor'if '  m_fontColor:'in doc else 'm_Color';cm=re.search(r'^  '+field+r': (\{[^}]+\})',doc,re.M)
  if not cm:continue
  rgba=[float(x)for x in re.findall(r'[rgba]: ([\d.eE+-]+)',cm[1])]
  if len(rgba)!=4 or rgba[3]<=0:continue
  def luminance(rgb):
   rgb=np.asarray(rgb);linear=np.where(rgb<=.04045,rgb/12.92,((rgb+.055)/1.055)**2.4);return float(linear@np.array([.2126,.7152,.0722]))
  bg_luma=luminance(np.array(PURPLE)/255);fg_luma=luminance(rgba[:3]);contrast=(max(fg_luma,bg_luma)+.05)/(min(fg_luma,bg_luma)+.05)
  if contrast>=4.5:continue
  value=re.search(r'^  m_[Tt]ext: (.*)$',doc,re.M);sample=value[1]if value else ''
  rgb=[1,.9529412,.89411765];semantic='Body/label text cream'
  # Preserve explicit positive/negative numeric meaning while lifting contrast.
  if '+'in sample and rgba[1]>rgba[0]*1.2:rgb=[.56,.894,.42];semantic='Positive numeric green retained as light mint'
  elif '-'in sample and rgba[0]>rgba[1]*1.2:rgb=[.96,.55,.59];semantic='Negative numeric red retained as light coral'
  old=cm[1];alpha=re.search(r'a: ([^}]+)',old)[1].strip();new='{r: '+str(rgb[0])+', g: '+str(rgb[1])+', b: '+str(rgb[2])+', a: '+alpha+'}';updated=doc.replace('  '+field+': '+old,'  '+field+': '+new,1);fields=[dict(field=field,old=old,new=new)]
  packed=re.search(r'(m_fontColor32:\r?\n\s+serializedVersion: \d+\r?\n\s+rgba:) (\d+)',updated)
  if packed:
   n=int(packed[2]);bytes_rgb=[round(x*255)for x in rgb];value=(n&0xff000000)|bytes_rgb[0]|(bytes_rgb[1]<<8)|(bytes_rgb[2]<<16);updated=updated[:packed.start()]+packed[1]+' '+str(value)+updated[packed.end():];fields.append(dict(field='m_fontColor32.rgba',old=str(n),new=str(value)))
  assert text.count(doc)==1;text=text.replace(doc,updated,1);value=re.search(r'^  m_[Tt]ext: (.*)$',doc,re.M);sample=value[1]if value else ''
  record=dict(kind='Related dark text RGB',componentID=ident,fields=fields,underBackgrounds=[r['node']for r in covered],backgroundRects=[dict(componentID=r['componentID'],node=r['node'],center=bc.tolist(),size=bs.tolist())for r,(bc,bs)in backgrounds if r in covered],rectCenter=center.tolist(),rectSize=size.tolist(),text=sample,contrastBeforeAgainstDeepPurple=contrast,contrastAfterAgainstDeepPurple=(luminance(rgb)+.05)/(bg_luma+.05),policy=semantic+'; only changed-background region; text/alpha/outline/rich text unchanged')
  changes.append(record);candidates.append(record)
 return text,changes,candidates

def main():
 parser=argparse.ArgumentParser();parser.add_argument('--write',action='store_true');args=parser.parse_args();assets=prototypes();DEST.mkdir(parents=True,exist_ok=True);manifest=[]
 template=(A/'KingsLeague/UI/Cards/KLCardCommon.png.meta').read_text(encoding='utf-8-sig')
 for name,(im,info)in assets.items():
  p=DEST/('KLUI'+name+'.png');buf=io.BytesIO();im.save(buf,format='PNG');data=buf.getvalue();meta=re.sub(r'^guid: \w+','guid: '+guid(p),template,flags=re.M);meta=re.sub(r'(spriteID:) \w+',r'\1 '+guid(p),meta);l,b,r,t=info['border'];meta=re.sub(r'spriteBorder: \{[^}]+\}',f'spriteBorder: {{x: {l}, y: {b}, z: {r}, w: {t}}}',meta)
  if args.write:p.write_bytes(data);Path(str(p)+'.meta').write_text(meta,encoding='utf-8')
  else:assert p.read_bytes()==data and Path(str(p)+'.meta').read_text()==meta,p
  info.update(output=rel(p),guid=guid(p),size=list(im.size),sha256=hashlib.sha256(data).hexdigest());manifest.append(info)
 with zipfile.ZipFile(OUT/'ui-implementation-before.zip')as before:
  paths=sorted({r['prefab']for r in USAGE});changes=[];skipped=[]
  for path in paths:
   original=before.read(path).decode('utf-8-sig');text=original;mask_go=set(re.findall(r'm_GameObject: \{fileID: (\d+)\}.*?m_ShowMaskGraphic:',original,re.S))if False else set()
   docs={int(m[1]):m[0]for m in re.finditer(r'(?m)^--- !u!114 &(\d+)\r?\n.*?(?=^--- !u!|\Z)',original,re.S)}
   for doc in docs.values():
    if 'm_ShowMaskGraphic:'in doc:mask_go.add(re.search(r'm_GameObject: \{fileID: (\d+)',doc)[1])
   changed_images=set()
   for row in [r for r in USAGE if r['prefab']==path]:
    name=choose(row)
    if not name:continue
    doc=docs[row['componentID']];go=re.search(r'm_GameObject: \{fileID: (\d+)',doc)[1]
    if go in mask_go:skipped.append(dict(prefab=path,node=row['node'],reason='Mask alpha geometry protected'));continue
    target=A/'KingsLeague/UI/Theme'/('KLUI'+name+'.png');newguid=guid(target);oldcolor=re.search(r'^  m_Color: (.+)$',doc,re.M)[1];alpha=re.search(r'a: ([^}]+)',oldcolor)[1].strip();newcolor='{r: 1, g: 1, b: 1, a: '+alpha+'}'
    changed=doc.replace('guid: '+row['spriteGuid'],'guid: '+newguid);changed=changed.replace('  m_Color: '+oldcolor,'  m_Color: '+newcolor)
    assert text.count(doc)==1;text=text.replace(doc,changed,1);changed_images.add(row['componentID']);changes.append(dict(kind='Image Sprite/RGB',prefab=path,componentID=row['componentID'],node=row['node'],oldGuid=row['spriteGuid'],newGuid=newguid,oldAsset=row['spriteAsset'],newAsset=rel(target),oldColor=oldcolor,newColor=newcolor,imageTypePreserved=row['imageType'],border=assets[name][1]['border']))
   for ident,doc in docs.items():
    tg=re.search(r'm_TargetGraphic: \{fileID: (\d+)',doc);state=re.search(r'm_SelectedSprite: \{fileID: (\d+), guid: ([a-f0-9]{32}), type: 3\}',doc)
    if tg and int(tg[1])in changed_images and state:
     new=guid(DEST/'KLUIPlateGold.png');changed=doc.replace(state[2],new);assert text.count(doc)==1;text=text.replace(doc,changed,1);changes.append(dict(kind='Selectable selected Sprite',prefab=path,componentID=ident,oldGuid=state[2],newGuid=new))
   text,text_changes,_=text_adjustments(original,text,[r for r in changes if r.get('prefab')==path])
   for row in text_changes:row['prefab']=path;changes.append(row)
   p=ROOT/path
   if args.write:p.write_bytes(text.encode('utf-8'))
   else:assert p.read_bytes().decode('utf-8-sig')==text,(path,'theme differs')
 # Dynamic fallback resources are UI-only and keep their exact key, dimensions and metadata.
 dynamic_map={'img_shtj_di':'Panel','img_gjgx_db':'Panel','img_com_tipdi002':'Tooltip','img_btn_ch':'Back'}
 dyn_paths=[A/'Resources/GUI/Icon/Com/FightCounter'/(name+'.png')for name in dynamic_map]
 archive=OUT/'dynamic-background-before.zip'
 if not archive.exists():
  assert args.write
  with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED)as z:
   for p in dyn_paths:
    for f in[p,Path(str(p)+'.meta')]:z.write(f,rel(f))
 dynamic_changes=[]
 with zipfile.ZipFile(archive)as before:
  for p in dyn_paths:
   data=before.read(rel(p));old=Image.open(io.BytesIO(data)).convert('RGBA');name=dynamic_map[p.stem];source,info=assets[name];im=slice_image(source,old.size,info['border']);buf=io.BytesIO();im.save(buf,format='PNG');result=buf.getvalue();assert Path(str(p)+'.meta').read_bytes()==before.read(rel(Path(str(p)+'.meta')))
   if args.write:p.write_bytes(result)
   else:assert p.read_bytes()==result,p
   dynamic_changes.append(dict(path=rel(p),key='GUI/Icon/Com/FightCounter/'+p.stem,oldSHA256=hashlib.sha256(data).hexdigest(),newSHA256=hashlib.sha256(result).hexdigest(),size=list(old.size),meta='Byte-identical; old border/PPU/GUID retained',source=info['output'],sourceMethod='Source9slice preadapted to exact old resource dimensions; no API/key/control changes'))
 result=dict(sourceAssets=manifest,staticChanges=changes,dynamicUIResources=dynamic_changes,skipped=skipped,counts=dict(images=sum(r['kind']=='Image Sprite/RGB'for r in changes),textColors=sum(r['kind']=='Related dark text RGB'for r in changes),selectableStates=sum(r['kind'].startswith('Selectable')for r in changes),prefabs=len({r['prefab']for r in changes}),newAssets=len(assets),dynamicResources=len(dynamic_changes)))
 provenance=DEST/'SOURCE_PROVENANCE.json';provenance_text=json.dumps(manifest,ensure_ascii=False,indent=2)
 provenance_meta=f'fileFormatVersion: 2\nguid: {guid(provenance)}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
 folder_meta=f'fileFormatVersion: 2\nguid: {guid(DEST)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
 if args.write:
  provenance.write_text(provenance_text,encoding='utf-8');Path(str(provenance)+'.meta').write_text(provenance_meta,encoding='utf-8');Path(str(DEST)+'.meta').write_text(folder_meta,encoding='utf-8')
 else:
  assert provenance.read_text(encoding='utf-8')==provenance_text
  assert Path(str(provenance)+'.meta').read_text()==provenance_meta
  assert Path(str(DEST)+'.meta').read_text()==folder_meta
 mp=OUT/'ui-theme-manifest.json'
 if args.write:mp.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
 else:assert json.loads(mp.read_text(encoding='utf-8'))==result
 # Actual old/new source textures; geometry/state validation is separate.
 sheet=Image.new('RGB',(1200,((len(assets)+5)//6)*160),(49,44,55));d=ImageDraw.Draw(sheet);font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',12)
 for i,(name,(im,info))in enumerate(assets.items()):
  thumb=im.copy();thumb.thumbnail((180,128));x=(i%6)*200;y=(i//6)*160;sheet.paste(thumb,(x+(200-thumb.width)//2,y),thumb);d.text((x+5,y+132),name,font=font,fill='white')
 sheet.save(OUT/'NEW_THEME_ASSETS.jpg',quality=94)
 (OUT/'dark-text-impact.json').write_text(json.dumps([r for r in changes if r['kind']=='Related dark text RGB'],ensure_ascii=False,indent=2),encoding='utf-8')
 print(json.dumps(result['counts']))

if __name__=='__main__':main()
