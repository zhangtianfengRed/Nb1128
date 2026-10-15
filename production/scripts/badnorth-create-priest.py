"""Create an authored, ordinary-RGBA Priest rig from the approved 4x2 part atlas.

No Unity process, C# compilation or original APK adaptation is invoked. Pixel
data is copied unchanged; sprite rects trim transparent cell margins in metadata.
"""
import argparse
import importlib.util
import json
import math
import re
import shutil
import uuid
import zlib
from pathlib import Path
from PIL import Image, ImageDraw

SPEC = importlib.util.spec_from_file_location('integration', Path(__file__).with_name('badnorth-integrate-prefabs.py'))
I = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(I)
MOTION_SPEC = importlib.util.spec_from_file_location('motion', Path(__file__).with_name('badnorth-priest-motion.py'))
R = importlib.util.module_from_spec(MOTION_SPEC)
MOTION_SPEC.loader.exec_module(R)
DEST = I.SOURCES / 'Priest'
PARTS = ['Head', 'Torso', 'ArmLeft', 'ArmRight', 'FootLeft', 'FootRight', 'Staff', 'HealSigil']
ACTIONS = {'Idle': (.6666667, True), 'Run': (.6666667, True), 'Walk': (.6666667, True), 'Cast': (.8, False), 'Heal': (.3, False), 'Hit': (.3, False), 'Death': (.8, False)}
WIDTHS = dict(zip(PARTS, [.225, .27, .095, .105, .08, .08, .12, .13]))
PIVOTS = dict(zip(PARTS, [(.5, .15), (.5, .02), (.42, .98), (.30, .98), (.5, 0), (.5, 0), (.43, .43), (.5, .5)]))
ORDERS = {'Head': 5, 'Torso': 1, 'ArmLeft': 3, 'ArmRight': 4, 'FootLeft': 0, 'FootRight': 0, 'Staff': 2, 'HealSigil': 20}


def guid(path):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'numberBattle/authored/Priest/' + path.relative_to(DEST).as_posix()).hex


def save(path, text, importer='NativeFormatImporter'):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding='utf-8')
    main_id = 7400000 if path.suffix == '.anim' else 9100000 if path.suffix == '.controller' else 2100000 if path.suffix == '.mat' else 0
    meta = 'fileFormatVersion: 2\nguid: %s\n%s:\n  externalObjects: {}\n' % (guid(path), importer)
    if importer == 'NativeFormatImporter':
        meta += '  mainObjectFileID: %s\n' % main_id
    path.with_suffix(path.suffix + '.meta').write_text(meta + '  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')


def folders():
    for relative in ('', 'Prefabs', 'Animations', 'Texture2D', 'Material', 'Source'):
        path = DEST / relative
        path.mkdir(parents=True, exist_ok=True)
        path.with_suffix('.meta').write_text('fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' % guid(path), encoding='utf-8')


def sprite_atlas(source):
    image = Image.open(source).convert('RGBA')
    assert image.width % 4 == 0 and image.height % 2 == 0
    assert image.getchannel('A').getextrema()[0] == 0, 'Atlas must have transparent background'
    texture = DEST / 'Texture2D/PriestParts.png'
    if source.resolve() != texture.resolve():
        shutil.copyfile(source, texture)
    assert I.digest(source.read_bytes()) == I.digest(texture.read_bytes())
    cw, ch = image.width // 4, image.height // 2
    rectangles, scales = {}, {'Rig': 1}
    for n, name in enumerate(PARTS):
        col, row = n % 4, n // 4
        boundaries = [0, 384, 832, 1152, 1536] if row == 0 and image.size == (1536, 1024) else [0, cw, 2 * cw, 3 * cw, 4 * cw]
        cell_left, cell_right = boundaries[col:col + 2]
        cell = image.crop((cell_left, row * ch, cell_right, (row + 1) * ch))
        bbox = cell.getchannel('A').point(lambda alpha: 255 if alpha >= 16 else 0).getbbox()
        assert bbox, name + ': empty atlas cell'
        left, top, right, bottom = bbox
        left, top, right, bottom = max(0, left - 2), max(0, top - 2), min(cell.width, right + 2), min(cell.height, bottom + 2)
        rectangles[name] = [cell_left + left, image.height - (row * ch + bottom), right - left, bottom - top]
        scales[name] = WIDTHS[name] / ((right - left) / 1024)
    texture_meta = '''fileFormatVersion: 2
guid: %s
TextureImporter:
  internalIDToNameTable:
%s  externalObjects: {}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
  isReadable: 0
  streamingMipmaps: 0
  grayScaleToAlpha: 0
  textureFormat: 1
  maxTextureSize: 2048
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
  compressionQuality: 100
  spriteMode: 2
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 9
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 1024
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  applyGammaDecoding: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 100
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites:
%s    outline: []
    physicsShape: []
    bones: []
    spriteID: %s
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable:
%s  spritePackingTag: 
  pSDRemoveMatte: 0
  pSDShowRemoveMatteOption: 0
  userData: authored ordinary RGBA Priest; no encoded palette lookup
  assetBundleName: 
  assetBundleVariant: 
'''
    internal, sprites, names = [], [], []
    for n, name in enumerate(PARTS):
        sid = 21300000 + n
        x, y, width, height = rectangles[name]
        px, py = PIVOTS[name]
        internal.append('  - first:\n      213: %s\n    second: %s\n' % (sid, name))
        names.append('      %s: %s\n' % (name, sid))
        sprites.append('''    - serializedVersion: 2
      name: %s
      rect:
        serializedVersion: 2
        x: %s
        y: %s
        width: %s
        height: %s
      alignment: 9
      pivot: {x: %s, y: %s}
      border: {x: 0, y: 0, z: 0, w: 0}
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: %s
      internalID: %s
      vertices: []
      indices: 
      edges: []
      weights: []
''' % (name, x, y, width, height, px, py, uuid.uuid5(uuid.NAMESPACE_URL, guid(texture) + name).hex, sid))
    texture.with_suffix('.png.meta').write_text(texture_meta % (guid(texture), ''.join(internal), ''.join(sprites), guid(texture), ''.join(names)), encoding='utf-8')
    return texture, rectangles, scales


def material_assets():
    shader = DEST / 'Material/PriestSprite.shader'
    save(shader, '''Shader "BadNorthReusable/Priest/SpriteRGBA"
{
 Properties {
  [PerRendererData] _MainTex ("RGBA part", 2D) = "white" {}
  _Tint ("Tint", Color) = (1,1,1,1)
  _BattleTint ("Battle palette", Color) = (1,1,1,1)
  _BattleTintAmount ("Battle palette amount", Range(0,1)) = 0
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
  Cull Off Lighting Off ZWrite Off
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
   sampler2D _MainTex;
   fixed4 _Tint, _BattleTint;
   float _BattleTintAmount;
   v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
   fixed4 frag(v2f i):SV_Target {
    fixed4 result=tex2D(_MainTex,i.uv)*i.color*_Tint;
    float neutral=dot(result.rgb,fixed3(.299,.587,.114));
    result.rgb=lerp(result.rgb,neutral*_BattleTint.rgb,_BattleTintAmount);
    result.a*=lerp(1,_BattleTint.a,_BattleTintAmount);
    return result;
   }
   ENDCG
  }
 }
}
''', 'ShaderImporter')
    mats = []
    for name in ('Priest_Body', 'Priest_Staff'):
        path = DEST / ('Material/' + name + '.mat')
        save(path, I.HEADER + '''--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: %s
  m_Shader: {fileID: 4800000, guid: %s, type: 3}
  m_Parent: {fileID: 0}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 1
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: 3000
  stringTagMap: {}
  disabledShaderPasses: []
  m_LockedProperties: 
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _MainTex:
        m_Texture: {fileID: 0}
        m_Scale: {x: 1, y: 1}
        m_Offset: {x: 0, y: 0}
    m_Ints: []
    m_Floats:
    - _BattleTintAmount: 0
    m_Colors:
    - _Tint: {r: 1, g: 1, b: 1, a: 1}
    - _BattleTint: {r: 1, g: 1, b: 1, a: 1}
  m_BuildTextureStacks: []
  m_AllowLocking: 0
''' % (name, guid(shader)))
        mats.append(path)
    return mats


def number(value):
    return '%.8g' % value


def vector(values):
    labels = 'xyzw'
    return '{' + ', '.join('%s: %s' % (labels[n], number(v)) for n, v in enumerate(values)) + '}'


def curve(keys, scalar=False, loop=False, stepped=False):
    out = '      serializedVersion: 2\n      m_Curve:\n'
    values = [(value,) if scalar else value for _, value in keys]
    tangents = []
    for n, (time, _) in enumerate(keys):
        if n in (0, len(keys) - 1) and not loop:
            tangents.append([0] * len(values[n]))
            continue
        previous = n - 1 if n > 0 else len(keys) - 2
        following = n + 1 if n < len(keys) - 1 else 1
        left_span = time - keys[previous][0] if n > 0 else keys[-1][0] - keys[-2][0]
        right_span = keys[following][0] - time if n < len(keys) - 1 else keys[1][0] - keys[0][0]
        derivative = []
        for a, b, c in zip(values[previous], values[n], values[following]):
            left, right = (b - a) / left_span, (c - b) / right_span
            # Monotone finite-difference tangents avoid stopping at every dense
            # key, while preserving stance plateaus and preventing lift/alpha
            # overshoot below zero. Both sides share the same tangent.
            derivative.append(0 if left * right <= 0 else 2 * left * right / (left + right))
        tangents.append(derivative)
    for n, (time, value) in enumerate(keys):
        tangent = number(tangents[n][0]) if scalar else vector(tangents[n])
        if stepped:tangent='Infinity' if scalar else '{'+', '.join(c+': Infinity'for c in 'xyzw'[:len(value)])+'}'
        weight = '0.33333334' if scalar else vector([.33333334] * len(value))
        out += '''      - serializedVersion: 3
        time: %s
        value: %s
        inSlope: %s
        outSlope: %s
        tangentMode: 0
        weightedMode: 0
        inWeight: %s
        outWeight: %s
''' % (number(time), number(value) if scalar else vector(value), tangent, tangent, weight, weight)
    return out + '      m_PreInfinity: 2\n      m_PostInfinity: 2\n      m_RotationOrder: 4\n'


def poses(action, scales):
    return R.keyframes(action, ACTIONS[action][0])


def animation_assets(scales):
    for action, (length, looping) in ACTIONS.items():
        frames = poses(action, scales)
        rotations, positions, scale_curves, floats, bindings, editors = [], [], [], [], [], []
        for node in R.MODEL['nodes']:
            if R.MODEL['nodes'][node].get('staticBind'):
                continue
            path = R.MODEL['paths'][node]
            path_hash = zlib.crc32(path.encode())
            for attr, collection, values in (
                (1, positions, [(t, s[node]['position']) for t, s in frames]),
                (2, rotations, [(t, [0, 0, math.sin(math.radians(s[node]['angle']) / 2), math.cos(math.radians(s[node]['angle']) / 2)]) for t, s in frames]),
                (3, scale_curves, [(t, [s[node]['scale']] * 3) for t, s in frames]),
            ):
                if node=='BodyFeel':
                    key={1:'position',2:'rotation',3:'scale'}[attr]
                    values=[(t,pose[key])for t,pose in R.feel_keyframes(action,length)]
                collection.append('  - curve:\n' + curve(values, loop=looping, stepped=node=='BodyFeel') + '    path: ' + path + '\n')
                bindings.append(binding(path_hash, attr, 4))
                if node=='BodyFeel':
                    property_name={1:'m_LocalPosition',2:'m_LocalRotation',3:'m_LocalScale'}[attr]
                    for index,component in enumerate('xyzw'[:len(values[0][1])]):
                        component_values=[(t,value[index])for t,value in values]
                        editors.append('  - curve:\n'+curve(component_values,True,stepped=True)+'    attribute: '+property_name+'.'+component+'\n    path: '+path+'\n    classID: 4\n    script: {fileID: 0}\n')
            if R.MODEL['nodes'][node]['part']:
                values = [(t, s[node]['alpha']) for t, s in frames]
                alpha_curve = '  - curve:\n' + curve(values, True, loop=looping) + '    attribute: m_Color.a\n    path: ' + path + '\n    classID: 212\n    script: {fileID: 0}\n'
                floats.append(alpha_curve)
                editors.append(alpha_curve)
                bindings.append(binding(path_hash, zlib.crc32(b'm_Color.a'), 212))
        clip = I.HEADER + '''--- !u!74 &7400000
AnimationClip:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Priest_%s
  serializedVersion: 7
  m_Legacy: 0
  m_Compressed: 0
  m_UseHighQualityCurve: 1
  m_RotationCurves:
%s  m_CompressedRotationCurves: []
  m_EulerCurves: []
  m_PositionCurves:
%s  m_ScaleCurves:
%s  m_FloatCurves:
%s  m_PPtrCurves: []
  m_SampleRate: 30
  m_WrapMode: 0
  m_Bounds:
    m_Center: {x: 0, y: 0.2, z: 0}
    m_Extent: {x: 0.5, y: 0.5, z: 0.1}
  m_ClipBindingConstant:
    genericBindings:
%s    pptrCurveMapping: []
  m_AnimationClipSettings:
    serializedVersion: 2
    m_AdditiveReferencePoseClip: {fileID: 0}
    m_AdditiveReferencePoseTime: 0
    m_StartTime: 0
    m_StopTime: %s
    m_OrientationOffsetY: 0
    m_Level: 0
    m_CycleOffset: 0
    m_HasAdditiveReferencePose: 0
    m_LoopTime: %s
    m_LoopBlend: 0
    m_LoopBlendOrientation: 0
    m_LoopBlendPositionY: 0
    m_LoopBlendPositionXZ: 0
    m_KeepOriginalOrientation: 0
    m_KeepOriginalPositionY: 1
    m_KeepOriginalPositionXZ: 0
    m_HeightFromFeet: 0
    m_Mirror: 0
  m_EditorCurves:
%s  m_EulerEditorCurves: []
  m_HasGenericRootTransform: 0
  m_HasMotionFloatCurves: 0
  m_Events: []
''' % (action, ''.join(rotations), ''.join(positions), ''.join(scale_curves), ''.join(floats), ''.join(bindings), number(length), int(looping), ''.join(editors))
        save(DEST / ('Animations/Priest_' + action + '.anim'), clip)


def binding(path_hash, attribute, type_id):
    return '''    - serializedVersion: 2
      path: %s
      attribute: %s
      script: {fileID: 0}
      typeID: %s
      customType: 0
      isPPtrCurve: 0
      isIntCurve: 0
      isSerializeReferenceCurve: 0
''' % (path_hash, attribute, type_id)


def controller_asset():
    template = I.documents((I.SOURCES / 'English_SwordShield/Prefabs/English_SwordShield_Preview.controller').read_text(encoding='utf-8-sig'))
    state_template = next(doc for kind, doc in template.values() if kind == 1102)
    controller = next(doc for kind, doc in template.values() if kind == 91)
    controller = re.sub(r'^  m_Name: .*$', '  m_Name: Priest_Preview', controller, flags=re.M)
    controller = re.sub(r'm_StateMachine: \{fileID: -?\d+\}', 'm_StateMachine: {fileID: 11070000}', controller)
    state_machine = next(doc for kind, doc in template.values() if kind == 1107)
    state_machine = re.sub(r'^--- !u!1107 &-?\d+', '--- !u!1107 &11070000', state_machine)
    child_states = ''.join('  - serializedVersion: 1\n    m_State: {fileID: %s}\n    m_Position: {x: %s, y: %s, z: 0}\n' % (11020000 + n, 200 + n * 40, n * 60) for n in range(len(ACTIONS)))
    state_machine = re.sub(r'^  m_ChildStates:.*?(?=^  m_ChildStateMachines:)', '  m_ChildStates:\n' + child_states, state_machine, flags=re.M | re.S)
    state_machine = I.set_scalar(state_machine, 'm_DefaultState', '{fileID: 11020000}')
    states = []
    for n, action in enumerate(ACTIONS):
        state = re.sub(r'^--- !u!1102 &-?\d+', '--- !u!1102 &%s' % (11020000 + n), state_template)
        state = I.set_scalar(state, 'm_Name', 'Priest_' + action)
        state = I.set_scalar(state, 'm_Motion', '{fileID: 7400000, guid: %s, type: 2}' % guid(DEST / ('Animations/Priest_' + action + '.anim')))
        states.append(state)
    save(DEST / 'Prefabs/Priest_Preview.controller', I.HEADER + controller + state_machine + ''.join(states))


def prefab_asset(texture, scales, mats):
    template = I.documents((I.SOURCES / 'English_SwordShield/Prefabs/English_SwordShield.prefab').read_text(encoding='utf-8-sig'))
    sprite = next(doc for kind, doc in template.values() if kind == 212)
    animator = next(doc for kind, doc in template.values() if kind == 95)
    helper = next(doc for kind, doc in template.values() if kind == 114 and 'guid: ' + I.CHARACTER in doc)
    out = []
    out.append(go_doc(1001, 'Priest', [4001, 9501, 11401, 11402]))
    out.append(transform_doc(4001, 1001, 0, [4002], (0, 0, 0), 1))
    animator = re.sub(r'^--- !u!95 &-?\d+', '--- !u!95 &9501', animator)
    animator = I.set_scalar(animator, 'm_GameObject', '{fileID: 1001}')
    animator = I.set_scalar(animator, 'm_Controller', '{fileID: 9100000, guid: %s, type: 2}' % guid(DEST / 'Prefabs/Priest_Preview.controller'))
    out.append(animator)
    helper = re.sub(r'^--- !u!114 &-?\d+', '--- !u!114 &11401', helper)
    helper = I.set_scalar(helper, 'm_GameObject', '{fileID: 1001}')
    helper = re.sub(r'^  actions:.*?(?=^  defaultLayerWeights:)', '  actions:\n' + ''.join('  - Priest_%s\n' % action for action in ACTIONS) + '  actionLayers: ' + '00000000' * len(ACTIONS) + '\n  actionStatePaths:\n' + ''.join('  - Base Layer.Priest_%s\n' % action for action in ACTIONS), helper, flags=re.M | re.S)
    helper = I.set_scalar(helper, 'defaultAction', 'Priest_Idle')
    helper = I.set_scalar(helper, 'animator', '{fileID: 9501}')
    helper = I.set_scalar(helper, 'playDefaultOnEnable', '0')
    out.append(helper)
    bridge = '''--- !u!114 &11402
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
''' % I.ADAPTER
    out.append(bridge)
    node_ids = {name: ((1002, 4002) if name == 'Rig' else (1010 + n, 4010 + n)) for n, name in enumerate(R.MODEL['nodes'])}
    for n, (name, node) in enumerate(R.MODEL['nodes'].items()):
        go_id, transform_id = node_ids[name]
        part = node['part']
        components = [transform_id] + ([21210 + n] if part else [])
        out.append(go_doc(go_id, name, components))
        father = node_ids[node['parent']][1] if node['parent'] else 4001
        children = [node_ids[child][1] for child, definition in R.MODEL['nodes'].items() if definition['parent'] == name]
        transform_text = transform_doc(transform_id, go_id, father, children, node['position'], node['scale'])
        angle = math.radians(node.get('angle', 0))
        transform_text = I.set_scalar(transform_text, 'm_LocalRotation', vector([0, 0, math.sin(angle / 2), math.cos(angle / 2)]))
        out.append(transform_text)
        if not part:
            continue
        renderer = re.sub(r'^--- !u!212 &-?\d+', '--- !u!212 &%s' % (21210 + n), sprite)
        renderer = I.set_scalar(renderer, 'm_GameObject', '{fileID: %s}' % go_id)
        renderer = re.sub(r'^  m_Materials:.*?(?=^  m_StaticBatchInfo:)', '  m_Materials:\n  - {fileID: 2100000, guid: %s, type: 2}\n' % guid(mats[1] if part == 'Staff' else mats[0]), renderer, flags=re.M | re.S)
        renderer = I.set_scalar(renderer, 'm_Sprite', '{fileID: %s, guid: %s, type: 3}' % (21300000 + PARTS.index(part), guid(texture)))
        renderer = I.set_scalar(renderer, 'm_SortingOrder', str(ORDERS[part]))
        renderer = I.set_scalar(renderer, 'm_Color', '{r: 1, g: 1, b: 1, a: %s}' % (0 if part == 'HealSigil' else 1))
        out.append(renderer)
    save(DEST / 'Prefabs/Priest.prefab', I.HEADER + ''.join(out), 'PrefabImporter')


def go_doc(ident, name, components):
    return '''--- !u!1 &%s
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
%s  m_Layer: 0
  m_Name: %s
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
''' % (ident, ''.join('  - component: {fileID: %s}\n' % c for c in components), name)


def transform_doc(ident, go, father, child_ids, position, scale):
    return '''--- !u!4 &%s
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: %s}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: %s
  m_LocalScale: %s
  m_ConstrainProportionsScale: 0
  m_Children:%s
  m_Father: {fileID: %s}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
''' % (ident, go, vector(position), vector([scale] * 3), '\n' + ''.join('  - {fileID: %s}\n' % c for c in child_ids).rstrip() if child_ids else ' []', father)



def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--rebuild-parts-overwrite-clips', action='store_true', help='Explicitly regenerate the split-part source and replace any manually edited animation clips.')
    parser.add_argument('--atlas', type=Path, default=DEST / 'Texture2D/PriestParts.png')
    args = parser.parse_args()
    if not args.rebuild_parts_overwrite_clips:
        parser.error('No files written. Edit Priest.prefab and Priest_*.anim directly. Rebuilding is destructive to manual clip edits and requires --rebuild-parts-overwrite-clips.')
    folders()
    texture, rectangles, scales = sprite_atlas(args.atlas)
    R.configure(PARTS, rectangles, scales, PIVOTS)
    mats = material_assets()
    animation_assets(scales)
    controller_asset()
    prefab_asset(texture, scales, mats)
    policy = {'origin': 'new authored ordinary RGBA Priest, not an extracted APK asset', 'atlasSha256': I.digest(texture.read_bytes()), 'grid': {'columns': 4, 'rows': 2, 'slotNamesTopToBottom': PARTS, 'topBoundaries': [0, 384, 832, 1152, 1536], 'bottomBoundaries': [0, 384, 768, 1152, 1536]}, 'spriteRectPolicy': 'metadata bounds alpha>=16 plus 2 pixels padding; atlas pixels unchanged', 'spriteRectsBottomOrigin': rectangles, 'partScales': scales, 'partSortingOrders': ORDERS, 'materials': [{'guid': guid(mats[0]), 'allowedRendererOrders': sorted({ORDERS[p] for p in PARTS if p != 'Staff'})}, {'guid': guid(mats[1]), 'allowedRendererOrders': [ORDERS['Staff']]}], 'rigVersion': 2, 'bonePaths': R.MODEL['paths'], 'partVisualPaths': {node['part']: R.MODEL['paths'][name] for name, node in R.MODEL['nodes'].items() if node['part']}, 'semanticAnchors': {'rightHandAtlasPixel': R.MODEL['handPixel'], 'staffGripLocal': [0, 0, 0], 'handGripPath': R.MODEL['paths']['HandGrip'], 'staffGripPath': R.MODEL['paths']['Staff'], 'shoulderLeftPath': R.MODEL['paths']['ShoulderLeft'], 'shoulderRightPath': R.MODEL['paths']['ShoulderRight'], 'neckPath': R.MODEL['paths']['Neck'], 'floorY': -.065}, 'castDuration': .8, 'castRelease': .5, 'healDuration': .3}
    policy['connectionRevision'] = 1
    policy['staticBindPaths'] = {name: R.MODEL['paths'][name] for name in ('ShoulderSocketLeft', 'ShoulderSocketRight')}
    policy['socketBindPositions'] = {name: R.MODEL['nodes'][name]['position'] for name in policy['staticBindPaths']}
    policy['connectionPolicy'] = 'Static shoulder sockets bury pointed sleeve roots into rounded shoulder; clips animate only child joints, never socket bind offsets.'
    policy['nativeIdleFeel']={'path':R.MODEL['paths']['BodyFeel'],'period':R.FEEL_PERIOD,'updatesHz':6,'scales':R.FEEL_SCALES,'offsetsX':R.FEEL_X,'rotationDegrees':0,'translationY':0,'healPhaseOffset':.5,'hitResetTime':.25,'deathEnabled':False,'origin':'authored common-cluster stepped approximation of original whole-body sprite frame changes; not shader time/noise'}
    save(DEST / 'Source/PriestAuthoring.json', json.dumps(policy, ensure_ascii=False, indent=2) + '\n', 'TextScriptImporter')
    readme = DEST / 'README.md'
    if readme.exists():
        readme.with_suffix('.md.meta').write_text('fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' % guid(readme), encoding='utf-8')
    for path in (DEST / 'Source').iterdir():
        if path.suffix == '.txt':
            path.with_suffix('.txt.meta').write_text('fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' % guid(path), encoding='utf-8')
        elif path.suffix == '.png':
            path.with_suffix('.png.meta').write_text('fileFormatVersion: 2\nguid: %s\nTextureImporter:\n  externalObjects: {}\n  serializedVersion: 12\n  mipmaps:\n    enableMipMap: 0\n    sRGBTexture: 1\n  textureType: 0\n  textureShape: 1\n  spriteMode: 0\n  alphaIsTransparency: 1\n  userData: approved Priest concept reference\n  assetBundleName: \n  assetBundleVariant: \n' % guid(path), encoding='utf-8')
    print('CREATED: authored Priest, 8 RGBA parts, 7 animation clips, native controller, 2 transparent materials; source pixels copied unchanged.')


if __name__ == '__main__':
    main()
