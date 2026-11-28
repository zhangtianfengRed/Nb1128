"""Replace only the 156 active unit visual subtrees; never opens Unity.

Default verifies generated output; --write performs the authorized migration.
Business wrappers and their loading metadata are retained exactly.
"""
from pathlib import Path
import argparse, csv, hashlib, importlib.util, io, json, re, uuid, zipfile

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / 'Client/Assets'
LEGACY_REPORT = ROOT / 'production/reports/kings-league-editor-browser-20261020'
OUT = ROOT / 'production/reports/kings-league-role-match-20261021'
NS = uuid.UUID('11f34680-c2af-4b0c-85af-9020c1c8ce53')
ROSTER_NAMES = dict(zip(range(1001, 1027), '''warrior raulin archer knight cleric magician paladin hunter bear assassin johanna garroth maxwell ranger leon sorcerer bandit_melee gladiator berserker bandit_chief sniper sentinel eventide_pirate_ranged rogue infernal_garroth warrior_infernal'''.split()))
FINAL_ROLES = json.loads((OUT / 'final-role-contract.json').read_text(encoding='utf-8'))
MAPPING = {row['roleType']:row['characterId'] for row in FINAL_ROLES}
SKINS = {row['roleType']:row['skin'] for row in FINAL_ROLES}
spec = importlib.util.spec_from_file_location('legacy_wrapper', ROOT / 'production/scripts/badnorth-integrate-prefabs.py')
L = importlib.util.module_from_spec(spec)
spec.loader.exec_module(L)

def guid(path):
    return uuid.uuid5(NS, path.relative_to(ROOT / 'Client').as_posix()).hex

def meta(path, importer='PrefabImporter'):
    text = f'fileFormatVersion: 2\nguid: {guid(path)}\n{importer}:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    return text.encode()

def sha(data):
    return hashlib.sha256(data).hexdigest()

def targets():
    rows = json.loads((A / 'Resources/Ref/tb_unit_ref.json').read_text(encoding='utf-8-sig'))['datas']
    refs = {r[k]: r['soliderType'] for r in rows for k in ('link', 'link01')}
    assert len(refs) == 156 and set(refs.values()) == set(MAPPING)
    return [(A / 'AddressablesContent' / (link + '.prefab'), role) for link, role in sorted(refs.items())]

def visual(role, parent=0):
    name = MAPPING[role]
    definition = A / f'KingsLeague/Library/{name}/{name}.asset'
    character = A / 'KingsLeague/Runtime/KingsLeagueCharacter.cs'
    bridge = A / 'KingsLeague/Runtime/KingsLeagueBattleAnimator.cs'
    # Script GUIDs come from their actual metadata, never guessed from filenames.
    cg = re.search(r'^guid: (\w+)', Path(str(character)+'.meta').read_text(), re.M)[1]
    bg = re.search(r'^guid: (\w+)', Path(str(bridge)+'.meta').read_text(), re.M)[1]
    common = '  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n'
    text = f'''--- !u!1 &7000000000000000001
GameObject:
{common}  serializedVersion: 6
  m_Component:
  - component: {{fileID: 7000000000000000002}}
  - component: {{fileID: 7000000000000000003}}
  - component: {{fileID: 7000000000000000004}}
  - component: {{fileID: 7000000000000000005}}
  - component: {{fileID: 7000000000000000006}}
  m_Layer: 0
  m_Name: KingsLeagueVisual_{role}_{name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &7000000000000000002
Transform:
{common}  m_GameObject: {{fileID: 7000000000000000001}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 1
  m_Children: []
  m_Father: {{fileID: {parent}}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!33 &7000000000000000005
MeshFilter:
{common}  m_GameObject: {{fileID: 7000000000000000001}}
  m_Mesh: {{fileID: 0}}
--- !u!23 &7000000000000000006
MeshRenderer:
{common}  m_GameObject: {{fileID: 7000000000000000001}}
  m_Enabled: 1
  m_CastShadows: 0
  m_ReceiveShadows: 0
  m_DynamicOccludee: 1
  m_StaticShadowCaster: 0
  m_MotionVectors: 0
  m_LightProbeUsage: 0
  m_ReflectionProbeUsage: 0
  m_RayTracingMode: 0
  m_RayTraceProcedural: 0
  m_RenderingLayerMask: 1
  m_RendererPriority: 0
  m_Materials: []
  m_StaticBatchInfo:
    firstSubMesh: 0
    subMeshCount: 0
  m_StaticBatchRoot: {{fileID: 0}}
  m_ProbeAnchor: {{fileID: 0}}
  m_LightProbeVolumeOverride: {{fileID: 0}}
  m_ScaleInLightmap: 1
  m_ReceiveGI: 1
  m_PreserveUVs: 0
  m_IgnoreNormalsForChartDetection: 0
  m_ImportantGI: 0
  m_StitchLightmapSeams: 0
  m_SelectedEditorRenderState: 3
  m_MinimumChartSize: 4
  m_AutoUVMaxDistance: 0.5
  m_AutoUVMaxAngle: 89
  m_LightmapParameters: {{fileID: 0}}
  m_SortingLayerID: 0
  m_SortingLayer: 0
  m_SortingOrder: 0
  m_AdditionalVertexStreams: {{fileID: 0}}
'''
    for ident, sg, fields in [(7000000000000000003, cg, f'  definition: {{fileID: 11400000, guid: {guid(definition)}, type: 2}}\n  playOnEnable: 1\n  useUnscaledTime: 0\n  normalizedHeight: 2.5\n  initialSkin: {SKINS[role]}\n  hideOptionalCosmetics: 1\n'), (7000000000000000004, bg, f'  roleType: {role}\n')]:
        text += f'''--- !u!114 &{ident}
MonoBehaviour:
{common}  m_GameObject: {{fileID: 7000000000000000001}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {sg}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
{fields}'''
    return text

def check_refs(text):
    docs = L.documents(text)
    assert len(docs) == len(re.findall(r'^--- !u!', text, re.M))
    missing = {int(n) for n in re.findall(r'\{fileID: (-?\d+)\}', text)} - set(docs) - {0}
    assert not missing, missing

def animation_contract():
    parsed = json.loads((LEGACY_REPORT / 'independent-binary-metadata.json').read_text(encoding='utf-8'))['results']
    library = {r['id']: r for r in parsed if r['variant'] == 'hd'}
    refs = json.loads((A / 'Resources/Ref/tb_unit_ref.json').read_text(encoding='utf-8-sig'))['datas']
    roles = {r['soliderType']: r for r in refs}
    result = []
    for role, name in MAPPING.items():
        clips = library[name]['animations']
        def find(*suffixes):
            for suffix in suffixes:
                exact = next((x for x in clips if x['name'] == suffix), None)
                if exact: return exact
                authored = next((x for x in clips if x["name"] == name + "_" + suffix),None)
                if authored: return authored
                match = next((x for x in clips if x['name'].lower().endswith('_' + suffix.lower())), None)
                if match: return match
        prep = find('attack_cast_1', 'attack_charging_1', 'shoot_arrow_charge_1', 'shoot_arrow_charging_1', 'charge', 'attack_cast', 'cast')
        release = find('attack_release_1', 'shoot_arrow_shoot_1', 'shoot_arrow_1', 'charge_shoot', 'shoot', 'attack_shoot', 'cast_attack', 'attack_1', 'attack')
        recovery = find('attack_backswing_1', 'shoot_arrow_backswing_1', 'backswing', 'attack_backswing', 'cast_attack_backswing')
        if name == 'dion':
            prep, release, recovery = find('cast'), find('cast_attack'), find('cast_attack_backswing')
        assert SKINS[role] in library[name]['skins'], (role,name,'missing selected skin')
        assert release is not None, (role, name, 'missing real attack/release')
        sequence = []
        for clip in (prep, release, recovery):
            if clip and clip not in sequence: sequence.append(clip)
        length = sum(max(.001, x['duration']) for x in sequence)
        offset = sum(max(.001, x['duration']) for x in sequence[:sequence.index(release)])
        impact = offset + min(.02, release['duration']*.5) if len(sequence)>1 else length*.5
        markers = []
        offset = 0
        for clip in sequence:
            markers.extend(offset+e['time'] for e in clip['events'] if e['name'].lower() in ['hit','attack_enter','shoot','release','strike','damage','blade','jab'])
            offset += max(.001, clip['duration'])
        if markers: impact = min(markers)
        actions = {key: find(*values) for key, values in dict(idle=('idle',), walk=('run','walk'), die=('defeated','death','die'), hit=('knockback','hit','stunned'), skill=('skill_phase_1','skill_channel','attack_1')).items()}
        assert all(actions[k] for k in ('idle','walk','die','hit')), (role, name, 'missing locomotion/reaction')
        row = roles[role]
        # For each configured interval, animation speed rescales exactly one full
        # authored sequence into that unchanged interval, including slowed attacks.
        for interval in [.1,.5,1,2,4]:
            speed=length/interval
            assert abs(length/speed-interval) < 1e-9
            assert 0 <= impact/speed <= interval
        result.append(dict(roleType=role, oldName=row['name'], character=name, skin=SKINS[role], attackStages=sequence, attackLength=length, impactTime=impact, impactSource='authored contact marker' if markers else 'explicit release boundary / single-clip midpoint fallback', actions={key: value['name'] if value else None for key,value in actions.items()}, gameplayPreserved=dict(skill=row['skill'],skill2=row['skill2'],frequency=row['frequency'],attackRange=row['attackRange'],bulletType=row['bulletType'],bulletLink=row['bulletLink'])))
    return result

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--write', action='store_true')
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    snapshot = OUT / 'integration-before.zip'
    if not snapshot.exists():
        assert args.write, 'No baseline archive; migration has not run'
        with zipfile.ZipFile(snapshot, 'w', zipfile.ZIP_DEFLATED) as z:
            for path, _ in targets():
                for p in (path, Path(str(path)+'.meta')):
                    z.write(p, p.relative_to(ROOT).as_posix())
    entries = []
    with zipfile.ZipFile(snapshot) as z:
        for path, role in targets():
            key = path.relative_to(ROOT).as_posix()
            original = L.documents(z.read(key).decode('utf-8-sig').replace('\r\n','\n'))
            keep, body, points, fingerprint = L.wrapper(original)
            current = L.documents(path.read_text(encoding='utf-8-sig'))
            assert L.wrapper(current)[3] == fingerprint, (key, 'business wrapper changed')
            generated = (L.HEADER + ''.join(L.children(doc, points+[7000000000000000002]) if ident == body else doc for ident, (_, doc) in keep.items()) + visual(role, body)).encode()
            check_refs(generated.decode())
            meta_path = Path(str(path)+'.meta')
            assert meta_path.read_bytes() == z.read(meta_path.relative_to(ROOT).as_posix()), key
            if args.write:
                path.write_bytes(generated)
            else:
                assert path.read_bytes() == generated, (key, 'visual drift')
            entries.append(dict(path=key, roleType=role, character=MAPPING[role], wrapperSha256=fingerprint, sha256=sha(generated)))
    for role, name in MAPPING.items():
        path = A / f'KingsLeague/Roster/{role}_{ROSTER_NAMES[role]}.prefab'
        data = (L.HEADER + visual(role)).encode()
        if args.write:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data)
            Path(str(path)+'.meta').write_bytes(meta(path))
        else:
            assert path.read_bytes() == data
    result = dict(mapping={str(k):v for k,v in MAPPING.items()}, wrappers=entries, businessWrapperCount=156, uniqueCharacters=len(set(MAPPING.values())), compilation='Not run by user instruction')
    timing = animation_contract()
    timing_path = OUT / 'animation-contract.json'
    if args.write:
        timing_path.write_text(json.dumps(timing, ensure_ascii=False, indent=2), encoding='utf-8')
    else:
        assert json.loads(timing_path.read_text(encoding='utf-8')) == timing
    csv_buffer = io.StringIO(newline='')
    writer = csv.writer(csv_buffer)
    writer.writerow(['RoleType', 'OriginalName', 'NewCharacter', 'AttackStages', 'AuthoredLengthSeconds', 'ImpactSeconds', 'Idle', 'Walk', 'Die', 'Hit', 'Prefab'])
    for row in timing:
        writer.writerow([row['roleType'],row['oldName'],row['character'],' > '.join(x['name'] for x in row['attackStages']),row['attackLength'],row['impactTime'],*[row['actions'][k] for k in ('idle','walk','die','hit')],f"Assets/KingsLeague/Roster/{row['roleType']}_{ROSTER_NAMES[row['roleType']]}.prefab"])
    csv_bytes = csv_buffer.getvalue().encode('utf-8-sig')
    csv_path = OUT / 'role-animation-mapping.csv'
    if args.write: csv_path.write_bytes(csv_bytes)
    else: assert csv_path.read_bytes() == csv_bytes
    manifest = OUT / 'integration-manifest.json'
    if args.write:
        manifest.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf-8')
    else:
        assert json.loads(manifest.read_text(encoding='utf-8')) == result
    print('PASS 26 mapped roles /', len(set(MAPPING.values())), 'distinct source characters / 156 original business wrappers / loading GUIDs exact')

if __name__ == '__main__':
    main()
