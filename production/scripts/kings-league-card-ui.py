"""Reproduce authentic APK card backgrounds without opening Unity."""
from pathlib import Path
import hashlib,json,re,uuid,io,math
import numpy as np
from PIL import Image,ImageDraw,ImageFont

ROOT=Path(__file__).resolve().parents[2]
A=ROOT/'Client/Assets'
OUT=ROOT/'production/reports/kings-league-role-match-20261021'
SOURCE=OUT/'ui-candidates'
DEST=A/'KingsLeague/UI/Cards'
NS=uuid.UUID('11f34680-c2af-4b0c-85af-9020c1c8ce53')
ROWS=json.loads((SOURCE/'candidates.json').read_text(encoding='utf-8'))

def guid(p):return uuid.uuid5(NS,p.relative_to(ROOT/'Client').as_posix()).hex
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def crop(name):
    r=next(x for x in ROWS if x['bundle']=='class_icon_4k.asset' and x['name']==name)
    img=Image.open(r['texture']).convert('RGBA')
    # The extracted NGUI sprite rects use top-left PNG coordinates, not Spine UVs.
    x,y,w,h=[r[k]for k in ['x','y','width','height']]
    cut=img.crop((x,y,x+w,y+h))
    assert np.array_equal(np.asarray(cut),np.asarray(Image.open(SOURCE/r['preview']).convert('RGBA')))
    pixels=np.asarray(cut);semi=(pixels[:,:,3]>0)&(pixels[:,:,3]<255)
    violations=((pixels[:,:,:3].astype(int)>pixels[:,:,3,None].astype(int)+1).any(2)&semi)
    assert violations.sum()>0,'Expected original straight-alpha evidence, do not unpremultiply twice'
    return cut,dict(sourceBundle=r['bundle'],sourceSprite=name,sourceTexture=r['texture'],sourceTextureSHA256=sha(Path(r['texture'])),sourceMetadata=r['metadata'],sourceMetadataSHA256=sha(Path(r['metadata'])),cropRectTopLeft=[x,y,w,h],rotation=0,semiTransparentPixels=int(semi.sum()),rgbExceedsAlphaPixels=int(violations.sum()),alphaMode='Source already straight alpha; RGB preserved, no unpremultiply')

def outline(image):
    alpha=np.asarray(image)[:,:,3];h,w=alpha.shape;cx=(w-1)/2;cy=(h-1)/2
    result=[]
    for i in range(64):
        angle=-math.pi/2+i*2*math.pi/64;dx,dy=math.cos(angle),math.sin(angle);hit=(cx,cy)
        for radius in np.arange(0,math.hypot(w,h),.25):
            x,y=cx+radius*dx,cy+radius*dy;ix,iy=round(x),round(y)
            if not(0<=ix<w and 0<=iy<h):break
            if alpha[iy,ix]>=32:hit=(x,y)
        result.append([round(hit[0]/(w-1),6),round(1-hit[1]/(h-1),6)])
    return result

def main():
    DEST.mkdir(parents=True,exist_ok=True)
    provenance=[];cards={};paths={}
    template=(A/'RawAssets/Soldier/img_yx_lb.png.meta').read_text(encoding='utf-8-sig')
    for tier in ['Common','Rare','Epic','Legendary']:
        frame,fr=crop('ui_frame_rarity_'+tier.lower());bg,br=crop('ui_frame_rarity_'+tier.lower()+'_bg')
        offset=((frame.width-bg.width)//2,(frame.height-bg.height)//2)
        card=Image.new('RGBA',frame.size);card.alpha_composite(bg,offset);card.alpha_composite(frame)
        pixels=np.asarray(card).copy();pixels[pixels[:,:,3]==0,:3]=0;card=Image.fromarray(pixels)
        p=DEST/('KLCard'+tier+'.png');card.save(p)
        meta=re.sub(r'^guid: \w+','guid: '+guid(p),template,flags=re.M)
        meta=re.sub(r'(spriteID:) \w+',r'\1 '+guid(p),meta)
        meta=re.sub(r'(nPOTScale:) \d+',r'\1 0',meta)
        meta=re.sub(r'(textureCompression:) \d+',r'\1 0',meta)
        meta=re.sub(r'(overridden:) \d+',r'\1 0',meta)
        Path(str(p)+'.meta').write_text(meta,encoding='utf-8')
        cards[tier]=card;paths[tier]=outline(card)
        provenance.append(dict(output=p.relative_to(ROOT).as_posix(),guid=guid(p),sha256=sha(p),size=list(card.size),frame=fr,background=br,composition=dict(backgroundOffsetTopLeft=list(offset),method='Pillow straight-alpha source-over: original background, then original frame; only alpha-zero RGB cleared'),outlineRaySamples=paths[tier]))
    main_cards={}
    for tier in ['Rare','Epic']:
        card=cards[tier];adapted=Image.new('RGBA',(272,414))
        for sy,ey,dy,dh in [(0,64,0,50),(64,190,50,338),(190,265,388,26)]:
            adapted.alpha_composite(card.crop((0,sy,231,ey)).resize((272,dh),Image.Resampling.LANCZOS),(0,dy))
        p=DEST/('KLCardMain'+tier+'.png');adapted.save(p);main_cards[tier]=adapted;paths[tier]=outline(adapted)
        meta=re.sub(r'^guid: \w+','guid: '+guid(p),template,flags=re.M)
        meta=re.sub(r'(spriteID:) \w+',r'\1 '+guid(p),meta)
        meta=re.sub(r'(nPOTScale:) \d+',r'\1 0',meta)
        meta=re.sub(r'(textureCompression:) \d+',r'\1 0',meta)
        meta=re.sub(r'(overridden:) \d+',r'\1 0',meta)
        Path(str(p)+'.meta').write_text(meta,encoding='utf-8')
        alpha=np.asarray(adapted)[:,:,3];region=alpha[336:376,74:259];assert int(region.min())>=250
        provenance.append(dict(output=p.relative_to(ROOT).as_posix(),guid=guid(p),sha256=sha(p),size=[272,414],sourceComposite='KLCard'+tier+'.png',composition=dict(method='Vertical3slice; preserve existing title/portrait/progress UI rects',sourceYRanges=[[0,64],[64,190],[190,265]],destinationYRanges=[[0,50],[50,388],[388,414]],bottomTipHeight=26),progressRectApprox=dict(center=[30.14586,-100.5],size=[183.6917,38],alphaMin=int(region.min())),outlineRaySamples=paths[tier]))
    proxy=Image.new('RGBA',(640,535),(38,43,48,255));d=ImageDraw.Draw(proxy);font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',18)
    for i,(tier,card) in enumerate(main_cards.items()):
        x=22+i*320;y=60;proxy.alpha_composite(card,(x,y));d.text((x,y-34),tier+' Main 272x414',font=font,fill='white')
        # Main root y=0 lies207+48px below the frame top, because Bg is at root y48.
        center=(x+136,y+255)
        def rect(cx,cy,w,h,color):
            box=(center[0]+cx-w/2,center[1]-cy-h/2,center[0]+cx+w/2,center[1]-cy+h/2);d.rectangle(box,outline=color,width=2);return box
        rect(-4.2,185.2,200,50,'#ffd700');d.text((x+85,y+62),'角色名称',font=font,fill='white')
        rect(0,47.5,210,235,'#55aaff');d.text((x+54,y+205),'Portrait area proxy',font=font,fill='#aaddff')
        box=rect(30.14586,-100.5,183.6917,38,'#00ff99');d.text((box[0]+8,box[1]+6),'3 / 6 进度区域',font=font,fill='white')
        d.text((x,y+426),'原标题/肖像/进度位置；非Unity截图',font=font,fill='white')
    proxy.convert('RGB').save(OUT/'MAIN_CARD_LAYOUT_PROXY.jpg',quality=94)
    round_cards={}
    for tier,card in cards.items():
        # Keep source ornament/tip short; stretch only the long text-bearing middle.
        # Desc bottom is 47.16px above the 743px card bottom, above the 44px tip.
        tall=Image.new('RGBA',(322,743))
        sections=[(0,64,0,50),(64,190,50,649),(190,265,699,44)]
        for sy,ey,dy,dh in sections:
            part=card.crop((0,sy,card.width,ey)).resize((322,dh),Image.Resampling.LANCZOS)
            tall.alpha_composite(part,(0,dy))
        p=DEST/('KLCardRound'+tier+'.png');tall.save(p);round_cards[tier]=tall
        meta=re.sub(r'^guid: \w+','guid: '+guid(p),template,flags=re.M)
        meta=re.sub(r'(spriteID:) \w+',r'\1 '+guid(p),meta)
        meta=re.sub(r'(nPOTScale:) \d+',r'\1 0',meta)
        meta=re.sub(r'(textureCompression:) \d+',r'\1 0',meta)
        meta=re.sub(r'(overridden:) \d+',r'\1 0',meta)
        Path(str(p)+'.meta').write_text(meta,encoding='utf-8')
        # Check every pixel under the unchanged exact Desc rect, including its corners.
        alpha=np.asarray(tall)[:,:,3];x0=math.floor(161-248.85/2);x1=math.ceil(161+248.85/2)
        y0=math.floor(743/2+172-304.64/2);y1=math.ceil(743/2+172+304.64/2)
        coverage=alpha[y0:y1,x0:x1];assert int(coverage.min())>=250,(tier,'Desc leaves card')
        provenance.append(dict(output=p.relative_to(ROOT).as_posix(),guid=guid(p),sha256=sha(p),size=[322,743],sourceComposite='KLCard'+tier+'.png',composition=dict(method='Vertical 3-slice of authentic frame/background composite; no UI layout changes',sourceYRanges=[[0,64],[64,190],[190,265]],destinationYRanges=[[0,50],[50,699],[699,743]],bottomTipHeight=44),descRect=dict(center=[0,-172],size=[248.85,304.64],alphaMin=int(coverage.min()))))
    proxy=Image.new('RGBA',(1400,805),(38,43,48,255));d=ImageDraw.Draw(proxy);font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',17)
    for i,(tier,card) in enumerate(round_cards.items()):
        x=10+i*350;y=45;proxy.alpha_composite(card,(x,y));d.text((x,y-30),tier+' Round 322x743',font=font,fill='white')
        box=(x+161-248.85/2,y+743/2+172-304.64/2,x+161+248.85/2,y+743/2+172+304.64/2)
        d.rectangle(box,outline='#00ff99',width=2)
        for n,line in enumerate(['原Desc区域，位置/尺寸不变','技能说明与数值文字保持','Source rect 248.85 x 304.64','底距47.16px，尖底44px','此代理用于检查底板覆盖','不是Unity运行截图']):d.text((box[0]+5,box[1]+10+n*35),line,font=font,fill='white')
    proxy.convert('RGB').save(OUT/'ROUND_CARD_DESC_PROXY.jpg',quality=94)
    prov=DEST/'PROVENANCE.json';prov.write_text(json.dumps(provenance,ensure_ascii=False,indent=2),encoding='utf-8')
    Path(str(prov)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {guid(prov)}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n',encoding='utf-8')
    for folder in [A/'KingsLeague/UI',DEST]:
        Path(str(folder)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {guid(folder)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n',encoding='utf-8')
    (OUT/'card-outline-paths.json').write_text(json.dumps(paths,indent=2))
    # Actual Image rect proportions; no layout fields are modified in Unity.
    sheet=Image.new('RGBA',(1240,1330),(38,43,48,255));draw=ImageDraw.Draw(sheet)
    font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',20)
    draw.text((24,15),'APK card frames at existing UI sizes / extracted source pixels',font=font,fill='white')
    for i,tier in enumerate(cards):
        for row,size in enumerate([(272,414),(322,743)]):
            thumb=cards[tier].resize(size,Image.Resampling.LANCZOS)
            # Fit recruitment previews to the sheet while retaining their true ratio.
            if row:thumb.thumbnail((272,628),Image.Resampling.LANCZOS)
            x=22+i*305+(272-thumb.width)//2;y=70+row*510
            sheet.alpha_composite(thumb,(x,y));draw.text((22+i*305,y-25),tier+f' {size[0]}x{size[1]}',font=font,fill='white')
    sheet.convert('RGB').save(OUT/'CARD_BACKGROUND_PROPORTIONS.jpg',quality=94)
    print('Created10 authentic card sprites / provenance / Main+Round layout proxies')

if __name__=='__main__':main()
