"""Rebuild exact decoded PC sprite rectangles on original canvases; never write Client."""
import argparse,collections,hashlib,json,pathlib,re,sys
W=pathlib.Path('C:/Users/admin/Documents/Codex/2026-10-13/jian/work')
sys.path[:0]=[str(W/'latest'),str(W/'python_libs')]
import UnityPy
from UnityPy.export.SpriteHelper import get_image,SpriteSettings
from PIL import Image
p=argparse.ArgumentParser();p.add_argument('--source',default='D:/SteamLibrary/steamapps/common/BadNorth/BadNorth_Data');p.add_argument('--staging',default='D:/BadNorth_PC_Extract');a=p.parse_args()
stage=pathlib.Path(a.staging);out=stage/'portable-sprites';out.mkdir(exist_ok=True,parents=True)
raw=[];synthetic=[]
for meta in sorted((stage/'raw-export/ExportedProject/Assets').rglob('*.png.meta')):
    s=meta.read_text('utf-8');guid=re.search(r'^guid: (\w+)',s,re.M)[1]
    ids=re.findall(r'^    (213\d+): (.*)$',s,re.M)
    blocks=re.findall(r'^    - serializedVersion: \d+\n      name: (.*?)\n      rect:\n(.*?)(?=^    - serializedVersion:|\Z)',s,re.M|re.S)
    if not ids:
        mode=re.search(r'^  spriteMode: (\d+)',s,re.M)
        if mode and mode[1]=='1':
            pivot=re.search(r'^  spritePivot: \{x: ([^,]+), y: ([^}]+)\}',s,re.M)
            ppu=re.search(r'^  spritePixelsToUnits: ([^\n]+)',s,re.M)
            raw.append({'guid':guid,'fileID':21300000,'name':meta.name[:-9],'rect':None,'textureFile':meta.name[:-5],
                        'exportPath':meta.relative_to(stage/'raw-export/ExportedProject/Assets').as_posix()[:-5],
                        'canvas':list(Image.open(str(meta)[:-5]).size),'pivot':[float(pivot[1]),float(pivot[2])],'pixelsToUnits':float(ppu[1])})
        continue
    if len(ids)!=len(blocks): raise RuntimeError(f'Sheet count mismatch {meta}: {len(ids)} vs {len(blocks)}')
    for (fid,name),(bname,b) in zip(ids,blocks):
        if name!=bname: raise RuntimeError('Sheet name/order mismatch '+str(meta))
        coords={k:float(v) for k,v in re.findall(r'^        (x|y|width|height): ([^\n]+)',b,re.M)[:4]}
        raw.append({'guid':guid,'fileID':int(fid),'name':name,'rect':coords,'textureFile':meta.name[:-5]})
env=UnityPy.load(a.source);records=[];errors=[];rotations=collections.Counter();offsets=0
for o in env.objects:
    if o.type.name!='Sprite':continue
    d=o.read();rd=d.m_RD
    if d.m_SpriteAtlas:
        atlas=d.m_SpriteAtlas.read();rd=next(v for k,v in atlas.m_RenderDataMap if k==d.m_RenderDataKey)
    settings=SpriteSettings(rd.settingsRaw);rot=int(settings.packingRotation);rotations[str(rot)]+=1
    original=get_image(d,rd.texture,rd.alphaTexture).convert('RGBA')
    r=rd.textureRect;box=tuple(round(v) for v in (r.x,r.y,r.x+r.width,r.y+r.height))
    if min(box)<0 or box[2]>original.width or box[3]>original.height: raise RuntimeError('Atlas crop outside texture '+d.m_Name)
    trim=original.crop(box)
    # Decode packed orientation exactly once, then convert bottom-left UV coordinates to PNG.
    if settings.packed and rot:
        transforms={1:Image.Transpose.FLIP_LEFT_RIGHT,2:Image.Transpose.FLIP_TOP_BOTTOM,3:Image.Transpose.ROTATE_180,4:Image.Transpose.ROTATE_270}
        if rot not in transforms:raise RuntimeError('Unsupported packed rotation '+str(rot))
        trim=trim.transpose(transforms[rot])
    trim=trim.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    width,height=round(d.m_Rect.width),round(d.m_Rect.height)
    x=round(rd.textureRectOffset.x);y=height-round(rd.textureRectOffset.y)-trim.height
    if x or y: offsets+=1
    if x<0 or y<0 or x+trim.width>width or y+trim.height>height: raise RuntimeError(f'Canvas bounds {d.m_Name}: {(x,y,trim.size,width,height)}')
    canvas=Image.new('RGBA',(width,height),(0,0,0,0));canvas.paste(trim,(x,y))
    # Preserve all channels including encoded RGB underneath alpha=0 (no mesh mask/interpolation).
    if canvas.crop((x,y,x+trim.width,y+trim.height)).tobytes()!=trim.tobytes():raise RuntimeError('Pixel identity failed')
    ident=f'{o.assets_file.name}:{o.path_id}';safe=re.sub(r'[^A-Za-z0-9_.-]','_',d.m_Name)
    filename=f'{safe}__{hashlib.sha256(ident.encode()).hexdigest()[:12]}.png';dest=out/filename
    canvas.save(dest)
    if Image.open(dest).convert('RGBA').tobytes()!=canvas.tobytes():raise RuntimeError('PNG roundtrip failed')
    rect={k:getattr(d.m_Rect,k) for k in ('x','y','width','height')}
    texture_name=rd.texture.read().m_Name
    matches=[q for q in raw if q['name']==d.m_Name]
    for q in matches:
        if q['rect'] is None and (q['canvas']!=[width,height] or abs(q['pixelsToUnits']-d.m_PixelsToUnits)>.001 or any(abs(a-b)>.00001 for a,b in zip(q['pivot'],[d.m_Pivot.x,d.m_Pivot.y]))):
            synthetic.append({**q,'status':'synthetic-non-equivalent','rejectedSourceIdentity':ident,'reason':'Single-sprite importer dimensions, pivot or PPU differ from original serialized Sprite; same basename does not prove equivalence.'})
    rejected={(q['guid'],q['fileID']) for q in synthetic}
    matches=[q for q in matches if (q['guid'],q['fileID']) not in rejected]
    if len(matches)>1: matches=[q for q in matches if q['rect'] is None or (all(abs(q['rect'][k]-rect[k])<.001 for k in rect) or all(abs(q['rect'][k]-getattr(r,k))<.001 for k in rect))]
    if len(matches)>1: matches=[q for q in matches if q['textureFile']==texture_name+'.png']
    builtin=d.m_Name in ('InputFieldBackground','UISprite','Knob','UnitySplash-cube')
    aliases=len(matches)>1 and all(q['rect'] is None and q['textureFile']==texture_name+'.png' for q in matches)
    if len(matches)!=1 and not aliases and not builtin: errors.append({'identity':ident,'name':d.m_Name,'rawCandidates':matches})
    records.append({'identity':ident,'sourceFile':o.assets_file.name,'pathID':o.path_id,'name':d.m_Name,'png':str(dest),'sha256':hashlib.sha256(dest.read_bytes()).hexdigest(),'rgbaSha256':hashlib.sha256(canvas.tobytes()).hexdigest(),'rect':rect,'canvas':[width,height],'pivot':[d.m_Pivot.x,d.m_Pivot.y],'pixelsToUnits':d.m_PixelsToUnits,'trimPlacement':[x,y,trim.width,trim.height],'textureRectOffset':[rd.textureRectOffset.x,rd.textureRectOffset.y],'textureRect':[r.x,r.y,r.width,r.height],'textureName':texture_name,'packed':settings.packed,'packingMode':int(settings.packingMode),'packingRotation':rot,'rawReferences':matches,'rawReferenceStatus':'engine-builtin-not-exported' if builtin and not matches else 'mapped','alphaBounds':canvas.getchannel('A').getbbox()})
manifest={'source':a.source,'staging':str(stage),'sprites':records,'syntheticNonEquivalentReferences':synthetic,'rawMappingErrors':errors,'count':len(records),'nonzeroTrimPlacementCount':offsets,'packingRotations':dict(rotations),'pixelPolicy':'Exact decoded atlas RGBA crop, one packing-orientation reversal, original canvas padding; no masking/resampling/repainting.','validation':'All atlas/canvas bounds, trim RGBA placement identity and PNG decoded RGBA roundtrip checked; single-sprite alias dimensions/pivot/PPU must equal serialized Sprite.'}
(out/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps({k:v for k,v in manifest.items() if k not in ('sprites','rawMappingErrors')},indent=2));print('mappingErrors',len(errors))
if errors:raise SystemExit(2)
