using UnityEngine;

namespace BadNorthReusable
{
    // Per-instance palette: shared materials and UI resource colours stay untouched.
    [DisallowMultipleComponent]
    public sealed class BattleUnitTint : MonoBehaviour
    {
        static readonly int TintId = Shader.PropertyToID("_BattleTint");
        static readonly int AmountId = Shader.PropertyToID("_BattleTintAmount");
        public static readonly Color Blue = new Color(.38f, .64f, .9f, 1f);
        public static readonly Color Red = new Color(.9f, .43f, .38f, 1f);
        Renderer[] renderers;
        MaterialPropertyBlock properties;
        Color team = Color.white;

        public void Apply(bool blue)
        {
            team = blue ? Blue : Red;
            ApplyEffect(Color.white);
        }

        public void ApplyEffect(Color effect)
        {
            if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);
            if (properties == null) properties = new MaterialPropertyBlock();
            foreach (var renderer in renderers)
            {
                if (!renderer || renderer.name.ToLowerInvariant().Contains("shadow")) continue;
                var curated = renderer.GetComponentInParent<BadNorthCuratedVisual>();
                bool normalEffect = effect.r == 1f && effect.g == 1f && effect.b == 1f && effect.a == 1f;
                float amount = curated && normalEffect ? Mathf.Clamp01(curated.teamTintStrength) : 1f;
                var materials = renderer.sharedMaterials;
                if (renderer is SpriteRenderer)
                {
                    if (materials.Length == 0 || !materials[0] || !materials[0].HasProperty(TintId)) continue;
                    // SpriteRenderer supplies the animated _MainTex in its renderer
                    // property block. A material-index block replaces that whole
                    // block instead of merging it, so use the renderer overload.
                    renderer.GetPropertyBlock(properties);
                    properties.SetColor(TintId, team * effect);
                    properties.SetFloat(AmountId, amount);
                    renderer.SetPropertyBlock(properties);
                    // Remove the indexed override left by the previous tint path
                    // on an instance that survived a script reload/pool reuse.
                    renderer.SetPropertyBlock(null, 0);
                    properties.Clear();
                    continue;
                }
                // Mesh/Spine atlas pages retain their material-index overrides.
                for (int i = 0; i < materials.Length; i++)
                {
                    if (!materials[i] || !materials[i].HasProperty(TintId)) continue;
                    renderer.GetPropertyBlock(properties, i);
                    properties.SetColor(TintId, team * effect);
                    properties.SetFloat(AmountId, amount);
                    renderer.SetPropertyBlock(properties, i);
                    properties.Clear();
                }
            }
        }
    }
}
