"""Read Assets, write report-only CPU color-region fixtures. Does not run Unity/C#.

Mirrors ColorBlocks convex RG coverage, RGB clustering and connected seed regions.
The independent reviewer must compare this model to the actual C# implementation.
"""
from pathlib import Path
from collections import Counter, deque
import re, json, math, hashlib, sys
import numpy as np
from PIL import Image, ImageDraw

ROOT=Path(__file__).resolve().parents[2]
ASSETS=ROOT/'Client/Assets/BadNorthReusable'
OUT=ROOT/'production/reports/badnorth-palette-20261016'
INDEX={re.search(r'^guid: (\w+)',p.read_text(encoding='utf-8-sig'),re.M)[1]:p.with_suffix('') for p in ASSETS.rglob('*.meta') if re.search(r'^guid: (\w+)',p.read_text(encoding='utf-8-sig'),re.M)}

def image(p): return np.asarray(Image.open(p).convert('RGBA'),dtype=np.float64)[::-1]/255
def vector(text,key,default):
    m=re.search(re.escape(key)+r': \{[^}]+\}',text)
    return np.array([float(x) for x in re.findall(r': (-?[\d.eE+-]+)',m[0])]) if m else np.array(default,dtype=float)
def texpath(text,prop):return INDEX[re.search(re.escape(prop)+r':\n\s+m_Texture:.*guid: (\w+)',text)[1]]
def mark(active,p):
    x,y=np.floor(p).astype(int);h,w=active.shape
    if x+1<0 or x-1>=w or y+1<0 or y-1>=h:return
    active[max(0,y-1):min(h,y+2),max(0,x-1):min(w,x+2)]=True
def cross(a,b):return a[0]*b[1]-a[1]*b[0]
def triangle(active,a,b,c):
    for p in (a,b,c):mark(active,p)
    area=cross(b-a,c-a)
    if abs(area)<1e-5:return
    h,w=active.shape;lo=np.maximum(0,np.floor(np.minimum(np.minimum(a,b),c)).astype(int)-1);hi=np.minimum([w-1,h-1],np.ceil(np.maximum(np.maximum(a,b),c)).astype(int)+1)
    if np.any(hi<lo):return
    yy,xx=np.mgrid[lo[1]:hi[1]+1,lo[0]:hi[0]+1];px=xx+.5;py=yy+.5
    u=((b[0]-px)*(c[1]-py)-(b[1]-py)*(c[0]-px))/area
    v=((c[0]-px)*(a[1]-py)-(c[1]-py)*(a[0]-px))/area
    valid=(u>=0)&(v>=0)&(u+v<=1)
    ys,xs=np.where(valid)
    for dy in (-1,0,1):
      for dx in (-1,0,1):active[np.clip(ys+lo[1]+dy,0,h-1),np.clip(xs+lo[0]+dx,0,w-1)]=True
def hull(active,points):
    pts=sorted(set(map(tuple,points)));lower=[]
    if len(pts)<3:
      for p in pts:mark(active,p)
      return
    for p in pts:
      p=np.array(p)
      while len(lower)>=2 and cross(lower[-1]-lower[-2],p-lower[-1])<=0:lower.pop()
      lower.append(p)
    upper=[]
    for p in reversed(pts):
      p=np.array(p)
      while len(upper)>=2 and cross(upper[-1]-upper[-2],p-upper[-1])<=0:upper.pop()
      upper.append(p)
    polygon=lower[:-1]+upper[:-1]
    if len(polygon)<3:
      for p in pts:mark(active,p)
    for i in range(1,len(polygon)-1):triangle(active,polygon[0],polygon[i],polygon[i+1])
def body_coverage(shape,sprites,offset,tiling):
    active=np.zeros(shape[:2],bool);cells=set()
    for p in sprites:
      a=np.asarray(Image.open(p).convert('RGBA'))[::-1];h,w,_=a.shape
      right=a[:,np.minimum(np.arange(w)+1,w-1)];up=a[np.minimum(np.arange(h)+1,h-1)];diag=up[:,np.minimum(np.arange(w)+1,w-1)]
      quad=np.stack([a,right,diag,up],axis=2);valid=quad[:,:,:,3].max(axis=2)>0
      for row in quad[valid,:,:2].reshape(-1,8):cells.add(tuple(row.tolist()))
    for row in sorted(cells):hull(active,np.array(row).reshape(4,2)/255*tiling[:2]+offset[:2])
    return active
def neighbors(p,w,h):
    x=p%w;y=p//w
    if x>0:yield p-1
    if x+1<w:yield p+1
    if y>0:yield p-w
    if y+1<h:yield p+w
def partition(pixels,active,factor):
    h,w,_=pixels.shape;effective=pixels[:,:,:3]*factor[:3];rgb=np.rint(np.clip(effective,0,1)*255).astype(int)
    packed=(rgb[:,:,0]<<16)|(rgb[:,:,1]<<8)|rgb[:,:,2];valid=active&(pixels[:,:,3]>=.5);hist=Counter(packed[valid].tolist());colors=[];mapping={}
    for value,count in sorted(hist.items(),key=lambda x:(-x[1],x[0])):
      color=np.array([(value>>16)&255,(value>>8)&255,value&255])/255;chosen=-1;best=.055**2
      for i,c in enumerate(colors):
        distance=float(np.dot(color-c,color-c))
        if distance<best:best=distance;chosen=i
      if chosen<0:chosen=len(colors);colors.append(color)
      mapping[value]=chosen
    classes=np.full(h*w,-1,int);labels=np.full(h*w,-1,int)
    for i in np.flatnonzero(valid):classes[i]=mapping[int(packed.flat[i])]
    slots=[]
    for start in np.flatnonzero(valid):
      if labels[start]>=0:continue
      region=len(slots);cl=classes[start];queue=deque([int(start)]);labels[start]=region;members=[]
      while queue:
        p=queue.popleft();members.append(p)
        for n in neighbors(p,w,h):
          if classes[n]==cl and labels[n]<0:labels[n]=region;queue.append(n)
      slots.append(dict(original=colors[cl],members=members))
    queue=deque(np.flatnonzero(labels>=0).tolist());flat=active.ravel()
    while queue:
      p=queue.popleft()
      for n in neighbors(p,w,h):
        if labels[n]<0 and flat[n]:labels[n]=labels[p];queue.append(n)
    return labels.reshape(h,w),slots
def apply(pixels,factor,labels,slots,choices):
    changed=choices
    if not changed:return pixels.copy(),factor.copy()
    result=pixels.copy();result[:,:,:3]*=factor[:3];weights=np.array([.299,.587,.114])
    for i,color in changed.items():
      mask=labels==i;reference=np.dot(slots[i]['original'],weights);shade=(result[mask,:3]@weights)/reference if reference>1e-5 else np.ones(mask.sum())
      result[mask,:3]=np.array(color)[None,:]*shade[:,None]
    newfactor=factor.copy();newfactor[:3]=1
    return result,newfactor
def check_case(name,pixels,active,factor,sprites=None,offset=None,tiling=None):
    labels,slots=partition(pixels,active,factor);assert slots,name
    default,df=apply(pixels,factor,labels,slots,{})
    assert np.array_equal(default,pixels) and np.array_equal(df,factor)
    white,wf=apply(pixels,factor,labels,slots,{i:np.ones(3) for i in range(len(slots))})
    assert np.array_equal(white[:,:,3],pixels[:,:,3]) and wf[3]==factor[3]
    reached=labels>=0;chroma=np.ptp(white[reached,:3],axis=1);assert chroma.max()<1e-10
    selected=max(range(len(slots)),key=lambda i:len(slots[i]['members']))
    baseline=pixels[:,:,:3]*factor[:3];errors=[]
    for color in ([1,0,0],[0,1,0],[0,0,1]):
      changed,cf=apply(pixels,factor,labels,slots,{selected:color});mask=labels!=selected
      errors.append(float(np.max(np.abs(changed[mask,:3]*cf[:3]-baseline[mask]))))
      assert errors[-1]<1e-10 and np.array_equal(changed[:,:,3],pixels[:,:,3]) and cf[3]==factor[3]
    counts=[len(s['members']) for s in slots]
    result=dict(name=name,slots=len(slots),tinySeedRegions=sum(c<=2 for c in counts),seedPixels=sum(counts),reachablePixels=int(active.sum()),defaultExact=True,alphaExact=True,whiteMaxChroma=float(chroma.max()),singleRegionUnaffectedMaxError=max(errors),factorAlpha=float(factor[3]))
    if sprites:
      chosen=next((p for p in sprites if 'Idle' in p.name),sprites[0]);enc=image(chosen);yy=np.clip(np.floor(offset[1]+enc[:,:,1]*tiling[1]).astype(int),0,pixels.shape[0]-1);xx=np.clip(np.floor(offset[0]+enc[:,:,0]*tiling[0]).astype(int),0,pixels.shape[1]-1)
      images=[]
      red,rf=apply(pixels,factor,labels,slots,{selected:[1,0,0]})
      for lookup,tint,title in [(pixels,factor,'Original'),(white,wf,'White'),(red,rf,'One region red')]:
        part=lookup[yy,xx];visible=(enc[:,:,3]>.5)&(part[:,:,3]>.5);assert visible.sum()>0,name
        rgb=part[:,:,:3]*(1+enc[:,:,2:3])*tint[:3];canvas=np.empty_like(rgb);canvas[:]=[.14,.18,.23];canvas[visible]=np.clip(rgb[visible],0,1)
        im=Image.fromarray(np.rint(canvas[::-1]*255).astype('uint8')).resize((240,240),Image.Resampling.NEAREST);ImageDraw.Draw(im).text((5,5),title,fill='white');images.append(im)
      sheet=Image.new('RGB',(720,240));[sheet.paste(im,(i*240,0))for i,im in enumerate(images)];sheet.save(OUT/(name+'.png'));result['decodedVisiblePixels']=int(visible.sum())
    return result
def main():
    OUT.mkdir(exist_ok=True);inventory=json.loads((OUT/'reviewer-body-frame-inventory.json').read_text())['bodies'];rows=[]
    for row in inventory:
      role=row['role']
      if not role.startswith(('English_','Viking_')):continue
      mat=(ASSETS/'Characters'/role/'Prefabs'/(role+'_Body.mat')).read_text();pixels=image(texpath(mat,'_PartTex'));offset=vector(mat,'_PartOffset',[0,0,0,0]);tiling=vector(mat,'_PartTexTiling',[128,128,1,1]);factor=vector(mat,'_Tint',[1,1,1,1]);sprites=[ROOT/p for p in row['spriteAssets']]
      active=body_coverage(pixels.shape,sprites,offset,tiling);result=check_case(role,pixels,active,factor,sprites,offset,tiling);rows.append(result);print(role,result['slots'],flush=True)
      if role=='English_SwordShield':
        rows.append(check_case('LegacyV3_TintedBody',pixels,active,factor*np.array([.45,.7,.9,.65]),sprites,offset,tiling))
      if role=='English_Standard':
        composed=image(ASSETS/'GeneratedHeroes/Variants_Hero_Standard/Parts.png');ca=body_coverage(composed.shape,sprites,np.zeros(4),tiling);rows.append(check_case('ComposedHero',composed,ca,np.ones(4),sprites,np.zeros(4),tiling))
    rows.extend(equipment_cases())
    (OUT/'palette-model-results.json').write_text(json.dumps(dict(note='Python model, not C# or Unity execution. Body-only nearest lookup visualization; excludes attachment pose and derivative AA.',results=rows),indent=2));print('PASS',len(rows))

def equipment_cases():
    results=[];audit=json.loads((OUT/'source-color-audit.json').read_text())
    for i,option in enumerate(json.loads((ASSETS/'Editor/CharacterEquipmentCatalog.json').read_text())['options']):
      leaf=option['path'].split('/')[-1];row=next(dict(r) for r in audit if r['unit']==option['unit'] and r['renderer']==leaf)
      row['_option']=i;row['_asset']=ROOT/'Client'/option['asset']
      if option['kind']=='mesh':row['mesh']=row['_asset'].relative_to(ASSETS).as_posix()
      audit.append(row)
    for row in audit:
      if not row['unit'].startswith(('English_','Viking_')) or not any(s in row['shader'] for s in ('FlatVoxel','Billboard')):continue
      mat=(ASSETS/row['material']).read_text();factor=vector(mat,'_Tint',[1,1,1,1])
      if 'mesh' in row:
        pixels=image(texpath(mat,'_MainTex'));active=np.zeros(pixels.shape[:2],bool);mesh=(ASSETS/row['mesh']).read_text();channels=[tuple(map(int,x)) for x in re.findall(r'- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)',mesh)];assert channels[3][3]==0
        uv=channels[4];assert uv[0]==0 and uv[2]==0 and uv[3]==2
        stride=max(o+d*4 for s,o,f,d in channels if s==0);data=bytes.fromhex(re.search(r'_typelessdata: (\w+)',mesh)[1]);count=int(re.search(r'm_VertexCount: (\d+)',mesh)[1]);coords=np.ndarray((count,2),dtype='<f4',buffer=data,offset=uv[1],strides=(stride,4)).astype(float)*[pixels.shape[1],pixels.shape[0]]
        triangles=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',mesh)[1]),dtype='<u2').reshape(-1,3)
        for a,b,c in triangles:triangle(active,coords[a],coords[b],coords[c])
      else:
        prefab=(ASSETS/'Characters'/row['unit']/'Prefabs'/(row['unit']+'.prefab')).read_text();docs={int(i):(int(k),b)for k,i,b in re.findall(r'^--- !u!(\d+) &(\d+)\n(.*?)(?=^--- !u!|\Z)',prefab,re.M|re.S)}
        go=next(i for i,(k,b) in docs.items() if k==1 and re.search(r'^  m_Name: '+re.escape(row['renderer'])+r'$',b,re.M));sr=next(b for k,b in docs.values() if k==212 and 'm_GameObject: {fileID: '+str(go)+'}' in b);sp=row.get('_asset',INDEX[re.search(r'm_Sprite:.*guid: (\w+)',sr)[1]]);pixels=image(sp);active=np.ones(pixels.shape[:2],bool);factor[:3]*=vector(sr,'m_Color',[1,1,1,1])[:3]
      name=row['unit']+'_'+row['renderer']+('_Option'+str(row['_option']) if '_option' in row else '');r=check_case(name,pixels,active,factor);results.append(r);print(name,r['slots'],flush=True)
      if row['unit']=='English_SwordShield' and '_option' not in row:results.append(check_case('LegacyV3_TintedShield',pixels,active,factor*np.array([.9,.3,.5,.8])))
    return results
if __name__=='__main__':
    if '--composed-only' in sys.argv:
      row=next(r for r in json.loads((OUT/'reviewer-body-frame-inventory.json').read_text())['bodies'] if r['role']=='English_Standard');sprites=[ROOT/p for p in row['spriteAssets']];pixels=image(ASSETS/'GeneratedHeroes/Variants_Hero_Standard/Parts.png');tiling=np.array([128,128,1,1]);offset=np.zeros(4);active=body_coverage(pixels.shape,sprites,offset,tiling);result=check_case('ComposedHero',pixels,active,np.ones(4),sprites,offset,tiling)
      report=OUT/'palette-model-results.json';data=json.loads(report.read_text());data['results']=[result if r['name']=='ComposedHero' else r for r in data['results']];report.write_text(json.dumps(data,indent=2));print('PASS composed',result)
    elif '--equipment-only' in sys.argv:
      rows=equipment_cases();(OUT/'palette-equipment-model-results.json').write_text(json.dumps(dict(note='Python texture/UV model; not Unity rendering.',results=rows),indent=2));print('PASS',len(rows))
    else:main()
