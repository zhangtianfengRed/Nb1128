from pathlib import Path
p=Path('Client/Assets/BadNorthReusable/Editor/BadNorthHeroCreator.cs');s=p.read_text();s=s.replace('public List<BadNorthColorBlocks.Choice> palette=new List<BadNorthColorBlocks.Choice>();','public List<BadNorthColorBlocks.Choice> palette=new List<BadNorthColorBlocks.Choice>();\n            public List<BadNorthTextureOverrides.Choice> textureOverrides=new List<BadNorthTextureOverrides.Choice>();')
s=s.replace('BadNorthColorBlocks.Session paletteSession;', 'BadNorthColorBlocks.Session paletteSession;BadNorthTextureOverrides.Session textureSession;\n        Texture2D appearancePreview;string appearancePreviewKey,appearanceGroup;int appearanceSlot;')
s=s.replace('recipe.bannerIndex=0;recipe.palette.Clear();}', 'recipe.bannerIndex=0;recipe.palette.Clear();recipe.textureOverrides.Clear();}')
s=s.replace('                    EditorGUILayout.Space();\n                    using(new EditorGUI.DisabledScope(loadedWork', '                    DrawAppearance();\n                    EditorGUILayout.Space();\n                    using(new EditorGUI.DisabledScope(loadedWork')
s=s.replace('                character=battle.GetComponent<BadNorthCharacter>();', '                if(recipe.textureOverrides==null)recipe.textureOverrides=new List<BadNorthTextureOverrides.Choice>();\n                textureSession=BadNorthTextureOverrides.Build(battle,colorAssets,composedHeadMask);BadNorthTextureOverrides.Apply(textureSession,recipe.textureOverrides);\n                character=battle.GetComponent<BadNorthCharacter>();')
s=s.replace('        void RefreshWorks()', '''        static string AppearanceGroup(BadNorthTextureOverrides.Slot slot)
        {
            if(slot.label.Contains("头"))return "头套";
            if(slot.label.Contains("盾"))return "盾牌";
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
                    if(available.Length>1){int next=EditorGUILayout.Popup("小部件",appearanceSlot,available.Select(s=>s.label).ToArray());if(next!=appearanceSlot){appearanceSlot=next;ClearAppearancePreview();}}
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
                        if(selected && string.IsNullOrEmpty(path))error="请先把图片导入项目，再为当前部件选择。";
                        else{recipe.textureOverrides.RemoveAll(c=>c.key==slot.key);if(selected)recipe.textureOverrides.Add(new BadNorthTextureOverrides.Choice{key=slot.key,textureGuid=AssetDatabase.AssetPathToGUID(path),sourceIdentity=slot.sourceIdentity});dirty=true;}
                    }
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        if(GUILayout.Button("导出此部件图片"))
                        {
                            try{string folder=Path.GetFullPath(Application.dataPath+"/../../outputs/BadNorthTextureEdits");Directory.CreateDirectory(folder);string path=EditorUtility.SaveFilePanel("导出当前部件外观",folder,BadNorthGeneratedWorkStore.SafeName(recipe.name)+"_"+BadNorthGeneratedWorkStore.SafeName(slot.label),"png");if(!string.IsNullOrEmpty(path)){BadNorthTextureOverrides.Export(slot,path);notice="已导出一张部件图。保持尺寸和布局，添加纹理后导入项目并在此选择。";}}catch(Exception ex){error=ex.Message;}
                        }
                        using(new EditorGUI.DisabledScope(choice==null))if(GUILayout.Button("恢复此部件原图")){recipe.textureOverrides.RemoveAll(c=>c.key==slot.key);dirty=true;}
                    }
                    EditorGUILayout.HelpBox("先导出当前部件，再按相同布局改图。新图覆盖这个部件的旧配色；轮廓和动画编码保持不变。",MessageType.None);
                }
                else EditorGUILayout.HelpBox("此样本暂没有可安全独立换图的部件；可换一个角色样本。",MessageType.Info);
            }
            if(recipe.textureOverrides.Count>0 && GUILayout.Button("移除所有替换图片")){recipe.textureOverrides.Clear();dirty=true;}
        }
        void RefreshWorks()''')
s=s.replace('                Action writePrefab=', '                var savedRecipe=JsonUtility.FromJson<Recipe>(JsonUtility.ToJson(recipe));savedRecipe.textureOverrides=BadNorthTextureOverrides.SavedChoices(textureSession,recipe.textureOverrides);\n                Action writePrefab=')
s=s.replace('JsonUtility.ToJson(recipe,true));\n                else{writePrefab();File.WriteAllText(folder+"/Recipe.json",JsonUtility.ToJson(recipe,true));', 'JsonUtility.ToJson(savedRecipe,true));\n                else{writePrefab();File.WriteAllText(folder+"/Recipe.json",JsonUtility.ToJson(savedRecipe,true));')
s=s.replace('committed=true;savedPath=target;', 'committed=true;recipe=savedRecipe;savedPath=target;')
s=s.replace('if(loaded.palette==null)loaded.palette=new List<BadNorthColorBlocks.Choice>();','if(loaded.palette==null)loaded.palette=new List<BadNorthColorBlocks.Choice>();\n                if(loaded.textureOverrides==null)loaded.textureOverrides=new List<BadNorthTextureOverrides.Choice>();')
s=s.replace('void Clear(){palettePanel.ClearPreview();', 'void Clear(){ClearAppearancePreview();textureSession=null;palettePanel.ClearPreview();')
p.write_text(s)
