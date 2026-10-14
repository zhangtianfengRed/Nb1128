"""Read-only native Priest resource/migration checks; requires Pillow and NumPy."""
import importlib.util,json,re
from pathlib import Path
from PIL import Image
S=importlib.util.spec_from_file_location('qa',Path(__file__).with_name('badnorth-priest-native-qa.py'))
Q=importlib.util.module_from_spec(S);S.loader.exec_module(Q)
N=Q.N;P=N.P;I=N.I

def main():
    root=P.DEST;report=N.REPORT
    authoring=json.loads((root/'Source/PriestAuthoring.json').read_text())
    assert authoring['rigVersion']==3 and authoring['shapeOffset']==[256,128]
    assert authoring['logicalColorDomain']==[128,128] and authoring['colorUV']=='encoded.rg' and not authoring['colorAlphaUsed']
    assert I.digest((root/'Texture2D/PriestNativeColor.png').read_bytes())==authoring['colorSha256']
    assert I.digest((root/'Texture2D/PriestNativeStaff.png').read_bytes())==authoring['staffSha256']
    image=Image.open(root/'Texture2D/PriestNativeColor.png').convert('RGBA')
    assert image.width==image.height and image.getchannel('A').getextrema()==(255,255)
    prefab=(root/'Prefabs/Priest.prefab').read_text();I.check_local_refs(prefab)
    docs=I.documents(prefab);names=I.gameobjects(docs)
    assert names['Priest']==1001 and prefab.count('SpriteRenderer:')==(4 if 'headwear' in authoring else 3) and 'Shoulder' not in prefab
    assert 'guid: '+I.PREVIEW not in prefab
    if 'headwear' in authoring:
        h=authoring['headwear'];hat=root/'Texture2D/PriestNativeMitre.png'
        assert I.digest(hat.read_bytes())==h['sha256']
        hattransform=docs[I.transform(docs,names['PriestMitre'])][1]
        bodyrenderer=next(d for k,d in docs.values()if k==212 and 'guid: '+P.guid(root/'Material/Priest_Body.mat')in d)
        assert I.reference(hattransform,'m_Father')==I.transform(docs,I.reference(bodyrenderer,'m_GameObject'))
        assert max(p['headUVFitRms']for p in h['frameAttachmentPoses'].values())<.004
    assert I.scalar(docs[I.transform(docs,1001)][1],'m_LocalPosition')=='{x: 0, y: 0, z: 0}'
    shader=(root/'Material/PriestNative.shader').read_text()
    assert 'tex2D(_ColorTex, encoded.rg).rgb' in shader and '* i.color.a' in shader
    assert 'SdfCoverage(encoded.a, mainWidth) * SdfCoverage(part.a, partWidth)' in shader
    assert 'ZWrite Off' in shader and 'ZTest Always' not in shader
    rig=Q.Rig();controller=(root/'Prefabs/Priest_Preview.controller').read_text()
    assert controller.count('AnimatorState:')==7
    for action,(length,loop) in P.ACTIONS.items():
        path=root/('Animations/Priest_'+action+'.anim');text=path.read_text();clip=rig.clip(action)
        assert abs(clip['length']-length)<1e-7 and clip['loop']==int(loop)
        assert P.guid(path) in controller and '  m_Name: Priest_'+action+'\n' in text
        pptr=text.split('  m_PPtrCurves:',1)[1].split('  m_SampleRate:',1)[0]
        cache=text.split('    pptrCurveMapping:',1)[1].split('  m_AnimationClipSettings:',1)[0]
        assert re.findall(r'      value: (.*)',pptr)==re.findall(r'    - (.*)',cache),action
        sigil=next(keys for p,a,keys in clip['curves']if p=='HealSigil' and a=='alpha')
        assert Q.hermite(sigil,0)==(0,) and Q.hermite(sigil,length)==(0,)
        if action=='Heal':assert Q.hermite(sigil,.07)[0]>.7
        else:assert all(Q.hermite(sigil,length*n/60)==(0,)for n in range(61))
        if action in ('Cast','Heal'):
            allowed={'BounceAnim/SpearAim/SpearAnim','HealSigil'}
            if 'headwear' in authoring:allowed.add(authoring['headwear']['path'])
            assert all(p in allowed for p,a,k in clip['curves'])
        if 'headwear' in authoring:
            h=authoring['headwear'];tracks=[(a,k)for p,a,k in clip['curves']if p==h['path']]
            assert len(tracks)==3
            expected=[t for t,g in clip['pptr']]or[0]
            for a,keys in tracks:
                assert [t for t,v,i,o in keys]==expected
                assert all(all(abs(x)==float('inf')for x in i+o)for t,v,i,o in keys)
    assert authoring['castDuration']==.8 and authoring['castRelease']==.5 and authoring['healDuration']==.3
    old = json.loads((I.ROOT / 'production/reports/badnorth-roster-replacement-20261013/baseline-hashes.json').read_text(encoding='utf-8'))
    old_hashes = {Path(entry['Path']).resolve(): entry['Hash'].lower() for entry in old['prefabs']}
    backups = I.ROOT / 'production/reports/badnorth-priest-20261014/baseline-prefabs'
    originals = sorted(backups.glob('*.prefab'))
    assert len(originals) == 6
    for before in originals:
        current = I.ASSETS / 'AddressablesContent/Prefab/Fight/Unit/2' / before.name
        assert I.digest(before.read_bytes()) == old_hashes[current.resolve()]
        assert before.with_suffix('.prefab.meta').read_bytes() == current.with_suffix('.prefab.meta').read_bytes()
        prior_wrapper = I.wrapper(I.documents(before.read_text(encoding='utf-8-sig')))[3]
        current_wrapper = I.wrapper(I.documents(current.read_text(encoding='utf-8-sig')))[3]
        assert prior_wrapper == current_wrapper
    prior=json.loads((report/'baseline/production/reports/badnorth-character-integration/prefab-manifest.json').read_text())
    unchanged=[e for e in prior['replacedPrefabs']if e['roleType']!=1005]+prior['retainedPrefabs']
    assert len(unchanged)==150
    for e in unchanged:assert I.digest((I.ROOT/e['path']).read_bytes())==e['sha256'],e['path']
    for e in old['refs']:assert I.digest(Path(e['Path']).read_bytes())==e['Hash'].lower(),e['Path']
    for e in json.loads((report/'baseline-hashes.json').read_text()):
        path=I.ROOT/e['path'];before=report/'baseline'/e['path']
        if path.suffix=='.meta':
            assert re.search(r'^guid: (\w+)',path.read_text(),re.M)[1]==re.search(r'^guid: (\w+)',before.read_text(),re.M)[1]
        if path.suffix=='.png' and path.name not in ('PriestNativeColor.png','PriestNativeStaff.png'):
            assert I.digest(path.read_bytes())==e['sha256']
        if path.name=='BadNorthPreview.unity':assert path.read_bytes()==before.read_bytes()
    refs=json.loads((report/'independent-native-reference-baseline.json').read_text())
    for path,sha in refs.items():assert I.digest((I.ROOT/path).read_bytes())==sha,path
    Q.run(render=False)
    print('PASS: native whole-body + staff + success-only sigil, seven clips with matching PPtr cache, fullRG ColorTex/original SDF; 258 original references/150 other prefabs/23 JSON/156 loading GUIDs/preview unchanged; six Priest wrappers/hooks preserved.')

if __name__=='__main__':main()
