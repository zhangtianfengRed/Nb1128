"""Native whole-body encoded Priest authoring. Original sprites/clips/SDF stay read-only."""
import importlib.util
import json
import math
import re
import zlib
from pathlib import Path
from PIL import Image

S=importlib.util.spec_from_file_location('priestutils',Path(__file__).with_name('badnorth-create-priest.py'))
P=importlib.util.module_from_spec(S);S.loader.exec_module(P)
I=P.I; DEST=P.DEST
SOURCE=I.SOURCES/'English_Spear'
REPORT=I.ROOT/'production/reports/badnorth-priest-20261014/native-puzzle-rebuild'
BODY_PATH='BodyAnim/BodySprite/BodySprite'
WEAPON_PATH='BounceAnim/SpearAim/SpearAnim/Spear_0'

def add_sigil_curve(text,action):
    keys=[(0,0),(.07,.8),(.18,.4),(.3,0)] if action=='Heal' else [(0,0)]
    curve='  - curve:\n      serializedVersion: 2\n      m_Curve:\n'
    for t,a in keys:
        curve+='      - serializedVersion: 3\n        time: %s\n        value: %s\n        inSlope: 0\n        outSlope: 0\n        tangentMode: 0\n        weightedMode: 0\n        inWeight: 0.33333334\n        outWeight: 0.33333334\n'%(number(t),number(a))
    curve+='      m_PreInfinity: 2\n      m_PostInfinity: 2\n      m_RotationOrder: 4\n    attribute: m_Color.a\n    path: HealSigil\n    classID: 212\n    script: {fileID: 0}\n'
    for section in ('m_FloatCurves','m_EditorCurves'):
        m=re.search(r'^  '+section+r':(.*?)(?=^  m_)',text,re.M|re.S)
        content='\n' if m[1].strip()=='[]' else m[1]
        text=text[:m.start(1)]+content+curve+text[m.end(1):]
    binding='    - serializedVersion: 2\n      path: %s\n      attribute: %s\n      script: {fileID: 0}\n      typeID: 212\n      customType: 0\n      isPPtrCurve: 0\n      isIntCurve: 0\n      isSerializeReferenceCurve: 0\n'%(zlib.crc32(b'HealSigil'),zlib.crc32(b'm_Color.a'))
    return text.replace('    pptrCurveMapping:',binding+'    pptrCurveMapping:',1)

def number(x):
    return ('-Infinity' if x<0 else 'Infinity') if math.isinf(x) else '%.9g'%x

def values(s):
    return tuple(float(x.replace('Infinity','inf')) for x in re.findall(r': ([-+\w.]+)',s)) if s.startswith('{') else (float(s.replace('Infinity','inf')),)

def formatted(v, original):
    return '{'+', '.join('%s: %s'%(c,number(x)) for c,x in zip('xyzw',v))+'}' if original.startswith('{') else number(v[0])

def remap_clip(text, action, mapping, segment=None, reverse=False):
    """Time-map all runtime/editor Hermite and PPtr keys with exact tangent chain rule.

    mapping returns (newTime, dNew/dOld left, dNew/dOld right). Segment boundaries
    for Heal and Hit are actual original key times, so no invented poses needed.
    """
    def curve(match):
        content=match[0]
        pattern=r'^      - serializedVersion: 3\n.*?(?=^      - serializedVersion: 3|^      m_PreInfinity:)'
        keys=list(re.finditer(pattern,content,re.M|re.S))
        if not keys:return content
        out=[]
        for key in keys:
            block=key[0]; t=float(re.search(r'        time: (.*)',block)[1])
            if segment and not segment[0]-1e-7<=t<=segment[1]+1e-7:continue
            nt,dl,dr=mapping(t)
            block=re.sub(r'        time: .*','        time: '+number(nt),block)
            for field,d in [('inSlope',dl),('outSlope',dr)]:
                block=re.sub(r'(        '+field+r': )([^\n]+)',lambda m:m[1]+formatted(tuple(x/d for x in values(m[2])),m[2]),block)
            out.append((nt,block))
        if reverse:
            # Short native recoil then exact return. Reverse slopes as time reverses.
            for nt,block in list(out)[-2::-1]:
                oldin=re.search(r'        inSlope: (.*)',block)[1]; oldout=re.search(r'        outSlope: (.*)',block)[1]
                block=re.sub(r'        time: .*','        time: '+number(.3-nt),block)
                block=re.sub(r'        inSlope: .*','        inSlope: '+formatted(tuple(-x for x in values(oldout)),oldout),block)
                block=re.sub(r'        outSlope: .*','        outSlope: '+formatted(tuple(-x for x in values(oldin)),oldin),block)
                out.append((.3-nt,block))
        if not out:
            # A curve starting after the truncated Fall interval is intentionally
            # held at its first original value; no full-collapse keys survive.
            block=keys[0][0]
            block=re.sub(r'        time: .*','        time: 0',block)
            for field in ('inSlope','outSlope'):
                block=re.sub(r'(        '+field+r': )([^\n]+)',lambda m:m[1]+formatted(tuple(0 for _ in values(m[2])),m[2]),block)
            out=[(0,block)]
        return content[:keys[0].start()]+''.join(b for _,b in sorted(out))+content[keys[-1].end():]
    text=re.sub(r'      m_Curve:\n.*?      m_PreInfinity:.*?\n',curve,text,flags=re.S)
    def pointers(match):
        content=match[0]; blocks=list(re.finditer(r'^    - time: .*\n      value: .*\n',content,re.M)); out=[]
        for key in blocks:
            block=key[0];t=float(re.search(r'time: (.*)',block)[1])
            if segment and not segment[0]-1e-7<=t<=segment[1]+1e-7:continue
            nt,_,_=mapping(t);out.append((nt,re.sub(r'time: .*','time: '+number(nt),block)))
        if reverse:
            for nt,block in list(out)[-2::-1]:out.append((.3-nt,re.sub(r'time: .*','time: '+number(.3-nt),block)))
        return content[:blocks[0].start()]+''.join(b for _,b in sorted(out))+content[blocks[-1].end():] if blocks else content
    text=re.sub(r'^  m_PPtrCurves:.*?(?=^  m_SampleRate:)',pointers,text,flags=re.M|re.S)
    if action=='Hit':
        section=re.search(r'^  m_PPtrCurves:.*?(?=^  m_SampleRate:)',text,re.M|re.S)
        framekeys=list(re.finditer(r'      value: \{fileID: 21300000, guid: (\w+), type: 3\}',section[0]))
        content=section[0]
        for key in reversed([framekeys[0],framekeys[-1]]):
            content=content[:key.start(1)]+'a25b55992df756d3bed3c2077c2a1f02'+content[key.end(1):]
        text=text[:section.start()]+content+text[section.end():]
    pptr=text.split('  m_PPtrCurves:',1)[1].split('  m_SampleRate:',1)[0]
    mapping_values=re.findall(r'^      value: (.*)$',pptr,re.M)
    text=re.sub(r'^    pptrCurveMapping:.*?(?=^  m_AnimationClipSettings:)',
        '    pptrCurveMapping:'+ ('\n'+''.join('    - '+value+'\n' for value in mapping_values) if mapping_values else ' []\n'),text,flags=re.M|re.S)
    text=I.set_scalar(text,'m_Name','Priest_'+action)
    length,loop=P.ACTIONS[action]
    text=re.sub(r'^    m_StopTime: .*','    m_StopTime: '+number(length),text,flags=re.M)
    text=re.sub(r'^    m_LoopTime: .*','    m_LoopTime: '+str(int(loop)),text,flags=re.M)
    return text

def clips():
    provenance={}
    for action in P.ACTIONS:
        original={'Cast':'Spearman_Attack','Heal':'Spearman_Attack','Hit':'Archer_Fall','Death':'Spearman_Death'}.get(action,'Spearman_'+action)
        path=SOURCE/('Animations/'+original+'.anim');text=path.read_text(encoding='utf-8-sig')
        if action=='Cast':
            mapping=lambda t:(t*5/3 if t<=.3 else .5+(t-.3)*1.5,5/3 if t<=.3 else 1.5,5/3 if t<.3 else 1.5)
            text=remap_clip(text,action,mapping)
        elif action=='Heal':text=remap_clip(text,action,lambda t:((t-.3)*1.5,1.5,1.5),(.3,.5))
        elif action=='Hit':text=remap_clip(text,action,lambda t:(t*.9,.9,.9),(0,1/6),True)
        else:text=remap_clip(text,action,lambda t:(t,1,1))
        P.save(DEST/('Animations/Priest_'+action+'.anim'),add_sigil_curve(text,action))
        provenance[action]={'source':str(path.relative_to(I.ROOT)).replace('\\','/'),'sourceSha256':I.digest(path.read_bytes()),'duration':P.ACTIONS[action][0],'policy':'unchanged native curves and frames' if action in ('Idle','Run','Walk','Death') else 'native thrust retimed release .3 to .5; recovery .5 to .8' if action=='Cast' else 'same native thrust recovery .3-.5 mapped to 0-.3' if action=='Heal' else 'early native Fall 0..1/6 then reverse, no full collapse'}
    return provenance

def textures():
    color=DEST/'Texture2D/PriestNativeColor.png';staff=DEST/'Texture2D/PriestNativeStaff.png'
    image=Image.open(staff).convert('RGBA');bbox=image.getchannel('A').point(lambda a:255 if a>=128 else 0).getbbox()
    # Full image remains intact. Logical pivot lies on the visible shaft ~20%
    # along its occupied length, matching native spear's butt/grip relationship.
    px=.5;py=(image.height-bbox[3]+.20232554*(bbox[3]-bbox[1]))/image.height
    ppu=(bbox[3]-bbox[1])/.52
    template=(I.ASSETS/'BadNorthReusable/Shared/RebuiltSprites/Archer0002.png.meta').read_text()
    template=re.sub(r'^guid: .*','guid: '+P.guid(staff),template,flags=re.M)
    template=re.sub(r'sRGBTexture: 0','sRGBTexture: 1',template)
    template=re.sub(r'spritePivot: .*','spritePivot: {x: %s, y: %s}'%(px,number(py)),template)
    template=re.sub(r'spritePixelsToUnits: .*','spritePixelsToUnits: '+number(ppu),template)
    template=re.sub(r'alphaIsTransparency: 0','alphaIsTransparency: 1',template)
    template=re.sub(r'maxTextureSize: \d+','maxTextureSize: 2048',template)
    template=re.sub(r'spriteID: \w+','spriteID: '+P.guid(staff),template)
    staff.with_suffix('.png.meta').write_text(template)
    color_meta=template.replace(P.guid(staff),P.guid(color))
    color_meta=re.sub(r'textureType: 8','textureType: 0',color_meta)
    color_meta=re.sub(r'spriteMode: 1','spriteMode: 0',color_meta)
    color_meta=re.sub(r'alphaIsTransparency: 1','alphaIsTransparency: 0',color_meta)
    color.with_suffix('.png.meta').write_text(color_meta)
    return {'colorSha256':I.digest(color.read_bytes()),'staffSha256':I.digest(staff.read_bytes()),'staffOpaqueBBoxTopOrigin':bbox,'staffPivot':[px,py],'staffPixelsPerUnit':ppu,'staffLength':.52}

def materials():
    shader=(I.ASSETS/'BadNorthReusable/Shared/Shader/Unlit_ColoredCharacter.shader').read_text()
    shader=shader.replace('BadNorthReusable/Unlit/ColoredCharacter','BadNorthReusable/Priest/NativeEncoded')
    shader=shader.replace('_PartTex ("Character parts", 2D)', '_ColorTex ("Priest RGB only, complete 128 domain", 2D) = "white" {}\n        _PartTex ("Original shape SDF", 2D)')
    shader=shader.replace('sampler2D _MainTex, _PartTex;','sampler2D _MainTex, _PartTex, _ColorTex;')
    shader=shader.replace('float2 uv:TEXCOORD0; };','float2 uv:TEXCOORD0; fixed4 color:COLOR; };',1)
    shader=shader.replace('float2 uv:TEXCOORD0; };','float2 uv:TEXCOORD0; fixed4 color:COLOR; };',1)
    shader=shader.replace('o.uv = v.uv;','o.uv = v.uv;\n                o.color = v.color;')
    shader=shader.replace('* _Tint.a;','* _Tint.a * i.color.a;')
    shader=shader.replace('fixed3 rgb = part.rgb * (1 + encoded.b) * _Tint.rgb;','// New image alpha never affects native shape. Full RG domain includes edge pixels beyond x64.\n                fixed3 color = tex2D(_ColorTex, encoded.rg).rgb;\n                fixed3 rgb = color * (1 + encoded.b) * _Tint.rgb * i.color.rgb;')
    native=DEST/'Material/PriestNative.shader';P.save(native,shader,'ShaderImporter')
    body=DEST/'Material/Priest_Body.mat';text=body.read_text()
    text=I.set_scalar(text,'m_Shader','{fileID: 4800000, guid: %s, type: 3}'%P.guid(native))
    texture_block=''
    for name,guid in [('_PartTex','2f092d9730e55da591a41f4975d16c85'),('_ColorTex',P.guid(DEST/'Texture2D/PriestNativeColor.png'))]:
        texture_block+='    - %s:\n        m_Texture: {fileID: 2800000, guid: %s, type: 3}\n        m_Scale: {x: 1, y: 1}\n        m_Offset: {x: 0, y: 0}\n'%(name,guid)
    text=re.sub(r'    - _PartTex:.*?(?=    m_Ints:)', '',text,flags=re.S)
    text=text.replace('    m_Ints: []',texture_block+'    m_Ints: []')
    text=re.sub(r'^    - _(PartOffset|PartTexTiling):.*\n','',text,flags=re.M)
    text=text.replace('    m_Colors:\n','    m_Colors:\n    - _PartOffset: {r: 256, g: 128, b: 0, a: 0}\n    - _PartTexTiling: {r: 128, g: 128, b: 1, a: 1}\n')
    P.save(body,text)

def prefab():
    docs=I.documents((SOURCE/'Prefabs/English_Spear.prefab').read_text(encoding='utf-8-sig'))
    names=I.gameobjects(docs);oldroot=names['English_Spear'];root=I.transform(docs,oldroot)
    removed={i for i,(k,d) in docs.items() if k==114 and 'guid: '+I.PREVIEW in d}
    # Shadow binding nodes remain, but its renderer is redundant with the wrapper.
    removed|={i for i,(k,d) in docs.items() if k==212 and I.reference(d,'m_GameObject')==names['Shadow']}
    sigilgo=docs[names['Spear_0']][1]
    sigiltransform=docs[I.transform(docs,names['Spear_0'])][1]
    sigilrenderer=next(d for k,d in docs.values()if k==212 and I.reference(d,'m_GameObject')==names['Spear_0'])
    out=[]
    for ident,(kind,doc) in docs.items():
        if ident in removed:continue
        if kind==1:
            for item in removed:doc=doc.replace('  - component: {fileID: %s}\n'%item,'')
        if ident==oldroot:
            doc=I.set_scalar(doc,'m_Name','Priest');doc=doc.replace('  m_Layer:', '  - component: {fileID: 11402}\n  m_Layer:',1)
        if kind==95:doc=I.set_scalar(doc,'m_Controller','{fileID: 9100000, guid: %s, type: 2}'%P.guid(DEST/'Prefabs/Priest_Preview.controller'))
        if kind==114 and 'guid: '+I.CHARACTER in doc:
            doc=re.sub(r'^  actions:.*?(?=^  defaultLayerWeights:)','  actions:\n'+''.join('  - Priest_%s\n'%a for a in P.ACTIONS)+'  actionLayers: '+'00000000'*7+'\n  actionStatePaths:\n'+''.join('  - Base Layer.Priest_%s\n'%a for a in P.ACTIONS),doc,flags=re.M|re.S)
            doc=I.set_scalar(doc,'defaultAction','Priest_Idle');doc=I.set_scalar(doc,'playDefaultOnEnable','0')
            doc=re.sub(r'^  defaultLayerWeights: .*','  defaultLayerWeights: []',doc,flags=re.M)
        if kind==4:
            name=I.scalar(docs[I.reference(doc,'m_GameObject')][1],'m_Name')
            if name=='BodySprite' and '  m_Children: []' not in doc:doc=I.set_scalar(doc,'m_LocalRotation','{x: 0, y: 0, z: 0, w: 1}')
            if name=='SpearAim':doc=I.set_scalar(doc,'m_LocalRotation','{x: 0, y: 0.707106781, z: 0, w: 0.707106781}')
            if name=='Spear_0':doc=I.set_scalar(doc,'m_LocalRotation','{x: 0.5, y: -0.5, z: -0.5, w: 0.5}')
            if ident==root:
                doc=I.set_scalar(doc,'m_LocalPosition','{x: 0, y: 0, z: 0}')
                doc=I.set_scalar(doc,'m_LocalRotation','{x: 0, y: 0, z: 0, w: 1}')
                childids=[int(x)for x in re.findall(r'  - \{fileID: (\d+)\}',doc)]
                doc=I.children(doc,childids+[44002])
        if kind==212:
            name=I.scalar(docs[I.reference(doc,'m_GameObject')][1],'m_Name');weapon=name=='Spear_0'
            doc=re.sub(r'^  m_Materials:.*?(?=^  m_StaticBatchInfo:)','  m_Materials:\n  - {fileID: 2100000, guid: %s, type: 2}\n'%P.guid(DEST/('Material/Priest_Staff.mat' if weapon else 'Material/Priest_Body.mat')),doc,flags=re.M|re.S)
            doc=I.set_scalar(doc,'m_SortingOrder','10' if weapon else '0')
            if weapon:doc=I.set_scalar(doc,'m_Sprite','{fileID: 21300000, guid: %s, type: 3}'%P.guid(DEST/'Texture2D/PriestNativeStaff.png'))
        doc=re.sub(r'^(--- !u!\d+ &)'+str(oldroot)+r'$',r'\g<1>1001',doc,flags=re.M)
        doc=doc.replace('{fileID: %s}'%oldroot,'{fileID: 1001}')
        out.append(doc)
    out.append('''--- !u!114 &11402
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 1001}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: %s, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
'''%I.ADAPTER)
    sigilgo=re.sub(r'^--- !u!1 &\d+','--- !u!1 &11002',sigilgo)
    sigilgo=I.set_scalar(sigilgo,'m_Name','HealSigil')
    sigilgo=re.sub(r'^  m_Component:.*?(?=^  m_Layer:)','  m_Component:\n  - component: {fileID: 44002}\n  - component: {fileID: 21202}\n',sigilgo,flags=re.M|re.S)
    sigiltransform=re.sub(r'^--- !u!4 &\d+','--- !u!4 &44002',sigiltransform)
    for field,value in [('m_GameObject','{fileID: 11002}'),('m_Father','{fileID: %s}'%root),('m_LocalRotation','{x: 0, y: 0, z: 0, w: 1}'),('m_LocalPosition','{x: 0.25, y: 0.2, z: -0.01}'),('m_LocalScale','{x: 0.7, y: 0.7, z: 0.7}')]:sigiltransform=I.set_scalar(sigiltransform,field,value)
    sigilrenderer=re.sub(r'^--- !u!212 &\d+','--- !u!212 &21202',sigilrenderer)
    for field,value in [('m_GameObject','{fileID: 11002}'),('m_Sprite','{fileID: 21300007, guid: %s, type: 3}'%P.guid(DEST/'Texture2D/PriestParts.png')),('m_Color','{r: 1, g: 1, b: 1, a: 0}'),('m_SortingOrder','20')]:sigilrenderer=I.set_scalar(sigilrenderer,field,value)
    sigilrenderer=re.sub(r'^  m_Materials:.*?(?=^  m_StaticBatchInfo:)','  m_Materials:\n  - {fileID: 2100000, guid: %s, type: 2}\n'%P.guid(DEST/'Material/Priest_Staff.mat'),sigilrenderer,flags=re.M|re.S)
    out.extend([sigilgo,sigiltransform,sigilrenderer])
    P.save(DEST/'Prefabs/Priest.prefab',I.HEADER+''.join(out),'PrefabImporter')

def build():
    provenance=clips();info=textures();materials();P.controller_asset();prefab()
    spec=importlib.util.spec_from_file_location('headwear',Path(__file__).with_name('badnorth-priest-headwear.py'))
    H=importlib.util.module_from_spec(spec);spec.loader.exec_module(H)
    # Explicit module facade avoids importing the active entry recursively.
    from types import SimpleNamespace
    headwear=H.build(SimpleNamespace(P=P,I=I,DEST=DEST))
    policy={'rigVersion':3,'origin':'Native original Spearman hierarchy, untouched encoded whole-body frames and Archer SDF; newly authored RGB lookup/staff','bodyPath':BODY_PATH,'weaponPath':WEAPON_PATH,'shapeOffset':[256,128],'logicalColorDomain':[128,128],'colorUV':'encoded.rg','colorAlphaUsed':False,'nativeSources':provenance,'castDuration':.8,'castRelease':.5,'healDuration':.3,'aimOwnership':'runtime SpearAim; clips animate SpearAnim only','staffLocalRotation':[.5,-.5,-.5,.5],'materials':[{'guid':P.guid(DEST/'Material/Priest_Body.mat'),'allowedRendererOrders':[0]},{'guid':P.guid(DEST/'Material/Priest_Staff.mat'),'allowedRendererOrders':[10]}],**info}
    policy['materials'][1]['allowedRendererOrders']=[10,20]
    if headwear:
        policy['headwear']=headwear
        policy['materials'][1]['allowedRendererOrders']=[5,10,20]
    policy['healSigil']={'path':'HealSigil','spriteFileID':21300007,'source':'previous approved atlas effect only; no body parts reused','alphaKeys':[[0,0],[.07,.8],[.18,.4],[.3,0]]}
    P.save(DEST/'Source/PriestAuthoring.json',json.dumps(policy,ensure_ascii=False,indent=2)+'\n','TextScriptImporter')
    for f in (DEST/'Source').iterdir():
        if f.suffix in ('.txt','.md') and not f.with_suffix(f.suffix+'.meta').exists():
            f.with_suffix(f.suffix+'.meta').write_text('fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'%P.guid(f))
    print('CREATED native Priest: encoded body + native-axis staff + success sigil%s; seven native-reference clips, root1001/GUIDs preserved.'%(' + frame-tracked mitre' if headwear else ''))

if __name__=='__main__':build()
