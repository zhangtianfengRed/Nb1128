using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace BadNorthReusable.Editor
{
    // Editor-only copy-on-edit palette. Source images, encoded sprites and old
    // materials never change; an empty choice list is an exact no-op.
    public static class BadNorthColorBlocks
    {
        [Serializable] public sealed class Choice { public string key; public Color color; }
        public sealed class Slot { public string key,label,kind; public Color originalColor; public int pixelCount; internal Source source; internal int region; }
        public sealed class Session
        {
            public List<Slot> slots=new List<Slot>();
            public List<string> warnings=new List<string>();
            internal List<Source> sources=new List<Source>();
            internal List<UnityEngine.Object> owned;
            public int matchedChoices;
        }
        internal sealed class Source
        {
            public Renderer renderer; public Material material; public Texture2D texture;
            public string property,path,kind,identity; public int materialIndex,width,height;
            public Color[] pixels; public Color factor=Color.white;
            public Color originalSpriteColor=Color.white;
            public int[] labels; public bool[] active; public List<Slot> slots=new List<Slot>();
            public bool spriteOverride,respectSpriteAlpha;
            public Mesh mesh; public Color[] meshColors;
            public bool applied;
        }
        public static Session Build(GameObject instance,List<UnityEngine.Object> owned)
        {
            if(!instance)throw new ArgumentNullException(nameof(instance));
            if(QualitySettings.activeColorSpace!=ColorSpace.Gamma)throw new NotSupportedException("色块烘焙目前仅支持本项目的 Gamma 颜色空间，未在 Linear 空间验证");
            var session=new Session{owned=owned};
            foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true).OrderBy(r=>Path(instance.transform,r.transform),StringComparer.Ordinal))
            {
                if(!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.name.IndexOf("shadow",StringComparison.OrdinalIgnoreCase)>=0)continue;
                var materials=renderer.sharedMaterials;
                for(int mi=0;mi<materials.Length;mi++)
                {
                    var mat=materials[mi];if(!mat||!mat.shader)continue;
                    string shader=mat.shader.name;
                    bool body=shader=="BadNorthReusable/Unlit/ColoredCharacter";
                    bool rgba=shader=="BadNorthReusable/Unlit/Billboard"||shader=="BadNorthReusable/Unlit/FlatVoxel"||shader=="BadNorthReusable/Priest/SpriteRGBA";
                    if(!body&&!rgba)continue; // Dedicated procedural banner has its own color controls.
                    var sr=renderer as SpriteRenderer;
                    var tex=(body?mat.GetTexture("_PartTex"):sr&&sr.sprite?sr.sprite.texture:mat.GetTexture("_MainTex"))as Texture2D;
                    if(!tex)continue;
                    var source=new Source{renderer=renderer,material=mat,texture=tex,property=body?"_PartTex":"_MainTex",path=Path(instance.transform,renderer.transform),kind=body||shader.Contains("Priest")?"身体":"装备",materialIndex=mi,width=tex.width,height=tex.height,spriteOverride=!body&&sr,respectSpriteAlpha=shader.Contains("Priest")};
                    source.pixels=Read(tex);source.active=new bool[source.pixels.Length];
                    source.factor=mat.HasProperty("_Tint")?mat.GetColor("_Tint"):Color.white;
                    if(sr&&!body){source.originalSpriteColor=sr.color;source.factor*=new Color(sr.color.r,sr.color.g,sr.color.b,1);}
                    if(body)BodyCoverage(instance,source,sr);
                    else if(sr)
                    {
                        var frames=Sprites(instance,source.path,sr.sprite);
                        if(frames.Any(s=>s.texture!=tex)){session.warnings.Add(source.path+": 多纹理动画装备尚未转换，保持原图");continue;}
                        foreach(var sprite in frames)RectCoverage(source,sprite.rect);
                    }
                    else
                    {
                        var mf=renderer.GetComponent<MeshFilter>();if(!mf||!mf.sharedMesh)continue;
                        source.mesh=mf.sharedMesh;source.meshColors=source.mesh.colors;
                        if(source.meshColors.Length>0)
                        {
                            Color first=source.meshColors[0];
                            if(source.meshColors.Any(c=>Mathf.Abs(c.r-first.r)+Mathf.Abs(c.g-first.g)+Mathf.Abs(c.b-first.b)>.00001f))
                            {session.warnings.Add(source.path+": 非均匀顶点色需独立UV重烘焙，保持原图");continue;}
                            source.factor*=new Color(first.r,first.g,first.b,1);
                        }
                        MeshCoverage(source,mi);
                    }
                    source.identity=Identity(source);
                    Partition(source);
                    if(source.slots.Count==0)continue;
                    session.sources.Add(source);session.slots.AddRange(source.slots);
                }
            }
            return session;
        }
        public static void Apply(Session session,List<Choice> choices)
        {
            session.matchedChoices=0;
            var selected=new Dictionary<string,Color>(StringComparer.Ordinal);
            foreach(var choice in choices??new List<Choice>())if(choice!=null&&choice.key!=null)selected[choice.key]=choice.color;
            foreach(var source in session.sources)
            {
                if(source.applied)
                {
                    var originalMats=source.renderer.sharedMaterials;originalMats[source.materialIndex]=source.material;source.renderer.sharedMaterials=originalMats;
                    if(source.spriteOverride)((SpriteRenderer)source.renderer).color=source.originalSpriteColor;
                    if(source.mesh)source.renderer.GetComponent<MeshFilter>().sharedMesh=source.mesh;
                    source.applied=false;
                }
                var changed=new Dictionary<int,Color>();
                foreach(var slot in source.slots)
                    if(selected.TryGetValue(slot.key,out var color))
                    {
                        session.matchedChoices++;
                        // An explicit choice recolors the entire region, even if
                        // its representative equals the target (near-white
                        // antialias members must also become neutral).
                        changed[slot.region]=color;
                    }
                if(changed.Count==0)continue;
                var pixels=(Color[])source.pixels.Clone();
                for(int i=0;i<pixels.Length;i++)
                {
                    var c=pixels[i];c.r*=source.factor.r;c.g*=source.factor.g;c.b*=source.factor.b;
                    int region=source.labels[i];
                    if(region>=0&&changed.TryGetValue(region,out var target))
                    {
                        Color original=source.slots[region].originalColor;
                        float light=Luma(c),reference=Luma(original);
                        float shade=reference>.00001f?light/reference:1;
                        c.r=target.r*shade;c.g=target.g*shade;c.b=target.b*shade;
                    }
                    pixels[i]=c; // Alpha/SDF is copied bit-for-bit as float, never recolored.
                }
                var texture=new Texture2D(source.width,source.height,TextureFormat.RGBAFloat,false,true){name="ColorBlocks_"+Safe(source.path)+"_"+source.materialIndex,filterMode=source.texture.filterMode,wrapMode=source.texture.wrapMode};
                texture.SetPixels(pixels);texture.Apply();
                var mat=UnityEngine.Object.Instantiate(source.material);mat.name=source.material.name+"_ColorBlocks";
                if(source.spriteOverride)
                {
                    var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/BadNorthReusable/Runtime/Shaders/ColorBlockSprite.shader");
                    if(!shader)throw new InvalidOperationException("缺少独立色块 Sprite shader");
                    mat.shader=shader;
                    mat.SetTexture("_BlockRGB",texture);mat.SetFloat("_RespectVertexAlpha",source.respectSpriteAlpha?1:0);
                    var sr=(SpriteRenderer)source.renderer;sr.color=new Color(1,1,1,source.originalSpriteColor.a);
                }
                else mat.SetTexture(source.property,texture);
                if(mat.HasProperty("_Tint"))mat.SetColor("_Tint",new Color(1,1,1,source.factor.a));
                if(source.meshColors!=null&&source.meshColors.Length>0)
                {
                    var mesh=UnityEngine.Object.Instantiate(source.mesh);mesh.name=source.mesh.name+"_ColorBlocks";
                    mesh.colors=source.meshColors.Select(c=>new Color(1,1,1,c.a)).ToArray();source.renderer.GetComponent<MeshFilter>().sharedMesh=mesh;session.owned.Add(mesh);
                }
                var mats=source.renderer.sharedMaterials;mats[source.materialIndex]=mat;source.renderer.sharedMaterials=mats;
                session.owned.Add(texture);session.owned.Add(mat);
                source.applied=true;
            }
        }
        // A temporary source-part map, not a character render. The caller owns
        // this texture and must DestroyImmediate it when selection changes.
        public static Texture2D RegionPreview(Slot slot)
        {
            if(slot==null||slot.source==null)return null;
            var s=slot.source;int minx=s.width,miny=s.height,maxx=-1,maxy=-1;
            for(int i=0;i<s.active.Length;i++)if(s.active[i])
            {int x=i%s.width,y=i/s.width;minx=Mathf.Min(minx,x);maxx=Mathf.Max(maxx,x);miny=Mathf.Min(miny,y);maxy=Mathf.Max(maxy,y);}
            if(maxx<minx)return null;
            int width=maxx-minx+1,height=maxy-miny+1;var pixels=new Color[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                int p=(y+miny)*s.width+x+minx;Color c=s.pixels[p];
                c.r*=s.factor.r;c.g*=s.factor.g;c.b*=s.factor.b;
                bool selected=s.labels[p]==slot.region;
                if(!selected){c.r*=.2f;c.g*=.2f;c.b*=.2f;}
                // Opaque map shows RGB lookup ownership, including SDF border
                // texels whose alpha is not conventional image opacity.
                c.a=1;pixels[y*width+x]=c;
            }
            var texture=new Texture2D(width,height,TextureFormat.RGBAFloat,false,true)
            {name="ColorBlockRegionPreview",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            texture.SetPixels(pixels);texture.Apply();return texture;
        }
        static string Safe(string s)=>s.Replace('/','_').Replace(' ','_');
        static string Identity(Source s)
        {
            var path=AssetDatabase.GetAssetPath(s.texture);
            // Composed body lookup changes from transient to saved asset. Its
            // content hash, not the presence of an importer GUID, is identity.
            var text=new StringBuilder(s.property=="_PartTex"?"":AssetDatabase.AssetPathToGUID(path));
            text.Append('|').Append(s.width).Append('x').Append(s.height).Append('|').Append(s.property);
            var offset=s.material.HasProperty("_PartOffset")?s.material.GetVector("_PartOffset"):Vector4.zero;
            var tiling=s.material.HasProperty("_PartTexTiling")?s.material.GetVector("_PartTexTiling"):Vector4.zero;
            foreach(float value in new[]{offset.x,offset.y,offset.z,offset.w,tiling.x,tiling.y,tiling.z,tiling.w,s.factor.r,s.factor.g,s.factor.b})text.Append('|').Append(value.ToString("R",CultureInfo.InvariantCulture));
            if(s.mesh)text.Append('|').Append(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(s.mesh)));
            // Transient composed textures have no asset GUID; hash their complete
            // baseline bytes. Also detects changed content behind a stable GUID.
            var bytes=new byte[s.pixels.Length*4];for(int i=0;i<s.pixels.Length;i++){Color32 c=s.pixels[i];bytes[i*4]=c.r;bytes[i*4+1]=c.g;bytes[i*4+2]=c.b;bytes[i*4+3]=c.a;}
            using(var hash=SHA256.Create())text.Append('|').Append(BitConverter.ToString(hash.ComputeHash(bytes)));
            using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()))).Replace("-","").Substring(0,20);
        }
        static string PartLabel(Source s)
        {
            string name=s.renderer.name;
            if(name.IndexOf("Bow",StringComparison.OrdinalIgnoreCase)>=0)return "弓";
            if(name.IndexOf("Shield",StringComparison.OrdinalIgnoreCase)>=0)return "盾";
            if(name.IndexOf("Spear",StringComparison.OrdinalIgnoreCase)>=0)return "矛";
            if(name.IndexOf("Flag",StringComparison.OrdinalIgnoreCase)>=0)return "旗杆";
            if(name=="BodySprite")return "身体";
            return name;
        }
        static float Luma(Color c)=>c.r*.299f+c.g*.587f+c.b*.114f;
        static string Path(Transform root,Transform t)=>t==root?"":Path(root,t.parent)+(t.parent==root?"":"/")+t.name;
        static Color[] Read(Texture2D texture)
        {
            if(texture.isReadable)return texture.GetPixels();
            var copy=BadNorthHeroCreator.ReadPng(texture);try{return copy.GetPixels();}finally{UnityEngine.Object.DestroyImmediate(copy);}
        }
        static List<Sprite> Sprites(GameObject root,string path,Sprite initial)
        {
            var sprites=new HashSet<Sprite>();if(initial)sprites.Add(initial);
            foreach(var animator in root.GetComponentsInChildren<Animator>(true))
            {
                if(!animator.runtimeAnimatorController)continue;
                string prefix=Path(root.transform,animator.transform);
                foreach(var clip in animator.runtimeAnimatorController.animationClips.Distinct())
                foreach(var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    string target=string.IsNullOrEmpty(prefix)?binding.path:prefix+"/"+binding.path;
                    if(target!=path||binding.type!=typeof(SpriteRenderer)||binding.propertyName!="m_Sprite")continue;
                    foreach(var key in AnimationUtility.GetObjectReferenceCurve(clip,binding))if(key.value is Sprite sprite)sprites.Add(sprite);
                }
            }
            return sprites.OrderBy(s=>AssetDatabase.GetAssetPath(s),StringComparer.Ordinal).ThenBy(s=>s.name,StringComparer.Ordinal).ToList();
        }
        static void RectCoverage(Source s,Rect rect)
        {for(int y=Mathf.FloorToInt(rect.yMin)-1;y<=Mathf.CeilToInt(rect.yMax);y++)for(int x=Mathf.FloorToInt(rect.xMin)-1;x<=Mathf.CeilToInt(rect.xMax);x++)Mark(s,x,y);}
        static void Mark(Source s,int x,int y)
        {if(x>=0&&y>=0&&x<s.width&&y<s.height)s.active[y*s.width+x]=true;}
        static void Point(Source s,Vector2 p)
        {int x=Mathf.FloorToInt(p.x),y=Mathf.FloorToInt(p.y);for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)Mark(s,x+i,y+j);}
        static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static void Triangle(Source s,Vector2 a,Vector2 b,Vector2 c)
        {
            Point(s,a);Point(s,b);Point(s,c);float area=Cross(b-a,c-a);if(Mathf.Abs(area)<.00001f)return;
            int minx=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,Mathf.Min(b.x,c.x)))-1),maxx=Mathf.Min(s.width-1,Mathf.CeilToInt(Mathf.Max(a.x,Mathf.Max(b.x,c.x)))+1);
            int miny=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,Mathf.Min(b.y,c.y)))-1),maxy=Mathf.Min(s.height-1,Mathf.CeilToInt(Mathf.Max(a.y,Mathf.Max(b.y,c.y)))+1);
            for(int y=miny;y<=maxy;y++)for(int x=minx;x<=maxx;x++)
            {var p=new Vector2(x+.5f,y+.5f);float u=Cross(b-p,c-p)/area,v=Cross(c-p,a-p)/area;if(u>=0&&v>=0&&u+v<=1)Point(s,p);}
        }
        static void MeshCoverage(Source s,int submesh)
        {
            var uv=s.mesh.uv;if(uv.Length==0)return;int[] triangles=s.mesh.GetTriangles(Mathf.Min(submesh,s.mesh.subMeshCount-1));
            for(int i=0;i+2<triangles.Length;i+=3)Triangle(s,Vector2.Scale(uv[triangles[i]],new Vector2(s.width,s.height)),Vector2.Scale(uv[triangles[i+1]],new Vector2(s.width,s.height)),Vector2.Scale(uv[triangles[i+2]],new Vector2(s.width,s.height)));
        }
        static void Hull(Source s,List<Vector2> points)
        {
            points=points.Distinct().OrderBy(p=>p.x).ThenBy(p=>p.y).ToList();if(points.Count<3){foreach(var p in points)Point(s,p);return;}
            var hull=new List<Vector2>();foreach(var p in points){while(hull.Count>=2&&Cross(hull[hull.Count-1]-hull[hull.Count-2],p-hull[hull.Count-1])<=0)hull.RemoveAt(hull.Count-1);hull.Add(p);}
            int lower=hull.Count;for(int i=points.Count-2;i>=0;i--){var p=points[i];while(hull.Count>lower&&Cross(hull[hull.Count-1]-hull[hull.Count-2],p-hull[hull.Count-1])<=0)hull.RemoveAt(hull.Count-1);hull.Add(p);}hull.RemoveAt(hull.Count-1);
            if(hull.Count<3){foreach(var p in points)Point(s,p);return;}
            for(int i=1;i+1<hull.Count;i++)Triangle(s,hull[0],hull[i],hull[i+1]);
        }
        static void BodyCoverage(GameObject root,Source s,SpriteRenderer sr)
        {
            var offset=s.material.GetVector("_PartOffset");var tiling=s.material.HasProperty("_PartTexTiling")?s.material.GetVector("_PartTexTiling"):new Vector4(128,128,1,1);
            foreach(var sprite in Sprites(root,s.path,sr?sr.sprite:null))
            {
                var tex=sprite.texture;var pixels=Read(tex);int w=tex.width,h=tex.height;
                int x0=Mathf.FloorToInt(sprite.rect.xMin),y0=Mathf.FloorToInt(sprite.rect.yMin),x1=Mathf.CeilToInt(sprite.rect.xMax),y1=Mathf.CeilToInt(sprite.rect.yMax);
                for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++)
                {
                    int xx=Mathf.Min(x+1,w-1),yy=Mathf.Min(y+1,h-1);var colors=new[]{pixels[y*w+x],pixels[y*w+xx],pixels[yy*w+xx],pixels[yy*w+x]};
                    if(colors.All(c=>c.a<=0))continue;
                    // Convex hull contains every bilinear RG value in this texel cell.
                    Hull(s,colors.Select(c=>new Vector2(offset.x+c.r*tiling.x,offset.y+c.g*tiling.y)).ToList());
                }
            }
        }
        static void Partition(Source s)
        {
            int n=s.pixels.Length;var effective=new Color[n];var histogram=new Dictionary<int,int>();
            for(int i=0;i<n;i++)
            {effective[i]=s.pixels[i]*s.factor;if(!s.active[i]||s.pixels[i].a<.5f)continue;int rgb=RGB(effective[i]);if(!histogram.ContainsKey(rgb))histogram[rgb]=0;histogram[rgb]++;}
            var colors=new List<Color>();var colorClass=new Dictionary<int,int>();
            foreach(var entry in histogram.OrderByDescending(e=>e.Value).ThenBy(e=>e.Key))
            {
                Color color=Unpack(entry.Key);int chosen=-1;float best=.055f*.055f;
                for(int i=0;i<colors.Count;i++){Color d=color-colors[i];float distance=d.r*d.r+d.g*d.g+d.b*d.b;if(distance<best){best=distance;chosen=i;}}
                if(chosen<0){chosen=colors.Count;colors.Add(color);}colorClass[entry.Key]=chosen;
            }
            var classes=Enumerable.Repeat(-1,n).ToArray();s.labels=Enumerable.Repeat(-1,n).ToArray();
            for(int i=0;i<n;i++)if(s.active[i]&&s.pixels[i].a>=.5f&&colorClass.TryGetValue(RGB(effective[i]),out var c))classes[i]=c;
            var queue=new Queue<int>();
            for(int start=0;start<n;start++)
            {
                if(classes[start]<0||s.labels[start]>=0)continue;
                int region=s.slots.Count,cl=classes[start];uint hash=2166136261;var members=new List<int>();queue.Enqueue(start);s.labels[start]=region;
                while(queue.Count>0)
                {
                    int p=queue.Dequeue();members.Add(p);foreach(int next in Neighbors(p,s.width,s.height))if(classes[next]==cl&&s.labels[next]<0){s.labels[next]=region;queue.Enqueue(next);}
                }
                foreach(int p in members.OrderBy(p=>p)){hash^=(uint)p;hash*=16777619;}
                var slot=new Slot{key=s.path+"|"+s.materialIndex+"|"+s.identity+"|"+start+"|"+hash.ToString("x8"),label=PartLabel(s)+"色块 "+(region+1),kind=s.kind,originalColor=colors[cl],pixelCount=members.Count,source=s,region=region};s.slots.Add(slot);
            }
            // Extend high-confidence IDs into low-alpha SDF/antialias texels;
            // retain the original alpha instead of treating it as image opacity.
            for(int i=0;i<n;i++)if(s.labels[i]>=0)queue.Enqueue(i);
            while(queue.Count>0){int p=queue.Dequeue();foreach(int next in Neighbors(p,s.width,s.height))if(s.labels[next]<0&&s.active[next]){s.labels[next]=s.labels[p];queue.Enqueue(next);}}
        }
        static IEnumerable<int> Neighbors(int p,int width,int height)
        {int x=p%width,y=p/width;if(x>0)yield return p-1;if(x+1<width)yield return p+1;if(y>0)yield return p-width;if(y+1<height)yield return p+width;}
        static int RGB(Color c)=>Mathf.Clamp(Mathf.RoundToInt(c.r*255),0,255)<<16|Mathf.Clamp(Mathf.RoundToInt(c.g*255),0,255)<<8|Mathf.Clamp(Mathf.RoundToInt(c.b*255),0,255);
        static Color Unpack(int rgb)=>new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,1);
    }
}
