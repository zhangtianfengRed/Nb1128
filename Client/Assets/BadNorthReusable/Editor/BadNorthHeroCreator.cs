using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BadNorthReusable.Editor
{
    public sealed class BadNorthHeroCreator : EditorWindow
    {
        const string Root="Assets/BadNorthReusable/";
        static readonly string[] Units={"English_Militia","English_SwordShield","English_Archer","English_Spear","English_Standard","Viking_Sword","Viking_SwordShield","Viking_Archer","Viking_TankArcher","Viking_AxeThrower","Viking_Berserker","Viking_Tank","Viking_Twohanded","English_Spear"};
        static readonly string[] Labels={"英军 · 民兵","英军 · 剑盾","英军 · 弓手","英军 · 长矛","英军 · 旗手","维京 · 剑士","维京 · 剑盾","维京 · 弓手","维京 · 重弓手","维京 · 投斧手","维京 · 狂战士","维京 · 重装兵","维京 · 双手武器","新作 · PC 法师"};
        const string MageSource=Root+"GeneratedHeroes/Curated_1006_Mage/Source/Base.prefab";
        [Serializable] public class AuthoredSource {public string path,unit,label;public bool lockedEquipment;}
        [Serializable] public class AuthoredCatalog {public AuthoredSource[] sources;}
        static readonly string[] Helmets={"原生头部与衣甲","尖顶盔","宽檐盔","方顶盔","软帽盔","圆顶盔"};
        static readonly string[] HelmetTags={"","Pointy","Kettle","Square","Beanie","Round"};
        static readonly string[] Bows={"English_Archer","Viking_Archer","Viking_TankArcher"};
        static readonly string[] Shields={"English_SwordShield","Viking_SwordShield"};
        [Serializable] public class Node { public string path,name,color;public string[] tokens,colorTargets;public int minLevel,maxLevel; }
        [Serializable] public class Library {public string name,prefab;public Node[] nodes;}
        [Serializable] public class Catalog {public Library[] libraries;}
        [Serializable] public class Equipment {public string unit,label,path,asset,kind,family;public int sourceLevel;}
        [Serializable] public class EquipmentCatalog {public Equipment[] options;}
        [Serializable] public class Choice {public string path;public int value;}
        [Serializable] public class KeyColor {public string key;public Color value;}
        [Serializable] public class Recipe
        {
            public int version=4,unitIndex=1,helmet,level=0,equipment;
            public List<BadNorthColorBlocks.Choice> palette=new List<BadNorthColorBlocks.Choice>();
            public List<BadNorthTextureOverrides.Choice> textureOverrides=new List<BadNorthTextureOverrides.Choice>();
            public int identity,squadLevel=1,scaleMode,bannerIndex,bannerMotif;
            public Color bannerColor=new Color(.25f,.5f,.75f,1);
            public bool bannerExtraTip=true,bannerFlipPattern;
            public float bannerWidth=1,bannerHeight=1;
            public string name="MyCharacter";
            public string authoredSource;
            public bool crown;
            public Color bodyTint=Color.white,equipmentTint=Color.white,steel=new Color(.75f,.75f,.75f),gold=new Color(.9f,.8f,.5f),gilded=new Color(1,.94f,.57f);
            // Version-one data is read only for explicit migration; never recreated.
            public int baseIndex; public List<Choice> choices;public KeyColor[] colors;
        }
        Recipe recipe=new Recipe();Catalog catalog;EquipmentCatalog gear;AuthoredCatalog authored;GameObject battle;PreviewRenderUtility preview;Texture2D composed;bool[] composedHeadMask;
        AuthoredSource CurrentAuthored => authored?.sources?.FirstOrDefault(s=>s.path==SourcePrefabPath);
        string SourcePrefabPath => !string.IsNullOrEmpty(recipe.authoredSource)?recipe.authoredSource:recipe.unitIndex==13?MageSource:PrefabPath(Units[recipe.unitIndex]);
        readonly HashSet<string> visibleColors=new HashSet<string>();bool hasEquipmentTint;
        readonly List<Material> materials=new List<Material>();
        readonly List<Object> bannerAssets=new List<Object>();
        readonly List<Object> colorAssets=new List<Object>();
        readonly BadNorthPalettePanel palettePanel=new BadNorthPalettePanel();
        BadNorthColorBlocks.Session paletteSession;BadNorthTextureOverrides.Session textureSession;
        Texture2D appearancePreview;string appearancePreviewKey,appearanceGroup;int appearanceSlot;
        BadNorthCharacter character;bool dirty=true,playing=true;int action;double lastTime;
        Vector2 scroll;string error,notice,savedPath;float viewSize=.85f;
        BadNorthGeneratedWorkStore.Work loadedWork;BadNorthGeneratedWorkStore.Work[] works=Array.Empty<BadNorthGeneratedWorkStore.Work>();
        GameObject workSelection;int workIndex;bool canUpdateLoaded,advancedAssembly;
        bool CanCompose => Units[recipe.unitIndex].StartsWith("English_",StringComparison.Ordinal);
        string EquipmentFamily => Bows.Contains(Units[recipe.unitIndex])?"bow":Shields.Contains(Units[recipe.unitIndex])?"shield":Units[recipe.unitIndex];
        Equipment[] EquipmentOptions => gear.options.Where(e=>e.family==EquipmentFamily).ToArray();
        string SlotName => Bows.Contains(Units[recipe.unitIndex])?"Bow":Shields.Contains(Units[recipe.unitIndex]) || Units[recipe.unitIndex]=="Viking_Berserker"?"Shield":"";
        [MenuItem("Tools/Bad North/角色组装器")]
        public static void Open(){GetWindow<BadNorthHeroCreator>("Bad North 角色组装");}
        [MenuItem("Tools/Bad North/英雄创作器")]
        static void OpenLegacy(){Open();}
        internal static bool IsAuthoredSourcePath(string path)
        {
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(Root+"Editor/CuratedSourceCatalog.json");
            var entries=asset?JsonUtility.FromJson<AuthoredCatalog>(asset.text)?.sources:null;
            return path.StartsWith(Root+"GeneratedHeroes/",StringComparison.Ordinal) && path.EndsWith("/Source/Base.prefab",StringComparison.Ordinal) && !path.Contains("..") && entries!=null && entries.Any(e=>e.path==path && Units.Contains(e.unit));
        }
        void OnEnable()
        {
            minSize=new Vector2(800,620);var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(Root+"Editor/HeroComposerCatalog.json");
            if(asset)catalog=JsonUtility.FromJson<Catalog>(asset.text);else error="缺少 PC 部件目录。";
            var equipment=AssetDatabase.LoadAssetAtPath<TextAsset>(Root+"Editor/CharacterEquipmentCatalog.json");if(equipment)gear=JsonUtility.FromJson<EquipmentCatalog>(equipment.text);
            var authoredAsset=AssetDatabase.LoadAssetAtPath<TextAsset>(Root+"Editor/CuratedSourceCatalog.json");if(authoredAsset)authored=JsonUtility.FromJson<AuthoredCatalog>(authoredAsset.text);
            RefreshWorks();lastTime=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;
        }
        void OnDisable(){EditorApplication.update-=Tick;Clear();}
        void Tick()
        {
            double now=EditorApplication.timeSinceStartup;float dt=Mathf.Min(.05f,(float)(now-lastTime));lastTime=now;
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(playing && character && character.animator){character.animator.Update(dt);Aim();foreach(var flag in battle.GetComponentsInChildren<BadNorthBannerWave>())flag.Sample((float)now);Repaint();}
        }
        void OnGUI()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode){EditorGUILayout.HelpBox("退出 Play 模式后组装和保存角色。",MessageType.Info);return;}
            if(catalog==null || gear==null){EditorGUILayout.HelpBox(error??"目录尚未导入。",MessageType.Error);return;}
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUILayout.VerticalScope(GUILayout.Width(310)))
                {
                    scroll=EditorGUILayout.BeginScrollView(scroll);
                    DrawExistingWorks();
                    EditorGUILayout.LabelField("完整角色",EditorStyles.boldLabel);EditorGUI.BeginChangeCheck();
                    recipe.name=EditorGUILayout.TextField("名称",recipe.name);
                    int old=recipe.unitIndex;recipe.unitIndex=EditorGUILayout.Popup("角色样本",recipe.unitIndex,Labels);
                    if(old!=recipe.unitIndex){recipe.authoredSource=null;recipe.helmet=0;recipe.equipment=0;recipe.crown=false;recipe.identity=0;recipe.scaleMode=0;recipe.bannerIndex=0;recipe.palette.Clear();recipe.textureOverrides.Clear();}
                    if(CurrentAuthored!=null)EditorGUILayout.HelpBox(CurrentAuthored.label+"：保留此作品的独立装备与节点；切换样本返回对应原生外观。",MessageType.None);
                    if(CanCompose)recipe.helmet=EditorGUILayout.Popup("头套样式",recipe.helmet,Helmets);
                    if(recipe.helmet==0){recipe.crown=false;recipe.identity=0;if(recipe.scaleMode==2)recipe.scaleMode=0;}
                    advancedAssembly=EditorGUILayout.Foldout(advancedAssembly,"更多组合选项",true);
                    if(CanCompose && advancedAssembly)
                    {
                        using(new EditorGUI.DisabledScope(recipe.helmet==0))recipe.identity=EditorGUILayout.Popup("身体分支",recipe.identity,new[]{"普通士兵","英雄"});
                        recipe.squadLevel=EditorGUILayout.Popup("队伍等级",recipe.squadLevel,new[]{"0 · 初始","1 · 一级","2 · 二级","3 · 三级"});
                        if(recipe.identity==0 && recipe.scaleMode==2)recipe.scaleMode=0;
                        recipe.scaleMode=EditorGUILayout.Popup("体型",recipe.scaleMode,recipe.unitIndex==4 && recipe.identity==1?new[]{"保留原生比例","原作等级比例","Giant 英雄比例"}:new[]{"保留原生比例","原作等级比例"});
                        if(recipe.scaleMode>0)EditorGUILayout.LabelField("实际比例",BadNorthCharacterVariantRules.Scale(recipe.scaleMode,recipe.squadLevel,1).ToString("0.###")+" 倍");
                    }
                    if(!CanCompose)EditorGUILayout.HelpBox("此样本使用整体头部与衣甲；需要独立头套时，请选英军或 PC 法师样本。",MessageType.None);
                    var equipment=EquipmentOptions;
                    if(equipment.Length>0 && !(CurrentAuthored?.lockedEquipment??false))recipe.equipment=EditorGUILayout.Popup(SlotName=="Shield"?"盾牌": "武器",recipe.equipment,new[]{CurrentAuthored?.lockedEquipment==true?"保留此作品的定制装备":"保留原生装备"}.Concat(equipment.Select(e=>(e.sourceLevel>0?EquipmentLabel(e.unit)+" · ":"")+e.label)).ToArray());
                    if(CurrentAuthored?.lockedEquipment==true)EditorGUILayout.HelpBox("此作品使用独立定制装备，沿原握点与动作播放。可在下方选择其实际武器部件并单独换图。",MessageType.None);
                    else if(equipment.Length==0)EditorGUILayout.HelpBox("此兵种武器随原生整套动作；不拆换动画帧中一体化的剑、斧或重武器。",MessageType.None);
                    if(SlotName!="Shield")EditorGUILayout.HelpBox("需要盾牌时，请选择剑盾等自带盾牌的样本。",MessageType.None);
                    if(recipe.unitIndex==4)
                    {
                        recipe.bannerIndex=EditorGUILayout.Popup("旗面",recipe.bannerIndex,BadNorthBannerComposer.Options);
                        if(recipe.bannerIndex>0){recipe.bannerColor=EditorGUILayout.ColorField("旗帜颜色",recipe.bannerColor);recipe.bannerExtraTip=EditorGUILayout.Toggle("旗尾装饰",recipe.bannerExtraTip);recipe.bannerFlipPattern=EditorGUILayout.Toggle("镜像图案",recipe.bannerFlipPattern);recipe.bannerWidth=EditorGUILayout.Slider("旗面宽度",recipe.bannerWidth,.757858f,1.319508f);recipe.bannerHeight=EditorGUILayout.Slider("旗面高度",recipe.bannerHeight,.757858f,1.319508f);recipe.bannerMotif=EditorGUILayout.Popup("旗面纹章",recipe.bannerMotif,BadNorthBannerComposer.MotifOptions);}
                    }
                    if(CanCompose && recipe.helmet>0 && advancedAssembly){if(recipe.identity==0)recipe.crown=false;using(new EditorGUI.DisabledScope(recipe.identity==0))recipe.crown=EditorGUILayout.Toggle("英雄冠饰",recipe.crown);}
                    if(EditorGUI.EndChangeCheck())dirty=true;
                    EditorGUILayout.HelpBox("已有配方颜色会保留。可导出当前外观图片，添加纹理后为这个角色换图。",MessageType.Info);
                    if(!dirty && paletteSession!=null && recipe.palette.Count>0)
                    {
                        foreach(string warning in paletteSession.warnings)EditorGUILayout.HelpBox(warning,MessageType.Warning);
                        if(paletteSession.matchedChoices<recipe.palette.Count)EditorGUILayout.HelpBox("部分旧外观颜色未匹配当前部件，请检查预览后再保存。",MessageType.Warning);
                    }
                    DrawAppearance();
                    EditorGUILayout.Space();
                    using(new EditorGUI.DisabledScope(loadedWork==null || !canUpdateLoaded))if(GUILayout.Button("保存当前角色"))Save(true);
                    if(GUILayout.Button("另存为新角色"))Save(false);
                    if(GUILayout.Button("载入角色配方（兼容旧版）"))Load();
                    if(!string.IsNullOrEmpty(savedPath) && GUILayout.Button("定位已保存的角色"))EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(savedPath));
                    EditorGUILayout.HelpBox("按配方与定制来源恢复组合。保存当前角色会更新该作品与 Preview；另存会创建新目录。不会自动同步已嵌入战斗的副本，也不反推在 Prefab 中手动修改的节点。",MessageType.Info);
                    if(!string.IsNullOrEmpty(notice))EditorGUILayout.HelpBox(notice,MessageType.Info);
                    EditorGUILayout.EndScrollView();
                }
                using(new EditorGUILayout.VerticalScope())
                {
                    if(dirty)Rebuild();if(!string.IsNullOrEmpty(error))EditorGUILayout.HelpBox(error,MessageType.Error);
                    if(character && character.actions.Length>0){EditorGUI.BeginChangeCheck();action=EditorGUILayout.Popup("动作",Mathf.Clamp(action,0,character.actions.Length-1),character.actions);if(EditorGUI.EndChangeCheck())Play();
                        using(new EditorGUILayout.HorizontalScope()){playing=GUILayout.Toggle(playing,"播放","Button");if(GUILayout.Button("从头播放"))Play();}}
                    viewSize=EditorGUILayout.Slider("统一取景（切换角色不变）",viewSize,.65f,1.5f);
                    var rect=GUILayoutUtility.GetRect(100,100,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));if(Event.current.type==EventType.Repaint)Draw(rect);
                }
            }
        }
        static string EquipmentLabel(string name){int i=Array.IndexOf(Units,name);return i>=0?Labels[i]+"原生装备":name;}
        static string PrefabPath(string unit)=>Root+"Characters/"+unit+"/Prefabs/"+unit+".prefab";
        static bool IsBody(Material m)=>m && m.shader && m.shader.name=="BadNorthReusable/Unlit/ColoredCharacter";
        static Transform Find(Transform t,string path){foreach(var item in path.Split('/')){if(item.Length==0)continue;int i=int.Parse(item);if(i>=t.childCount)throw new InvalidDataException("部件路径无效："+path);t=t.GetChild(i);}return t;}
        void Validate()
        {
            if(recipe.unitIndex<0 || recipe.unitIndex>=Units.Length || recipe.helmet<0 || recipe.helmet>=Helmets.Length || recipe.level<0 || recipe.level>2)throw new InvalidDataException("角色配方中的兵种或护甲选项无效。");
            if(!string.IsNullOrEmpty(recipe.authoredSource) || recipe.unitIndex==13)
            {
                var entry=CurrentAuthored;
                if(entry==null || entry.unit!=Units[recipe.unitIndex] || !entry.path.StartsWith(Root+"GeneratedHeroes/",StringComparison.Ordinal) || !entry.path.EndsWith("/Source/Base.prefab",StringComparison.Ordinal) || entry.path.Contains(".."))throw new InvalidDataException("定制作品来源无效或与所选兵种不兼容。");
                if(entry.lockedEquipment && recipe.equipment!=0)throw new InvalidDataException("定制作品使用独立武器，请保留其定制装备。");
            }
            if(!CanCompose && recipe.helmet!=0)throw new InvalidDataException("此兵种不支持独立头盔，请选择原生头部。");
            if(recipe.identity<0 || recipe.identity>1 || recipe.squadLevel<0 || recipe.squadLevel>3 || recipe.scaleMode<0 || recipe.scaleMode>2)throw new InvalidDataException("英雄分支、队伍等级或体型无效。");
            if(recipe.identity==1 && (!CanCompose || recipe.helmet==0))throw new InvalidDataException("英雄分支需要选择可组合的头盔。");
            if(recipe.crown && recipe.identity!=1)throw new InvalidDataException("冠饰仅属于英雄分支。");
            if(recipe.scaleMode>0 && !CanCompose)throw new InvalidDataException("原作 EnglishSquad 等级体型不能用于维京兵种。");
            if(recipe.scaleMode==2 && (recipe.identity!=1 || recipe.unitIndex!=4))throw new InvalidDataException("原作 Giant 属于旗手英雄，请选择英军旗手、组合头盔和英雄分支。");
            if(recipe.bannerIndex<0 || recipe.bannerIndex>=BadNorthBannerComposer.Options.Length || (recipe.bannerIndex>0 && recipe.unitIndex!=4))throw new InvalidDataException("旗面仅支持英军旗手的真实旗杆挂点。");
            if(recipe.bannerWidth<.757858f || recipe.bannerWidth>1.319508f || recipe.bannerHeight<.757858f || recipe.bannerHeight>1.319508f)throw new InvalidDataException("旗面尺寸超出原始随机尺寸范围。");
            if(recipe.bannerMotif<0 || recipe.bannerMotif>=BadNorthBannerComposer.MotifOptions.Length)throw new InvalidDataException("旗面纹章选项无效。");
            if(recipe.equipment<0 || recipe.equipment>EquipmentOptions.Length)throw new InvalidDataException("装备不兼容所选兵种。");
        }
        void Rebuild()
        {
            dirty=false;error=null;Clear();
            try
            {
                Validate();var source=AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefabPath);if(!source)throw new InvalidDataException("找不到角色来源 Prefab。");
                battle=Instantiate(source);battle.hideFlags=HideFlags.HideAndDontSave;battle.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                ApplyScale();
                preview=new PreviewRenderUtility();preview.AddSingleGO(battle);
                if(recipe.equipment>0)
                {
                    var selected=EquipmentOptions[recipe.equipment-1];var target=battle.transform.Find(selected.path);if(!target)throw new InvalidDataException("装备挂点不存在："+selected.path);
                    if(selected.kind=="mesh"){var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(selected.asset);if(!mesh || !target.GetComponent<MeshFilter>())throw new InvalidDataException("装备 Mesh 缺失。");target.GetComponent<MeshFilter>().sharedMesh=mesh;}
                    else {var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(selected.asset);if(!sprite || !target.GetComponent<SpriteRenderer>())throw new InvalidDataException("装备 Sprite 缺失。");target.GetComponent<SpriteRenderer>().sprite=sprite;}
                    // Stop rather than silently let an animation undo a selected part.
                    var animator=battle.GetComponent<Animator>();foreach(var clip in animator.runtimeAnimatorController.animationClips)
                        if(AnimationUtility.GetObjectReferenceCurveBindings(clip).Any(b=>b.path==selected.path && (b.propertyName=="m_Sprite" || b.propertyName=="m_Mesh")))throw new InvalidDataException("该动作会覆盖所选装备，需要兼容动画："+clip.name);
                }
                var bodies=battle.GetComponentsInChildren<SpriteRenderer>(true).Where(r=>IsBody(r.sharedMaterial)).ToArray();if(bodies.Length==0)throw new InvalidDataException("所选兵种没有有效身体材质。");
                if(recipe.helmet>0)composed=Compose(bodies[0].sharedMaterial);
                foreach(var renderer in battle.GetComponentsInChildren<Renderer>(true))
                {
                    if(renderer.name=="Shadow" || renderer.name=="Godray")continue;
                    var original=renderer.sharedMaterials;var replacements=(Material[])original.Clone();
                    for(int i=0;i<original.Length;i++)
                    {
                        var m=original[i];if(!m || !m.HasProperty("_Tint"))continue;
                        var clone=new Material(m);materials.Add(clone);bool body=IsBody(m);
                        clone.SetColor("_Tint",m.GetColor("_Tint")*(body?recipe.bodyTint:recipe.equipmentTint));if(!body)hasEquipmentTint=true;
                        if(body && composed){clone.SetTexture("_PartTex",composed);clone.SetVector("_PartOffset",Vector4.zero);clone.SetVector("_PartTexTiling",new Vector4(128,128,1,1));}
                        replacements[i]=clone;
                    }
                    renderer.sharedMaterials=replacements;
                }
                if(recipe.bannerIndex>0)BadNorthBannerComposer.Apply(battle,recipe.bannerIndex,recipe.bannerColor,bannerAssets,recipe.bannerExtraTip,recipe.bannerFlipPattern,recipe.bannerWidth,recipe.bannerHeight,recipe.bannerMotif);
                if(recipe.version>=4){paletteSession=BadNorthColorBlocks.Build(battle,colorAssets);BadNorthColorBlocks.Apply(paletteSession,recipe.palette);}
                if(recipe.textureOverrides==null)recipe.textureOverrides=new List<BadNorthTextureOverrides.Choice>();
                textureSession=BadNorthTextureOverrides.Build(battle,colorAssets,composedHeadMask);BadNorthTextureOverrides.Apply(textureSession,recipe.textureOverrides);
                character=battle.GetComponent<BadNorthCharacter>();if(!character || !character.animator || !character.animator.runtimeAnimatorController)throw new InvalidDataException("兵种控制器或动作列表缺失。");
                character.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;action=Mathf.Max(0,Array.IndexOf(character.actions,character.defaultAction));Play();
            }catch(Exception ex){Clear();error=ex.Message;Debug.LogException(ex);}
        }
        void ApplyScale()
        {
            if(recipe.scaleMode==0)return;
            float normal=BadNorthCharacterVariantRules.NormalScale(recipe.squadLevel);
            float scale=BadNorthCharacterVariantRules.Scale(recipe.scaleMode,recipe.squadLevel,battle.transform.localScale.x);
            battle.transform.localScale=Vector3.one*scale;
            if(recipe.scaleMode==2)
            {
                // PC HeroTraitGiant compensates the FlagPole component transform.
                var pole=battle.transform.Find("BounceAnim/Standard/Billboard");
                if(!pole)throw new InvalidDataException("原生 Giant 需要 FlagPole 挂点。");
                pole.localScale*=normal/scale;
            }
        }
        Texture2D Compose(Material source)
        {
            var lib=catalog.libraries.Single(l=>l.name=="PartTex_Spriteshop");var asset=AssetDatabase.LoadAssetAtPath<GameObject>(lib.prefab);if(!asset)throw new InvalidDataException("缺少 PartTex 部件库。");
            var go=Instantiate(asset);
            // Instantiate appends "(Clone)"; the catalog includes the root name.
            // Restore only that generated name, keeping child validation strict.
            go.name=asset.name;go.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                var targets=new Dictionary<SpriteRenderer,string>();
                foreach(var n in lib.nodes)
                {
                    var t=Find(go.transform,n.path);if(t.name!=n.name)throw new InvalidDataException("部件目录与层级不匹配：路径="+(string.IsNullOrEmpty(n.path)?"<根节点>":n.path)+"，目录="+n.name+"，实际="+t.name);
                    if(n.minLevel>=0)t.gameObject.SetActive(BadNorthCharacterVariantRules.LevelVisible(n.minLevel,n.maxLevel,recipe.squadLevel,recipe.identity==1));
                    if(n.tokens.Contains("Hero"))t.gameObject.SetActive(recipe.identity==1 && BadNorthCharacterVariantRules.LevelVisible(n.minLevel,n.maxLevel,recipe.squadLevel,true));
                    if(n.tokens.Contains("Maybe"))t.gameObject.SetActive(recipe.crown && n.tokens.Contains("#HasCrown"));
                    if(!string.IsNullOrEmpty(n.color))foreach(var path in n.colorTargets){var sr=Find(go.transform,path).GetComponent<SpriteRenderer>();if(sr){sr.color=n.color=="Steel"?recipe.steel:n.color=="Gold"?recipe.gold:recipe.gilded;targets[sr]=n.color;}}
                }
                var body=lib.nodes.Single(n=>n.tokens.Contains("Body"));var bodyT=Find(go.transform,body.path);bodyT.localPosition=Vector3.zero;
                var old=lib.nodes.Single(n=>n.tokens.Contains("Helmet") && n.tokens.Contains("#Pointy"));
                var next=lib.nodes.Single(n=>n.tokens.Contains("Helmet") && n.tokens.Contains("#"+HelmetTags[recipe.helmet]));
                var helmetTransform=Find(go.transform,old.path);
                foreach(Transform t in go.transform)t.gameObject.SetActive(t==bodyT);
                if(old!=next){var dst=Find(go.transform,old.path);var src=Find(go.transform,next.path);src.SetParent(dst.parent,false);src.localPosition=dst.localPosition;src.localRotation=dst.localRotation;src.localScale=dst.localScale;dst.gameObject.SetActive(false);src.gameObject.SetActive(true);helmetTransform=src;}
                // Determine actual visible color channels before any hierarchy reparent
                // changes invalidate catalog indices: inspect the colored renderers.
                foreach(var target in targets)if(target.Key.enabled && target.Key.gameObject.activeInHierarchy)visibleColors.Add(target.Value);
                return BakeLookup(go,source,helmetTransform,out composedHeadMask);
            }finally{DestroyImmediate(go);}
        }
        // CPU sampling uses bottom-left texture coordinates throughout. No graphics
        // projection/readback Y-flip, and no source importer/readability changes.
        internal static Texture2D ReadPng(Texture texture)
        {
            string path=AssetDatabase.GetAssetPath(texture);if(!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("组合源纹理必须为已导入 PNG："+path);
            var copy=new Texture2D(2,2,TextureFormat.RGBA32,false);if(!copy.LoadImage(File.ReadAllBytes(path))){DestroyImmediate(copy);throw new InvalidDataException("PNG 解码失败："+path);}return copy;
        }
        static Color Sample(Color[] pixels,int w,int h,float x,float y)
        {
            x-=.5f;y-=.5f;int x0=Mathf.FloorToInt(x),y0=Mathf.FloorToInt(y);float fx=x-x0,fy=y-y0;
            Color a=Pixel(pixels,w,h,x0,y0),b=Pixel(pixels,w,h,x0+1,y0),c=Pixel(pixels,w,h,x0,y0+1),d=Pixel(pixels,w,h,x0+1,y0+1);
            return Color.LerpUnclamped(Color.LerpUnclamped(a,b,fx),Color.LerpUnclamped(c,d,fx),fy);
        }
        static Color Pixel(Color[] p,int w,int h,int x,int y)=>x<0||x>=w||y<0||y>=h?Color.clear:p[y*w+x];
        internal static Texture2D BakeLookup(GameObject go,Material source)=>BakeLookup(go,source,null,out _);
        static Texture2D BakeLookup(GameObject go,Material source,Transform helmet,out bool[] headMask)
        {
            headMask=null;
            var result=new Color[128*128];var native=ReadPng(source.GetTexture("_PartTex"));
            try{var data=native.GetPixels();var offset=source.GetVector("_PartOffset");for(int y=0;y<128;y++)for(int x=0;x<128;x++)result[y*128+x]=Sample(data,native.width,native.height,x+offset.x+.5f,y+offset.y+.5f);}finally{DestroyImmediate(native);}
            var canvas=new Color[64*126];var headContribution=helmet?new float[canvas.Length]:null;
            foreach(var sr in go.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.enabled && r.sprite).OrderByDescending(r=>r.transform.position.z))
            {
                var sp=sr.sprite;var texture=ReadPng(sp.texture);
                try
                {
                    var pixels=texture.GetPixels();var inverse=sr.transform.worldToLocalMatrix*go.transform.localToWorldMatrix;
                    for(int y=0;y<126;y++)for(int x=0;x<64;x++)
                    {
                        var local=inverse.MultiplyPoint3x4(new Vector3((x+.5f)/100f-.32f,(y+.5f)/100f-.63f,0));
                        if(sr.flipX)local.x=-local.x;if(sr.flipY)local.y=-local.y;
                        float sx=local.x*sp.pixelsPerUnit+sp.pivot.x,sy=local.y*sp.pixelsPerUnit+sp.pivot.y;
                        if(sx<0||sy<0||sx>=sp.rect.width||sy>=sp.rect.height)continue;
                        Color c=Sample(pixels,texture.width,texture.height,sp.rect.x+sx,sp.rect.y+sy)*sr.color;
                        int i=y*64+x;if(headContribution!=null)headContribution[i]=(sr.transform==helmet || sr.transform.IsChildOf(helmet)?c.a:0)+headContribution[i]*(1-c.a);Color old=canvas[i];canvas[i]=new Color(c.r*c.a+old.r*(1-c.a),c.g*c.a+old.g*(1-c.a),c.b*c.a+old.b*(1-c.a),c.a+old.a*(1-c.a));
                    }
                }finally{DestroyImmediate(texture);}
            }
            for(int y=0;y<126;y++)for(int x=0;x<64;x++){var c=canvas[y*64+x];if(c.a>0){c.r/=c.a;c.g/=c.a;c.b/=c.a;}result[y*128+x]=c;}
            if(headContribution!=null){headMask=new bool[128*128];for(int y=0;y<126;y++)for(int x=0;x<64;x++)headMask[y*128+x]=headContribution[y*64+x]>.00001f;}
            var output=new Texture2D(128,128,TextureFormat.RGBA32,false);output.SetPixels(result);output.Apply();output.wrapMode=TextureWrapMode.Clamp;return output;
        }
        void Play(){if(character && character.actions.Length>0){character.Play(character.actions[action]);Aim();}}
        void Aim(){if(!battle)return;var motion=battle.GetComponent<BadNorthPcVisualMotion>();var t=battle.transform.Find("BounceAnim/BowAimer");if(motion && t)t.localRotation=motion.ResolveLocalAim(t.parent.InverseTransformVector(Vector3.right).normalized,Vector3.up);var spear=battle.transform.Find("BounceAnim/SpearAim");if(spear){bool raised=character && action<character.actions.Length && character.actions[action].Contains("Upward");var local=spear.parent.InverseTransformVector(raised?Vector3.up:Vector3.right).normalized;spear.localRotation=Quaternion.LookRotation(local,Mathf.Abs(Vector3.Dot(local,Vector3.up))>.99f?Vector3.back:Vector3.up);}}
        void Draw(Rect rect)
        {
            if(preview==null)return;preview.BeginPreview(rect,GUIStyle.none);var cam=preview.camera;cam.orthographic=true;cam.orthographicSize=viewSize;
            cam.transform.SetPositionAndRotation(new Vector3(0,.55f,-20),Quaternion.identity);cam.nearClipPlane=.01f;cam.farClipPlane=100;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.14f,.18f,.23f);preview.Render();GUI.DrawTexture(rect,preview.EndPreview(),ScaleMode.StretchToFill,false);
            // Fixed world-space ruler, independent of current renderer bounds.
            float pixels=rect.height/(2*viewSize),ground=rect.center.y+.55f*pixels;
            for(int i=0;i<=15;i++){float y=ground-i*.1f*pixels;if(y<rect.y || y>rect.yMax)continue;EditorGUI.DrawRect(new Rect(rect.x+5,y,i%5==0?25:12,1),new Color(.7f,.8f,.9f,.6f));if(i%5==0)GUI.Label(new Rect(rect.x+32,y-8,80,20),(i*.1f).ToString("0.0"));}
            GUI.Label(new Rect(rect.x+5,rect.y+5,220,20),"世界单位 · 每格 0.1，统一倍率");
        }
        string AppearanceLabel(BadNorthTextureOverrides.Slot slot)=>SlotName!="Shield" && slot.label.Contains("盾牌")?slot.label.Replace("盾牌",recipe.unitIndex==9?"投掷武器":"装备"):slot.label;
        string AppearanceGroup(BadNorthTextureOverrides.Slot slot)
        {
            if(slot.label.Contains("头套") || slot.label.StartsWith("头部",StringComparison.Ordinal))return "头套";
            if(SlotName=="Shield" && (slot.label.Contains("盾") || slot.label.Contains("Shield")))return "盾牌";
            if(slot.label.Contains("衣") || slot.label.Contains("身体"))return "衣甲";
            return "武器 / 其他配件";
        }
        void ClearAppearancePreview(){if(appearancePreview)DestroyImmediate(appearancePreview);appearancePreview=null;appearancePreviewKey=null;}
        void DrawAppearance()
        {
            EditorGUILayout.Space();EditorGUILayout.LabelField("单个部件换图",EditorStyles.boldLabel);
            if(recipe.textureOverrides==null)recipe.textureOverrides=new List<BadNorthTextureOverrides.Choice>();
            if(textureSession!=null && !dirty)
            {
                foreach(string warning in textureSession.warnings)EditorGUILayout.HelpBox(warning,MessageType.Warning);
                var slots=textureSession.slots.Where(s=>s.canReplace).ToArray();
                var groups=slots.Select(AppearanceGroup).Distinct().ToArray();
                if(groups.Length>0)
                {
                    int old=Math.Max(0,Array.IndexOf(groups,appearanceGroup));int index=EditorGUILayout.Popup("部件",old,groups);
                    if(appearanceGroup!=groups[index]){appearanceGroup=groups[index];appearanceSlot=0;ClearAppearancePreview();}
                    var available=slots.Where(s=>AppearanceGroup(s)==appearanceGroup).ToArray();appearanceSlot=Mathf.Clamp(appearanceSlot,0,available.Length-1);
                    if(available.Length>1){int next=EditorGUILayout.Popup("小部件",appearanceSlot,available.Select(AppearanceLabel).ToArray());if(next!=appearanceSlot){appearanceSlot=next;ClearAppearancePreview();}}
                    var slot=available[appearanceSlot];
                    if(!string.IsNullOrEmpty(slot.warning))EditorGUILayout.HelpBox(slot.warning,MessageType.Info);
                    if(appearancePreviewKey!=slot.key || !appearancePreview){ClearAppearancePreview();try{appearancePreview=BadNorthTextureOverrides.Preview(slot);appearancePreviewKey=slot.key;}catch(Exception ex){EditorGUILayout.HelpBox(ex.Message,MessageType.Error);}}
                    if(appearancePreview){var rect=GUILayoutUtility.GetRect(270,140);GUI.DrawTexture(rect,appearancePreview,ScaleMode.ScaleToFit,true);}
                    EditorGUILayout.LabelField("图片尺寸",slot.width+" × "+slot.height);
                    var choice=recipe.textureOverrides.FirstOrDefault(c=>c.key==slot.key);
                    var current=choice==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(choice.textureGuid));
                    EditorGUI.BeginChangeCheck();var selected=(Texture2D)EditorGUILayout.ObjectField("替换图片",current,typeof(Texture2D),false);
                    if(EditorGUI.EndChangeCheck())
                    {
                        string path=selected?AssetDatabase.GetAssetPath(selected):null;
                        if(selected && string.IsNullOrEmpty(path))notice="请先把图片导入项目，再为当前部件选择。";
                        else{recipe.textureOverrides.RemoveAll(c=>c.key==slot.key);if(selected)recipe.textureOverrides.Add(new BadNorthTextureOverrides.Choice{key=slot.key,textureGuid=AssetDatabase.AssetPathToGUID(path),sourceIdentity=slot.sourceIdentity});dirty=true;}
                    }
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        if(GUILayout.Button("导出此部件图片"))
                        {
                            try{string folder=Path.GetFullPath(Application.dataPath+"/../../outputs/BadNorthTextureEdits");Directory.CreateDirectory(folder);string path=EditorUtility.SaveFilePanel("导出当前部件外观",folder,BadNorthGeneratedWorkStore.SafeName(recipe.name)+"_"+BadNorthGeneratedWorkStore.SafeName(AppearanceLabel(slot)),"png");if(!string.IsNullOrEmpty(path)){BadNorthTextureOverrides.Export(slot,path);notice="已导出一张部件图。保持尺寸和布局，添加纹理后导入项目并在此选择。";}}catch(Exception ex){error=ex.Message;}
                        }
                        using(new EditorGUI.DisabledScope(choice==null))if(GUILayout.Button("恢复此部件原图")){recipe.textureOverrides.RemoveAll(c=>c.key==slot.key);dirty=true;}
                    }
                    EditorGUILayout.HelpBox("先导出当前部件，再按相同布局改图。新图覆盖这个部件的旧配色；轮廓和动画编码保持不变。",MessageType.None);
                }
                else EditorGUILayout.HelpBox("此样本暂没有可安全独立换图的部件；可换一个角色样本。",MessageType.Info);
            }
            if(recipe.textureOverrides.Count>0 && GUILayout.Button("移除所有替换图片")){recipe.textureOverrides.Clear();dirty=true;}
        }
        void RefreshWorks(){works=BadNorthGeneratedWorkStore.List();workIndex=0;}
        void DrawExistingWorks()
        {
            EditorGUILayout.LabelField("已有作品",EditorStyles.boldLabel);
            string[] names=new[]{"选择已生成角色…"}.Concat(works.Select(w=>w.label)).ToArray();
            int next=EditorGUILayout.Popup("作品列表",Mathf.Clamp(workIndex,0,names.Length-1),names);
            if(next!=workIndex){workIndex=next;if(next>0)workSelection=AssetDatabase.LoadAssetAtPath<GameObject>(works[next-1].prefabPath);}
            workSelection=(GameObject)EditorGUILayout.ObjectField("角色 Prefab",workSelection,typeof(GameObject),false);
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUI.DisabledScope(!workSelection))if(GUILayout.Button("载入并编辑"))
                {
                    try{var work=BadNorthGeneratedWorkStore.Read(AssetDatabase.GetAssetPath(workSelection));LoadRecipe(work.recipePath,work);}catch(Exception ex){error=ex.Message;}
                }
                if(GUILayout.Button("刷新列表"))RefreshWorks();
            }
            if(loadedWork!=null)EditorGUILayout.HelpBox("当前作品："+loadedWork.label+(canUpdateLoaded?"":"（旧版迁移，只能另存）"),MessageType.Info);
            EditorGUILayout.Space();
        }
        static void PersistOwned(Object asset,string path)
        {
            if(!asset || AssetDatabase.Contains(asset))throw new IOException("无法把非临时资源写入新作品目录："+path);
            asset.hideFlags=HideFlags.None;AssetDatabase.CreateAsset(asset,path);
            if(!AssetDatabase.Contains(asset) || AssetDatabase.GetAssetPath(asset)!=path)throw new IOException("资源持久化失败："+path);
        }
        void Save(bool update)
        {
            if(dirty || !string.IsNullOrEmpty(error))Rebuild();if(!battle || !string.IsNullOrEmpty(error))return;
            string safe=BadNorthGeneratedWorkStore.SafeName(recipe.name);if(string.IsNullOrEmpty(safe)){error="请填写角色名称。";return;}
            if(update && (loadedWork==null || !canUpdateLoaded)){error="请先载入可更新的版本四作品。";return;}
            if(update && Path.GetFileName(loadedWork.prefabPath)!=safe+"_Animated.prefab"){error="修改名称后请使用另存为新角色；保存当前角色会保留原文件名。";return;}
            if(update){try{BadNorthGeneratedWorkStore.CheckUnchanged(loadedWork);}catch(Exception ex){error=ex.Message;return;}}
            string folder=AssetDatabase.GenerateUniqueAssetPath(update?Path.GetDirectoryName(loadedWork.prefabPath).Replace('\\','/')+"/Revisions/Edit_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff"):Root+"GeneratedHeroes/"+safe);
            string target=update?loadedWork.prefabPath:folder+"/"+safe+"_Animated.prefab";
            bool committed=false;
            try
            {
                Directory.CreateDirectory(folder+"/Materials");AssetDatabase.Refresh();Texture2D savedTexture=null;
                if(composed){string path=folder+"/Parts.png";File.WriteAllBytes(path,composed.EncodeToPNG());AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=false;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();savedTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(!savedTexture)throw new IOException("组合贴图导入失败。");}
                // Only owned new materials may be changed here. A palette backend
                // can keep the unedited composed lookup in another texture slot.
                if(savedTexture)foreach(var material in materials.Concat(colorAssets.OfType<Material>()).Concat(bannerAssets.OfType<Material>()).Distinct())
                    foreach(string property in material.GetTexturePropertyNames())if(material.GetTexture(property)==composed)material.SetTexture(property,savedTexture);
                // Persist replacement textures before any material that refers to
                // them, including materials already cloned by the creator.
                if(colorAssets.Count>0){Directory.CreateDirectory(folder+"/Palette");AssetDatabase.Refresh();for(int i=0;i<colorAssets.Count;i++){var asset=colorAssets[i];if(!asset || asset is Material || AssetDatabase.Contains(asset))continue;asset.hideFlags=HideFlags.None;PersistOwned(asset,folder+"/Palette/"+i+"_"+asset.name+".asset");}}
                for(int i=0;i<materials.Count;i++){var m=materials[i];if(savedTexture && IsBody(m) && m.GetTexture("_PartTex")==composed)m.SetTexture("_PartTex",savedTexture);m.name=safe+"_Material_"+i;PersistOwned(m,folder+"/Materials/"+m.name+".mat");}materials.Clear();
                if(bannerAssets.Count>0){Directory.CreateDirectory(folder+"/Banner");AssetDatabase.Refresh();for(int i=0;i<bannerAssets.Count;i++){var asset=bannerAssets[i];asset.hideFlags=HideFlags.None;PersistOwned(asset,folder+"/Banner/"+i+"_"+asset.name+(asset is Material?".mat":".asset"));}bannerAssets.Clear();}
                if(colorAssets.Count>0){Directory.CreateDirectory(folder+"/Palette");AssetDatabase.Refresh();for(int i=0;i<colorAssets.Count;i++){var asset=colorAssets[i];if(!asset || AssetDatabase.Contains(asset))continue;asset.hideFlags=HideFlags.None;PersistOwned(asset,folder+"/Palette/"+i+"_"+asset.name+(asset is Material?".mat":".asset"));}colorAssets.Clear();}
                battle.hideFlags=HideFlags.None;battle.name=update?AssetDatabase.LoadAssetAtPath<GameObject>(target).name:safe+"_Animated";action=Mathf.Max(0,Array.IndexOf(character.actions,character.defaultAction));Play();foreach(var flag in battle.GetComponentsInChildren<BadNorthBannerWave>())flag.PrepareForSave();
                BadNorthGeneratedWorkStore.CheckPersistentVisual(battle);
                var savedRecipe=JsonUtility.FromJson<Recipe>(JsonUtility.ToJson(recipe));savedRecipe.textureOverrides=BadNorthTextureOverrides.SavedChoices(textureSession,recipe.textureOverrides);
                Action writePrefab=()=>{PrefabUtility.SaveAsPrefabAsset(battle,target,out bool success);if(!success)throw new IOException("Unity 未能保存完整角色 Prefab。");};
                if(update)BadNorthGeneratedWorkStore.Commit(loadedWork,folder+"/Backup",writePrefab,JsonUtility.ToJson(savedRecipe,true));
                else{writePrefab();File.WriteAllText(folder+"/Recipe.json",JsonUtility.ToJson(savedRecipe,true));AssetDatabase.Refresh();}
                committed=true;recipe=savedRecipe;savedPath=target;loadedWork=BadNorthGeneratedWorkStore.Read(target);canUpdateLoaded=loadedWork.recipeVersion==4;workSelection=AssetDatabase.LoadAssetAtPath<GameObject>(target);dirty=true;RefreshWorks();
                BadNorthBuild.RefreshPreviewCatalog();EditorGUIUtility.PingObject(workSelection);notice=update?"已更新当前作品，原 Prefab 引用保持不变。战斗中的内嵌副本需另行同步。":"已另存新作品并登记 Preview。";
            }catch(Exception ex){Clear();dirty=true;error=(committed?"作品已保存，但刷新浏览列表未完成：":update?"更新未完成；新依赖与提交前备份（如已生成）保留在 revision 目录：":"保存未完成；新目录保留供检查：")+folder+"\n"+ex.Message;Debug.LogException(ex);}
        }
        void Load()
        {
            string path=EditorUtility.OpenFilePanel("载入角色配方",Application.dataPath+"/BadNorthReusable/GeneratedHeroes","json");if(string.IsNullOrEmpty(path))return;
            BadNorthGeneratedWorkStore.Work work=null;
            try{if(Path.GetFileName(path)!="Recipe.json")throw new InvalidDataException("独立配方只能另存。");var data=JsonUtility.FromJson<Recipe>(File.ReadAllText(path));string candidate=Path.GetDirectoryName(path).Replace('\\','/')+"/"+BadNorthGeneratedWorkStore.SafeName(data?.name)+"_Animated.prefab";string project=Path.GetFullPath(Application.dataPath+"/..").Replace('\\','/').TrimEnd('/')+"/";if(candidate.StartsWith(project,StringComparison.OrdinalIgnoreCase))candidate=candidate.Substring(project.Length);work=BadNorthGeneratedWorkStore.Read(candidate);}catch{ /* Standalone recipes can still be imported and saved as new works. */ }
            LoadRecipe(path,work);
        }
        void LoadRecipe(string path,BadNorthGeneratedWorkStore.Work work)
        {
            try
            {
                var loaded=JsonUtility.FromJson<Recipe>(File.ReadAllText(path));if(loaded==null || loaded.version<1 || loaded.version>4)throw new InvalidDataException("不支持此配方版本。");
                int originalVersion=loaded.version;
                if(loaded.palette==null)loaded.palette=new List<BadNorthColorBlocks.Choice>();
                if(loaded.textureOverrides==null)loaded.textureOverrides=new List<BadNorthTextureOverrides.Choice>();
                if(loaded.version==1)
                {
                    if(loaded.unitIndex<0||loaded.unitIndex>3)throw new InvalidDataException("旧配方兵种无效。");
                    int helmet=0;if(loaded.baseIndex==1){int chosen=loaded.choices?.FirstOrDefault(c=>c.path=="1/4")?.value??0;int[] helmetMap={5,4,1,3,2};if(chosen<0 || chosen>=helmetMap.Length)throw new InvalidDataException("旧配方的头盔选项无效。");helmet=helmetMap[chosen];}
                    loaded.helmet=helmet;loaded.version=2;loaded.equipment=0;loaded.bodyTint=Color.white;loaded.equipmentTint=Color.white;
                    foreach(var color in loaded.colors??Array.Empty<KeyColor>()){if(color.key=="Steel")loaded.steel=color.value;else if(color.key=="Gold")loaded.gold=color.value;else if(color.key=="Guilded")loaded.gilded=color.value;}
                    notice="旧配方已迁移：兵种、可匹配的头盔与金属配色已保留；无法映射的头部恢复原生外观。头像专用颜色和装饰已移除。护甲等级使用普通/老兵/精英，不沿用旧英雄升阶。旧文件不会覆盖。";
                }
                if(loaded.version==2){loaded.identity=loaded.crown?1:0;loaded.squadLevel=loaded.level+1;loaded.scaleMode=0;loaded.bannerIndex=0;loaded.bannerWidth=loaded.bannerHeight=1;loaded.version=3;notice=(notice??"")+" 已迁移为真实英雄/士兵分支；旧冠饰配方使用英雄分支，其等级显示会遵循原作规则。";}
                var previous=recipe;recipe=loaded;try{Validate();}catch{recipe=previous;throw;}loadedWork=work;canUpdateLoaded=work!=null && originalVersion==4;workSelection=work==null?null:AssetDatabase.LoadAssetAtPath<GameObject>(work.prefabPath);savedPath=work?.prefabPath;error=null;dirty=true;notice=originalVersion==4?"已按配方恢复部件、颜色和定制来源。手动修改的输出节点不自动反推进配方。":notice;
            }catch(Exception ex){error=ex.Message;}
        }
        void Clear(){ClearAppearancePreview();textureSession=null;palettePanel.ClearPreview();if(preview!=null){preview.Cleanup();preview=null;}if(battle)DestroyImmediate(battle);if(composed)DestroyImmediate(composed);composedHeadMask=null;foreach(var m in materials)if(m && !AssetDatabase.Contains(m))DestroyImmediate(m);materials.Clear();foreach(var asset in bannerAssets)if(asset && !AssetDatabase.Contains(asset))DestroyImmediate(asset);bannerAssets.Clear();foreach(var asset in colorAssets)if(asset && !AssetDatabase.Contains(asset))DestroyImmediate(asset);colorAssets.Clear();paletteSession=null;character=null;hasEquipmentTint=false;visibleColors.Clear();}
    }
}
