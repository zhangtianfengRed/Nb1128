using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BadNorthReusable
{
    // Portable preview choreography using extracted assets, not recovered game AI/combat code.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BadNorthCharacter))]
    public sealed class BadNorthAttackPreview : MonoBehaviour
    {
        public GameObject arrowPrefab;
        public float drawDuration = 0.6666667f;
        public float releaseDuration = 0.25f;
        public float spearDuration = 0.5f;
        public float spearHitTime = 0.3f;
        public float arrowTravelDistance = 1.1f;
        public float arrowTravelTime = 0.35f;
        public Vector3 worldAttackDirection = Vector3.right;
        public UnityEvent onShot = new UnityEvent();
        public UnityEvent onHit = new UnityEvent();
        public bool busy { get; private set; }
        public bool spearRaised { get; private set; }
        BadNorthCharacter character;
        Transform aimer;
        BadNorthPcVisualMotion pcMotion;
        Coroutine sequence;
        GameObject heldArrow;
        readonly List<GameObject> flyingArrows = new List<GameObject>();

        void Awake()
        {
            character = GetComponent<BadNorthCharacter>();
            aimer = transform.Find("BounceAnim/SpearAim");
            if (!aimer) aimer = transform.Find("BounceAnim/BowAimer");
            pcMotion = GetComponent<BadNorthPcVisualMotion>();
        }

        void Start() { SetSpearRaised(false); }

        Vector3 Direction
        {
            get { return worldAttackDirection.sqrMagnitude > .00001f ? worldAttackDirection.normalized : Vector3.right; }
        }

        void LateUpdate()
        {
            if (!aimer) return;
            Vector3 direction = spearRaised ? Vector3.up : Direction;
            Vector3 local = aimer.parent ? aimer.parent.InverseTransformDirection(direction) : direction;
            Vector3 up = Mathf.Abs(Vector3.Dot(local.normalized, Vector3.up)) > .99f ? Vector3.back : Vector3.up;
            aimer.localRotation = pcMotion && aimer.name == "BowAimer"
                ? pcMotion.ResolveLocalAim(local, up) : Quaternion.LookRotation(local, up);
        }

        public void SetSpearRaised(bool raised)
        {
            if (busy) return;
            spearRaised = raised;
            if (!character) character = GetComponent<BadNorthCharacter>();
            if (aimer && aimer.name == "SpearAim")
            {
                string pose = raised ? "Spearman_Spear_Upward_Idle" : "Spearman_Spear_Forward_Idle";
                character.Play(pose);
                LateUpdate();
            }
        }

        public void Attack()
        {
            if (busy || !isActiveAndEnabled) return;
            if (!character) character = GetComponent<BadNorthCharacter>();
            if (System.Array.IndexOf(character.actions, "Archer_Shoot_Shoot") >= 0)
                sequence = StartCoroutine(ArcherAttack());
            else if (System.Array.IndexOf(character.actions, "Spearman_Attack") >= 0)
                sequence = StartCoroutine(SpearAttack());
        }

        IEnumerator ArcherAttack()
        {
            busy = true;
            character.Play("Archer_Shoot_Draw");
            LateUpdate();
            var nock = transform.Find("BounceAnim/BowAimer/ArrowAnim");
            if (arrowPrefab && nock)
            {
                heldArrow = Instantiate(arrowPrefab, nock, false);
                heldArrow.name = "Preview held arrow";
                heldArrow.transform.localPosition = Vector3.zero;
                heldArrow.transform.localRotation = Quaternion.identity;
                heldArrow.transform.localScale = Vector3.one;
            }
            yield return new WaitForSeconds(Mathf.Max(.01f, drawDuration));
            // Read the animated nock before Rebind resets the draw pose.
            Vector3 origin = nock ? nock.position : transform.position + Vector3.up * .25f;
            if (heldArrow) Destroy(heldArrow);
            heldArrow = null;
            character.Play("Archer_Shoot_Shoot");
            LateUpdate();
            if (arrowPrefab)
            {
                var arrow = Instantiate(arrowPrefab, origin, Quaternion.LookRotation(Direction, Vector3.up));
                arrow.name = "Preview arrow flight";
                arrow.transform.localScale = Vector3.one;
                var flight = arrow.AddComponent<BadNorthPreviewArrow>();
                flight.Configure(Direction, arrowTravelDistance, arrowTravelTime, this);
                flyingArrows.RemoveAll(a => !a);
                flyingArrows.Add(arrow);
            }
            onShot.Invoke();
            yield return new WaitForSeconds(Mathf.Max(.01f, releaseDuration));
            character.Play(character.defaultAction);
            busy = false;
            sequence = null;
        }

        IEnumerator SpearAttack()
        {
            busy = true;
            character.Play("Spearman_Attack");
            int layer = character.animator.GetLayerIndex("Forwardness");
            // This override layer writes the same position/scale as the thrust clip.
            if (layer >= 0) character.animator.SetLayerWeight(layer, 0f);
            LateUpdate();
            float impact = Mathf.Clamp(spearHitTime, 0f, spearDuration);
            yield return new WaitForSeconds(impact);
            onHit.Invoke();
            yield return new WaitForSeconds(Mathf.Max(.01f, spearDuration - impact));
            character.Play(character.defaultAction);
            string pose = spearRaised ? "Spearman_Spear_Upward_Idle" : "Spearman_Spear_Forward_Idle";
            character.Play(pose);
            LateUpdate();
            busy = false;
            sequence = null;
        }

        public void Cancel()
        {
            if (sequence != null) StopCoroutine(sequence);
            sequence = null;
            if (heldArrow) Destroy(heldArrow);
            heldArrow = null;
            foreach (var arrow in flyingArrows) if (arrow) Destroy(arrow);
            flyingArrows.Clear();
            if (character) character.RestoreLayerWeights();
            busy = false;
        }

        void OnDisable() { Cancel(); }
    }

    // Transient visual only: does not deal damage or add physics to the destination game.
    public sealed class BadNorthPreviewArrow : MonoBehaviour
    {
        Vector3 origin, direction;
        float distance, duration, elapsed;
        BadNorthAttackPreview owner;
        public void Configure(Vector3 direction, float distance, float duration, BadNorthAttackPreview owner)
        {
            origin = transform.position;
            this.direction = direction;
            this.distance = Mathf.Max(.05f, distance);
            this.duration = Mathf.Max(.05f, duration);
            this.owner = owner;
        }
        void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.position = origin + direction * (distance * t);
            if (t >= 1f)
            {
                if (owner) owner.onHit.Invoke();
                Destroy(gameObject);
            }
        }
    }
}
