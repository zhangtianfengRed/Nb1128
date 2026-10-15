"""Independent raw controller-to-clip roster coverage, no asset writes."""
from pathlib import Path
import re,json
OUT=Path(__file__).resolve().parent
BASE=Path('D:/BadNorth_PC_Extract/raw-export/ExportedProject/Assets')
index={}
for meta in BASE.rglob('*.meta'):
    m=re.search(r'^guid: ([a-f0-9]{32})',meta.read_text(encoding='utf-8-sig'),re.M)
    if m:index[m[1]]=meta.with_suffix('')
rows=json.loads((OUT/'reviewer-raw-audit.json').read_text())['prefabs']
characters=[r for r in rows if r['rendererTotal'] and r['animators'] and Path(r['path']).stem.startswith(('English_','Viking_'))]
clips=set();roster=[]
for row in characters:
    controllers=[];names=set()
    for guid in row['controllerGuids']:
        controller=index[guid];controllers.append(controller.relative_to(BASE).as_posix())
        for cg in set(re.findall(r'guid: ([a-f0-9]{32})',controller.read_text())):
            path=index.get(cg)
            if path and path.suffix=='.anim':names.add(path.name)
    clips.update(names);roster.append({'prefab':row['path'],'controllers':controllers,'clips':sorted(names)})
family_clips={p.name for p in (BASE/'AnimationClip').glob('*.anim') if p.stem.startswith(('Archer_','Onehanded_','Spearman_','Swordsman_','Twohanded_'))}
result={'roster':roster,'allCharacterControllerClips':sorted(clips),'allFamilyNamedClips':sorted(family_clips),'familyNamedOutsideControllers':sorted(family_clips-clips),'allRawAnimationClips':sorted(p.name for p in (BASE/'AnimationClip').glob('*.anim'))}
(OUT/'reviewer-controller-coverage.json').write_text(json.dumps(result,indent=2)+'\n')
print({'characters':len(roster),'controllerClips':len(clips),'familyNamedClips':len(family_clips),'familyNamedOutsideControllers':sorted(family_clips-clips)})
