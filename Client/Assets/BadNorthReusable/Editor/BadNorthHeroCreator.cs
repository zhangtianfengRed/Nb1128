using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace BadNorthReusable.Editor
{
    // Source rules are exported by production/scripts/badnorth-hero-catalog.py.
    // No original game MonoBehaviours or campaign state are required at runtime.
    public sealed class BadNorthHeroCreator : EditorWindow
    {
        const string Root = "Assets/BadNorthReusable/";
        [Serializable] public sealed class Catalog { public Library[] libraries; public KeyColor[] colors; }
        [Serializable] public sealed class Library { public string name, prefab; public Node[] nodes; }
        [Serializable] public sealed class Node
        {
            public string path, name, color; public string[] tokens, colorTargets;
            public bool group; public int minLevel = -1, maxLevel = -1;
        }
        [Serializable] public sealed class KeyColor { public string key; public Color value; }
        [Serializable] public sealed class Choice { public string path; public int value; }
        [Serializable] public sealed class Recipe
        {
            public int version = 1, baseIndex = 1, unitIndex = 1, level = 2;
            public string name = "MyHero";
            public List<Choice> choices = new List<Choice>();
            public KeyColor[] colors;
        }
        static readonly string[] UnitNames = { "English_Militia", "English_SwordShield", "English_Archer", "English_Spear" };
        static readonly string[] UnitLabels = { "民兵", "剑盾兵", "弓箭手", "长矛兵" };
        Catalog catalog;
        Recipe recipe = new Recipe();
        GameObject portrait, battle, parts;
        Texture2D partTexture;
        readonly List<Material> ownedMaterials = new List<Material>();
        PreviewRenderUtility preview;
        Node[] bases;
        bool dirty = true, playing = true;
        string error, savedPath;
        int tab, action;
        float time;
        double lastTime;
        Vector2 scroll;
        BadNorthCharacter character;
        Bounds battleFrame, portraitFrame;

        [MenuItem("Tools/Bad North/英雄创作器")]
        public static void Open() { GetWindow<BadNorthHeroCreator>("Bad North 英雄"); }
        void OnEnable()
        {
            minSize = new Vector2(760, 600);
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Editor/HeroComposerCatalog.json");
            if (!text) { error = "缺少英雄组合目录，请先完成 PC 资源导入。"; return; }
            catalog = JsonUtility.FromJson<Catalog>(text.text);
            bases = catalog.libraries[0].nodes.Where(n => n.path.IndexOf('/') < 0 && n.tokens.Contains("Base")).ToArray();
            recipe.colors = catalog.colors.Select(c => new KeyColor { key = c.key, value = c.value }).Concat(new[] {
                new KeyColor { key = "Banner", value = new Color(.32f,.47f,.63f) },
                new KeyColor { key = "DimPattern", value = Color.white } }).ToArray();
            lastTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }
        void OnDisable() { EditorApplication.update -= Tick; Clear(); }
        void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            float dt = Mathf.Min((float)(now - lastTime), .05f); lastTime = now;
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if (playing && battle && character && character.animator)
            {
                character.animator.Update(dt); time += dt; Repaint();
                UpdateEditorAim();
            }
        }
        void OnGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) {
                EditorGUILayout.HelpBox("请退出 Play 模式后创建和保存英雄。", MessageType.Info); return;
            }
            if (catalog == null) { EditorGUILayout.HelpBox(error ?? "资源尚未导入。", MessageType.Warning); return; }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(300)))
                {
                    scroll = EditorGUILayout.BeginScrollView(scroll);
                    EditorGUILayout.LabelField("创建英雄", EditorStyles.boldLabel);
                    EditorGUI.BeginChangeCheck();
                    recipe.name = EditorGUILayout.TextField("名字", recipe.name);
                    int oldBase = recipe.baseIndex;
                    recipe.baseIndex = EditorGUILayout.Popup("肖像样式", recipe.baseIndex, bases.Select(n => Label(n.name)).ToArray());
                    recipe.unitIndex = EditorGUILayout.Popup("战斗兵种", recipe.unitIndex, UnitLabels);
                    recipe.level = EditorGUILayout.Popup("装备等级", recipe.level, new[] { "初级", "老兵", "精英" });
                    if (oldBase != recipe.baseIndex) recipe.choices.Clear();
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("外观组合", EditorStyles.boldLabel);
                    DrawChoices();
                    EditorGUILayout.Space();
                    foreach (var c in recipe.colors)
                        c.value = EditorGUILayout.ColorField(ColorLabel(c.key), c.value);
                    if (EditorGUI.EndChangeCheck()) dirty = true;
                    EditorGUILayout.Space();
                    if (GUILayout.Button("换一组细节")) { Randomize(); dirty = true; }
                    if (GUILayout.Button("保存肖像和动画角色")) Save();
                    if (GUILayout.Button("载入已有创作配方")) LoadRecipe();
                    if (!string.IsNullOrEmpty(savedPath) && GUILayout.Button("定位已保存的角色"))
                        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(savedPath));
                    EditorGUILayout.HelpBox("肖像与战斗角色共享配色和可对应的头盔。战斗采用原版小人造型，脸部细节只用于肖像。动作来自所选兵种。", MessageType.Info);
                    EditorGUILayout.EndScrollView();
                }
                using (new EditorGUILayout.VerticalScope())
                {
                    tab = GUILayout.Toolbar(tab, new[] { "动画角色", "组合肖像" });
                    if (dirty) Rebuild();
                    if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
                    if (character && character.actions.Length > 0)
                    {
                        EditorGUI.BeginChangeCheck();
                        action = EditorGUILayout.Popup("动作", Mathf.Clamp(action,0,character.actions.Length-1), character.actions);
                        if (EditorGUI.EndChangeCheck()) StartAction();
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            playing = GUILayout.Toggle(playing, "播放", "Button");
                            if (GUILayout.Button("重播")) StartAction();
                        }
                    }
                    Rect area = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                    if (Event.current.type == EventType.Repaint) DrawPreview(area);
                }
            }
        }
        static string Label(string name)
        {
            var tag = name.Split(' ').FirstOrDefault(t => t.StartsWith("#"));
            return tag == null ? name : tag.Substring(1);
        }
        static string ColorLabel(string key)
        {
            switch(key) {
                case "Skin": return "肤色"; case "Hair": return "发色"; case "Maille": return "衣甲颜色";
                case "Padding": return "内衬"; case "Banner": return "标识颜色"; case "Gold": return "金属饰边";
                case "Steel": return "钢铁"; case "Guilded": return "冠饰"; case "Leather": return "皮革";
                case "RedNose": return "鼻部颜色"; case "Graying": return "灰发"; case "DimPattern": return "纹样";
                default:return key;
            }
        }
        static bool Under(string child, string parent) { return child == parent || child.StartsWith(parent + "/", StringComparison.Ordinal); }
        int GetChoice(string path, int fallback)
        {
            var c=recipe.choices.FirstOrDefault(x=>x.path==path);
            return c == null ? fallback : c.value;
        }
        void SetChoice(string path, int value)
        {
            var c=recipe.choices.FirstOrDefault(x=>x.path==path);
            if(c==null) recipe.choices.Add(new Choice {path=path,value=value}); else c.value=value;
        }
        Node[] Children(Node n) { return catalog.libraries[0].nodes.Where(x => x.group && Parent(x.path)==n.path).ToArray(); }
        static string Parent(string path) { int i=path.LastIndexOf('/'); return i<0 ? "" : path.Substring(0,i); }
        void DrawChoices()
        {
            string root=bases[recipe.baseIndex].path;
            foreach(var n in catalog.libraries[0].nodes.Where(n=>Under(n.path,root)))
            {
                if (!SelectionActive(n.path)) continue;
                if(n.tokens.Contains("Maybe")) {
                    bool value=GetChoice(n.path+"/$enabled",0)!=0;
                    SetChoice(n.path+"/$enabled",EditorGUILayout.ToggleLeft(Label(n.name),value)?1:0);
                    if (!value) continue;
                }
                if(n.tokens.Contains("Pick")) {
                    var options=Children(n); if(options.Length==0)continue;
                    int value=Mathf.Clamp(GetChoice(n.path,0),0,options.Length-1);
                    SetChoice(n.path,EditorGUILayout.Popup(Label(n.name),value,options.Select(x=>Label(x.name)).ToArray()));
                }
            }
        }
        bool SelectionActive(string path)
        {
            foreach(var ancestor in catalog.libraries[0].nodes.Where(n=>n.path!=path && Under(path,n.path)))
            {
                if(ancestor.tokens.Contains("Maybe") && GetChoice(ancestor.path+"/$enabled",0)==0)return false;
                if(ancestor.tokens.Contains("Pick")) {
                    var children=Children(ancestor); if(children.Length==0)continue;
                    var selected=children[Mathf.Clamp(GetChoice(ancestor.path,0),0,children.Length-1)];
                    if(!Under(path,selected.path))return false;
                }
            }
            return true;
        }
        void Randomize()
        {
            var random=new System.Random();
            foreach(var n in catalog.libraries[0].nodes.Where(n=>Under(n.path,bases[recipe.baseIndex].path))) {
                if(n.tokens.Contains("Pick"))SetChoice(n.path,random.Next(Math.Max(1,Children(n).Length)));
                else if(n.tokens.Contains("Maybe"))SetChoice(n.path+"/$enabled",random.NextDouble()<.2?1:0);
            }
        }
        static Transform Find(Transform root,string path)
        {
            if(string.IsNullOrEmpty(path))return root;
            foreach(string p in path.Split('/')) { int i=int.Parse(p); if(i>=root.childCount)throw new InvalidDataException("PC 部件目录与 Prefab 层级不一致："+path); root=root.GetChild(i); }
            return root;
        }
        GameObject InstantiateLibrary(Library library)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(library.prefab);
            if(!asset)throw new InvalidDataException("尚未导入部件库："+library.prefab);
            var go=Instantiate(asset); go.name=library.name;
            go.hideFlags=HideFlags.HideAndDontSave;
            go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            try {
                foreach(var n in library.nodes)
                    if(Find(go.transform,n.path).name!=n.name)throw new InvalidDataException("PC 部件目录与 Prefab 名称不一致："+n.name);
            } catch { DestroyImmediate(go); throw; }
            return go;
        }
        void ApplyRules(GameObject go,Library library,bool isPortrait)
        {
            foreach(var n in library.nodes)
            {
                var t=Find(go.transform,n.path);
                if(n.tokens.Contains("Dead") || n.tokens.Contains("Blood"))t.gameObject.SetActive(false);
                if(n.tokens.Contains("Alive"))t.gameObject.SetActive(true);
                if(n.minLevel>=0) {
                    // MonoHero raises hero equipment one tier by deleting militia-only
                    // groups and reducing remaining minLevel before applying squad level.
                    int min=n.minLevel, max=n.maxLevel;
                    bool active=max!=0 && recipe.level>=Math.Max(0,min-1) && recipe.level<=max;
                    t.gameObject.SetActive(active);
                }
                if(n.tokens.Contains("Maybe"))t.gameObject.SetActive(isPortrait ? GetChoice(n.path+"/$enabled",0)!=0 : false);
                if(isPortrait && n.tokens.Contains("Pick")) {
                    var children=Children(n); if(children.Length>0) {
                        int selected=Mathf.Clamp(GetChoice(n.path,0),0,children.Length-1);
                        for(int i=0;i<children.Length;i++)Find(go.transform,children[i].path).gameObject.SetActive(i==selected);
                    }
                }
                if(!string.IsNullOrEmpty(n.color)) {
                    var c=recipe.colors.FirstOrDefault(x=>x.key==n.color);
                    if(c!=null) foreach(string target in n.colorTargets) {
                        var sr=Find(go.transform,target).GetComponent<SpriteRenderer>();
                        if(sr)sr.color=c.value;
                    }
                }
            }
        }
        string SelectedHelmet()
        {
            string root=bases[recipe.baseIndex].path;
            foreach(var n in catalog.libraries[0].nodes.Where(n=>Under(n.path,root) && n.tokens.Contains("Pick")))
            {
                if(!n.tokens.Contains("#Helmet") || !SelectionActive(n.path))continue;
                var choices=Children(n); if(choices.Length>0)return Label(choices[Mathf.Clamp(GetChoice(n.path,0),0,choices.Length-1)].name);
            }
            return "Pointy";
        }
        void Rebuild()
        {
            dirty=false; error=null; Clear();
            try
            {
                var lib=catalog.libraries[0]; portrait=InstantiateLibrary(lib); ApplyRules(portrait,lib,true);
                foreach(Transform child in portrait.transform)child.gameObject.SetActive(child==Find(portrait.transform,bases[recipe.baseIndex].path));
                Find(portrait.transform,bases[recipe.baseIndex].path).localPosition=Vector3.zero;
                lib=catalog.libraries[1]; parts=InstantiateLibrary(lib); ApplyRules(parts,lib,false);
                var body=lib.nodes.First(n=>n.tokens.Contains("Body")); var bodyT=Find(parts.transform,body.path); bodyT.localPosition=Vector3.zero;
                string helmet=SelectedHelmet();
                var original=lib.nodes.First(n=>Under(n.path,body.path) && n.tokens.Contains("Helmet"));
                var replacement=lib.nodes.FirstOrDefault(n=>n.tokens.Contains("Helmet") && n.tokens.Contains("#"+helmet)) ?? original;
                foreach(Transform child in parts.transform)child.gameObject.SetActive(child==bodyT);
                if(replacement!=original) {
                    var dst=Find(parts.transform,original.path); var src=Find(parts.transform,replacement.path);
                    src.SetParent(dst.parent,false);src.localPosition=dst.localPosition;src.localRotation=dst.localRotation;src.localScale=dst.localScale;
                    dst.gameObject.SetActive(false);src.gameObject.SetActive(true);
                }
                partTexture=Bake(parts,new Rect(-.32f,-.63f,.64f,1.26f),64,126,true);
                DestroyImmediate(parts);parts=null;
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Characters/"+UnitNames[recipe.unitIndex]+"/Prefabs/"+UnitNames[recipe.unitIndex]+".prefab");
                if(!asset)throw new InvalidDataException("尚未导入所选兵种。");
                battle=Instantiate(asset);battle.name=recipe.name; battle.hideFlags=HideFlags.HideAndDontSave;
                battle.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                foreach(var renderer in battle.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    var old=renderer.sharedMaterial;
                    if(!old || !old.HasProperty("_PartTex"))continue;
                    var mat=new Material(old); mat.name=recipe.name+"_"+old.name; ownedMaterials.Add(mat);
                    mat.SetTexture("_PartTex",partTexture);mat.SetVector("_PartOffset",Vector4.zero);mat.SetVector("_PartTexTiling",new Vector4(128,128,1,1));
                    renderer.sharedMaterial=mat;
                }
                character=battle.GetComponent<BadNorthCharacter>();
                if(!character || !character.animator || !character.animator.runtimeAnimatorController)throw new InvalidDataException("兵种缺少可播放控制器。");
                preview=new PreviewRenderUtility();preview.AddSingleGO(battle);preview.AddSingleGO(portrait);
                character.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                action=0;StartAction();
                battleFrame=VisibleBounds(battle);portraitFrame=VisibleBounds(portrait);
            }
            catch(Exception ex) { error=ex.Message; Clear(); Debug.LogException(ex); }
        }
        void StartAction()
        {
            if(!character || character.actions.Length==0)return;
            action=Mathf.Clamp(action,0,character.actions.Length-1);
            character.Play(character.actions[action]);time=0;
            UpdateEditorAim();
        }
        void UpdateEditorAim()
        {
            if(!battle)return;
            var motion=battle.GetComponent<BadNorthPcVisualMotion>();
            var aimer=battle.transform.Find("BounceAnim/BowAimer");
            if(!motion || !aimer)return;
            var local=aimer.parent.InverseTransformVector(Vector3.right).normalized;
            aimer.localRotation=motion.ResolveLocalAim(local,Vector3.up);
        }
        void DrawPreview(Rect rect)
        {
            if(preview==null || !battle || !portrait)return;
            foreach(var r in battle.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=tab!=0;
            foreach(var r in portrait.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=tab!=1;
            // Keep the camera fixed while limbs and the stepped body frames move.
            Bounds bounds=tab==0?battleFrame:portraitFrame;
            preview.BeginPreview(rect,GUIStyle.none);
            var cam=preview.camera;cam.orthographic=true;
            cam.orthographicSize=Mathf.Max(.7f,Mathf.Max(bounds.extents.y,bounds.extents.x/Mathf.Max(.1f,rect.width/rect.height))*1.25f);
            cam.transform.position=new Vector3(bounds.center.x,bounds.center.y,-20);cam.transform.rotation=Quaternion.identity;
            cam.nearClipPlane=.01f;cam.farClipPlane=100;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.14f,.18f,.23f);
            preview.Render();GUI.DrawTexture(rect,preview.EndPreview(),ScaleMode.StretchToFill,false);
        }
        static Bounds VisibleBounds(GameObject target)
        {
            var renderers=target.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && r.gameObject.activeInHierarchy).ToArray();
            if(renderers.Length==0)return new Bounds(Vector3.zero,Vector3.one);
            Bounds bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
        static Texture2D Bake(GameObject root,Rect rect,int width,int height,bool pad)
        {
            var shader=Shader.Find("Hidden/BadNorthReusable/HeroCompose");
            if(!shader)throw new InvalidDataException("缺少英雄烘焙 Shader。");
            var material=new Material(shader);var meshes=new List<Mesh>();
            var rt=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var previous=RenderTexture.active;var buffer=new CommandBuffer();
            try
            {
                buffer.SetRenderTarget(rt);buffer.ClearRenderTarget(true,true,Color.clear);
                buffer.SetViewProjectionMatrices(Matrix4x4.identity,GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(rect.xMin,rect.xMax,rect.yMin,rect.yMax,-100,100),true));
                var renderers=root.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.enabled && r.sprite).OrderByDescending(r=>r.transform.position.z);
                foreach(var sr in renderers)
                {
                    var sp=sr.sprite;var mesh=new Mesh();meshes.Add(mesh);
                    mesh.vertices=sp.vertices.Select(v=>new Vector3(v.x*(sr.flipX?-1:1),v.y*(sr.flipY?-1:1),0)).ToArray();mesh.uv=sp.uv;mesh.triangles=sp.triangles.Select(v=>(int)v).ToArray();
                    var block=new MaterialPropertyBlock();block.SetTexture("_MainTex",sp.texture);block.SetColor("_Color",sr.color);
                    buffer.DrawMesh(mesh,root.transform.worldToLocalMatrix*sr.transform.localToWorldMatrix,material,0,0,block);
                }
                Graphics.ExecuteCommandBuffer(buffer);RenderTexture.active=rt;
                var read=new Texture2D(width,height,TextureFormat.RGBA32,false);read.ReadPixels(new Rect(0,0,width,height),0,0);read.Apply();
                var pixels=read.GetPixels();Object.DestroyImmediate(read);
                // Alpha-over render target contains premultiplied RGB. Persist straight
                // RGB because ColoredCharacter reads lookup RGB independently of alpha.
                for(int i=0;i<pixels.Length;i++)if(pixels[i].a>0) { var c=pixels[i];pixels[i]=new Color(c.r/c.a,c.g/c.a,c.b/c.a,c.a); }
                var output=new Texture2D(pad?128:width,pad?128:height,TextureFormat.RGBA32,false);
                if(pad)output.SetPixels(new Color[128*128]);
                output.SetPixels(0,0,width,height,pixels);output.Apply();output.wrapMode=TextureWrapMode.Clamp;output.filterMode=FilterMode.Bilinear;return output;
            }
            finally { RenderTexture.active=previous;buffer.Release();RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(material);foreach(var mesh in meshes)Object.DestroyImmediate(mesh); }
        }
        void Save()
        {
            if(dirty)Rebuild();if(!string.IsNullOrEmpty(error) || !battle || !portrait)return;
            string safe=string.Concat(recipe.name.Where(c=>char.IsLetterOrDigit(c) || c=='_' || c=='-'));
            if(string.IsNullOrEmpty(safe)){error="请填写角色名字。";return;}
            string folder=AssetDatabase.GenerateUniqueAssetPath(Root+"GeneratedHeroes/"+safe);
            try
            {
                Directory.CreateDirectory(folder+"/Materials");AssetDatabase.Refresh();
                string texPath=folder+"/Parts.png";File.WriteAllBytes(texPath,partTexture.EncodeToPNG());AssetDatabase.ImportAsset(texPath);
                var importer=(TextureImporter)AssetImporter.GetAtPath(texPath);importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=false;importer.sRGBTexture=true;importer.SaveAndReimport();
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                for(int i=0;i<ownedMaterials.Count;i++) {
                    var m=ownedMaterials[i];m.name=safe+"_Body_"+i;m.SetTexture("_PartTex",texture);
                    AssetDatabase.CreateAsset(m,folder+"/Materials/"+m.name+".mat");
                }
                ownedMaterials.Clear();
                battle.hideFlags=HideFlags.None;battle.name=safe+"_Animated";battle.SetActive(true);
                foreach(var renderer in battle.GetComponentsInChildren<Renderer>(true))renderer.forceRenderingOff=false;
                // Store rest/default pose, never the currently sampled attack/death frame.
                character.Play(character.defaultAction);
                savedPath=folder+"/"+safe+"_Animated.prefab";PrefabUtility.SaveAsPrefabAsset(battle,savedPath);
                var head=Instantiate(Find(portrait.transform,bases[recipe.baseIndex].path).gameObject);
                try { head.hideFlags=HideFlags.None;head.name=safe+"_Portrait";head.SetActive(true);foreach(var renderer in head.GetComponentsInChildren<Renderer>(true))renderer.forceRenderingOff=false;head.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);PrefabUtility.SaveAsPrefabAsset(head,folder+"/"+safe+"_Portrait.prefab"); }
                finally { DestroyImmediate(head); }
                File.WriteAllText(folder+"/Recipe.json",JsonUtility.ToJson(recipe,true));AssetDatabase.Refresh();
                BadNorthBuild.RefreshPreviewCatalog();
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(savedPath));
                dirty=true;
            }
            catch(Exception ex) { error="保存失败："+ex.Message;Debug.LogException(ex); }
        }
        void LoadRecipe()
        {
            string path=EditorUtility.OpenFilePanel("载入英雄配方",Application.dataPath+"/BadNorthReusable/GeneratedHeroes","json");
            if(string.IsNullOrEmpty(path))return;
            try {
                var loaded=JsonUtility.FromJson<Recipe>(File.ReadAllText(path));
                if(loaded==null || loaded.version!=1 || loaded.colors==null || loaded.choices==null || loaded.baseIndex<0 || loaded.baseIndex>=bases.Length || loaded.unitIndex<0 || loaded.unitIndex>=UnitNames.Length || loaded.level<0 || loaded.level>2)throw new InvalidDataException("不是有效的英雄配方。");
                recipe=loaded;dirty=true;
            } catch(Exception ex){error=ex.Message;}
        }
        void Clear()
        {
            if(preview!=null){preview.Cleanup();preview=null;}
            if(battle)DestroyImmediate(battle);if(portrait)DestroyImmediate(portrait);if(parts)DestroyImmediate(parts);
            if(partTexture)DestroyImmediate(partTexture);
            foreach(var m in ownedMaterials)if(m && !AssetDatabase.Contains(m))DestroyImmediate(m);
            ownedMaterials.Clear();character=null;
        }
    }
}
