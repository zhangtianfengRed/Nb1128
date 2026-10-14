from pathlib import Path
import openpyxl, json
root=Path('E:/numberBattle/production/reports/mcp-repair-20260920')
for name in ['Guide','Affix','Sound']:
 a=openpyxl.load_workbook(root/'content-baseline'/'xls(1)'/'xls'/f'{name}.xlsx')
 b=openpyxl.load_workbook(Path('E:/numberBattle/xls(1)/xls')/f'{name}.xlsx')
 changes=[];style_changes=[]
 assert a.sheetnames==b.sheetnames
 for sa,sb in zip(a,b):
  for row in sa:
   for ca in row:
    cb=sb[ca.coordinate]
    if ca.value!=cb.value: changes.append([sa.title,ca.coordinate,ca.value,cb.value])
    if str(ca.font)!=str(cb.font) or str(ca.fill)!=str(cb.fill) or str(ca.alignment)!=str(cb.alignment) or ca.number_format!=cb.number_format:
     style_changes.append([sa.title,ca.coordinate])
  print(name,sa.title,'tables',list(sa.tables),list(sb.tables),'merged',str(sa.merged_cells),str(sb.merged_cells),'freeze',sa.freeze_panes,sb.freeze_panes)
 print(name,'values',json.dumps(changes,ensure_ascii=False),'styles',len(style_changes),style_changes[:5])
