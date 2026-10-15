using System;
using UnityEngine;

namespace BadNorthReusable
{
    // Battle choreography. Damage/projectiles remain exclusively owned by BaseMonster.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BadNorthCharacter))]
    public sealed class BadNorthBattleAnimator : MonoBehaviour
    {
        // Authored Priest_Cast release marker (0.5s / 0.8s).
        const float PriestReleaseRatio = .625f;
        BadNorthCharacter character;
        Animator controller;
        Transform aimer;
        BadNorthPcVisualMotion pcMotion;
        Transform arrowNock;
        GameObject heldArrow;
        string family;
        string current;
        Action impact;
        float elapsed, duration, impactTime, speed = 1f;
        bool attacking, released, impacted;
        bool invokingShot;
        Vector3 direction = Vector3.right;
        Vector3 shotOrigin;

        public float AttackLength { get; private set; }

        public void Initialize()
        {
            character = GetComponent<BadNorthCharacter>();
            controller = character.animator ? character.animator : GetComponent<Animator>();
            character.animator = controller;
            character.playDefaultOnEnable = false;
            var preview = GetComponent<BadNorthAttackPreview>();
            if (preview) { preview.Cancel(); preview.enabled = false; }
            family = Has("Priest_Idle") ? "Priest" : Has("Archer_Idle") ? "Archer" : Has("Spearman_Idle") ? "Spearman"
                : Has("Twohanded_Idle") ? "Twohanded" : Has("Onehanded_Attack") ? "Onehanded" : "Swordsman";
            aimer = transform.Find("BounceAnim/SpearAim");
            if (!aimer) aimer = transform.Find("BounceAnim/BowAimer");
            pcMotion = GetComponent<BadNorthPcVisualMotion>();
            arrowNock = family == "Archer" ? transform.Find("BounceAnim/BowAimer/ArrowAnim") : null;
            var held = arrowNock ? arrowNock.Find("BattleHeldArrow") : null;
            heldArrow = held ? held.gameObject : null;
            AttackLength = family == "Priest" ? Length("Priest_Cast")
                : family == "Archer" ? Length("Archer_Shoot_Draw") + Length("Archer_Shoot_Shoot") : Length(family + "_Attack");
            Cancel();
            ResetPose();
            PlayIdle();
            current = "idle";
        }

        public static bool PreparePreview(GameObject root)
        {
            var source = root.GetComponentInChildren<BadNorthCharacter>(true);
            if (!source) return false;
            var bridge = source.GetComponent<BadNorthBattleAnimator>();
            if (!bridge) bridge = source.gameObject.AddComponent<BadNorthBattleAnimator>();
            bridge.Initialize();
            bridge.SetSpeed(1f);
            bridge.SetDirection(Vector2.right);
            bridge.ApplyAim();
            return true;
        }

        public void SetSpeed(float value)
        {
            speed = Mathf.Max(0f, value);
            if (controller) controller.speed = !Has(family + "_Idle") && current == "idle" ? 0f : speed;
        }

        public void SetDirection(Vector2 value)
        {
            if (value.sqrMagnitude > .00001f) direction = new Vector3(value.x, value.y, 0f).normalized;
        }

        public void Play(string action, Action onImpact)
        {
            if (!character) Initialize();
            // Repeated walk/idle refreshes must not restart the native animation.
            if (action == current && (action == "idle" || action == "walk")) return;
            Cancel();
            current = action;
            if (controller) controller.speed = speed;
            ResetPose();
            if (action == "attack")
            {
                attacking = true;
                impact = onImpact;
                duration = AttackLength;
                // Original exported Hit events: Onehanded/Swordsman 1/3s,
                // Spearman .3s, Twohanded .5833333s. Twohanded's earlier
                // FirstHit remains visual only: this game's attack deals damage once.
                impactTime = family == "Priest" ? duration * PriestReleaseRatio : family == "Archer" ? Length("Archer_Shoot_Draw")
                    : family == "Spearman" ? .3f : family == "Twohanded" ? .5833333f : .33333334f;
                if (Has(family + "_Idle")) PlayNative(family + "_Idle");
                PlayNative(family == "Priest" ? "Priest_Cast" : family == "Archer" ? "Archer_Shoot_Draw" : family + "_Attack");
                if (family == "Archer" && heldArrow) heldArrow.SetActive(true);
                // Forwardness otherwise overrides the thrust's animated position/scale.
                int forward = controller ? controller.GetLayerIndex("Forwardness") : -1;
                if (family == "Spearman" && forward >= 0) controller.SetLayerWeight(forward, 0f);
            }
            else if (action == "walk") PlayNative(family + "_Run");
            else if (action == "die") PlayNative(Has(family + "_Death") ? family + "_Death" : family + "_Fall");
            else if (action == "hit") PlayNative(Has(family + "_Hit") ? family + "_Hit" : Has(family + "_Clash") ? family + "_Clash" : family + "_Idle");
            else if (Has(action)) PlayNative(action);
            else PlayIdle();
        }

        void Update()
        {
            if (!attacking) return;
            elapsed += Time.deltaTime * speed;
            if (!impacted && elapsed >= impactTime)
            {
                impacted = true;
                if (family == "Archer" && !released)
                {
                    // Capture the animated draw nock before switching to the
                    // release pose; the existing BulletMgr reads this synchronously.
                    ApplyAim();
                    shotOrigin = arrowNock ? arrowNock.position : transform.position;
                    released = true;
                    if (heldArrow) heldArrow.SetActive(false);
                    PlayNative("Archer_Shoot_Shoot");
                }
                // Mark first, as the gameplay callback may cancel/kill/recycle this unit.
                var callback = impact;
                impact = null;
                invokingShot = family == "Archer" && released;
                try { callback?.Invoke(); }
                finally { invokingShot = false; }
            }
            if (attacking && elapsed >= duration)
            {
                attacking = false;
                ResetPose();
                PlayIdle();
                current = "idle";
            }
        }

        void LateUpdate()
        {
            ApplyAim();
        }

        void ApplyAim()
        {
            if (!aimer) return;
            // Include the mirrored body's scale, otherwise left-facing units
            // reflect an already-left local vector back toward world right.
            Vector3 local = aimer.parent ? aimer.parent.InverseTransformVector(direction).normalized : direction;
            // Priest's native staff is a flat sprite. Keep its plane facing the
            // battle camera when aiming vertically instead of rolling it edge-on.
            Vector3 aimUp = family == "Priest" ? new Vector3(-local.y, local.x, 0f)
                : Mathf.Abs(Vector3.Dot(local.normalized, Vector3.up)) > .99f ? Vector3.back : Vector3.up;
            aimer.localRotation = pcMotion && family == "Archer"
                ? pcMotion.ResolveLocalAim(local, aimUp) : Quaternion.LookRotation(local, aimUp);
        }

        public bool TryGetShotOrigin(out Vector3 origin)
        {
            origin = default(Vector3);
            if (family != "Archer" || !arrowNock) return false;
            ApplyAim();
            origin = invokingShot ? shotOrigin : arrowNock.position;
            return true;
        }

        public void NotifyHealPerformed()
        {
            // Called only by the existing skill after it applies healing. This
            // changes the release pose, never skill cooldowns, HP or callbacks.
            if (family != "Priest" || !attacking || !impacted || !isActiveAndEnabled) return;
            // Heal is a separate 0.3s recovery clip, starting at the staff's
            // released pose. The Cast timer still finishes the same attack.
            PlayNative("Priest_Heal");
        }

        void ResetPose()
        {
            if (!controller || !controller.runtimeAnimatorController) return;
            // Rebind only when changing an action, never once per render frame.
            controller.Rebind();
            character.RestoreLayerWeights();
            controller.Update(0f);
            if (family == "Spearman") PlayNative("Spearman_Spear_Forward_Idle");
        }

        bool Has(string name) => character && Array.IndexOf(character.actions, name) >= 0;

        void PlayIdle()
        {
            if (Has(family + "_Idle")) PlayNative(family + "_Idle");
            else
            {
                // Extracted Onehanded controllers have no idle clip. Use their
                // standing first walk frame, rather than their default attack state.
                PlayNative(family + "_Walk");
                if (controller) { controller.Update(0f); controller.speed = 0f; }
            }
        }

        void PlayNative(string name)
        {
            if (!controller || !controller.runtimeAnimatorController) return;
            int index = Array.IndexOf(character.actions, name);
            if (index < 0) return;
            int layer = index < character.actionLayers.Length ? character.actionLayers[index] : 0;
            if (layer < 0 || layer >= controller.layerCount) return;
            string path = index < character.actionStatePaths.Length ? character.actionStatePaths[index] : controller.GetLayerName(layer) + "." + name;
            int hash = Animator.StringToHash(path);
            if (layer < controller.layerCount && controller.HasState(layer, hash)) controller.Play(hash, layer, 0f);
        }

        float Length(string name)
        {
            if (controller && controller.runtimeAnimatorController)
                foreach (var clip in controller.runtimeAnimatorController.animationClips)
                    if (clip.name == name) return Mathf.Max(.01f, clip.length);
            return .5f;
        }

        public void Cancel()
        {
            attacking = released = impacted = false;
            invokingShot = false;
            if (heldArrow) heldArrow.SetActive(false);
            impact = null;
            elapsed = 0f;
            current = null;
        }

        void OnDisable() { Cancel(); }
    }
}
