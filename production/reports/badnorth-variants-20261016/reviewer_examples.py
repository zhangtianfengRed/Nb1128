from pathlib import Path
import sys
O=Path(__file__).parent
s=(O.parent/'badnorth-character-builder-20261016/reviewer_acceptance.py').read_text(encoding='utf-8-sig')
s=s.replace("(O/'reviewer-user-baseline.json')", "(O.parent/'badnorth-character-builder-20261016/reviewer-user-baseline.json')")
for name in ['Variants_Soldier_Standard','Variants_Hero_Standard','Variants_Hero_Standard_Giant','Variants_Berserker_Shield10']:
 sys.argv=['reviewer_acceptance.py','Assets/BadNorthReusable/GeneratedHeroes/'+name]
 code=s.replace("O/'reviewer-acceptance-results.json'", "O/'reviewer-acceptance-"+name+".json'")
 try:exec(compile(code,str(O/'acceptance.py'),'exec'),{'__file__':str(O/'acceptance.py'),'__name__':'__main__'})
 except SystemExit as e:
  if e.code:raise
