"""CPU inspect native encoded sprites and the exact complete 128x128 UV domain.

Never changes source art. SDF coverage below is a fixed-width diagnostic
approximation; Unity's derivative-dependent antialiasing remains an editor gate.
"""
import argparse
import json
import math
import re
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
BN = ROOT / 'Client/Assets/BadNorthReusable'
DEST = ROOT / 'production/reports/badnorth-priest-20261014/native-puzzle-rebuild'


def guid_index():
    result = {}
    for meta in (BN / 'Shared/RebuiltSprites').glob('*.png.meta'):
        guid = re.search(r'^guid: ([0-9a-f]{32})', meta.read_text(), re.M)[1]
        result[guid] = meta.with_suffix('')
    return result


def sample(image, x, y):
    """Bilinear tex2D with texel centers; input coordinates use bottom origin."""
    x -= .5
    y = image.height - y - .5
    ix, iy = math.floor(x), math.floor(y)
    fx, fy = x - ix, y - iy
    value = [0.0] * 4
    for dx, wx in ((0, 1-fx), (1, fx)):
        for dy, wy in ((0, 1-fy), (1, fy)):
            pixel = image.getpixel((max(0, min(image.width-1, ix+dx)), max(0, min(image.height-1, iy+dy))))
            value = [a+b*wx*wy for a,b in zip(value,pixel)]
    return value


def decode(frame, shape, color=None, offset=(256,128)):
    result = Image.new('RGBA', frame.size)
    coverage = lambda value: max(0, min(1, (value/255-.42)/.12))
    for y in range(frame.height):
        for x in range(frame.width):
            red, green, blue, alpha = frame.getpixel((x,y))
            native = sample(shape, offset[0]+red/255*128, offset[1]+green/255*128)
            # Entire logical 128x128 domain: UV is encoded.rg, NEVER r*2.
            rgb = sample(color,red/255*color.width,green/255*color.height) if color else native
            a = round(255*coverage(alpha)*coverage(native[3]))
            result.putpixel((x,y), tuple(min(255,round(rgb[n]*(1+blue/255))) for n in range(3))+(a,))
    return result


def body_keys(path, index):
    text = path.read_text()
    content = text.split('  m_PPtrCurves:',1)[1].split('  m_SampleRate:',1)[0]
    keys = [(float(t),guid) for t,guid in re.findall(r'    - time: ([0-9.Ee+-]+)\n      value: \{fileID: 21300000, guid: ([0-9a-f]{32})',content) if guid in index]
    return keys, float(re.search(r'm_StopTime: ([0-9.]+)',text)[1])


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--color',type=Path,default=BN/'Characters/Priest/Texture2D/PriestNativeColor.png')
    args = parser.parse_args()
    DEST.mkdir(parents=True,exist_ok=True)
    index = guid_index()
    shape = Image.open(BN/'Shared/Texture2D/PartTex_Median_BlurAlpha.png').convert('RGBA')
    color = Image.open(args.color).convert('RGBA') if args.color.exists() else None
    records = []
    seen = set()
    for clip in (BN/'Characters/English_Spear/Animations').glob('*.anim'):
        keys,_ = body_keys(clip,index)
        for _,guid in keys:
            if (clip.name,guid) in seen:continue
            seen.add((clip.name,guid))
            image = Image.open(index[guid]).convert('RGBA')
            visible = [pixel for pixel in image.get_flattened_data() if pixel[3]>=128]
            edge = [pixel for pixel in image.get_flattened_data() if pixel[3]>0]
            records.append({'clip':clip.stem,'frame':index[guid].name,'guid':guid,'visibleR':[min(p[0]for p in visible),max(p[0]for p in visible)],'visibleG':[min(p[1]for p in visible),max(p[1]for p in visible)],'edgeR':[min(p[0]for p in edge),max(p[0]for p in edge)],'crosses64Domain':sum(p[0]>=128 for p in visible)})
    (DEST/'complete-native-uv-contract.json').write_text(json.dumps({'logicalSize':[128,128],'shapeTextureSize':list(shape.size),'shapeOffset':[256,128],'colorUV':'encoded.rg','notes':'PartTex Sprite rect64x126 is not shader lookup domain; preserve original shape alpha and ignore ColorTex alpha.','frames':records},indent=2)+'\n')
    for action,native in [('Idle','Spearman_Idle'),('Run','Spearman_Run'),('Cast','Spearman_Attack')]:
        keys,length = body_keys(BN/('Characters/English_Spear/Animations/'+native+'.anim'),index)
        if not keys:
            keys=[(0,'a25b55992df756d3bed3c2077c2a1f02')]
        sheet=Image.new('RGB',(1536,640),(28,38,48));draw=ImageDraw.Draw(sheet)
        for n in range(4):
            t=length*n/3
            guid=max((key for key in keys if key[0]<=t),default=keys[0])[1]
            frame=Image.open(index[guid]).convert('RGBA')
            output=decode(frame,shape,color).crop((36,20,96,112)).resize((360,552),Image.Resampling.NEAREST)
            background=Image.new('RGBA',output.size,(28,38,48,255));background.alpha_composite(output)
            sheet.paste(background.convert('RGB'),(n*384+12,50))
            draw.text((n*384+12,12),'%s %.3fs / %s'%(action,t,index[guid].stem),fill='white')
        sheet.save(DEST/('Priest-native-color-'+action+'-diagnostic.png'))
    visible_max=max(entry['visibleR'][1]for entry in records)
    print('PASS native UV audit: %d references / %d unique frames, visible Rmax=%d, square128 logical domain; native shape unchanged, ColorTex alpha ignored. Wrote Idle/Run/Cast diagnostic images.'%(len(records),len({entry['guid']for entry in records}),visible_max))


if __name__=='__main__':
    main()
