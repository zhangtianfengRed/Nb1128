using System;
using System.Collections.Generic;
using UnityEngine;
using Legacy = KingsLeague.Spine36;

namespace KingsLeague
{
    /// <summary>Presentation only: the existing battle owner still applies all damage and skills.</summary>
    [DisallowMultipleComponent]
    public sealed class KingsLeagueBattleAnimator : MonoBehaviour
    {
        public int roleType;
        [SerializeField] RecoveredSpritePlayer recoveredPlayer;
        [SerializeField] string recoveredIdle, recoveredWalk, recoveredAttack, recoveredHit;
        [SerializeField] string recoveredDeath, recoveredRevive, recoveredDance, recoveredHeal;
        [SerializeField] float recoveredAttackLength, recoveredImpactTime;
        float recoveredAttackPlaybackRatio;
        SpriteRenderer recoveredRenderer;
        bool authoredRecoveredFlipX;
        bool recoveredPreview;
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
        internal bool UsesRecoveredSprites => recoveredPlayer != null;

        public void Initialize()
        {
            Initialize(false);
        }

        void Initialize(bool preview)
        {
            recoveredPreview = preview;
            Cancel();
            if (recoveredPlayer != null)
            {
                if (recoveredRenderer == null)
                {
                    recoveredRenderer = recoveredPlayer.GetComponent<SpriteRenderer>();
                    if (recoveredRenderer != null) authoredRecoveredFlipX = recoveredRenderer.flipX;
                }
                // Battle uses the opposite horizontal orientation from the recovered sprites.
                // Flip only the renderer so attack anchors stay in gameplay coordinates.
                if (recoveredRenderer != null) recoveredRenderer.flipX = preview ? authoredRecoveredFlipX : !authoredRecoveredFlipX;
                var clip = Array.Find(recoveredPlayer.clips, candidate => candidate.name == recoveredAttack);
                if (clip == null || clip.fps <= 0f || clip.frames.Length == 0)
                    throw new InvalidOperationException("Recovered role has no mapped attack: " + roleType);
                if (recoveredAttackLength <= 0f || recoveredImpactTime < 0f || recoveredImpactTime > recoveredAttackLength)
                    throw new InvalidOperationException("Recovered role has invalid battle timing: " + roleType);
                AttackLength = recoveredAttackLength;
                impactTime = recoveredImpactTime;
                recoveredAttackPlaybackRatio = clip.frames.Length / clip.fps / AttackLength;
                recoveredPlayer.UseExternalClock = true;
                ApplyEffect(Color.white);
                Play("idle", null);
                return;
            }
            character = GetComponent<KingsLeagueCharacter>();
            character.Initialize();
            // Pool reuse keeps the renderer/data instance, but must never keep
            // a death pose, deformation, hidden attachment or queued skill.
            character.ResetPose();
            attack.Clear();
            AddAttack(Find("attack_cast_1", "attack_charging_1", "shoot_arrow_charge_1", "shoot_arrow_charging_1", "charge", "attack_cast", "cast"));
            var release = Find("attack_release_1", "shoot_arrow_shoot_1", "shoot_arrow_1", "charge_shoot", "shoot", "attack_shoot", "cast_attack", "attack_1", "attack");
            AddAttack(release);
            AddAttack(Find("attack_backswing_1", "shoot_arrow_backswing_1", "backswing", "attack_backswing", "cast_attack_backswing"));
            if (character.Definition.characterId == "dion")
            {
                attack.Clear();
                AddAttack(Find("cast"));
                release = Find("cast_attack");
                AddAttack(release);
                AddAttack(Find("cast_attack_backswing"));
            }
            if (release == null) throw new InvalidOperationException("Kings League role has no mapped attack: " + roleType);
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
                var authored = data.FindAnimation(character.Definition.characterId + "_" + suffix);
                if (authored != null) return authored;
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
            if (character == null && recoveredRenderer == null) Initialize();
            if (current == action && (action == "idle" || action == "walk")) return;
            Cancel();
            current = action;
            if (action == "attack")
            {
                impact = onImpact;
                attacking = true;
                if (recoveredPlayer != null) recoveredPlayer.Play(recoveredAttack);
                else if (attack.Count > 0) character.Play(attack[0].Name, false);
                return;
            }
            if (recoveredPlayer != null)
            {
                PlayRecovered(action);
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

        void PlayRecovered(string action)
        {
            string clip;
            switch (action)
            {
                case "idle": clip = recoveredIdle; break;
                case "walk": case "move": clip = recoveredWalk; break;
                case "die": case "death": clip = recoveredDeath; break;
                case "hit": clip = recoveredHit; break;
                case "revive": clip = recoveredRevive; break;
                case "dance": clip = recoveredDance; break;
                default: clip = action; break;
            }
            if (string.IsNullOrEmpty(clip) || !recoveredPlayer.Play(clip))
                recoveredPlayer.Play(recoveredIdle);
        }

        void Update()
        {
            float deltaTime = (recoveredPreview ? Time.unscaledDeltaTime : Time.deltaTime) * speed;
            int playingRevision = revision;
            if (recoveredPlayer != null)
            {
                recoveredPlayer.Advance(attacking && !healing ? deltaTime * recoveredAttackPlaybackRatio : deltaTime);
                if (playingRevision != revision) return;
            }
            if (!attacking) return;
            elapsed += deltaTime;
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
                        ? Find("attack_heal_backswing_1", "attack_release_heal_backswing", "heal_backswing", "cast_heal_backswing")
                        : Find("attack_release_heal_1", "attack_release_heal", "attack_heal", "cast_heal");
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
            if (!attacking || !impacted) return;
            if (recoveredPlayer != null)
            {
                if (!string.IsNullOrEmpty(recoveredHeal)) recoveredPlayer.Play(recoveredHeal);
                return;
            }
            if (character == null) return;
            healing = true;
            var clip = Find("attack_release_heal_1", "attack_release_heal", "attack_heal", "cast_heal");
            if (clip != null) character.Play(clip.Name, false);
        }

        public void SetTeam(bool blue, int stars = 1)
        {
            team = blue ? new Color(.85f, .94f, 1f) : new Color(1f, .82f, .80f);
            if (roleType != 1001 || recoveredPlayer == null)
            {
                if (stars == 2)
                    team = blue ? new Color(.78f, 1f, .97f) : new Color(1f, .88f, .75f);
                else if (stars >= 3)
                    team = blue ? new Color(.88f, .88f, 1f) : new Color(1f, .76f, .83f);
            }
            ApplyEffect(Color.white);
        }

        public void ApplyEffect(Color effect)
        {
            if (recoveredRenderer != null) recoveredRenderer.color = team * effect;
            if (character != null) character.Tint = team * effect;
        }

        public void SetMergeReadyMaterial(Material material)
        {
            if (recoveredPlayer != null && !recoveredPreview) recoveredPlayer.SetMergeReadyMaterial(material);
        }

        public void SetDirection(Vector2 value)
        {
            if (value.sqrMagnitude > .00001f) direction = value.normalized;
        }

        public bool TryGetShotOrigin(out Vector3 origin)
        {
            if (recoveredPlayer != null)
            {
                Transform attackPoint = transform.parent != null ? transform.parent.Find("attPoint") : null;
                if (attackPoint != null)
                {
                    origin = attackPoint.position;
                    return true;
                }
            }
            if (character != null)
                foreach (string bone in ShotBones)
                    if (character.TryGetBoneWorldPosition(bone, out origin)) return true;
            // The old stable attPoint remains available for effect references.
            // A flat Spine replacement has no old bow hierarchy; emit from its
            // visible upper/front area rather than the legacy ground-level pivot.
            Renderer renderer = recoveredRenderer != null ? recoveredRenderer : GetComponentInChildren<MeshRenderer>();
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
            if (recoveredPlayer != null) recoveredPlayer.Stop();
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
            foreach (var candidate in root.GetComponentsInChildren<KingsLeagueBattleAnimator>(true))
            {
                if (candidate.recoveredPlayer == null) continue;
                candidate.enabled = true;
                candidate.Initialize(true);
                candidate.SetSpeed(1f);
                return true;
            }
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
