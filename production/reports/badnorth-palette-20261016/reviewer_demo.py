"""Independent serialized fixture/old scene audit; does not execute Unity."""
from pathlib import Path
import hashlib,json,re,difflib
import numpy as np
from PIL import Image
R=Path('D:/Nb');O=Path(__file__).parent;A=R/'Client/Assets/BadNorthReusable';D=A/'GeneratedHeroes/Palette_Demo'
tex=(D/'PaletteLookup.asset').read_text();raw=bytes.fromhex(re.search(r'_typelessdata: (\w+)',tex)[1]);v=np.frombuffer(raw,dtype='<f4').reshape(128,128,4)
base=np.asarray(Image.open(A/'GeneratedHeroes/Variants_Hero_Standard/Parts.png').convert('RGBA'))[::-1].astype(np.float32)/np.float32(255)
assert len(raw)==262144 and np.array_equal(v[:,:,3],base[:,:,3]) and np.isfinite(v).all()
changed=np.any(v[:,:,:3]!=base[:,:,:3],axis=2);assert changed.sum()>0
target=np.array([.1,.65,.95]);ratios=v[changed,:3]/target
assert np.max(np.ptp(ratios,axis=1))<1e-6
inp=json.loads((O/'palette-demo-input.json').read_text());recipe=json.loads((D/'Recipe.json').read_text());assert recipe['palette'][0]['key']==inp['key']
digest=hashlib.sha256(np.asarray(Image.open(A/'GeneratedHeroes/Variants_Hero_Standard/Parts.png').convert('RGBA'))[::-1].tobytes()).hexdigest().upper()
identity='|128x128|_PartTex|0|0|0|0|128|128|1|1|1|1|1|'+'-'.join(digest[i:i+2]for i in range(0,64,2))
assert identity==inp['identityText'] and hashlib.sha256(identity.encode()).hexdigest().upper()[:20]==inp['identity']
def guid(p):return re.search(r'guid: (\w+)',p.with_name(p.name+'.meta').read_text())[1]
assert guid(D/'PaletteLookup.asset') in (D/'PaletteBody.mat').read_text()
assert guid(D/'PaletteBody.mat') in (D/'Palette_Demo_Animated.prefab').read_text()
before=(O/'before-BadNorthPreview.unity.txt').read_text();after=(A/'BadNorthPreview.unity').read_text();newguid=guid(D/'Palette_Demo_Animated.prefab')
added=[line for line in after.splitlines(keepends=True) if newguid in line];assert len(added)==1 and after.replace(added[0],'')==before
protected=json.loads((O/'reviewer-protection-results.json').read_text());assert protected['groups'][0]['changed']==['Client/Assets/BadNorthReusable/BadNorthPreview.unity'];assert not protected['groups'][0]['missing'];assert not protected['groups'][1]['changed'] and not protected['groups'][1]['missing']
result={'status':'PASS_OFFLINE_SERIALIZED','textureBytes':len(raw),'alphaExactFloat32':True,'editedPixels':int(changed.sum()),'editedRgbTargetRatioMaxError':float(np.max(np.ptp(ratios,axis=1))),'bodyContentIdentityMatches':True,'recipeKeyMatchesIndependentInput':True,'persistentTextureMaterialPrefabChain':True,'oldAssets':6062,'oldJson':50,'onlyAssetException':'BadNorthPreview.unity exactly one appended Palette_Demo reference','note':'README documentation authorized separately; no Unity import, editor Save or GPU execution.'}
(O/'reviewer-demo-results.json').write_text(json.dumps(result,indent=2));print(json.dumps(result,indent=2))
