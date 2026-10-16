"""Create-only serialized palette fixture. No Unity/editor execution."""
from pathlib import Path
import importlib.util, json, re, hashlib, uuid
import numpy as np

ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('model',ROOT/'production/scripts/badnorth-palette-verify.py')
m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
A=m.ASSETS; OUT=A/'GeneratedHeroes/Palette_Demo'
def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'BadNorthPaletteDemo/'+name).hex
def meta(path,importer='NativeFormatImporter',fileid=None,folder=False):
    text='fileFormatVersion: 2\nguid: '+guid(str(path.relative_to(OUT)))+'\n'
    if folder:text+='folderAsset: yes\n'
    text+=importer+':\n  externalObjects: {}\n'
    if fileid:text+='  mainObjectFileID: '+str(fileid)+'\n'
    text+='  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    path.with_name(path.name+'.meta').write_text(text)
def main():
    if OUT.exists():raise SystemExit('Refusing to overwrite existing Palette_Demo; create-only fixture')
    src=A/'GeneratedHeroes/Variants_Hero_Standard'
    pixels=m.image(src/'Parts.png');factor=np.ones(4);offset=np.zeros(4);tiling=np.array([128,128,1,1])
    inv=json.loads((m.OUT/'reviewer-body-frame-inventory.json').read_text())['bodies']
    sprites=[ROOT/p for p in next(r for r in inv if r['role']=='English_Standard')['spriteAssets']]
    active=m.body_coverage(pixels.shape,sprites,offset,tiling);labels,slots=m.partition(pixels,active,factor)
    selected=max(range(len(slots)),key=lambda i:len(slots[i]['members']))
    members=slots[selected]['members'];h=2166136261
    for p in sorted(members):h=((h^int(p))*16777619)&0xffffffff
    # Matches C# source identity: composed body content, invariant numeric
    # strings and complete baseline Color32 bytes (Unity bottom-up order).
    raw=np.rint(pixels*255).astype('uint8').tobytes()
    digest=hashlib.sha256(raw).hexdigest().upper();bytehash='-'.join(digest[i:i+2]for i in range(0,64,2))
    identitytext='|128x128|_PartTex|0|0|0|0|128|128|1|1|1|1|1|'+bytehash
    identity=hashlib.sha256(identitytext.encode()).hexdigest().upper()[:20]
    key='BodyAnim/BodySprite/BodySprite|0|'+identity+'|'+str(min(members))+'|'+format(h,'08x')
    target=[.1,.65,.95];result,newfactor=m.apply(pixels,factor,labels,slots,{selected:target})
    assert np.array_equal(result[:,:,3],pixels[:,:,3])
    OUT.mkdir();meta(OUT,'DefaultImporter',folder=True)
    tex=OUT/'PaletteLookup.asset';texguid=guid(tex.name)
    data=np.asarray(result,dtype='<f4').tobytes().hex()
    tex.write_text('''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!28 &2800000
Texture2D:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Palette_Demo_Lookup
  serializedVersion: 2
  m_Width: 128
  m_Height: 128
  m_CompleteImageSize: 262144
  m_TextureFormat: 20
  m_MipCount: 1
  m_IsReadable: 1
  m_StreamingMipmaps: 0
  m_StreamingMipmapsPriority: 0
  m_AlphaIsTransparency: 0
  m_ImageCount: 1
  m_TextureDimension: 2
  m_TextureSettings:
    serializedVersion: 2
    m_FilterMode: 1
    m_Aniso: 1
    m_MipBias: 0
    m_WrapU: 1
    m_WrapV: 1
    m_WrapW: 1
  m_LightmapFormat: 0
  m_ColorSpace: 0
  image data: 262144
  _typelessdata: '''+data+'''
  m_StreamData:
    offset: 0
    size: 0
    path: 
''');meta(tex,fileid=2800000)
    sm=src/'Materials/Variants_Hero_Standard_Body.mat';mattext=sm.read_text();oldmatguid=re.search(r'^guid: (\w+)',sm.with_name(sm.name+'.meta').read_text(),re.M)[1]
    mattext=re.sub(r'(_PartTex:\n\s+m_Texture: \{fileID: 2800000, guid: )\w+',r'\g<1>'+texguid,mattext)
    mattext=mattext.replace('m_Name: Variants_Hero_Standard_Body','m_Name: Palette_Demo_Body')
    mat=OUT/'PaletteBody.mat';mat.write_text(mattext);meta(mat,fileid=2100000)
    pf=OUT/'Palette_Demo_Animated.prefab';pftext=(src/'Variants_Hero_Standard_Animated.prefab').read_text().replace(oldmatguid,guid(mat.name)).replace('m_Name: Variants_Hero_Standard','m_Name: Palette_Demo')
    pf.write_text(pftext);meta(pf,fileid=100100000)
    recipe=json.loads((src/'Recipe.json').read_text());recipe.update(version=4,name='Palette_Demo',palette=[dict(key=key,color=dict(r=target[0],g=target[1],b=target[2],a=1))])
    recipe.pop('bannerInvertMotif',None);rp=OUT/'Recipe.json';rp.write_text(json.dumps(recipe,indent=2));meta(rp,'TextScriptImporter')
    from PIL import Image,ImageDraw
    imgs=[]
    for arr,title in [(pixels,'Original source'),(result,'One block cyan')]:
      im=Image.fromarray(np.rint(np.clip(arr[::-1,:,:3],0,1)*255).astype('uint8')).resize((384,384));ImageDraw.Draw(im).text((5,5),title,fill='black');imgs.append(im)
    sheet=Image.new('RGB',(768,384));sheet.paste(imgs[0],(0,0));sheet.paste(imgs[1],(384,0));sheet.save(m.OUT/'palette-demo-lookup.png')
    decoded=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',tex.read_text())[1]),dtype='<f4').reshape(128,128,4)
    assert np.array_equal(decoded[:,:,3],pixels[:,:,3].astype('float32'))
    refs=re.findall(r'guid: (\w+)',pftext+mattext);index=set(m.INDEX)|{guid(tex.name),guid(mat.name)};assert all(g in index or set(g)=={'0'} for g in refs)
    report=dict(note='Offline serialized fixture; not Unity Save or import/play test',source=str(src),target=str(OUT),slots=len(slots),selected=selected,key=key,sourceIdentity=identity,seedPixels=len(members),format='RGBAFloat (20)',imageBytes=len(bytes.fromhex(data)),alphaExactFloat32=True,referenceClosure=True,files={p.name:hashlib.sha256(p.read_bytes()).hexdigest()for p in OUT.iterdir()if p.is_file()})
    (m.OUT/'palette-demo-validation.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
