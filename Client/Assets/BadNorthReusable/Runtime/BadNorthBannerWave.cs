using UnityEngine;
namespace BadNorthReusable
{
    /// <summary>Portable twelve-segment flag motion, not the original island physics.</summary>
    [DisallowMultipleComponent]
    public sealed class BadNorthBannerWave : MonoBehaviour
    {
        public Mesh baseMesh;
        [Range(0, .04f)] public float amplitude = .012f;
        [Range(.1f, 4)] public float frequency = 1.3f;
        Mesh instance;
        Vector3[] rest, vertices;
        void OnEnable() { Sample(0); }
        void Update() { if (Application.isPlaying) Sample(Time.time); }
        public void Sample(float time)
        {
            if (!baseMesh) return;
            if (!instance)
            {
                instance = Instantiate(baseMesh);
                instance.name = baseMesh.name + " (instance)";
                rest = baseMesh.vertices;
                vertices = new Vector3[rest.Length];
                GetComponent<MeshFilter>().sharedMesh = instance;
            }
            float width = Mathf.Max(.0001f, baseMesh.bounds.size.x);
            for (int i = 0; i < vertices.Length; i++)
            {
                float t = Mathf.Clamp01(rest[i].x / width);
                vertices[i] = rest[i];
                // The first edge stays fixed at the pole; only the cloth deforms.
                float wave = amplitude * t * t * Mathf.Sin(time * frequency * Mathf.PI * 2 - t * 5);
                vertices[i].z += wave;
                // Source FlagPhysics also advances along cameraSide. A small
                // horizontal ripple stays visible in an unlit frontal preview.
                vertices[i].x += wave * .5f;
            }
            instance.vertices = vertices;
            instance.RecalculateBounds();
            instance.RecalculateNormals();
        }
        public void PrepareForSave()
        {
            var filter = GetComponent<MeshFilter>();
            if (filter) filter.sharedMesh = baseMesh;
            if (instance) { if (Application.isPlaying) Destroy(instance); else DestroyImmediate(instance); }
            instance = null; rest = null; vertices = null;
        }
        void OnDisable() { PrepareForSave(); }
        void OnDestroy() { PrepareForSave(); }
    }
}
