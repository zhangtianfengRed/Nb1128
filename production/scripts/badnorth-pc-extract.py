"""Read-only PC installation export through a dedicated local AssetRipper process."""
import argparse, hashlib, json, pathlib, subprocess, time, urllib.parse, urllib.request

def main():
    p=argparse.ArgumentParser()
    p.add_argument('--source',default='D:/SteamLibrary/steamapps/common/BadNorth/BadNorth_Data')
    p.add_argument('--tool',default='C:/Users/admin/Documents/Codex/2026-10-13/jian/work/assetripper/AssetRipper.GUI.Free.exe')
    p.add_argument('--output',default='D:/Nb/production/reports/badnorth-pc-20261015')
    p.add_argument('--staging',default='D:/BadNorth_PC_Extract')
    p.add_argument('--port',type=int,default=17873)
    a=p.parse_args(); source=pathlib.Path(a.source); out=pathlib.Path(a.output)
    out.mkdir(parents=True,exist_ok=True); staging=pathlib.Path(a.staging)
    staging.mkdir(parents=True,exist_ok=True); dest=staging/'raw-export'
    if dest.exists(): raise SystemExit('Refusing to overwrite existing raw-export; inspect prior process/result first.')
    rows=[]
    for f in sorted(source.rglob('*')):
        if f.is_file(): rows.append({'path':str(f.relative_to(source)).replace('\\','/'),'bytes':f.stat().st_size,'sha256':hashlib.sha256(f.read_bytes()).hexdigest()})
    (out/'source-manifest.json').write_text(json.dumps({'source':str(source),'files':rows},indent=2),encoding='utf-8')
    settings={'BundledAssetsExportMode':'DirectExport','ScriptContentLevel':'Level2','AudioExportFormat':'Native','ImageExportFormat':'Png','LightmapTextureExportFormat':'Yaml','SpriteExportMode':'Native','ShaderExportMode':'Dummy','TextExportMode':'Parse','ScriptLanguageVersion':'AutoSafe','ScriptExportMode':'Hybrid','DefaultVersion':'0.0.0a0','TargetVersion':'0.0.0a0'}
    (out/'export-settings.json').write_text(json.dumps(settings,indent=2),encoding='utf-8')
    op=urllib.request.build_opener(urllib.request.ProxyHandler({})); url=f'http://127.0.0.1:{a.port}'
    def post(route,data):
        return op.open(url+route,urllib.parse.urlencode(data).encode(),timeout=7200).read()
    with (out/'server.log').open('w',encoding='utf-8') as log:
        proc=subprocess.Popen([a.tool,'--headless','--port',str(a.port),'--log-path',str(out/'assetripper.log')],stdout=log,stderr=log,creationflags=0x08000000)
        (out/'process.json').write_text(json.dumps({'pid':proc.pid,'port':a.port,'status':'running','started':time.time()},indent=2))
        print('AssetRipper PID',proc.pid,'port',a.port,flush=True)
        status='failed'
        try:
            ready=False
            for i in range(60):
                if proc.poll() is not None: raise RuntimeError('AssetRipper exited during startup')
                try: op.open(url,timeout=2); ready=True; break
                except OSError: time.sleep(1)
            if not ready: raise RuntimeError('Local AssetRipper endpoint unreachable; inspect sandbox network permission and server.log')
            print('SETTINGS',len(post('/Settings/Update',settings)),flush=True)
            print('LOAD',source,flush=True); post('/LoadFolder',{'Path':str(source)})
            print('EXPORT',dest,flush=True); response=post('/Export/UnityProject',{'Path':str(dest)})
            (out/'export-response.html').write_bytes(response)
            if not (dest/'ExportedProject/Assets').is_dir(): raise RuntimeError('Expected exported Assets missing')
            status='completed'; print('DONE',flush=True)
        finally:
            proc.terminate()
            try: proc.wait(timeout=15)
            except subprocess.TimeoutExpired: proc.kill(); proc.wait()
            (out/'process.json').write_text(json.dumps({'pid':proc.pid,'port':a.port,'status':status,'ended':time.time()},indent=2))

if __name__=='__main__': main()
