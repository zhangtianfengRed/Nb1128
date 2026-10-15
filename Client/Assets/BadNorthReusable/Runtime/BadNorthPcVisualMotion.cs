using UnityEngine;

namespace BadNorthReusable
{
    /// <summary>Portable target for the PC Archery animation's visual aim curve.</summary>
    [DisallowMultipleComponent]
    public sealed class BadNorthPcVisualMotion : MonoBehaviour
    {
        // Keep this serialized name identical to the original Archery binding.
        public float aimInterpolator;

        public Quaternion ResolveLocalAim(Vector3 localDirection, Vector3 localUp)
        {
            // Archery.UpdateBowAim blends parent rotation -> aimed rotation.
            // In parent space this is identity -> target. Callers retain their
            // established mirrored-scale and vertical-direction handling.
            if (aimInterpolator == 0f || localDirection.sqrMagnitude < .000001f)
                return Quaternion.identity;
            return Quaternion.Lerp(Quaternion.identity,
                Quaternion.LookRotation(localDirection, localUp), aimInterpolator);
        }
    }
}
