"""Report actual serialized art geometry, including inherited overrides; never edits Assets."""
from pathlib import Path
import json,re,importlib.util
ROOT=Path(__file__).resolve().parents[2];OUT=ROOT/'production/reports/kings-league-characterstyle-ui-20261021'
s=importlib.util.spec_from_file_location('ledger',ROOT/'production/scripts/kings-league-characterstyle-ledger.py');L=importlib.util.module_from_spec(s);s.loader.exec_module(L)
def main():
 names=['img_zjm_bg','img_js_gxhd_e','img_js_sb_e','img_js_sl_e','img_js_sl_guang','font_sl','font_sb','font_gxhd','img_zjm_font_htde']
 assets={}
 for n in names:
  for p in (ROOT/'Client/Assets/RawAssets').rglob(n+'.*'):
   if p.suffix=='.meta':continue
   m=Path(str(p)+'.meta')
   if not m.exists():continue
   guid=re.search(r'^guid: (\w+)',m.read_text(),re.M)[1];assets[guid]=p.relative_to(ROOT).as_posix()
 result=[]
 for folder in ['Client/Assets/AddressablesContent','Client/Assets/Resources']:
  for p in (ROOT/folder).rglob('*.prefab'):
   text=L.read(p)
   if not any(g in text for g in assets):continue
   ds=L.docs(text);trs={i:t for i,(k,t)in ds.items()if k in[4,224]};gos={i:t for i,(k,t)in ds.items()if k==1};gotr={L.ref(t,'m_GameObject'):i for i,t in trs.items()}
   def node(go):
    tr=trs.get(gotr.get(go),'');parent=L.ref(tr,'m_Father');return(node(L.ref(trs[parent],'m_GameObject'))+'/'if parent in trs else'')+(L.field(gos.get(go,''),'m_Name')or str(go))
   for ident,(kind,t)in ds.items():
    refs=[g for g in assets if g in t]
    if not refs:continue
    go=L.ref(t,'m_GameObject');tr=trs.get(gotr.get(go),'')
    result.append(dict(consumer=p.relative_to(ROOT).as_posix(),documentID=ident,unityClass=kind,node=node(go),assets=[assets[g]for g in refs],rect={k:L.field(tr,k)for k in['m_AnchorMin','m_AnchorMax','m_Pivot','m_AnchoredPosition','m_SizeDelta','m_LocalScale']},image={k:L.field(t,k)for k in['m_Color','m_Type','m_PreserveAspect','m_RaycastTarget']},active=L.field(gos.get(go,''),'m_IsActive'),document=t))
 (OUT/'main-results-level-presentation-contract.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8');print('contracts',len(result))
if __name__=='__main__':main()
