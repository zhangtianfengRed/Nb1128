using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace BadNorthReusable.Editor
{
    // This store recognizes generated outputs, never source prefabs or library assets.
    internal static class BadNorthGeneratedWorkStore
    {
        internal const string Root="Assets/BadNorthReusable/GeneratedHeroes/";
        internal sealed class Work
        {
            internal string prefabPath,recipePath,label,guid,prefabHash,recipeHash;
            internal long rootFileId;
            internal int recipeVersion;
        }
        internal static string SafeName(string name)=>string.Concat((name??"").Where(c=>char.IsLetterOrDigit(c)||c=='_'||c=='-'));
        internal static Work Read(string path)
        {
            path=(path??"").Replace('\\','/');
            if(!path.StartsWith(Root,StringComparison.Ordinal) || path.Split('/').Any(s=>s==".."||s==".") || !path.EndsWith("_Animated.prefab",StringComparison.Ordinal))throw new InvalidDataException("请选择 GeneratedHeroes 中工具生成的完整角色 Prefab。");
            string folder=Path.GetDirectoryName(path).Replace('\\','/'),recipePath=folder+"/Recipe.json";
            if(Directory.GetFiles(folder,"*_Animated.prefab",SearchOption.TopDirectoryOnly).Length!=1)throw new InvalidDataException("此目录存在多个角色产物，无法确定配方归属，请使用一份配方对应一个作品目录。");
            if(!File.Exists(recipePath))throw new InvalidDataException("此角色没有同目录 Recipe.json，无法恢复可编辑组合。");
            var recipe=JsonUtility.FromJson<BadNorthHeroCreator.Recipe>(File.ReadAllText(recipePath));
            if(recipe==null || recipe.version<1 || recipe.version>4 || Path.GetFileName(path)!=SafeName(recipe.name)+"_Animated.prefab")throw new InvalidDataException("Prefab 与同目录配方名称不匹配，不能作为可更新作品载入。");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var character=prefab?prefab.GetComponent<BadNorthCharacter>():null;
            if(!character || !character.animator || !character.animator.runtimeAnimatorController)throw new InvalidDataException("此文件缺少完整角色与动画控制器。");
            if(!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab,out string guid,out long fileId))throw new InvalidDataException("无法识别角色的持久化引用。");
            return new Work{prefabPath=path,recipePath=recipePath,label=folder.Substring(Root.Length),guid=guid,rootFileId=fileId,recipeVersion=recipe.version,prefabHash=Hash(path),recipeHash=Hash(recipePath)};
        }
        internal static Work[] List()
        {
            return AssetDatabase.FindAssets("t:Prefab",new[]{Root.TrimEnd('/')}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith("_Animated.prefab",StringComparison.Ordinal)).Select(p=>{try{return Read(p);}catch{return null;}}).Where(w=>w!=null).OrderBy(w=>w.label,StringComparer.Ordinal).ToArray();
        }
        internal static void CheckUnchanged(Work work)
        {
            var current=Read(work.prefabPath);
            if(current.guid!=work.guid || current.rootFileId!=work.rootFileId || current.prefabHash!=work.prefabHash || current.recipeHash!=work.recipeHash)throw new InvalidDataException("作品在载入后已被外部修改，请重新载入，或将当前调整另存为新角色。");
        }
        internal static void Commit(Work work,string backupFolder,Action savePrefab,string recipeJson)
        {
            CheckUnchanged(work);
            string[] paths={work.prefabPath,work.prefabPath+".meta",work.recipePath,work.recipePath+".meta"};
            byte[][] before=paths.Select(p=>File.Exists(p)?File.ReadAllBytes(p):null).ToArray();
            string expectedPrefix=Path.GetDirectoryName(work.prefabPath).Replace('\\','/')+"/Revisions/";
            if(!backupFolder.StartsWith(expectedPrefix,StringComparison.Ordinal) || backupFolder.Split('/').Any(s=>s==".." || s=="."))throw new InvalidDataException("更新备份必须位于当前作品的 revision 目录。");
            Directory.CreateDirectory(backupFolder);
            for(int i=0;i<paths.Length;i++)if(before[i]!=null)File.WriteAllBytes(backupFolder+"/"+i+".bytes",before[i]);
            File.WriteAllLines(backupFolder+"/paths.txt",paths);
            try
            {
                savePrefab();
                File.WriteAllText(work.recipePath,recipeJson);
                AssetDatabase.ImportAsset(work.prefabPath,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(work.recipePath,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                var saved=Read(work.prefabPath);
                CheckPersistentVisual(AssetDatabase.LoadAssetAtPath<GameObject>(work.prefabPath));
                if(saved.guid!=work.guid || saved.rootFileId!=work.rootFileId)throw new InvalidDataException("保存改变了角色引用标识，已取消本次更新。");
            }
            catch(Exception failure)
            {
                try
                {
                    for(int i=0;i<paths.Length;i++){if(before[i]!=null)File.WriteAllBytes(paths[i],before[i]);else if(File.Exists(paths[i]))File.Delete(paths[i]);}
                    AssetDatabase.ImportAsset(work.prefabPath,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                    AssetDatabase.ImportAsset(work.recipePath,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                }
                catch(Exception restore){throw new AggregateException("保存失败且自动恢复遇到错误，请停止编辑并检查作品文件。",failure,restore);}
                throw new IOException("已恢复原 Prefab、配方及 meta。保存错误："+failure.Message,failure);
            }
        }
        internal static void CheckPersistentVisual(GameObject root)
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
        static string Hash(string path){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));}
    }
}
