"""Independent all-sprite check using top-left decoded atlases, not SpriteHelper/get_image."""
from pathlib import Path
import sys,json,hashlib,re,collections
W=Path('C:/Users/admin/Documents/Codex/2026-10-13/jian/work')
sys.path[:0]=[str(W/'latest'),str(W/'python_libs')]
import UnityPy
from UnityPy.export.Texture2DConverter import get_image_from_texture2d
from PIL import Image
OUT=Path(__file__).resolve().parent
STAGE=Path('D:/BadNorth_PC_Extract')
manifest=json.loads((STAGE/'portable-sprites/manifest.json').read_text())
rows={r['identity']:r for r in manifest['sprites']}
assert len(rows)==1043
env=UnityPy.load(manifest['source'])
cache={};count=0;aliases=[];builtins=[];keys={};invisible_rgb=0
def texture(ptr):
    reader=ptr.read();key=(reader.object_reader.assets_file.name,reader.object_reader.path_id)
    if key not in cache:cache[key]=get_image_from_texture2d(reader,True).convert('RGBA')
    return cache[key]
for obj in env.objects:
    if obj.type.name!='Sprite':continue
    d=obj.read();ident=f'{obj.assets_file.name}:{obj.path_id}';r=rows[ident];count+=1
    assert r['name']==d.m_Name
    assert r['canvas']==[round(d.m_Rect.width),round(d.m_Rect.height)]
    assert r['pivot']==[d.m_Pivot.x,d.m_Pivot.y] and r['pixelsToUnits']==d.m_PixelsToUnits and d.m_PixelsToUnits>0,ident
    rd=d.m_RD
    if d.m_SpriteAtlas:rd=next(v for k,v in d.m_SpriteAtlas.read().m_RenderDataMap if k==d.m_RenderDataKey)
    assert ((rd.settingsRaw>>2)&15)==0,'Nonzero rotation needs independent branch'
    atlas=texture(rd.texture)
    if rd.alphaTexture:
        alpha=texture(rd.alphaTexture);atlas=Image.merge('RGBA',(*atlas.split()[:3],alpha.split()[0]))
    tr=rd.textureRect
    box=(round(tr.x),atlas.height-round(tr.y+tr.height),round(tr.x+tr.width),atlas.height-round(tr.y))
    trim=atlas.crop(box)
    x=round(rd.textureRectOffset.x);y=round(d.m_Rect.height)-round(rd.textureRectOffset.y)-trim.height
    expected=Image.new('RGBA',tuple(r['canvas']));expected.paste(trim,(x,y))
    actual=Image.open(r['png']).convert('RGBA')
    assert actual.size==expected.size and actual.tobytes()==expected.tobytes(),ident
    assert hashlib.sha256(actual.tobytes()).hexdigest()==r['rgbaSha256'],ident
    if any(a==0 and (rr or g or b) for rr,g,b,a in trim.getdata()):invisible_rgb+=1
    refs=r['rawReferences']
    if not refs:
        assert r['rawReferenceStatus']=='engine-builtin-not-exported' and d.m_Name in ('InputFieldBackground','UISprite','Knob','UnitySplash-cube'),ident
        builtins.append({'identity':ident,'name':d.m_Name})
    elif len(refs)>1:aliases.append({'identity':ident,'name':d.m_Name,'refs':len(refs)})
    for ref in refs:
        key=(ref['guid'],ref['fileID'])
        assert key not in keys or keys[key]==ident,(ident,'ambiguous raw ref',key)
        keys[key]=ident
assert count==len(rows)
raw={}
for meta in (STAGE/'raw-export/ExportedProject/Assets').rglob('*.png.meta'):
    raw[re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1]]=meta.with_suffix('')
alias_mismatches=[]
for alias in aliases:
    r=rows[alias['identity']];actual=Image.open(r['png']).convert('RGBA')
    for ref in r['rawReferences']:
        exported=Image.open(raw[ref['guid']]).convert('RGBA')
        if exported.size!=actual.size or exported.tobytes()!=actual.tobytes():
            alias_mismatches.append({'name':r['name'],'guid':ref['guid'],'fileID':ref['fileID'],'rawPath':str(raw[ref['guid']]),'rawSize':exported.size,'spriteCanvas':actual.size})
for alias in alias_mismatches:
    alias['yamlConsumers']=[]
    for p in (STAGE/'raw-export/ExportedProject/Assets').rglob('*'):
        if p.suffix in ('.prefab','.unity','.asset','.controller','.anim','.mat') and alias['guid'] in p.read_text(encoding='utf-8-sig'):
            alias['yamlConsumers'].append(str(p))
fractional=[r['name'] for r in rows.values() if r['rect']['width']!=round(r['rect']['width']) or r['rect']['height']!=round(r['rect']['height'])]
result={'sourceSprites':count,'allPixelCanvasesMatchDirectTextureDecode':True,'metadataPivotPPUMatch':True,'packedRotations':{'0':count},'rawReferenceCount':len(keys),'aliases':aliases,'nonEquivalentRawAliases':alias_mismatches,'builtins':builtins,'fractionalRectSprites':fractional,'spritesWithPreservedRgbUnderZeroAlpha':invisible_rgb,'textureDecodeCount':len(cache),'boundary':'No Unity import/render test. Rotation branches 1–4 are unused in this source and not claimed tested. Ten UI logo sprites have fractional original rectangles; rounded PNG dimensions alone do not preserve exact world extents, so consumers must retain the manifest original rect.'}
(OUT/'reviewer-sprite-results.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
