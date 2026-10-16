using UnityEngine;

namespace BadNorthReusable
{
    // Opt-in presentation policy for the five curated replacements only.
    // Existing roles and independently authored works keep their tint policy.
    [DisallowMultipleComponent]
    public sealed class BadNorthCuratedVisual : MonoBehaviour
    {
        [Range(0f, 1f)] public float teamTintStrength = .12f;
        public const float BattleNormalization = 2.5f;
    }
}
