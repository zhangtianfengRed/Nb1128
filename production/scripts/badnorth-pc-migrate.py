"""PC source import, stable project GUIDs, read-only external source; no Unity.

Default plans only. --write-source imports PC art/canonical animation data.
Per-recipient hierarchy/controller adaptation follows as a separate stage.
"""
import argparse,collections,hashlib,importlib.util,json,re,shutil,uuid
from pathlib import Path

ROOT=Path(__file__).resolve().parents[2]
TARGET=ROOT/'Client/Assets/BadNorthReusable'
REPORT=ROOT/'production/reports/badnorth-pc-20261015'
DEFAULT_SOURCE=Path('D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets')
DEFAULT_SPRITES=Path('D:/BadNorth_PC_Extract/portable-sprites/manifest.json')
GUID=re.compile(r'guid: ([a-fA-F0-9]{32})')
SPRITE=re.compile(r'\{fileID: (213\d+), guid: ([a-f0-9]{32}), type: \d+\}')
NS=uuid.UUID('b9354ace-4550-45d2-9a79-dc591b00db8e')
SPRITE_NS=uuid.UUID('9e5fb0dc-9b49-4bd6-bf48-c3c1e60ee711')
SPRITE_SCRIPT='a262348fd3ac312499ba3ea82fd6a446'
AIM_SOURCE='b464b7a00d2fcdfea6578426f2e1259a'
AIM_TARGET='7b70f6fd270c5e9d8ee76d965d8be4dd'
KEEP={1,4,23,33,95,137,198,199,212,222}
TEXT_SUFFIX={'.prefab','.anim','.controller','.asset','.mat','.shader','.overrideController','.mask'}

def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def read(path):return path.read_text(encoding='utf-8-sig')
def guid(path):
    meta=path.with_suffix(path.suffix+'.meta')
    if meta.exists():return GUID.search(read(meta))[1]
    return uuid.uuid5(NS,path.relative_to(TARGET).as_posix()).hex

def blocks(text):
    return [(int(m[1]),int(m[2]),m[0])for m in re.finditer(r'^--- !u!(\d+) &(-?\d+).*?\n.*?(?=^--- !u!|\Z)',text,re.M|re.S)]

def array_transform(text,key,fn,indent=2):
    spaces=' '*indent;m=re.search(r'^'+spaces+re.escape(key)+r':[^\n]*\n',text,re.M)
    if not m:return text
    end=re.search(r'^ {0,'+str(indent)+r'}\w[^\n]*:',text[m.end():],re.M)
    stop=m.end()+end.start()if end else len(text);body=text[m.end():stop]
    starts=list(re.finditer(r'^'+spaces+'- ',body,re.M))
    if not starts:return text
    items=[body[v.start():starts[n+1].start()if n+1<len(starts)else len(body)]for n,v in enumerate(starts)]
    kept=[v for item in items if(v:=fn(item))]
    return text[:m.start()]+spaces+key+':'+('\n'+''.join(kept)if kept else' []\n')+text[stop:]

def clean_clip(text):
    def curve(item):
        if re.search(r'^    classID: 114$',item,re.M):
            if AIM_SOURCE in item and 'attribute: aimInterpolator'in item:return item.replace(AIM_SOURCE,AIM_TARGET)
            if SPRITE_SCRIPT not in item:return ''
            item=re.sub(r'^    attribute: .*','    attribute: m_Sprite',item,flags=re.M)
            item=item.replace('    classID: 114','    classID: 212')
            item=re.sub(r'^    script: .*','    script: {fileID: 0}',item,flags=re.M)
        return item
    text=array_transform(text,'m_PPtrCurves',curve)
    for key in('m_FloatCurves','m_EditorCurves','m_EulerEditorCurves'):
        text=array_transform(text,key,lambda item:item.replace(AIM_SOURCE,AIM_TARGET)if AIM_SOURCE in item and 'attribute: aimInterpolator'in item else(''if re.search(r'^    classID: 114$',item,re.M)else item))
    def binding(item):
        if re.search(r'^      typeID: 114$',item,re.M):
            if AIM_SOURCE in item and 'attribute: 705548388'in item:return item.replace(AIM_SOURCE,AIM_TARGET)
            if SPRITE_SCRIPT not in item or'isPPtrCurve: 1'not in item:return ''
            item=re.sub(r'^      attribute: .*','      attribute: 0',item,flags=re.M)
            item=re.sub(r'^      script: .*','      script: {fileID: 0}',item,flags=re.M)
            item=item.replace('      typeID: 114','      typeID: 212').replace('      customType: 0','      customType: 23')
        return item
    text=array_transform(text,'genericBindings',binding,4)
    return array_transform(text,'m_Events',lambda item:'')

def clean_controller(text):
    prefix=text[:text.index('--- !u!')];out=[]
    for kind,ident,doc in blocks(text):
        if kind==114:continue
        for key in('m_StateMachineBehaviours','m_Behaviours'):doc=array_transform(doc,key,lambda item:'')
        out.append(doc)
    return prefix+''.join(out)

def save(path,data,meta_source=None):
    path.parent.mkdir(parents=True,exist_ok=True)
    old_guid=guid(path)
    if isinstance(data,bytes):path.write_bytes(data)
    else:path.write_text(data,encoding='utf-8')
    if not path.with_suffix(path.suffix+'.meta').exists():
        if meta_source:
            meta=re.sub(r'^guid: .*','guid: '+old_guid,read(meta_source),flags=re.M)
        else:
            importer='NativeFormatImporter'if path.suffix in('.anim','.mat','.controller','.asset')else'DefaultImporter'
            meta='fileFormatVersion: 2\nguid: '+old_guid+'\n'+importer+':\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
        path.with_suffix(path.suffix+'.meta').write_text(meta,encoding='utf-8')

class Migration:
    def __init__(self,source,sprite_manifest):
        self.source=source;self.sprites=json.loads(read(sprite_manifest))['sprites']
        self.index={};self.orig_guid={}
        for meta in source.rglob('*.meta'):
            match=GUID.search(read(meta))
            if match:self.index[match[1]]=meta.with_suffix('');self.orig_guid[meta.with_suffix('')]=match[1]
        old=json.loads(read(REPORT/'target-baseline/Client/Assets/BadNorthReusable/Manifest.json'))
        previous={p.replace('\\','/'):v for p,v in old['assetPaths'].items()}
        self.paths={};self.remap={}
        for asset,g in self.orig_guid.items():
            rel=asset.relative_to(source).as_posix()
            if rel in previous:out=previous[rel]
            elif rel.startswith('Mesh/'):out='Shared/Models/'+asset.name
            elif rel.startswith('GameObject/'):
                name=asset.stem
                if name.startswith(('English_','Viking_'))or name=='MonoHero':out=f'Characters/{name}/Prefabs/{asset.name}'
                elif name.startswith('Longship_'):out=f'Ships/{name}/Prefabs/{asset.name}'
                elif name.endswith('_Spriteshop'):out=f'CharacterParts/{name}/Prefabs/{asset.name}'
                else:out=f'Environment/{name}/Prefabs/{asset.name}'
            else:out='Shared/'+rel
            self.paths[asset]=TARGET/out;self.remap[g]=guid(TARGET/out)
        self.sprite_refs={};self.sprite_outputs={};self.name_counts=collections.Counter(s['name'].casefold()for s in self.sprites)
        for record in self.sprites:
            name=record['name'];filename=name if self.name_counts[name.casefold()]==1 else name+'__'+re.sub(r'[^A-Za-z0-9_]','_',record['identity'])
            filename=re.sub(r'[^A-Za-z0-9_\-.]','_',filename)
            path=TARGET/'Shared/RebuiltSprites'/(filename+'.png')
            sg=guid(path)if path.with_suffix('.png.meta').exists()else uuid.uuid5(SPRITE_NS,filename).hex
            self.sprite_outputs[record['identity']]=(path,sg,record)
            for ref in record['rawReferences']:self.sprite_refs[(ref['guid'],str(ref['fileID']))]=(sg,record['identity'])
        self.records=[]

    def rewrite(self,text):
        def sprite(match):
            key=(match[2],match[1]);assert key in self.sprite_refs,('unmappedPCsprite',key)
            return '{fileID: 21300000, guid: '+self.sprite_refs[key][0]+', type: 3}'
        text=SPRITE.sub(sprite,text)
        return GUID.sub(lambda m:'guid: '+self.remap.get(m[1],m[1]),text)

    def import_sprites(self):
        template=read(REPORT/'target-baseline/Client/Assets/BadNorthReusable/Shared/RebuiltSprites/Archer0002.png.meta')
        for path,sg,record in self.sprite_outputs.values():
            path.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(record['png'],path)
            meta=re.sub(r'^guid: .*','guid: '+sg,template,flags=re.M)
            meta=re.sub(r'spriteID: \w+','spriteID: '+sg,meta)
            px,py=record['pivot'];meta=re.sub(r'spritePivot: .*',f'spritePivot: {{x: {px}, y: {py}}}',meta)
            meta=re.sub(r'spritePixelsToUnits: .*','spritePixelsToUnits: '+str(record['pixelsToUnits']),meta)
            path.with_suffix('.png.meta').write_text(meta,encoding='utf-8')
            assert sha(path)==record['sha256']
            self.records.append({'kind':'rebuiltSprite','target':path.relative_to(TARGET).as_posix(),'guid':sg,'sourceIdentity':record['identity'],'name':record['name'],'sourceSha256':record['sha256'],'canvas':record['canvas'],'pivot':record['pivot'],'pixelsPerUnit':record['pixelsToUnits']})

    def import_assemblies(self,environment=False):
        entries=[]
        for source in sorted((self.source/'GameObject').glob('*.prefab')):
            if not environment and source.stem!='MonoHero' and not source.stem.endswith('_Spriteshop'):continue
            if environment and (source.stem.startswith(('English_','Viking_','Longship_'))or source.stem=='MonoHero'or source.stem.endswith('_Spriteshop')):continue
            if environment and not any(k in(23,212)for k,i,d in blocks(read(source))):continue
            raw=read(source); docs=blocks(raw); keep={i for k,i,d in docs if k in KEEP}; scripts=[]; output=[]
            for k,i,d in docs:
                if k==114:
                    scripts.append({'fileID':i,'gameObject':re.search(r'm_GameObject: \{fileID: (-?\d+)',d)[1],'yaml':d})
                if k not in KEEP:continue
                if k==1:
                    d=re.sub(r'^  - component: \{fileID: (-?\d+)\}\n',lambda m:m[0]if int(m[1])in keep else'',d,flags=re.M)
                    d=re.sub(r'^  m_Layer: .*','  m_Layer: 0',d,flags=re.M)
                    d=re.sub(r'^  m_TagString: .*','  m_TagString: Untagged',d,flags=re.M)
                if k==212 and not environment:
                    # Sprite-library colors are ordinary RGBA, not encoded unit pixels.
                    d=re.sub(r'(  m_Materials:\n)(?:  - .*\n)+',r'\1  - {fileID: 2100000, guid: '+guid(TARGET/'Shared/PreviewSprite.mat')+', type: 2}\n',d)
                output.append(d)
            target=self.paths[source];save(target,self.rewrite(raw[:raw.index('--- !u!')]+''.join(output)),source.with_suffix('.prefab.meta'))
            meta=target.parent.parent/'Source/PCAssemblyMetadata.json'
            save(meta,json.dumps({'source':str(source),'sourceSha256':sha(source),'preservedHierarchy':True,'originalComponents':scripts},indent=2)+'\n')
            entries.append({'name':source.stem,'prefab':target.relative_to(TARGET).as_posix(),'metadata':meta.relative_to(TARGET).as_posix(),'classification':'static composition template; source has no Animator','renderers':sum(k==212 for k,i,d in docs)})
        save(TARGET/('PCEnvironmentCatalog.json'if environment else'PCAssemblyCatalog.json'),json.dumps({'schemaVersion':1,'assemblies':entries},indent=2)+'\n')
        print('PC ASSEMBLIES:',len(entries),sum(x['renderers']for x in entries),'renderers')

    def import_source(self):
        self.import_sprites()
        for kind,pattern in [('Texture2D','*.png'),('Mesh','*.asset'),('AnimationClip','*.anim'),('AnimatorController','*.controller')]:
            for source in sorted((self.source/kind).glob(pattern)):
                target=self.paths[source]
                if source.suffix=='.png':data=source.read_bytes()
                else:
                    data=read(source)
                    if source.suffix=='.anim':data=clean_clip(data)
                    elif source.suffix=='.controller':data=clean_controller(data)
                    data=self.rewrite(data)
                save(target,data,source.with_suffix(source.suffix+'.meta'))
                self.records.append({'kind':kind,'source':source.relative_to(self.source).as_posix(),'target':target.relative_to(TARGET).as_posix(),'sourceSha256':sha(source),'targetSha256':sha(target),'sourceGuid':self.orig_guid[source],'guid':guid(target),'preservedTargetGuid':(REPORT/'target-baseline'/target.relative_to(ROOT)).exists()})
        save(TARGET/'PCImportSourceManifest.json',json.dumps({'source':str(self.source),'sourceUnity':'2018.3/2018.4 PC','records':self.records},indent=2)+'\n')
        (REPORT/'source-layer-import.json').write_text(json.dumps({'records':self.records,'source':str(self.source)},indent=2)+'\n')
        print('PC SOURCE IMPORT:',dict(collections.Counter(r['kind']for r in self.records)))

def main():
    p=argparse.ArgumentParser();p.add_argument('--source',type=Path,default=DEFAULT_SOURCE);p.add_argument('--sprites',type=Path,default=DEFAULT_SPRITES);p.add_argument('--write-source',action='store_true');p.add_argument('--write-assemblies',action='store_true');p.add_argument('--write-environment',action='store_true');a=p.parse_args()
    migration=Migration(a.source,a.sprites)
    if a.write_source:migration.import_source()
    elif a.write_assemblies:migration.import_assemblies()
    elif a.write_environment:migration.import_assemblies(environment=True)
    else:print('READY: raw assets',len(migration.paths),'sprites',len(migration.sprite_outputs),'raw sprite aliases',len(migration.sprite_refs),'stable target GUID mapping built; no project writes')

if __name__=='__main__':main()
