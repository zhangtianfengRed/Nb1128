"""Install approved generated main-card family plus contour/state presentation."""
from pathlib import Path
import json,re,uuid,hashlib,io,zipfile,math
import importlib.util
import numpy as np
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021';DEST=ROOT/'Client/Assets/KingsLeague/UI/CharacterStyleV1';NS=uuid.UUID('11f34680-c2af-4b0c-85af-9020c1c8ce53')
GLOW='Client/Assets/Src/Game/Modules/Main/Tab/Solider/SelectedDeckReplacementGlow.cs'
def guid(p):return uuid.uuid5(NS,p.relative_to(ROOT/'Client').as_posix()).hex
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 spec=importlib.util.spec_from_file_location('p',ROOT/'production/scripts/kings-league-characterstyle-process.py');p=importlib.util.module_from_spec(spec);spec.loader.exec_module(p)
 processed={r['id']:r for r in json.loads((OUT/'card-process-outputs.json').read_text())};normal=Image.open(ROOT/processed['main-card-normal-272x414']['output']).convert('RGBA');hero=Image.open(ROOT/processed['main-card-hero-272x414']['output']).convert('RGBA');assets={'main-card-normal-272x414':normal,'main-card-hero-272x414':hero,'main-card-locked-272x421':p.sliced(normal,(272,421),[32,32,32,32])}
 # Detail uses its own exact229x341 canvas; keep corner weights with middle-band adaptation.
 base=normal.resize((229,349),Image.Resampling.LANCZOS);assets['main-card-normal-229x341']=p.sliced(base,(229,341),[27,27,27,27])
 ledger=json.loads((OUT/'master-coverage-ledger.json').read_text());plans=[]
 for r in ledger:
  if r['kind']!='Image':continue
  node=r.get('node','');target=None
  if node in ['MainSoliderItemUI/Bg/Bg (1)','MainSoliderItemUI/Bg/Bg (3)']:target='main-card-normal-272x414'
  elif node=='MainSoliderItemUI/Bg/Bg (2)':target='main-card-hero-272x414'
  elif node=='MainSoliderItemUI/LockBox':target='main-card-locked-272x421'
  elif node=='MainSoliderInfoUI/Box/Top/SoliderCard/ItemFrame03_CornerDeco_Gray/Bg':target='main-card-normal-229x341'
  if target:plans.append(dict(row=r,target=target))
 archive=OUT/'batch4-cards-before.zip';paths=sorted({r['row']['consumer']for r in plans}|{GLOW})
 if not archive.exists():
  with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED)as z:
   for path in paths:
    for f in [ROOT/path,Path(str(ROOT/path)+'.meta')]:z.write(f,f.relative_to(ROOT).as_posix())
 with zipfile.ZipFile(archive)as z:original={path:z.read(path).decode('utf-8-sig')for path in paths}
 texts=dict(original);records=[];assetrecords=[];template=(ROOT/'Client/Assets/KingsLeague/UI/Cards/KLCardCommon.png.meta').read_text(encoding='utf-8-sig')
 for name,im in assets.items():
  path=DEST/(name+'.png');buf=io.BytesIO();im.save(buf,format='PNG');data=buf.getvalue();meta=re.sub(r'^guid: \w+','guid: '+guid(path),template,flags=re.M);meta=re.sub(r'(spriteID:) \w+',r'\1 '+guid(path),meta);path.write_bytes(data);Path(str(path)+'.meta').write_text(meta,encoding='utf-8');assetrecords.append(dict(asset=path.relative_to(ROOT).as_posix(),guid=guid(path),sha256=sha(data),size=list(im.size),sourceProcessed=processed['main-card-hero-272x414'if'hero'in name else'main-card-normal-272x414'],method='Generated original-color frame/bands; native resize/center nine-slice only; locked darkening is Unity Image state, never baked old paint'))
 for plan in plans:
  r=plan['row'];path=r['consumer'];ident=r['componentID'];doc=re.search(r'(?m)^--- !u!114 &'+str(ident)+r'\r?\n.*?(?=^--- !u!|\Z)',texts[path],re.S)[0];old=re.search(r'^  m_Sprite: (\{[^}]+\})',doc,re.M)[1];new='{fileID: 21300000, guid: '+guid(DEST/(plan['target']+'.png'))+', type: 3}';oldcolor=re.search(r'^  m_Color: (\{[^}]+\})',doc,re.M)[1];newcolor='{r: 0.05, g: 0.06, b: 0.08, a: 0.6024}'if plan['target'].startswith('main-card-locked')else oldcolor;updated=doc.replace('  m_Sprite: '+old,'  m_Sprite: '+new).replace('  m_Color: '+oldcolor,'  m_Color: '+newcolor);texts[path]=texts[path].replace(doc,updated,1);records.append(dict(recordID=r['recordID'],consumer=path,componentID=ident,node=r['node'],oldSpriteReference=old,newSpriteReference=new,oldColor=oldcolor,newColor=newcolor,newAsset=(DEST/(plan['target']+'.png')).relative_to(ROOT).as_posix(),imageType=r['imageType'],rect=r['rect'],status='installed generated main-card family'))
 contour={}
 for name in ['main-card-normal-272x414','main-card-hero-272x414']:
  alpha=np.array(assets[name])[:,:,3];h,w=alpha.shape;points=[]
  for i in range(64):
   angle=math.pi/2-i*2*math.pi/64;last=(w/2,h/2)
   for distance in np.arange(0,1000,.25):
    x=(w-1)/2+math.cos(angle)*distance;y=(h-1)/2-math.sin(angle)*distance;ix,iy=round(x),round(y)
    if not(0<=ix<w and 0<=iy<h):break
    if alpha[iy,ix]>=32:last=(x,y)
   points.append([last[0]/(w-1),1-last[1]/(h-1)])
  contour[name]=points
 arrays=''
 for name,label in [('main-card-normal-272x414','GeneratedNormalPath'),('main-card-hero-272x414','GeneratedHeroPath')]:arrays+='    // Sampled from generated sprite alpha>=32; no legacy contour.\n    private static readonly Vector2[] '+label+' =\n    {\n'+''.join('        new Vector2(%.6ff, %.6ff),\n'%tuple(x)for x in contour[name])+'    };\n\n'
 code=texts[GLOW];code=code.replace('    private Vector2[] ActivePath',arrays+'    private Vector2[] ActivePath',1);line='            Sprite sprite = this.cardFrameImage != null ? this.cardFrameImage.sprite : null;';code=code.replace(line,line+'\n            if (sprite != null && sprite.name == "main-card-normal-272x414") return GeneratedNormalPath;\n            if (sprite != null && sprite.name == "main-card-hero-272x414") return GeneratedHeroPath;',1);texts[GLOW]=code
 for path,text in texts.items():
  current=(ROOT/path).read_text(encoding='utf-8-sig');assert current in [original[path].replace('\r\n','\n'),text.replace('\r\n','\n')],'Concurrent card edit: '+path;(ROOT/path).write_bytes(text.encode('utf-8'))
 result=dict(batch=4,images=records,assets=assetrecords,contours=contour,codeChanges=[dict(path=GLOW,beforeSHA256=sha(original[GLOW].encode()),afterSHA256=sha(code.encode()),purpose='Actual generated normal/hero alpha paths only; legacy path remains solely for legacy sprites')],lockPresentation=dict(oldOverlayTexture='img_yx_lb_z.png272x144',oldInteriorAlpha=153,newTextureFaceAlpha=254,newImageRGBA=[.05,.06,.08,.6024],effectiveNewAlpha=254*.6024,characterContributionApprox=.4,toggleAndHierarchy='unchanged',geometry='existing272x421.2801 rect; new272x421 contour'),extraBg3=dict(activeSelf=0,code='No direct Bg(3)/img_yx_lb03 references in Src or anim/controller; replace hidden extra state with same generated normal family, preserve active'),afterHashes={path:sha((ROOT/path).read_bytes())for path in paths},status='main card family subset installed; full UI coverage remains active')
 (OUT/'batch4-cards-installed-manifest.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
 # State proxy applies the exact Unity Image multiplication/alpha to generated shape.
 unlocked=Image.open(OUT/'MAIN_NORMAL_NATIVE_QA.png').convert('RGBA');locked=Image.new('RGBA',(272,421));locked.alpha_composite(unlocked);a=np.array(assets['main-card-locked-272x421']).copy();a[:,:,:3]=np.rint(a[:,:,:3]*np.array([.05,.06,.08])).astype('uint8');a[:,:,3]=np.rint(a[:,:,3]*.6024).astype('uint8');locked.alpha_composite(Image.fromarray(a));icon=Image.open(ROOT/'Client/Assets/RawAssets/Soldier/img_yx_suo.png').convert('RGBA').resize((61,74),Image.Resampling.LANCZOS);locked.alpha_composite(icon,(106,203));locked.save(OUT/'MAIN_LOCKED_NATIVE_QA.png');sheet=Image.new('RGB',(1000,500),(68,72,76));sheet.paste(unlocked,(20,40),unlocked);heroQA=Image.open(OUT/'MAIN_HERO_NATIVE_QA.png');sheet.paste(heroQA,(330,40),heroQA);sheet.paste(locked,(640,40),locked);sheet.save(OUT/'MAIN_ALL_STATES_NATIVE_QA.jpg',quality=96)
 print('installed cards',len(records),'assets',len(assets))
if __name__=='__main__':main()
