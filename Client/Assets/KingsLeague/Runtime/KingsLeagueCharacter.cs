using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using KingsLeague.Spine36;
using AnimationState = KingsLeague.Spine36.AnimationState;

namespace KingsLeague {
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class KingsLeagueCharacter : MonoBehaviour {
        public KingsLeagueCharacterAsset definition;
        public bool playOnEnable = true;
        public bool useUnscaledTime;
        public float normalizedHeight = 2.5f;
        public KingsLeagueCharacterAsset Definition { get { return definition; } }
        public Skeleton Skeleton { get; private set; }
        public AnimationState AnimationState { get; private set; }
        float timeScale = 1;
        Color tint = Color.white;
        Mesh mesh;
        float normalization = 1, originX, originY;
        readonly SkeletonClipping clipping = new SkeletonClipping();
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> colors = new List<Color>();
        readonly List<Vector4> darkColors = new List<Vector4>();
        readonly List<List<int>> triangles = new List<List<int>>();
        readonly List<Material> drawMaterials = new List<Material>();
        readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();
        float[] world = new float[32];
        static readonly int[] Quad = { 0, 1, 2, 2, 3, 0 };
        public float TimeScale {
            get { return timeScale; }
            set { timeScale = value; if (AnimationState != null) AnimationState.TimeScale = value; }
        }
        public Color Tint {
            get { return tint; }
            set { tint = value; ApplyTint(); }
        }
        void ApplyTint() {
            if (Skeleton == null) return;
            Skeleton.R = tint.r; Skeleton.G = tint.g; Skeleton.B = tint.b; Skeleton.A = tint.a;
        }
        void OnEnable() { if (definition) Initialize(); }
        public void Initialize() {
            if (!definition) throw new InvalidOperationException("Kings League character definition is missing.");
            if (Skeleton != null && Skeleton.Data == definition.GetSkeletonData()) return;
            Skeleton = new Skeleton(definition.GetSkeletonData());
            AnimationState = new AnimationState(new AnimationStateData(Skeleton.Data));
            AnimationState.TimeScale = timeScale;
            ApplyTint();
            Skeleton.SetToSetupPose();
            if (playOnEnable && Skeleton.Data.Animations.Count > 0) {
                var idle = Skeleton.Data.FindAnimation("idle");
                if (idle == null) {
                    foreach (var candidate in Skeleton.Data.Animations)
                        if (candidate.Name.EndsWith("_idle", StringComparison.OrdinalIgnoreCase)) { idle = candidate; break; }
                }
                if (idle == null) idle = Skeleton.Data.Animations.Items[0];
                AnimationState.SetAnimation(0, idle, true); AnimationState.Apply(Skeleton);
            }
            Skeleton.UpdateWorldTransform();
            float x, y, w, h;
            Skeleton.GetBounds(out x, out y, out w, out h, ref world);
            if (float.IsInfinity(x) || float.IsNaN(x) || float.IsInfinity(h) || float.IsNaN(h)) {
                // Some effects have no visible setup attachment. Use authored dimensions
                // until their animation exposes geometry; never emit NaN mesh vertices.
                h = Mathf.Max(.01f, Skeleton.Data.Height * definition.scale);
                w = Mathf.Max(.01f, Skeleton.Data.Width * definition.scale);
                x = -w * .5f; y = 0;
            }
            normalization = normalizedHeight > 0 && h > .00001f ? normalizedHeight / h : 1;
            originX = x + w * .5f; originY = y;
            if (!mesh) {
                mesh = new Mesh { name = "Kings League " + definition.characterId, hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic(); GetComponent<MeshFilter>().sharedMesh = mesh;
            }
            Skeleton.UpdateWorldTransform(); UpdateMesh();
        }
        public void Play(string animation, bool loop) {
            Initialize();
            if (Skeleton.Data.FindAnimation(animation) == null)
                throw new ArgumentException("Animation not found on " + definition.characterId + ": " + animation);
            AnimationState.SetAnimation(0, animation, loop);
            AnimationState.Apply(Skeleton); Skeleton.UpdateWorldTransform(); UpdateMesh();
        }
        public void SetSkin(string skin) {
            Initialize(); Skeleton.SetSkin(skin); Skeleton.SetSlotsToSetupPose();
            AnimationState.Apply(Skeleton); Skeleton.UpdateWorldTransform(); UpdateMesh();
        }
        public void ResetPose() {
            Initialize(); AnimationState.ClearTracks(); Skeleton.SetToSetupPose();
            Skeleton.UpdateWorldTransform(); UpdateMesh();
        }
        public bool TryGetBoneWorldPosition(string boneName, out Vector3 position) {
            position = transform.position;
            if (Skeleton == null) return false;
            var bone = Skeleton.FindBone(boneName);
            if (bone == null) return false;
            position = transform.TransformPoint(new Vector3((bone.WorldX - originX) * normalization, (bone.WorldY - originY) * normalization, 0));
            return true;
        }
        void LateUpdate() { if (Application.isPlaying && Skeleton != null) Tick(useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime); }
        public void Tick(float delta) {
            if (Skeleton == null) return;
            Skeleton.Update(delta * timeScale); AnimationState.Update(delta); AnimationState.Apply(Skeleton);
            Skeleton.UpdateWorldTransform(); UpdateMesh();
        }
        Material GetMaterial(Texture texture, KingsLeague.Spine36.BlendMode blend) {
            if (!definition.material) throw new InvalidOperationException(definition.name + ": PMA material is missing.");
            string key = texture.GetInstanceID() + ":" + (int)blend;
            Material result;
            if (materialCache.TryGetValue(key, out result)) return result;
            result = new Material(definition.material) { name = texture.name + " " + blend, hideFlags = HideFlags.DontSave };
            result.mainTexture = texture;
            var src = UnityEngine.Rendering.BlendMode.One;
            var dst = UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha;
            if (blend == KingsLeague.Spine36.BlendMode.Additive) dst = UnityEngine.Rendering.BlendMode.One;
            if (blend == KingsLeague.Spine36.BlendMode.Multiply) src = UnityEngine.Rendering.BlendMode.DstColor;
            if (blend == KingsLeague.Spine36.BlendMode.Screen) dst = UnityEngine.Rendering.BlendMode.OneMinusSrcColor;
            result.SetInt("_SrcBlend", (int)src); result.SetInt("_DstBlend", (int)dst);
            materialCache.Add(key, result); return result;
        }
        public void UpdateMesh() {
            if (Skeleton == null || !mesh) return;
            vertices.Clear(); uvs.Clear(); colors.Clear(); darkColors.Clear(); triangles.Clear(); drawMaterials.Clear();
            clipping.ClipEnd();
            foreach (var slot in Skeleton.DrawOrder) {
                var attachment = slot.Attachment;
                var clip = attachment as ClippingAttachment;
                if (clip != null) { clipping.ClipStart(slot, clip); continue; }
                var region = attachment as RegionAttachment;
                var weighted = attachment as MeshAttachment;
                float[] attachmentUV; int[] indices; int count;
                object renderer; float r, g, b, a;
                if (region != null) {
                    count = 8; region.ComputeWorldVertices(slot.Bone, world, 0);
                    attachmentUV = region.UVs; indices = Quad; renderer = region.RendererObject;
                    r = region.R; g = region.G; b = region.B; a = region.A;
                } else if (weighted != null) {
                    count = weighted.WorldVerticesLength;
                    if (world.Length < count) world = new float[count];
                    weighted.ComputeWorldVertices(slot, 0, count, world, 0);
                    attachmentUV = weighted.UVs; indices = weighted.Triangles; renderer = weighted.RendererObject;
                    r = weighted.R; g = weighted.G; b = weighted.B; a = weighted.A;
                } else { clipping.ClipEnd(slot); continue; }
                var atlasRegion = renderer as AtlasRegion;
                var texture = atlasRegion == null ? null : atlasRegion.page.rendererObject as Texture;
                if (!texture) throw new InvalidOperationException("Attachment has no atlas texture: " + attachment.Name);
                float[] positions = world;
                int indexCount = indices.Length;
                if (clipping.IsClipping) {
                    clipping.ClipTriangles(world, count, indices, indexCount, attachmentUV);
                    positions = clipping.ClippedVertices.Items; count = clipping.ClippedVertices.Count;
                    attachmentUV = clipping.ClippedUVs.Items;
                    indices = clipping.ClippedTriangles.Items; indexCount = clipping.ClippedTriangles.Count;
                }
                var material = GetMaterial(texture, slot.Data.BlendMode);
                if (drawMaterials.Count == 0 || drawMaterials[drawMaterials.Count - 1] != material) {
                    drawMaterials.Add(material); triangles.Add(new List<int>());
                }
                int start = vertices.Count;
                float alpha = Skeleton.A * slot.A * a;
                var color = new Color(Skeleton.R * slot.R * r * alpha, Skeleton.G * slot.G * g * alpha, Skeleton.B * slot.B * b * alpha, alpha);
                var dark = slot.HasSecondColor ? new Vector4(Skeleton.R * slot.R2 * r * alpha, Skeleton.G * slot.G2 * g * alpha, Skeleton.B * slot.B2 * b * alpha, 0) : Vector4.zero;
                for (int i = 0; i < count; i += 2) {
                    vertices.Add(new Vector3((positions[i] - originX) * normalization, (positions[i + 1] - originY) * normalization, 0));
                    uvs.Add(new Vector2(attachmentUV[i], 1 - attachmentUV[i + 1])); colors.Add(color); darkColors.Add(dark);
                }
                var target = triangles[triangles.Count - 1];
                for (int i = 0; i < indexCount; i++) target.Add(start + indices[i]);
                clipping.ClipEnd(slot);
            }
            clipping.ClipEnd(); mesh.Clear();
            mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices); mesh.SetUVs(0, uvs); mesh.SetUVs(1, darkColors); mesh.SetColors(colors);
            mesh.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++) mesh.SetTriangles(triangles[i], i, false);
            mesh.RecalculateBounds(); GetComponent<MeshRenderer>().sharedMaterials = drawMaterials.ToArray();
        }
        void OnDestroy() {
            foreach (var material in materialCache.Values) DestroyOwned(material);
            if (mesh) DestroyOwned(mesh);
        }
        static void DestroyOwned(UnityEngine.Object obj) { if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj); }
    }
}
