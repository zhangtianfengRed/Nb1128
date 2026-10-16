from pathlib import Path
p=Path('Client/Assets/BadNorthReusable/Editor/BadNorthHeroCreator.cs');s=p.read_text().replace('canUpdateLoaded=true;workSelection=', 'canUpdateLoaded=loadedWork.recipeVersion==4;workSelection=')
s=s.replace('try{var data=JsonUtility.FromJson<Recipe>(File.ReadAllText(path));string candidate=', 'try{if(Path.GetFileName(path)!="Recipe.json")throw new InvalidDataException("独立配方只能另存。");var data=JsonUtility.FromJson<Recipe>(File.ReadAllText(path));string candidate=')
s=s.replace('savedTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);}', 'savedTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(!savedTexture)throw new IOException("组合贴图导入失败。");}')
s=s.replace('AssetDatabase.CreateAsset(asset,folder+"/Palette/"+i+"_"+asset.name+".asset");','PersistOwned(asset,folder+"/Palette/"+i+"_"+asset.name+".asset");')
s=s.replace('AssetDatabase.CreateAsset(m,folder+"/Materials/"+m.name+".mat");','PersistOwned(m,folder+"/Materials/"+m.name+".mat");')
s=s.replace('AssetDatabase.CreateAsset(asset,folder+"/Banner/"+i+"_"+asset.name+(asset is Material?".mat":".asset"));','PersistOwned(asset,folder+"/Banner/"+i+"_"+asset.name+(asset is Material?".mat":".asset"));')
s=s.replace('AssetDatabase.CreateAsset(asset,folder+"/Palette/"+i+"_"+asset.name+(asset is Material?".mat":".asset"));','PersistOwned(asset,folder+"/Palette/"+i+"_"+asset.name+(asset is Material?".mat":".asset"));')
s=s.replace('                Action writePrefab=', '                BadNorthGeneratedWorkStore.CheckPersistentVisual(battle);\n                Action writePrefab=')
s=s.replace('BadNorthGeneratedWorkStore.Commit(loadedWork,writePrefab,', 'BadNorthGeneratedWorkStore.Commit(loadedWork,folder+"/Backup",writePrefab,')
s=s.replace('        void Save(bool update)', '''        static void PersistOwned(Object asset,string path)
        {
            if(!asset || AssetDatabase.Contains(asset))throw new IOException("无法把非临时资源写入新作品目录："+path);
            asset.hideFlags=HideFlags.None;AssetDatabase.CreateAsset(asset,path);
            if(!AssetDatabase.Contains(asset) || AssetDatabase.GetAssetPath(asset)!=path)throw new IOException("资源持久化失败："+path);
        }
        void Save(bool update)''')
p.write_text(s)
p=Path('Client/Assets/BadNorthReusable/Editor/BadNorthGeneratedWorkStore.cs');s=p.read_text()
s=s.replace('if(!File.Exists(recipePath))', 'if(Directory.GetFiles(folder,"*_Animated.prefab",SearchOption.TopDirectoryOnly).Length!=1)throw new InvalidDataException("此目录存在多个角色产物，无法确定配方归属，请使用一份配方对应一个作品目录。\");\n            if(!File.Exists(recipePath))')
s=s.replace('internal static void Commit(Work work,Action savePrefab,string recipeJson)', 'internal static void Commit(Work work,string backupFolder,Action savePrefab,string recipeJson)')
s=s.replace('            try\n            {\n                savePrefab();','''            string expectedPrefix=Path.GetDirectoryName(work.prefabPath).Replace('\\\\','/')+"/Revisions/";
            if(!backupFolder.StartsWith(expectedPrefix,StringComparison.Ordinal) || backupFolder.Split('/').Any(s=>s==".." || s=="."))throw new InvalidDataException("更新备份必须位于当前作品的 revision 目录。");
            Directory.CreateDirectory(backupFolder);
            for(int i=0;i<paths.Length;i++)if(before[i]!=null)File.WriteAllBytes(backupFolder+"/"+i+".bytes",before[i]);
            File.WriteAllLines(backupFolder+"/paths.txt",paths);
            try
            {
                savePrefab();''')
s=s.replace('                var saved=Read(work.prefabPath);','                var saved=Read(work.prefabPath);\n                CheckPersistentVisual(AssetDatabase.LoadAssetAtPath<GameObject>(work.prefabPath));')
s=s.replace('        static string Hash(string path)', '''        internal static void CheckPersistentVisual(GameObject root)
        {
            Action<UnityEngine.Object> check=o=>{if(o && !EditorUtility.IsPersistent(o))throw new InvalidDataException("角色仍引用未保存的临时资源："+o.name);};
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))foreach(var material in renderer.sharedMaterials)
            {
                if(!material)throw new InvalidDataException("角色包含缺失材质。");check(material);
                if(!material.shader)throw new InvalidDataException("角色包含缺失着色器。");
                foreach(var property in material.GetTexturePropertyNames())check(material.GetTexture(property));
            }
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))check(filter.sharedMesh);
            foreach(var sprite in root.GetComponentsInChildren<SpriteRenderer>(true))check(sprite.sprite);
            foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))check(skin.sharedMesh);
            foreach(var animator in root.GetComponentsInChildren<Animator>(true))check(animator.runtimeAnimatorController);
            foreach(var flag in root.GetComponentsInChildren<BadNorthBannerWave>(true))check(flag.baseMesh);
        }
        static string Hash(string path)''')
p.write_text(s)
