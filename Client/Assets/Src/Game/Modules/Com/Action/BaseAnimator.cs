using System.Collections;
using System;
using System.Collections.Generic;
using Spine;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Events;

public enum AniamtorType
{
    None = 0,
    Animator = 1,
    Spine = 2,
    KingsLeague = 3
}

/// <summary>
/// Animation bridge for Unity Animator and Spine animation components.
/// </summary>
public class BaseAnimator : BaseUI
{
    public Animator animator;
    public SkeletonAnimation spineAnimator;
    public SkeletonGraphic spineGraphicAnimator;
    public AniamtorType AnimatorType;
    private BadNorthReusable.BadNorthBattleAnimator badNorthAnimator;
    private KingsLeague.KingsLeagueBattleAnimator kingsLeagueAnimator;

    protected float actionLength;

    private UnityAction attackEnter;
    protected LivingData livingData;
    [SerializeField] protected string animName;
    [SerializeField] protected string spineAttackEventName = "Attack_Enter";
    [SerializeField] protected string spineAttackAnimationName = "atk";
    [SerializeField] protected string spineWalkAnimationName = "go";
    [SerializeField] protected float spineAttackFallbackTimeRatio = 0.5f;
    protected Vector3 initPos;

    private const float DefaultActionLength = 0.5f;
    private const string DefaultSpineAttackAnimationName = "atk";
    private const string DefaultSpineWalkAnimationName = "go";

    // Existing soldier Spine resources use these authored hit events instead of
    // the legacy "Attack_Enter" name.  Treat only impact/projectile events as
    // attack events; preparation events (lift, axe, block, etc.) must not deal
    // damage early.
    private static readonly HashSet<string> DefaultSpineAttackEventNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Attack_Enter",
        "blade",
        "shoot",
        "strike",
        "jab",
        "throw",
    };

    private Spine.AnimationState spineAnimationState;
    private TrackEntry spineAttackTrackEntry;
    private Coroutine spineAttackFallbackCoroutine;
    private bool spineEventSubscribed;
    private bool spineAttackTriggered;
    private float animationSpeed = 1f;
    private string SpineAttackAnimationName => string.IsNullOrEmpty(spineAttackAnimationName) ? DefaultSpineAttackAnimationName : spineAttackAnimationName;
    private string SpineWalkAnimationName => string.IsNullOrEmpty(spineWalkAnimationName) ? DefaultSpineWalkAnimationName : spineWalkAnimationName;

    public override void Init()
    {
        base.Init();

        StopSpineAttackFallback();
        UnsubscribeSpineEvents();

        animator = gameObject.GetComponent<Animator>();
        spineAnimator = gameObject.GetComponent<SkeletonAnimation>();
        spineGraphicAnimator = gameObject.GetComponent<SkeletonGraphic>();
        kingsLeagueAnimator = GetComponent<KingsLeague.KingsLeagueBattleAnimator>();
        if (GetComponent<KingsLeague.KingsLeagueCharacter>() != null)
        {
            if (kingsLeagueAnimator == null) kingsLeagueAnimator = gameObject.AddComponent<KingsLeague.KingsLeagueBattleAnimator>();
            kingsLeagueAnimator.Initialize();
        }
        AnimatorType = GetAnimatorType();
        badNorthAnimator = GetComponent<BadNorthReusable.BadNorthBattleAnimator>();
        var badNorthCharacter = GetComponent<BadNorthReusable.BadNorthCharacter>();
        if (badNorthCharacter != null)
        {
            if (badNorthAnimator == null) badNorthAnimator = gameObject.AddComponent<BadNorthReusable.BadNorthBattleAnimator>();
            badNorthAnimator.Initialize();
        }

        if (AnimatorType == AniamtorType.Spine)
        {
            SubscribeSpineEvents();
        }

        float len = GetAnimationLength(RoleActionType.attack.ToString());
        actionLength = len > 0.0001f ? len : DefaultActionLength;
        if (badNorthAnimator != null) actionLength = badNorthAnimator.AttackLength;
        if (kingsLeagueAnimator != null) actionLength = kingsLeagueAnimator.AttackLength;
        initPos = transform.localPosition;
    }

    public override void Show()
    {
        base.Show();
    }

    public override void Hide()
    {
        base.Hide();
        StopSpineAttackFallback();
        UnsubscribeSpineEvents();
        if (badNorthAnimator != null) badNorthAnimator.Cancel();
        if (kingsLeagueAnimator != null) kingsLeagueAnimator.Cancel();
    }

    public virtual void SetHeroData(LivingData livingData)
    {
        this.livingData = livingData;
        OnChangeAttSpeed(livingData.currAttSpeed);
    }

    public virtual void Play(string animName)
    {
        if (string.IsNullOrEmpty(animName))
        {
            Debug.LogWarning($"[{nameof(BaseAnimator)}] Empty animation name. go={gameObject.name}");
            return;
        }

        this.animName = animName;
        if (kingsLeagueAnimator != null)
        {
            kingsLeagueAnimator.Play(animName, Attack_Enter);
            return;
        }
        if (badNorthAnimator != null)
        {
            badNorthAnimator.Play(animName, Attack_Enter);
            return;
        }
        if (AnimatorType == AniamtorType.Animator)
        {
            if (animator != null)
            {
                animator.Play(animName, 0, 0);
            }
            else
            {
                Debug.LogWarning($"[{nameof(BaseAnimator)}] Missing Animator. anim={animName} go={gameObject.name}");
            }
        }
        else if (AnimatorType == AniamtorType.Spine)
        {
            PlaySpine(animName);
        }
        else
        {
            Debug.LogWarning($"[{nameof(BaseAnimator)}] Missing animation component. anim={animName} go={gameObject.name}");
        }
    }

    public void SetAttackBack(UnityAction attackBack)
    {
        attackEnter = attackBack;
    }

    public virtual void Attack_Enter()
    {
        attackEnter?.Invoke();
    }

    public virtual void Attack_End()
    {
    }

    public virtual void OnRevive()
    {
        transform.localEulerAngles = Vector3.zero;
        transform.localPosition = initPos;
        if (kingsLeagueAnimator != null)
        {
            kingsLeagueAnimator.Initialize();
            OnChangeAttSpeed();
        }
        if (badNorthAnimator != null)
        {
            badNorthAnimator.Initialize();
            OnChangeAttSpeed();
        }
    }

    public virtual void OnChangeAttSpeed()
    {
        if (livingData == null)
        {
            return;
        }
        OnChangeAttSpeed(livingData.currAttSpeed);
    }

    protected void OnChangeAttSpeed(float attSpeed)
    {
        if (AnimatorType == AniamtorType.None)
        {
            return;
        }

        // Keep one attack animation exactly aligned with one configured attack
        // interval. This applies in both directions: short intervals speed the
        // clip up, while long intervals slow it down instead of leaving a
        // motionless cooldown gap after the clip ends.
        float speed = attSpeed <= 0.0001f ? 1f : actionLength / attSpeed;
        SetAnimationSpeed(speed);
    }

    public float AnimatorSpeed
    {
        get
        {
            if (kingsLeagueAnimator != null) return kingsLeagueAnimator.Speed;
            if (AnimatorType == AniamtorType.Spine)
            {
                if (spineAnimator != null) return spineAnimator.timeScale;
                if (spineGraphicAnimator != null) return spineGraphicAnimator.timeScale;
            }
            if (animator != null) return animator.speed;
            return animationSpeed;
        }
        set
        {
            SetAnimationSpeed(value);
        }
    }

    private AniamtorType GetAnimatorType()
    {
        if (kingsLeagueAnimator != null) return AniamtorType.KingsLeague;
        if (spineAnimator != null || spineGraphicAnimator != null)
        {
            return AniamtorType.Spine;
        }
        if (animator != null)
        {
            return AniamtorType.Animator;
        }
        return AniamtorType.None;
    }

    private void PlaySpine(string animationName)
    {
        StopSpineAttackFallback();
        spineAttackTrackEntry = null;
        spineAttackTriggered = false;
        string spineAnimationName = GetSpineAnimationName(animationName);

        Spine.AnimationState state = GetSpineAnimationState();
        if (state == null)
        {
            Debug.LogWarning($"[{nameof(BaseAnimator)}] Missing Spine AnimationState. anim={animationName} go={gameObject.name}");
            return;
        }

        Spine.Animation animation = GetSpineAnimationWithFallback(spineAnimationName, animationName, out spineAnimationName);
        if (animation == null)
        {
            Debug.LogWarning($"[{nameof(BaseAnimator)}] Missing Spine animation. request={animationName} mapped={spineAnimationName} go={gameObject.name}");
            return;
        }

        SubscribeSpineEvents();

        bool loop = IsLoopAnimation(animationName) || IsLoopAnimation(spineAnimationName);
        TrackEntry entry = state.SetAnimation(0, spineAnimationName, loop);

        if (IsAttackAnimationName(animationName) || IsAttackAnimationName(spineAnimationName))
        {
            spineAttackTrackEntry = entry;
            spineAttackTriggered = false;
            if (!SpineAnimationHasAttackEvent(animation))
            {
                float ratio = Mathf.Clamp01(spineAttackFallbackTimeRatio);
                float triggerTime = Mathf.Max(0f, animation.Duration * ratio);
                spineAttackFallbackCoroutine = StartCoroutine(SpineAttackFallback(triggerTime, entry));
            }
        }
        else
        {
            spineAttackTrackEntry = null;
            spineAttackTriggered = false;
        }
    }

    private Spine.AnimationState GetSpineAnimationState()
    {
        if (spineAnimator != null)
        {
            if (spineAnimator.AnimationState == null)
            {
                spineAnimator.Initialize(false, true);
            }
            return spineAnimator.AnimationState;
        }

        if (spineGraphicAnimator != null)
        {
            if (spineGraphicAnimator.AnimationState == null)
            {
                spineGraphicAnimator.Initialize(false);
            }
            return spineGraphicAnimator.AnimationState;
        }

        return null;
    }

    private Spine.Animation GetSpineAnimation(string animationName)
    {
        if (string.IsNullOrEmpty(animationName))
        {
            return null;
        }

        SkeletonDataAsset skeletonDataAsset = null;
        if (spineAnimator != null)
        {
            skeletonDataAsset = spineAnimator.SkeletonDataAsset;
        }
        else if (spineGraphicAnimator != null)
        {
            skeletonDataAsset = spineGraphicAnimator.SkeletonDataAsset;
        }

        SkeletonData skeletonData = skeletonDataAsset != null ? skeletonDataAsset.GetSkeletonData(false) : null;
        return skeletonData != null ? skeletonData.FindAnimation(animationName) : null;
    }

    private float GetAnimationLength(string animationName)
    {
        if (AnimatorType == AniamtorType.Spine)
        {
            string spineAnimationName = GetSpineAnimationName(animationName);
            Spine.Animation animation = GetSpineAnimationWithFallback(spineAnimationName, animationName, out spineAnimationName);
            return animation != null ? animation.Duration : 0f;
        }
        if (AnimatorType == AniamtorType.Animator)
        {
            return AnimatorUtils.GetLengthByName(animator, animationName);
        }
        return 0f;
    }

    private Spine.Animation GetSpineAnimationWithFallback(string primaryName, string fallbackName, out string resolvedName)
    {
        resolvedName = primaryName;
        Spine.Animation animation = GetSpineAnimation(primaryName);
        if (animation != null)
        {
            return animation;
        }

        if (primaryName != fallbackName)
        {
            Spine.Animation fallbackAnimation = GetSpineAnimation(fallbackName);
            if (fallbackAnimation != null)
            {
                resolvedName = fallbackName;
                return fallbackAnimation;
            }
        }

        return null;
    }

    private string GetSpineAnimationName(string animationName)
    {
        if (animationName == RoleActionType.attack.ToString())
        {
            return SpineAttackAnimationName;
        }
        if (animationName == RoleActionType.walk.ToString())
        {
            return SpineWalkAnimationName;
        }
        return animationName;
    }

    private bool SpineAnimationHasAttackEvent(Spine.Animation animation)
    {
        if (animation == null)
        {
            return false;
        }

        ExposedList<Timeline> timelines = animation.Timelines;
        if (timelines == null)
        {
            return false;
        }

        Timeline[] items = timelines.Items;
        for (int i = 0; i < timelines.Count; i++)
        {
            EventTimeline eventTimeline = items[i] as EventTimeline;
            if (eventTimeline == null)
            {
                continue;
            }

            Spine.Event[] events = eventTimeline.Events;
            for (int j = 0; j < events.Length; j++)
            {
                Spine.Event spineEvent = events[j];
                if (spineEvent != null && spineEvent.Data != null && IsAttackEventName(spineEvent.Data.Name))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private IEnumerator SpineAttackFallback(float triggerTime, TrackEntry trackEntry)
    {
        float elapsed = 0f;
        while (elapsed < triggerTime)
        {
            elapsed += Time.deltaTime * Mathf.Max(0f, AnimatorSpeed);
            yield return null;
        }

        if (!spineAttackTriggered && IsCurrentSpineAttackTrack(trackEntry))
        {
            spineAttackFallbackCoroutine = null;
            TriggerSpineAttackEnter();
            yield break;
        }
        spineAttackFallbackCoroutine = null;
    }

    private void SubscribeSpineEvents()
    {
        Spine.AnimationState state = GetSpineAnimationState();
        if (state == null)
        {
            return;
        }
        if (spineEventSubscribed && spineAnimationState == state)
        {
            return;
        }

        UnsubscribeSpineEvents();
        spineAnimationState = state;
        spineAnimationState.Event += OnSpineAnimationEvent;
        spineEventSubscribed = true;
    }

    private void UnsubscribeSpineEvents()
    {
        if (spineEventSubscribed && spineAnimationState != null)
        {
            spineAnimationState.Event -= OnSpineAnimationEvent;
        }
        spineEventSubscribed = false;
        spineAnimationState = null;
    }

    private void OnSpineAnimationEvent(TrackEntry trackEntry, Spine.Event spineEvent)
    {
        if (trackEntry == null || spineEvent == null || spineEvent.Data == null)
        {
            return;
        }
        if (trackEntry != spineAttackTrackEntry)
        {
            return;
        }
        if (!IsAttackEventName(spineEvent.Data.Name))
        {
            return;
        }

        TriggerSpineAttackEnter();
    }

    private bool IsAttackEventName(string eventName)
    {
        if (string.IsNullOrEmpty(eventName))
        {
            return false;
        }

        // Keep supporting a per-prefab custom event name, while recognizing
        // the standard authored names used by the current soldier assets.
        return string.Equals(eventName, spineAttackEventName, StringComparison.OrdinalIgnoreCase)
            || DefaultSpineAttackEventNames.Contains(eventName);
    }

    private void TriggerSpineAttackEnter()
    {
        if (spineAttackTriggered)
        {
            return;
        }

        spineAttackTriggered = true;
        StopSpineAttackFallback();
        Attack_Enter();
    }

    private bool IsCurrentSpineAttackTrack(TrackEntry trackEntry)
    {
        Spine.AnimationState state = GetSpineAnimationState();
        return trackEntry != null && state != null && state.GetCurrent(0) == trackEntry;
    }

    private bool IsLoopAnimation(string animationName)
    {
        return animationName == RoleActionType.idle.ToString()
            || animationName == RoleActionType.walk.ToString()
            || animationName == RoleActionType.dance.ToString()
            || animationName == SpineWalkAnimationName;
    }

    private bool IsAttackAnimationName(string animationName)
    {
        return animationName == RoleActionType.attack.ToString()
            || animationName == SpineAttackAnimationName;
    }

    private void StopSpineAttackFallback()
    {
        if (spineAttackFallbackCoroutine != null)
        {
            StopCoroutine(spineAttackFallbackCoroutine);
            spineAttackFallbackCoroutine = null;
        }
    }

    private void SetAnimationSpeed(float speed)
    {
        animationSpeed = speed;
        if (kingsLeagueAnimator != null)
        {
            kingsLeagueAnimator.SetSpeed(speed);
            return;
        }
        if (badNorthAnimator != null)
        {
            badNorthAnimator.SetSpeed(speed);
            return;
        }
        if (animator != null) animator.speed = speed;
        if (spineAnimator != null) spineAnimator.timeScale = speed;
        if (spineGraphicAnimator != null) spineGraphicAnimator.timeScale = speed;
    }

    private void OnDestroy()
    {
        StopSpineAttackFallback();
        UnsubscribeSpineEvents();
    }
}
