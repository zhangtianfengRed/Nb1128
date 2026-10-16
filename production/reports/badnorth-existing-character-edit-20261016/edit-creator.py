from pathlib import Path
p=Path('Client/Assets/BadNorthReusable/Editor/BadNorthHeroCreator.cs');s=p.read_text()
s=s.replace('Vector2 scroll;string error,notice,savedPath;float viewSize=.85f;', 'Vector2 scroll;string error,notice,savedPath;float viewSize=.85f;\n        BadNorthGeneratedWorkStore.Work loadedWork;BadNorthGeneratedWorkStore.Work[] works=Array.Empty<BadNorthGeneratedWorkStore.Work>();\n        GameObject workSelection;int workIndex;bool canUpdateLoaded;')
s=s.replace('lastTime=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;', 'RefreshWorks();lastTime=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;')
s=s.replace('EditorGUILayout.LabelField("完整角色",EditorStyles.boldLabel);EditorGUI.BeginChangeCheck();','DrawExistingWorks();\n                    EditorGUILayout.LabelField("完整角色",EditorStyles.boldLabel);EditorGUI.BeginChangeCheck();')
s=s.replace('notice="当前外观作为原配色，保存会创建新目录。";', 'notice="当前外观作为原配色；旧版迁移作品请另存为新角色。";')
s=s.replace('if(GUILayout.Button("保存完整动画角色"))Save();', 'using(new EditorGUI.DisabledScope(loadedWork==null || !canUpdateLoaded))if(GUILayout.Button("保存当前角色"))Save(true);\n                    if(GUILayout.Button("另存为新角色"))Save(false);')
s=s.replace('"输出独立动画 Prefab、材质和配方，并加入原 BadNorthPreview 列表。不会生成头像，不修改原兵种或已有作品。"', '"按配方与定制来源恢复组合。保存当前角色会更新该作品与 Preview；另存会创建新目录。不会自动同步已嵌入战斗的副本，也不反推在 Prefab 中手动修改的节点。"')
s=s.replace('        void Save()\n', '''        void RefreshWorks(){works=BadNorthGeneratedWorkStore.List();workIndex=0;}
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
        void Save(bool update)
''')
s=s.replace('string safe=string.Concat(recipe.name.Where(c=>char.IsLetterOrDigit(c)||c==\'_\'||c==\'-\'));', 'string safe=BadNorthGeneratedWorkStore.SafeName(recipe.name);')
s=s.replace('string folder=AssetDatabase.GenerateUniqueAssetPath(Root+"GeneratedHeroes/"+safe);', '''if(update && (loadedWork==null || !canUpdateLoaded)){error="请先载入可更新的版本四作品。";return;}
            if(update && Path.GetFileName(loadedWork.prefabPath)!=safe+"_Animated.prefab"){error="修改名称后请使用另存为新角色；保存当前角色会保留原文件名。";return;}
            if(update){try{BadNorthGeneratedWorkStore.CheckUnchanged(loadedWork);}catch(Exception ex){error=ex.Message;return;}}
            string folder=AssetDatabase.GenerateUniqueAssetPath(update?Path.GetDirectoryName(loadedWork.prefabPath).Replace('\\\\','/')+"/Revisions/Edit_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff"):Root+"GeneratedHeroes/"+safe);
            string target=update?loadedWork.prefabPath:folder+"/"+safe+"_Animated.prefab";
            bool committed=false;''')
old='battle.hideFlags=HideFlags.None;battle.name=safe+"_Animated";action=Mathf.Max(0,Array.IndexOf(character.actions,character.defaultAction));Play();foreach(var flag in battle.GetComponentsInChildren<BadNorthBannerWave>())flag.PrepareForSave();savedPath=folder+"/"+safe+"_Animated.prefab";PrefabUtility.SaveAsPrefabAsset(battle,savedPath);\n                File.WriteAllText(folder+"/Recipe.json",JsonUtility.ToJson(recipe,true));AssetDatabase.Refresh();BadNorthBuild.RefreshPreviewCatalog();EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(savedPath));notice="已保存完整角色并登记 Preview。";dirty=true;'
new='''battle.hideFlags=HideFlags.None;battle.name=update?AssetDatabase.LoadAssetAtPath<GameObject>(target).name:safe+"_Animated";action=Mathf.Max(0,Array.IndexOf(character.actions,character.defaultAction));Play();foreach(var flag in battle.GetComponentsInChildren<BadNorthBannerWave>())flag.PrepareForSave();
                Action writePrefab=()=>{PrefabUtility.SaveAsPrefabAsset(battle,target,out bool success);if(!success)throw new IOException("Unity 未能保存完整角色 Prefab。");};
                if(update)BadNorthGeneratedWorkStore.Commit(loadedWork,writePrefab,JsonUtility.ToJson(recipe,true));
                else{writePrefab();File.WriteAllText(folder+"/Recipe.json",JsonUtility.ToJson(recipe,true));AssetDatabase.Refresh();}
                committed=true;savedPath=target;loadedWork=BadNorthGeneratedWorkStore.Read(target);canUpdateLoaded=true;workSelection=AssetDatabase.LoadAssetAtPath<GameObject>(target);dirty=true;RefreshWorks();
                BadNorthBuild.RefreshPreviewCatalog();EditorGUIUtility.PingObject(workSelection);notice=update?"已更新当前作品，原 Prefab 引用保持不变。战斗中的内嵌副本需另行同步。":"已另存新作品并登记 Preview。";'''
assert old in s;s=s.replace(old,new)
s=s.replace('error="保存失败（已生成的文件保留在新目录，可检查）："+folder+"\\n"+ex.Message;', 'error=(committed?"作品已保存，但刷新浏览列表未完成：":update?"更新未完成；原作品文件已保留或恢复，新依赖保留在 revision 目录：":"保存未完成；新目录保留供检查：")+folder+"\\n"+ex.Message;')
old='''            try
            {
                var loaded=JsonUtility.FromJson<Recipe>(File.ReadAllText(path));'''
new='''            BadNorthGeneratedWorkStore.Work work=null;
            try{var data=JsonUtility.FromJson<Recipe>(File.ReadAllText(path));string candidate=Path.GetDirectoryName(path).Replace('\\\\','/')+"/"+BadNorthGeneratedWorkStore.SafeName(data?.name)+"_Animated.prefab";string project=Path.GetFullPath(Application.dataPath+"/..").Replace('\\\\','/').TrimEnd('/')+"/";if(candidate.StartsWith(project,StringComparison.OrdinalIgnoreCase))candidate=candidate.Substring(project.Length);work=BadNorthGeneratedWorkStore.Read(candidate);}catch{ /* Standalone recipes can still be imported and saved as new works. */ }
            LoadRecipe(path,work);
        }
        void LoadRecipe(string path,BadNorthGeneratedWorkStore.Work work)
        {
            try
            {
                var loaded=JsonUtility.FromJson<Recipe>(File.ReadAllText(path));'''
assert old in s;s=s.replace(old,new)
s=s.replace('if(loaded.palette==null)loaded.palette=new List<BadNorthColorBlocks.Choice>();', 'int originalVersion=loaded.version;\n                if(loaded.palette==null)loaded.palette=new List<BadNorthColorBlocks.Choice>();')
s=s.replace('var previous=recipe;recipe=loaded;try{Validate();}catch{recipe=previous;throw;}dirty=true;', 'var previous=recipe;recipe=loaded;try{Validate();}catch{recipe=previous;throw;}loadedWork=work;canUpdateLoaded=work!=null && originalVersion==4;workSelection=work==null?null:AssetDatabase.LoadAssetAtPath<GameObject>(work.prefabPath);savedPath=work?.prefabPath;error=null;dirty=true;notice=originalVersion==4?"已按配方恢复部件、颜色和定制来源。手动修改的输出节点不自动反推进配方。":notice;')
p.write_text(s)
