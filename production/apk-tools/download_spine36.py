import pathlib,urllib.request,concurrent.futures
root=pathlib.Path('Client/Assets/KingsLeague/LegacySpine36'); root.mkdir(parents=True,exist_ok=True)
paths=[str(p.relative_to('Client/Assets/Spine/Runtime/spine-csharp')).replace('\\','/') for p in pathlib.Path('Client/Assets/Spine/Runtime/spine-csharp').rglob('*.cs')]
def get(p):
 try:
  data=urllib.request.urlopen('https://raw.githubusercontent.com/EsotericSoftware/spine-runtimes/3.6/spine-csharp/src/'+p,timeout=30).read().decode('utf-8-sig')
  data=data.replace('namespace Spine {','namespace KingsLeague.Spine36 {').replace('namespace Spine\n','namespace KingsLeague.Spine36\n').replace('using Spine;','using KingsLeague.Spine36;').replace('Spine.Animation','KingsLeague.Spine36.Animation')
  dest=root/p;dest.parent.mkdir(parents=True,exist_ok=True);dest.write_text(data,encoding='utf-8');return p+' OK'
 except Exception as e:return p+' '+str(e)
with concurrent.futures.ThreadPoolExecutor(max_workers=12) as pool:
 for r in pool.map(get,paths):print(r)
