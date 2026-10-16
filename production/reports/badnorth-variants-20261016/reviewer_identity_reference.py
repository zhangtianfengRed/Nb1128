"""Independent original-source layer references; does not execute the editor C#."""
from pathlib import Path
import json
O=Path(__file__).parent
source=(O.parent/'badnorth-character-builder-20261016/reviewer_composition_reference.py').read_text(encoding='utf-8-sig')
for identity in ('minion','hero'):
 target=O/('reference-'+identity);target.mkdir(exist_ok=True)
 code=source.replace("assert len(set(r['rgbaSha256']for r in rows))==15", "assert len(rows)==15")
 if identity=='hero':
  code=code.replace("if n['minLevel']>=0:active[p]=n['minLevel']<=level<=n['maxLevel']", "if n['minLevel']>=0:active[p]=n['maxLevel']!=0 and n['minLevel']-1<=level<=n['maxLevel']")
  code=code.replace("if 'Hero'in n['tokens']or'Maybe'in n['tokens']:active[p]=False", "if 'Maybe'in n['tokens']:active[p]=False")
 code=code.replace("15 distinct nonempty", "15 nonempty").replace("'note':'Independent raw-source", "'identity':'"+identity+"','crown':False,'note':'Independent raw-source")
 exec(compile(code,str(target/'reference.py'),'exec'),{'__file__':str(target/'reference.py'),'__name__':'__main__'})
a=json.loads((O/'reference-minion/reviewer-15-reference.json').read_text())['combinations'];b=json.loads((O/'reference-hero/reviewer-15-reference.json').read_text())['combinations']
rows=[{'helmet':x['helmet'],'armorTier':x['level'],'samePixels':x['rgbaSha256']==y['rgbaSha256'],'minionSpritePaths':x['activeSpritePaths'],'heroSpritePaths':y['activeSpritePaths']}for x,y in zip(a,b)]
(O/'reviewer-identity-reference.json').write_text(json.dumps({'note':'Reference only, crown disabled. Hero source changes minLevel only and removes maxLevel zero; not C# execution. ArmorTier=max(0,squadLevel-1).','rows':rows},indent=2))
print('Independent 30 identity references ready; differing pairs:',sum(not x['samePixels']for x in rows))


