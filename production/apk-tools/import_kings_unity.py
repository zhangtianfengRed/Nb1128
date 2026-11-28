"""Import verified HD source data without invoking Unity or any compiler."""
import pathlib,json,uuid,shutil,hashlib,sys,re
PROJECT=pathlib.Path(r'D:\Nb\Client'); SOURCE=pathlib.Path(r'D:\kings-league')
REPORT=pathlib.Path(r'D:\Nb\production\reports\kings-league-editor-browser-20261020')
NS=uuid.UUID('11f34680-c2af-4b0c-85af-9020c1c8ce53')
# Verified against all attachment requests in all 151 original Spine 3.6 binaries.
# These 17 authoring packages depend on the original shared training atlas.
SHARED_TRAINING_IDS=frozenset('auriol daphne darqul dion fae fraylix garroth gwynelle kiyo maxwell ophelia peanut raulin sella tyshia vespir warrior_infernal'.split())
SHARED_TRAINING=PROJECT/'Assets/KingsLeague/Shared/TrainingElements'
def guid(path):return uuid.uuid5(NS,path.relative_to(PROJECT).as_posix()).hex
def meta(path,kind='TextScriptImporter'):
    p=path.with_name(path.name+'.meta')
    if p.exists():return
    prefix=f'fileFormatVersion: 2\nguid: {guid(path)}\n'
    if path.is_dir():text=prefix+'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    elif kind=='TextureImporter':text=prefix+'''TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMasterTextureLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 4096
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 0
  spriteTessellationDetail: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 4096
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: KingsLeague original PMA pixels - do not alpha bleed
  assetBundleName: 
  assetBundleVariant: 
'''
    else:text=prefix+kind+':\n  externalObjects: {}\n'+('  mainObjectFileID: 11400000\n' if kind=='NativeFormatImporter' else '')+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    p.write_text(text,encoding='utf-8')
def copy(src,dst,kind='TextScriptImporter'):
    dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(src,dst);meta(dst,kind)
    return {'path':dst.relative_to(PROJECT).as_posix(),'guid':guid(dst),'sha256':hashlib.sha256(dst.read_bytes()).hexdigest(),'bytes':dst.stat().st_size}

def import_shared_training():
    source=SOURCE/'Resources/Android/training_element_atlas_hd.asset'
    copy(source/'training_element.atlas.txt',SHARED_TRAINING/'training_element.atlas.bytes')
    copy(source/'training_element.png',SHARED_TRAINING/'training_element.png','TextureImporter')
    meta(SHARED_TRAINING)

def shared_training_refs(name):
    if name not in SHARED_TRAINING_IDS:return [],[]
    files=[]
    for filename in ('training_element.atlas.bytes','training_element.png'):
        asset=SHARED_TRAINING/filename
        if not asset.is_file() or not asset.with_name(asset.name+'.meta').is_file():
            raise FileNotFoundError(f'{name} needs {asset}; run the source import before --definitions')
        # Preserve an existing meta GUID rather than replacing resource identity.
        actual_guid=re.search(r'^guid: (\w+)',asset.with_name(asset.name+'.meta').read_text(),re.M)[1]
        files.append({'path':asset.relative_to(PROJECT).as_posix(),'guid':actual_guid})
    return [files[0]],[files[1]]
def definitions():
    material=PROJECT/'Assets/KingsLeague/Shared/KingsLeaguePMA.mat'
    material_guid=re.search(r'^guid: (\w+)',material.with_name(material.name+'.meta').read_text(),re.M)[1]
    imported=json.loads((REPORT/'import-manifest.json').read_text())
    for p in imported:
        name=p['id'];dst=PROJECT/p['path'];asset=PROJECT/p['definition_path']
        category='Portrait' if 'avatar' in name else 'Environment' if any(t in name for t in ['banner','flag','dungeon_','quest_town_','wagon','village_league_tree','violetfair_tournament_']) else 'Effect' if name.startswith(('skill_','projectiles')) else 'Character'
        skeleton=next(f for f in p['files'] if f['path'].endswith('skeleton.bytes'))
        atlases=[f for f in p['files'] if f['path'].endswith('.atlas.bytes')]
        textures=[f for f in p['files'] if f['path'].endswith('.png')]
        shared_atlases,shared_textures=shared_training_refs(name)
        atlases+=shared_atlases;textures+=shared_textures
        text='''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: 1d72f85c9b514709b9285e6e36839a01, type: 3}
  m_Name: '''+name+'''
  m_EditorClassIdentifier: 
  characterId: '''+name+'''
  displayName: '''+name.replace('_',' ').title()+'''
  category: '''+category+f'''
  skeletonBinary: {{fileID: 4900000, guid: {skeleton['guid']}, type: 3}}
  atlasFiles:
'''
        text+=''.join(f"  - {{fileID: 4900000, guid: {a['guid']}, type: 3}}\n" for a in atlases)
        text+='  textures:\n'+''.join(f"  - {{fileID: 2800000, guid: {t['guid']}, type: 3}}\n" for t in textures)
        text+=f'  material: {{fileID: 2100000, guid: {material_guid}, type: 2}}\n  scale: 0.01\n'
        asset.write_text(text,encoding='utf-8');meta(asset,'NativeFormatImporter')
        p['definition_sha256']=hashlib.sha256(asset.read_bytes()).hexdigest()
    (REPORT/'import-manifest.json').write_text(json.dumps(imported,indent=2),encoding='utf-8')
    print('Generated',len(imported),'character definitions; material',material_guid)
def main():
    packages=[p for p in json.loads((SOURCE/'Reports/character_validation.json').read_text())['packages'] if p['variant']=='hd']
    assert len(packages)==151
    import_shared_training()
    imported=[]
    for p in packages:
        name=p['character'];src=SOURCE/'EditorReady/Spine'/name/'hd';dst=PROJECT/'Assets/KingsLeague/Library'/name
        files=[copy(src/p['skeletons'][0],dst/'skeleton.bytes')]
        for atlas in p['atlases']:files.append(copy(src/atlas,dst/(atlas.removesuffix('.atlas.txt')+'.atlas.bytes')))
        for texture in sorted(src.glob('*.png')):files.append(copy(texture,dst/texture.name,'TextureImporter'))
        imported.append({'id':name,'path':dst.relative_to(PROJECT).as_posix(),'definition_path':(dst/(name+'.asset')).relative_to(PROJECT).as_posix(),'definition_guid':guid(dst/(name+'.asset')),'files':files,'source_quality':'hd','version':p['spine_versions'][0]})
    for folder in [PROJECT/'Assets/KingsLeague',*(PROJECT/'Assets/KingsLeague/Library').rglob('*')]:
        if folder.is_dir():meta(folder)
    meta(PROJECT/'Assets/KingsLeague/Library')
    REPORT.mkdir(parents=True,exist_ok=True)
    (REPORT/'import-manifest.json').write_text(json.dumps(imported,indent=2),encoding='utf-8')
    print('Imported',len(imported),'groups;',sum(len(p['files']) for p in imported),'files;',sum(f['bytes'] for p in imported for f in p['files']),'bytes; no Unity invocation')
if __name__=='__main__':
    if '--definitions' in sys.argv:definitions()
    else:main()
