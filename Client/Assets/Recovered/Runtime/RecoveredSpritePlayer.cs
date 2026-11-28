using System;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class RecoveredSpritePlayer : MonoBehaviour
{
    [Serializable] public class Frame
    {
        public Sprite sprite;
        public bool triggerEvent;
        public string eventInfo;
        public int eventInt;
        public float eventFloat;
    }
    [Serializable] public class Clip
    {
        public string name;
        public float fps;
        public int wrapMode, loopStart;
        public Material materialOverride;
        public Frame[] frames;
    }
    public Clip[] clips;
    public bool UseExternalClock { get; set; }
    public bool playOnEnable = true;
    public int defaultClip;
    public event Action<Frame> FrameEvent;
    public event Action<string> Completed;
    SpriteRenderer target;
    Material authoredMaterial;
    Material mergeReadyMaterial;
    bool materialOverridden;
    Clip current;
    int index, direction = 1;
    double accumulator;
    bool playing;
    int playbackVersion;

    void OnEnable() { target=GetComponent<SpriteRenderer>(); if(playOnEnable) Play(defaultClip); }
    void OnDisable() { SetMergeReadyMaterial(null); }

    public void SetMergeReadyMaterial(Material material)
    {
        if (mergeReadyMaterial == material) return;
        if (target == null) target = GetComponent<SpriteRenderer>();
        mergeReadyMaterial = material;
        RefreshMaterial();
    }
    public bool Play(string clipName)
    {
        if(clips==null) return false;
        for(int i=0;i<clips.Length;i++) if(clips[i].name==clipName) return Play(i);
        return false;
    }
    public bool Play(int clipIndex)
    {
        if(clips==null || clipIndex<0 || clipIndex>=clips.Length) return false;
        var c=clips[clipIndex];
        if(c.frames==null || c.frames.Length==0 || c.fps<=0) return false;
        playbackVersion++;
        current=c; accumulator=0; direction=1;
        index=c.wrapMode==4 ? UnityEngine.Random.Range(0,c.frames.Length) : 0;
        playing=c.wrapMode!=4 && c.wrapMode!=6;
        if(target==null) target=GetComponent<SpriteRenderer>();
        RefreshMaterial();
        // This adapter owns SpriteRenderer while playing; do not race Animator.
        var animator=GetComponent<Animator>(); if(animator!=null) animator.enabled=false;
        Show(); return true;
    }

    void RefreshMaterial()
    {
        Material material = mergeReadyMaterial != null ? mergeReadyMaterial : current?.materialOverride;
        if (material != null)
        {
            if (!materialOverridden) authoredMaterial = target.sharedMaterial;
            target.sharedMaterial = material;
            materialOverridden = true;
        }
        else if (materialOverridden)
        {
            target.sharedMaterial = authoredMaterial;
            authoredMaterial = null;
            materialOverridden = false;
        }
    }
    public void Stop() { playbackVersion++; playing=false; }
    void Show()
    {
        var f=current.frames[index];target.sprite=f.sprite;
        if(f.triggerEvent) FrameEvent?.Invoke(f);
    }
    void Update()
    {
        if (!UseExternalClock) Advance(Time.deltaTime);
    }

    public void Advance(float deltaTime)
    {
        if(!playing || current==null) return;
        accumulator+=deltaTime;
        double step=1.0/current.fps;
        int version=playbackVersion;
        while(playing && accumulator>=step)
        {
            accumulator-=step;
            int n=current.frames.Length;
            if(current.wrapMode==5) index=UnityEngine.Random.Range(0,n);
            else if(current.wrapMode==3)
            {
                if(n==1) index=0;
                else { index+=direction; if(index>=n) {direction=-1;index=n-2;} else if(index<0) {direction=1;index=1;} }
            }
            else
            {
                index++;
                if(index>=n)
                {
                    if(current.wrapMode==2) {index=n-1;playing=false;Completed?.Invoke(current.name);break;}
                    index=current.wrapMode==1 ? Mathf.Clamp(current.loopStart,0,n-1) : 0;
                }
            }
            Show();
            // Event subscribers may switch clips, stop playback, or disable this object.
            if(version!=playbackVersion || !isActiveAndEnabled) return;
        }
    }
}
