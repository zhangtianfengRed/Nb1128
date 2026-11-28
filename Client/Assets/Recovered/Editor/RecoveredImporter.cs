using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

// Optional editor action. No automatic import-time execution.
public static class RecoveredImporter
{
    [Serializable] public class Data { public Library[] libraries; }
    [Serializable] public class Library { public string name; public Clip[] clips; }
    [Serializable] public class Clip { public string name; public int id, mode, loopStart; public float fps; public Frame[] frames; }
    [Serializable] public class Frame { public string path, info; public bool @event; public int intValue; public float floatValue; }

    [MenuItem("Tools/Recovered Assets/Build Animation Controllers and Prefabs")]
    public static void Build()
    {
        var data = JsonUtility.FromJson<Data>(File.ReadAllText("Assets/Recovered/import-data.json"));
        foreach (var lib in data.libraries)
        {
            string folder = "Assets/Recovered/Generated/" + Safe(lib.name);
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            string controllerPath = folder + "/Animations.controller";
            // Preserve existing assets and GUIDs on subsequent runs.
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine = controller.layers[0].stateMachine;
            var recoveredClips = new List<RecoveredSpritePlayer.Clip>();
            foreach (var c in lib.clips)
            {
                var sprites = new List<Sprite>();
                foreach (var f in c.frames) sprites.Add(AssetDatabase.LoadAssetAtPath<Sprite>(f.path));
                if (sprites.Exists(s => s == null)) { Debug.LogWarning(lib.name + "/" + c.name + ": source texture missing"); continue; }
                var playbackFrames = new RecoveredSpritePlayer.Frame[c.frames.Length];
                for(int i=0;i<playbackFrames.Length;i++) playbackFrames[i]=new RecoveredSpritePlayer.Frame {sprite=sprites[i],triggerEvent=c.frames[i].@event,eventInfo=c.frames[i].info,eventInt=c.frames[i].intValue,eventFloat=c.frames[i].floatValue};
                recoveredClips.Add(new RecoveredSpritePlayer.Clip {name=c.name,fps=c.fps,wrapMode=c.mode,loopStart=c.loopStart,frames=playbackFrames});
                var order = new List<int>();
                for (int i=0;i<sprites.Count;i++) order.Add(i);
                if(c.mode==3) for(int i=sprites.Count-2;i>0;i--) order.Add(i);
                var keys = new ObjectReferenceKeyframe[order.Count+1];
                for(int i=0;i<order.Count;i++) keys[i]=new ObjectReferenceKeyframe {time=i/c.fps,value=sprites[order[i]]};
                keys[order.Count]=new ObjectReferenceKeyframe {time=order.Count/c.fps,value=sprites[order[order.Count-1]]};
                string path=folder+"/"+c.id.ToString("D3")+" "+Safe(c.name)+".anim";
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if(clip==null) { clip=new AnimationClip(); AssetDatabase.CreateAsset(clip,path); }
                clip.name=c.name; clip.frameRate=c.fps;
                AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
                var settings=AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime=c.mode==0 || c.mode==3;
                AnimationUtility.SetAnimationClipSettings(clip,settings);
                AnimatorState state=null;
                foreach(var child in machine.states) if(child.state.name==c.name) {state=child.state;break;}
                if(state==null) state=machine.AddState(c.name);
                state.motion=clip;
                EditorUtility.SetDirty(clip);
            }
            var go=new GameObject(lib.name);
            go.AddComponent<SpriteRenderer>(); go.AddComponent<Animator>().runtimeAnimatorController=controller;
            var player=go.AddComponent<RecoveredSpritePlayer>();player.clips=recoveredClips.ToArray();
            PrefabUtility.SaveAsPrefabAsset(go,folder+"/"+Safe(lib.name)+".prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }
        AssetDatabase.SaveAssets();
    }
    static string Safe(string s) { foreach(char c in Path.GetInvalidFileNameChars()) s=s.Replace(c,'_'); return s; }
}
