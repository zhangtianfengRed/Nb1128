using System;
using System.Collections.Generic;
using UnityEngine;
using Legacy = KingsLeague.Spine36;

namespace KingsLeague
{
    /// <summary>Presentation only: the existing battle owner still applies all damage and skills.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(KingsLeagueCharacter))]
    public sealed class KingsLeagueBattleAnimator : MonoBehaviour
    {
        public int roleType;
        KingsLeagueCharacter character;
        readonly List<Legacy.Animation> attack = new List<Legacy.Animation>();
        string current;
        Action impact;
        float elapsed, impactTime, speed = 1f;
        int stage, revision;
        bool attacking, impacted, healing;
        Vector2 direction = Vector2.right;
        static readonly string[] ShotBones = { "arrow_bone", "projectile", "right_weapon", "left_weapon", "right_hand", "left_hand" };
        Color team = Color.white;
        public float AttackLength { get; private set; }
        public float Speed => speed;

        public void Initialize()
        {
            Cancel();
            character = GetComponent<KingsLeagueCharacter>();
            character.Initialize();
            // Pool reuse keeps the renderer/data instance, but must never keep
            // a death pose, deformation, hidden attachment or queued skill.
            character.ResetPose();
            attack.Clear();
            AddAttack(Find("attack_cast_1", "attack_charging_1", "shoot_arrow_charge_1", "shoot_arrow_charging_1", "charge", "cast"));
            var release = Find("attack_release_1", "shoot_arrow_shoot_1", "shoot_arrow_1", "charge_shoot", "shoot", "cast_attack", "attack_1", "attack");
            AddAttack(release);
            AddAttack(Find("attack_backswing_1", "shoot_arrow_backswing_1", "backswing", "cast_attack_backswing"));
            if (attack.Count == 0) AddAttack(Find("idle"));
            AttackLength = 0f;
            float releaseStart = 0f;
            foreach (var clip in attack)
            {
                if (clip == release) releaseStart = AttackLength;
                AttackLength += Mathf.Max(.001f, clip.Duration);
            }
            AttackLength = Mathf.Max(.05f, AttackLength);
            impactTime = release != null && attack.Count > 1 ? releaseStart + Mathf.Min(.02f, release.Duration * .5f) : AttackLength * .5f;
            // Use actual authored contact/release marker times when present.
            float prefix = 0f;
            bool found = false;
            foreach (var clip in attack)
            {
                foreach (var timeline in clip.Timelines)
                {
                    var events = timeline as Legacy.EventTimeline;
                    if (events == null) continue;
                    foreach (var marker in events.Events)
                    {
                        if (marker == null || marker.Data == null || !IsImpact(marker.Data.Name)) continue;
                        if (!found || prefix + marker.Time < impactTime) impactTime = prefix + marker.Time;
                        found = true;
                    }
                }
                prefix += Mathf.Max(.001f, clip.Duration);
            }
            current = null;
            Play("idle", null);
        }

        void AddAttack(Legacy.Animation clip)
        {
            if (clip != null && !attack.Contains(clip)) attack.Add(clip);
        }

        Legacy.Animation Find(params string[] suffixes)
        {
            if (character == null || character.Definition == null) return null;
            var data = character.Definition.GetSkeletonData();
            foreach (string suffix in suffixes)
            {
                var exact = data.FindAnimation(suffix);
                if (exact != null) return exact;
                foreach (var clip in data.Animations)
                    if (clip.Name.EndsWith("_" + suffix, StringComparison.OrdinalIgnoreCase)) return clip;
            }
            return null;
        }

        static bool IsImpact(string name)
        {
            name = name.ToLowerInvariant();
            // "attack" in this library also marks frame-zero control/audio
            // cues. It is not a reliable contact event (unlike Attack_Enter).
            return name == "hit" || name == "attack_enter" || name == "shoot"
                || name == "release" || name == "strike" || name == "damage" || name == "blade" || name == "jab";
        }

        public void SetSpeed(float value)
        {
            speed = Mathf.Max(0f, value);
            if (character != null) character.TimeScale = speed;
        }

        public void Play(string action, Action onImpact)
        {
            if (character == null) Initialize();
            if (current == action && (action == "idle" || action == "walk")) return;
            Cancel();
            current = action;
            if (action == "attack")
            {
                impact = onImpact;
                attacking = true;
                if (attack.Count > 0) character.Play(attack[0].Name, false);
                return;
            }
            Legacy.Animation clip;
            bool loop = false;
            switch (action)
            {
                case "walk": case "move": clip = Find("run", "walk", "idle"); loop = true; break;
                case "die": case "death": clip = Find("defeated", "death", "die", "knockback", "idle"); break;
                case "hit": clip = Find("knockback", "hit", "stunned", "idle"); break;
                case "revive": clip = Find("revive", "idle"); break;
                case "idle": clip = Find("idle"); loop = true; break;
                case "dance": clip = Find("winning_animation_loop_2", "winning_animation_loop_1", "winning_animation", "idle"); loop = true; break;
                default: clip = Find(action, "skill_phase_1", "skill_channel", "attack_1", "idle"); break;
            }
            if (clip != null) character.Play(clip.Name, loop);
        }

        void Update()
        {
            if (!attacking) return;
            int playingRevision = revision;
            elapsed += Time.deltaTime * speed;
            float cursor = 0f;
            int nextStage = 0;
            for (int i = 0; i < attack.Count - 1; i++)
            {
                cursor += Mathf.Max(.001f, attack[i].Duration);
                if (elapsed >= cursor) nextStage = i + 1;
            }
            if (nextStage != stage && nextStage < attack.Count)
            {
                stage = nextStage;
                var next = attack[stage];
                if (healing)
                {
                    var heal = next.Name.IndexOf("backswing", StringComparison.OrdinalIgnoreCase) >= 0
                        ? Find("attack_heal_backswing_1", "attack_release_heal_backswing", "cast_heal_backswing")
                        : Find("attack_release_heal_1", "attack_release_heal", "cast_heal");
                    if (heal != null) next = heal;
                }
                character.Play(next.Name, false);
            }
            if (!impacted && elapsed >= impactTime)
            {
                impacted = true;
                var callback = impact;
                impact = null;
                callback?.Invoke();
                if (playingRevision != revision || !attacking) return;
            }
            if (elapsed >= AttackLength) Play("idle", null);
        }

        public void NotifyHealPerformed()
        {
            if (!attacking || !impacted || character == null) return;
            healing = true;
            var clip = Find("attack_release_heal_1", "attack_release_heal", "cast_heal");
            if (clip != null) character.Play(clip.Name, false);
        }

        public void SetTeam(bool blue)
        {
            team = blue ? new Color(.85f, .94f, 1f) : new Color(1f, .82f, .80f);
            ApplyEffect(Color.white);
        }

        public void ApplyEffect(Color effect)
        {
            if (character == null) return;
            character.Tint = team * effect;
        }

        public void SetDirection(Vector2 value)
        {
            if (value.sqrMagnitude > .00001f) direction = value.normalized;
        }

        public bool TryGetShotOrigin(out Vector3 origin)
        {
            if (character != null)
                foreach (string bone in ShotBones)
                    if (character.TryGetBoneWorldPosition(bone, out origin)) return true;
            // The old stable attPoint remains available for effect references.
            // A flat Spine replacement has no old bow hierarchy; emit from its
            // visible upper/front area rather than the legacy ground-level pivot.
            var renderer = GetComponentInChildren<MeshRenderer>();
            if (renderer != null && renderer.bounds.size.sqrMagnitude > .00001f)
            {
                Bounds bounds = renderer.bounds;
                origin = bounds.center + new Vector3(direction.x * bounds.extents.x * .65f, bounds.size.y * .12f, 0f);
                return true;
            }
            Transform point = transform.parent != null ? transform.parent.Find("attPoint") : null;
            origin = point != null ? point.position : transform.position;
            return point != null;
        }

        public void Cancel()
        {
            revision++;
            attacking = impacted = healing = false;
            impact = null;
            elapsed = 0f;
            stage = 0;
            current = null;
        }

        void OnDisable() { Cancel(); }
        void OnDestroy() { Cancel(); }

        public static bool PreparePreview(GameObject root)
        {
            var visual = root.GetComponentInChildren<KingsLeagueCharacter>(true);
            if (visual == null) return false;
            var bridge = visual.GetComponent<KingsLeagueBattleAnimator>();
            if (bridge == null) bridge = visual.gameObject.AddComponent<KingsLeagueBattleAnimator>();
            visual.useUnscaledTime = true;
            bridge.Initialize();
            bridge.SetSpeed(1f);
            bridge.enabled = false;
            return true;
        }
    }
}
