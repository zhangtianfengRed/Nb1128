import json,hashlib,pathlib,re
R=pathlib.Path('D:/Nb'); O=R/'production/reports/badnorth-existing-character-edit-20261016'
b=json.loads((O/'reviewer-baseline.json').read_text(encoding='utf-8-sig'))
external=json.loads((O/'reviewer-external-baseline.json').read_text(encoding='utf-8-sig'))
b.update(external)
changed=[];missing=[]
for p,h in b.items():
 f=R/p
 if not f.exists():missing.append(p)
 elif hashlib.sha256(f.read_bytes()).hexdigest()!=h:changed.append(p)
works=[]
for f in (R/'Client/Assets/BadNorthReusable/GeneratedHeroes').rglob('Recipe.json'):
 d=json.loads(f.read_text(encoding='utf-8-sig')); name=''.join(c for c in d.get('name','') if c.isalnum() or c in '_-'); out=f.parent/(name+'_Animated.prefab')
 works.append(dict(recipe=str(f.relative_to(R)),version=d.get('version'),outputExists=out.exists(),authoredSource=d.get('authoredSource'),paletteCount=len(d.get('palette',[]))))
result=dict(baselineCount=len(b),changed=changed,missing=missing,works=works,scope='Static filesystem protection/discovery only; no Unity API or save transaction executed')
(O/'reviewer-protection-results.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(dict(baselineCount=len(b),changed=changed,missing=missing,works=len(works)),ensure_ascii=False))
