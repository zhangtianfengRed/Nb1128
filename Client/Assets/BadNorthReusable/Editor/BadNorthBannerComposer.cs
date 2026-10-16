using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace BadNorthReusable.Editor
{
 public static class BadNorthBannerComposer
 {
  const string Root="Assets/BadNorthReusable";
  [Serializable] class Catalog {public string library;public int pixelsPerUnit,paddingPixels;public Option[] options;public Motif[] motifs;}
  [Serializable] class Option {public string id,label,path,slotPath;public Vector2 slotSize;}
  [Serializable] class Motif {public string id,label,sprite,source;}
  static Catalog Load()=>JsonUtility.FromJson<Catalog>(File.ReadAllText(Root+"/Editor/BannerCatalog.json"));
  public static string[] Options=>new[]{"不加旗面"}.Concat(Load().options.Select(o=>o.label)).ToArray();
  public static string[] MotifOptions=>new[]{"无纹章"}.Concat(Load().motifs.Select(m=>m.label)).ToArray();
  static Transform Find(Transform root,string path){foreach(var n in path.Split('/'))if(n.Length>0)root=root.GetChild(int.Parse(n));return root;}
  public static GameObject Apply(GameObject battle,int option,Color color,List<UnityEngine.Object> owned,bool extraTip=true,bool flipPattern=false,float widthScale=1,float heightScale=1,int motif=0)
  {
   if(option==0)return null;
   var catalog=Load();if(option<1||option>catalog.options.Length)throw new ArgumentOutOfRangeException("option");
   var mount=battle.transform.Find("BounceAnim/Standard/Billboard");
   if(!mount)throw new InvalidOperationException("此角色没有原生持旗挂点");
   var top=mount.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="FlagTop");
   if(!top)throw new InvalidOperationException("原生旗顶挂点缺失");
   if(motif<0||motif>catalog.motifs.Length)throw new ArgumentOutOfRangeException("motif");
   var library=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(catalog.library));
   try {
    library.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
    var selected=Find(library.transform,catalog.options[option-1].path);
    selected.SetParent(null,false);
    // MonoHero Banner2 destination, in compositor-local space (not its editor display scale2.6).
    selected.localPosition=new Vector3(-.007f,0,0);
    selected.localRotation=Quaternion.identity;
    selected.localScale=new Vector3(.2291724f,.22917241f,.22917241f);
    library.SetActive(false);selected.gameObject.SetActive(true);
    GameObject trait=null;
    try {
     foreach(var t in selected.GetComponentsInChildren<Transform>(true))
     {
      var tokens=t.name.Split(' ');
      if(tokens.Contains("Maybe"))t.gameObject.SetActive(extraTip);
      var scale=t.localScale;
      if(tokens.Contains("FlagX"))scale.x*=Mathf.Clamp(widthScale,Mathf.Pow(2,-.4f),Mathf.Pow(2,.4f));
      if(tokens.Contains("FlagY"))scale.y*=Mathf.Clamp(heightScale,Mathf.Pow(2,-.4f),Mathf.Pow(2,.4f));
      if(tokens.Contains("MaybeFlipY")&&flipPattern)scale.y=-scale.y;
      t.localScale=scale;
     }
     var slot=Find(selected,catalog.options[option-1].slotPath);
     Vector3 anchor=Vector3.zero;
     if(motif>0)
     {
      var sp=AssetDatabase.LoadAssetAtPath<Sprite>(catalog.motifs[motif-1].sprite);
      if(!sp)throw new InvalidDataException("纹章Sprite缺失");
      var g=new GameObject("Trait emblem");trait=g;g.transform.SetParent(selected,false);
      g.transform.SetParent(null,false);
      var sr=g.AddComponent<SpriteRenderer>();sr.sprite=sp;sr.sortingOrder=100;
      g.transform.localScale=Vector3.one*.22710001f;
      g.transform.position=-g.transform.TransformVector(sp.bounds.center);
      // Original MonoHero scales Banner2 to the infoSprite, not the reverse.
      var size=catalog.options[option-1].slotSize;
      var scale=selected.localScale;
      scale.x*=sr.bounds.size.x/Mathf.Max(.0001f,size.x*Mathf.Abs(slot.lossyScale.x));
      scale.y*=sr.bounds.size.y/Mathf.Max(.0001f,size.y*Mathf.Abs(slot.lossyScale.y));
      selected.localScale=scale;
      selected.position-=slot.position;
      g.transform.SetParent(selected,true);
      sr.color=new Color(.18f,.18f,.18f,1);
      slot.gameObject.SetActive(false);
     }
     if(motif==0)selected.position-=slot.position;
     var texture=Bake(selected.gameObject,catalog.pixelsPerUnit,catalog.paddingPixels,out var bounds);
     texture.name="Banner_"+catalog.options[option-1].id;
     var mat=new Material(AssetDatabase.LoadAssetAtPath<Shader>(Root+"/Runtime/Shaders/BannerRGBA.shader")){name=texture.name+"_Material",mainTexture=texture,renderQueue=3000};
     mat.SetColor("_Tint",color);
     var mesh=CreateMesh(bounds.size.x,bounds.size.y,catalog.paddingPixels/(float)catalog.pixelsPerUnit);mesh.name=texture.name+"_Mesh";
     owned.Add(texture);owned.Add(mat);owned.Add(mesh);
     var flag=new GameObject("GeneratedBanner");flag.transform.SetParent(top,false);
     flag.transform.localPosition=Vector3.zero;flag.transform.localRotation=Quaternion.Inverse(top.rotation)*mount.rotation;
     flag.AddComponent<MeshFilter>().sharedMesh=mesh;
     var renderer=flag.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.sortingOrder=30;
     flag.AddComponent<BadNorthBannerWave>().baseMesh=mesh;
     return flag;
    } finally {if(trait)UnityEngine.Object.DestroyImmediate(trait);UnityEngine.Object.DestroyImmediate(selected.gameObject);}
   } finally {UnityEngine.Object.DestroyImmediate(library);}
  }
  public static Mesh CreateMesh(float width,float height,float border=0)
  {
   var vertices=new Vector3[26];var uv=new Vector2[26];var triangles=new int[72];
   for(int i=0;i<=12;i++){float x=i/12f;vertices[i*2]=new Vector3(x*(width-border),-height+border,0);vertices[i*2+1]=new Vector3(x*(width-border),border,0);uv[i*2]=new Vector2((border+x*(width-border))/width,0);uv[i*2+1]=new Vector2((border+x*(width-border))/width,1);}
   for(int i=0;i<12;i++){int v=i*2,j=i*6;triangles[j]=v;triangles[j+1]=v+1;triangles[j+2]=v+2;triangles[j+3]=v+2;triangles[j+4]=v+1;triangles[j+5]=v+3;}
   var mesh=new Mesh();mesh.vertices=vertices;mesh.uv=uv;mesh.colors=Enumerable.Repeat(Color.white,26).ToArray();mesh.triangles=triangles;mesh.RecalculateBounds();mesh.RecalculateNormals();return mesh;
  }
  static Texture2D Bake(GameObject go,int ppu,int padding,out Bounds bounds)
  {
   var renderers=go.GetComponentsInChildren<SpriteRenderer>().Where(s=>s.sprite&&s.enabled).OrderBy(s=>s.sortingOrder).ToArray();
   var actual=renderers.Where(s=>!HasToken(s.transform,"Decal")).ToArray();if(actual.Length==0)throw new InvalidDataException("旗面为空");
   bounds=actual[0].bounds;foreach(var sr in actual)bounds.Encapsulate(sr.bounds);
   bounds.Expand(new Vector3(2f*padding/ppu,2f*padding/ppu,0));
   int width=Mathf.Max(1,Mathf.CeilToInt(bounds.size.x*ppu)),height=Mathf.Max(1,Mathf.CeilToInt(bounds.size.y*ppu));
   var pixels=new Color[width*height];
   foreach(var sr in renderers)
   {
    var sprite=sr.sprite;var texture=BadNorthHeroCreator.ReadPng(sprite.texture);
    try{var source=texture.GetPixels();for(int y=0;y<height;y++)for(int x=0;x<width;x++)
    {
     var world=new Vector3(bounds.min.x+(x+.5f)/ppu,bounds.min.y+(y+.5f)/ppu,sr.transform.position.z);
     var local=sr.transform.InverseTransformPoint(world);float sx=local.x*sprite.pixelsPerUnit+sprite.pivot.x,sy=local.y*sprite.pixelsPerUnit+sprite.pivot.y;
     if(sr.flipX)sx=sprite.rect.width-sx;if(sr.flipY)sy=sprite.rect.height-sy;
     if(sx<0||sy<0||sx>=sprite.rect.width||sy>=sprite.rect.height)continue;
     int ix=Mathf.Clamp((int)(sx+sprite.rect.x),0,texture.width-1),iy=Mathf.Clamp((int)(sy+sprite.rect.y),0,texture.height-1);
     Color c=source[iy*texture.width+ix]*sr.color,old=pixels[y*width+x];
     if(sr.gameObject.name=="Trait emblem")
     {
      float ink=source[iy*texture.width+ix].a;
      pixels[y*width+x]=new Color(old.r,ink,old.b,old.a);
      continue;
     }
     if(HasToken(sr.transform,"Decal"))
     {
      // Pattern changes the color mask, never adds an opaque rectangle outside cloth.
      pixels[y*width+x]=new Color(Mathf.Lerp(old.r,c.r,c.a),old.g,old.b,old.a);
      continue;
     }
     float a=c.a+old.a*(1-c.a);
     pixels[y*width+x]=a>0?new Color((c.r*c.a+old.r*old.a*(1-c.a))/a,(c.g*c.a+old.g*old.a*(1-c.a))/a,(c.b*c.a+old.b*old.a*(1-c.a))/a,a):Color.clear;
    }}finally{UnityEngine.Object.DestroyImmediate(texture);}
   }
   var result=new Texture2D(width,height,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};result.SetPixels(pixels);result.Apply();return result;
  }
  static bool HasToken(Transform t,string token){while(t){if(t.name.Split(' ').Contains(token))return true;t=t.parent;}return false;}
 }
}
