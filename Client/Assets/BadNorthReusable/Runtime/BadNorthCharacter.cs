using UnityEngine;

namespace BadNorthReusable
{
    [DisallowMultipleComponent]
    public sealed class BadNorthCharacter : MonoBehaviour
    {
        public string[] actions = new string[0];
        public int[] actionLayers = new int[0];
        public string[] actionStatePaths = new string[0];
        public float[] defaultLayerWeights = new float[0];
        public string defaultAction;
        public Animator animator;
        public bool playDefaultOnEnable = true;

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (playDefaultOnEnable && !string.IsNullOrEmpty(defaultAction)) Play(defaultAction);
        }

        public void Play(string action)
        {
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (!animator || !animator.runtimeAnimatorController) return;
            int index = System.Array.IndexOf(actions, action);
            if (index < 0) return;
            int layer = index < actionLayers.Length ? actionLayers[index] : 0;
            if (layer < 0 || layer >= animator.layerCount) return;
            string state = index < actionStatePaths.Length ? actionStatePaths[index] : animator.GetLayerName(layer) + "." + action;
            int hash = Animator.StringToHash(state);
            if (!animator.HasState(layer, hash)) return;
            // Preview starts each requested action from the prefab/controller defaults.
            // This also restores the companion body/equipment layers before switching.
            animator.Rebind();
            RestoreLayerWeights();
            // An explicit preview request must enable its selected layer, including
            // native UI/Highlight layers whose controller default weight is zero.
            animator.SetLayerWeight(layer, 1f);
            animator.Update(0f);
            animator.Play(hash, layer, 0f);
            animator.Update(0f);
        }

        public void RestoreLayerWeights()
        {
            if (!animator || !animator.runtimeAnimatorController) return;
            for (int i = 0; i < animator.layerCount; i++)
                animator.SetLayerWeight(i, i < defaultLayerWeights.Length ? defaultLayerWeights[i] : 1f);
        }
    }
}
