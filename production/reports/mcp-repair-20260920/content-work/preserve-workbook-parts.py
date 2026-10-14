"""Transplant artifact-authored cells only; preserve original XLSX styles and other parts.

The artifact export normalizes unrelated Guide/Sound styles. Do not replace the
workbooks wholesale. Values are taken from its authored output, never reauthored.
"""
from pathlib import Path
from zipfile import ZipFile
import re, xml.etree.ElementTree as ET, json
root=Path('E:/numberBattle/production/reports/mcp-repair-20260920')
ns={'s':'http://schemas.openxmlformats.org/spreadsheetml/2006/main'}
spec={'Guide':['C9'],'Affix':['P112','P177'],'Sound':[f'{c}{r}' for r in [29,30] for c in 'ABCDEFGH']}
records=[]
for name,coords in spec.items():
 original=root/'content-baseline'/'xls(1)'/'xls'/f'{name}.xlsx'
 authored=root/'content-work'/'outputs'/f'{name}.xlsx'
 dest=Path('E:/numberBattle/xls(1)/xls')/f'{name}.xlsx'
 with ZipFile(original) as old, ZipFile(authored) as generated:
  part='xl/worksheets/sheet1.xml'
  doc=ET.fromstring(generated.read(part)); cells={c.attrib['r']:c for c in doc.findall('.//s:sheetData/s:row/s:c',ns)}
  strings=[]
  if 'xl/sharedStrings.xml' in generated.namelist():
   strings=[''.join(e.itertext()) for e in ET.fromstring(generated.read('xl/sharedStrings.xml')).findall('s:si',ns)]
  xml=old.read(part).decode('utf-8')
  prefix=re.search(r'<([\w]*:)?worksheet\b',xml).group(1) or ''
  for coord in coords:
   cell=cells[coord]; t=cell.attrib.get('t','n'); v=cell.find('s:v',ns)
   if t=='s':
    text=strings[int(v.text)]; content='<is><t>'+text.replace('&','&amp;').replace('<','&lt;').replace('>','&gt;')+'</t></is>';t='inlineStr'
   elif t=='inlineStr':
    text=''.join(cell.find('s:is',ns).itertext());content='<is><t>'+text.replace('&','&amp;').replace('<','&lt;').replace('>','&gt;')+'</t></is>'
   else: content='<v>'+v.text+'</v>'
   pattern=rf'<{prefix}c\b[^>]*\br="{coord}"[^>]*?(?:/>|>.*?</{prefix}c>)'
   match=re.search(pattern,xml)
   if match:
    style=re.search(r'\bs="(\d+)"',match.group())
   else:
    template=re.search(rf'<{prefix}c\b[^>]*\br="{coord[0]}28"[^>]*?(?:/>|>.*?</{prefix}c>)',xml)
    style=re.search(r'\bs="(\d+)"',template.group()) if template else None
   styleattr=f' s="{style.group(1)}"' if style else ''
   content=re.sub(r'<(/?)(is|t|v)>',rf'<\1{prefix}\2>',content)
   new=f'<{prefix}c r="{coord}"{styleattr} t="{t}">{content}</{prefix}c>'
   if match: xml=xml[:match.start()]+new+xml[match.end():]
   else:
    row=re.search(rf'<{prefix}row\b[^>]*\br="{coord[1:]}"[^>]*>.*?</{prefix}row>',xml)
    close=f'</{prefix}row>'
    if row: xml=xml[:row.end()-len(close)]+new+xml[row.end()-len(close):]
    else: xml=xml.replace(f'</{prefix}sheetData>',f'<{prefix}row r="{coord[1:]}">{new}</{prefix}row></{prefix}sheetData>')
  if name=='Sound': xml=re.sub(r'<dimension ref="[^"]+"\s*/>','<dimension ref="A1:H30"/>',xml)
  with ZipFile(dest,'w') as out:
   for info in old.infolist(): out.writestr(info,xml.encode('utf-8') if info.filename==part else old.read(info.filename))
 with ZipFile(original) as old,ZipFile(dest) as final:
  changed=[p for p in old.namelist() if old.read(p)!=final.read(p)]
  assert changed==[part],changed
 records.append({'file':str(dest),'authored_cells':coords,'changed_parts':changed,'other_parts_byte_identical':True})
print(json.dumps(records,ensure_ascii=False))
