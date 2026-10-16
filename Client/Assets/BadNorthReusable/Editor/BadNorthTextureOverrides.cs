using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BadNorthReusable.Editor
{
    // Copies only RGB. Alpha/SDF, encoded body frames and shared assets stay owned
    // by their source; imported replacement files are read, never modified.
    public static class BadNorthTextureOverrides
    {
        [Serializable] public sealed class Choice { public string key, textureGuid, sourceIdentity; }
        public sealed class Slot
        {
            public string key, label, sourceIdentity, warning;
            public int width, height;
            public bool canReplace = true;
            internal Source source;
            internal RectInt rect;
            internal bool[] mask;
        }
        public sealed class Session
        {
            public List<Slot> slots = new List<Slot>();
            public List<string> warnings = new List<string>();
            public int matchedChoices;
            internal List<Source> sources = new List<Source>();
            internal List<UnityEngine.Object> owned;
            internal Dictionary<string, Texture2D> savedInputs = new Dictionary<string, Texture2D>();
        }
        internal sealed class Source
        {
            public Renderer renderer; public Material material; public Texture2D texture;
            public GameObject root;
            public int index, width, height; public string property, path;
            public Color[] pixels; public Color factor = Color.white;
            public Color[] effectivePixels; public Color originalSpriteColor;
            public bool applied;
            public bool body, sprite, respectAlpha;
            public Mesh mesh; public Vector2[] projectedUV; public Color[] meshColors;
            public List<Slot> slots = new List<Slot>();
        }
        public static Session Build(GameObject instance, List<UnityEngine.Object> owned, bool[] composedHeadMask = null)
        {
            if (!instance || owned == null) throw new ArgumentNullException("instance/owned");
            if (QualitySettings.activeColorSpace != ColorSpace.Gamma) throw new NotSupportedException("换图目前仅支持本项目 Gamma 颜色空间。");
            var session = new Session { owned = owned };
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true).OrderBy(r => Path(instance.transform, r.transform), StringComparer.Ordinal))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                var materials = renderer.sharedMaterials;
                for (int index = 0; index < materials.Length; index++)
                {
                    var mat = materials[index]; if (!mat || !mat.shader) continue;
                    string shader = mat.shader.name;
                    bool body = shader == "BadNorthReusable/Unlit/ColoredCharacter";
                    bool plain = shader == "BadNorthReusable/Unlit/Billboard" || shader == "BadNorthReusable/Unlit/FlatVoxel" || shader == "BadNorthReusable/Priest/SpriteRGBA" || shader == "BadNorthReusable/ColorBlockSprite";
                    if (!body && !plain) { session.warnings.Add(renderer.name + "：此材质不是已支持的普通外观图，未提供换图入口。"); continue; }
                    var sr = renderer as SpriteRenderer;
                    string property = body ? "_PartTex" : shader == "BadNorthReusable/ColorBlockSprite" ? "_BlockRGB" : "_MainTex";
                    var texture = (mat.GetTexture(property) ?? (!body && sr && sr.sprite ? sr.sprite.texture : null)) as Texture2D;
                    if (!body && sr && sr.sprite && property == "_MainTex") texture = sr.sprite.texture;
                    if (!texture) { session.warnings.Add(renderer.name + "：没有可用的二维外观图。"); continue; }
                    var source = new Source { root = instance, renderer = renderer, material = mat, texture = texture, index = index, property = property, path = Path(instance.transform, renderer.transform), body = body, sprite = !body && sr, width = texture.width, height = texture.height, pixels = Read(texture) };
                    source.factor = mat.HasProperty("_Tint") ? mat.GetColor("_Tint") : Color.white;
                    if (shader == "BadNorthReusable/ColorBlockSprite") source.factor = new Color(1, 1, 1, source.factor.a);
                    source.respectAlpha = shader.Contains("Priest") || (mat.HasProperty("_RespectVertexAlpha") && mat.GetFloat("_RespectVertexAlpha") > .5f);
                    string unsupported = null;
                    if (source.sprite)
                    {
                        source.originalSpriteColor = sr.color;
                        if (shader != "BadNorthReusable/ColorBlockSprite") source.factor *= new Color(sr.color.r, sr.color.g, sr.color.b, 1);
                        if (materials.Length != 1) unsupported = "多材质 Sprite 暂不支持单图覆盖。";
                        if (Sprites(instance, source.path, sr.sprite).Select(s => s.texture).Distinct().Count() > 1) unsupported = "此部件在动作中切换多张纹理，不能用一张图安全覆盖。";
                    }
                    else if (!body)
                    {
                        var filter = renderer.GetComponent<MeshFilter>();
                        if (!filter || !filter.sharedMesh) continue;
                        source.mesh = filter.sharedMesh; source.meshColors = source.mesh.colors;
                        if (source.meshColors.Length > 0)
                        {
                            var c = source.meshColors[0];
                            if (source.meshColors.Any(v => v.r != c.r || v.g != c.g || v.b != c.b)) unsupported = "非均匀顶点染色需要专用烘焙，暂不支持。";
                            else if (c.r != 1 || c.g != 1 || c.b != 1)
                            {
                                if (materials.Length != 1) unsupported = "多材质顶点染色暂不支持。";
                                source.factor *= new Color(c.r, c.g, c.b, 1);
                            }
                        }
                        var uv = source.mesh.uv;
                        bool constant = uv.Length == 0 || uv.All(v => (v - uv[0]).sqrMagnitude < 1e-12f);
                        if (constant)
                        {
                            string assetPath = AssetDatabase.GetAssetPath(source.mesh);
                            bool authored = assetPath.StartsWith("Assets/BadNorthReusable/GeneratedHeroes/Curated_", StringComparison.Ordinal);
                            if (!authored || source.width != 1 || source.height != 1) unsupported = "此网格没有可编辑的展开图，暂不支持换纹理。";
                            else
                            {
                                source.projectedUV = Project(source.mesh);
                                Color pixel = source.pixels[0]; source.width = source.height = 256;
                                source.pixels = Enumerable.Repeat(pixel, 256 * 256).ToArray();
                            }
                        }
                        else
                        {
                            var triangles = source.mesh.GetTriangles(Mathf.Min(index, source.mesh.subMeshCount - 1));
                            bool area = false;
                            for (int t = 0; t + 2 < triangles.Length; t += 3)
                            { var a = uv[triangles[t + 1]] - uv[triangles[t]]; var b = uv[triangles[t + 2]] - uv[triangles[t]]; if (Mathf.Abs(a.x * b.y - a.y * b.x) > 1e-10f) { area = true; break; } }
                            if (!area) unsupported = "此部件UV仅用于逐面色板，不能显示细纹理，未提供换图入口。";
                        }
                    }
                    bool split = body && composedHeadMask != null && composedHeadMask.Length == source.pixels.Length && composedHeadMask.Any(v => v);
                    if (body && composedHeadMask != null && composedHeadMask.Length != source.pixels.Length) throw new InvalidOperationException("头部语义遮罩尺寸与当前查色图不一致。");
                    if (split)
                    {
                        AddSlot(session, source, "head", "头套图片（保持当前帽型）", composedHeadMask, unsupported);
                        AddSlot(session, source, "body", "衣甲 / 身体图片", composedHeadMask.Select(v => !v).ToArray(), unsupported);
                    }
                    else
                    {
                        AddSlot(session, source, "image", body ? "身体外观图（含原生头部）" : Label(renderer.name), Enumerable.Repeat(true, source.pixels.Length).ToArray(), unsupported);
                        if (body) session.warnings.Add("独立头套图片只用于已选择的 English 组合帽型；原生头部不使用猜测裁片。");
                    }
                    session.sources.Add(source);
                }
            }
            return session;
        }
        static void AddSlot(Session session, Source source, string suffix, string label, bool[] mask, string warning)
        {
            var indices = Enumerable.Range(0, mask.Length).Where(i => mask[i]).ToArray(); if (indices.Length == 0) return;
            int x0 = indices.Min(i => i % source.width), x1 = indices.Max(i => i % source.width), y0 = indices.Min(i => i / source.width), y1 = indices.Max(i => i / source.width);
            var slot = new Slot { key = source.path + "|" + source.index + "|" + source.property + "|" + suffix, label = label, source = source, rect = new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1), mask = (bool[])mask.Clone(), width = x1 - x0 + 1, height = y1 - y0 + 1, canReplace = warning == null, warning = warning };
            slot.sourceIdentity = Identity(source, slot); source.slots.Add(slot); session.slots.Add(slot);
            if (source.projectedUV != null) slot.warning = "此定制部件使用256×256主平面展开；换图时才复制网格UV，不改变形状。";
            else if (source.mesh && warning == null) slot.warning = "按原图布局绘制，部分表面共用纹理。";
            if (source.pixels.Any(c => c.r < 0 || c.g < 0 || c.b < 0 || c.r > 1 || c.g > 1 || c.b > 1)) slot.warning = (slot.warning ?? "") + " PNG导出会把超出0–1的颜色截断到8位；不选替换时原图不变。";
            if (warning != null) session.warnings.Add(label + "：" + warning);
        }
        public static void Apply(Session session, List<Choice> choices)
        {
            var selected = new Dictionary<string, Choice>(StringComparer.Ordinal);
            foreach (var c in choices ?? new List<Choice>()) if (c != null && !string.IsNullOrEmpty(c.key)) selected[c.key] = c;
            var inputs = new Dictionary<string, Color[]>();
            // Validate every input before changing any renderer.
            foreach (var pair in selected)
            {
                var slot = session.slots.SingleOrDefault(s => s.key == pair.Key);
                if (slot == null) throw new InvalidOperationException("换图部件已不存在，请移除此图片选择后重试：" + pair.Key);
                if (!slot.canReplace) throw new InvalidOperationException(slot.label + "：" + slot.warning);
                if (slot.sourceIdentity != pair.Value.sourceIdentity) throw new InvalidOperationException(slot.label + "：原图布局/轮廓或装备已改变，请重新导出兼容图片。");
                string path = AssetDatabase.GUIDToAssetPath(pair.Value.textureGuid);
                if (!path.StartsWith("Assets/", StringComparison.Ordinal)) throw new InvalidOperationException("请先将替换图片导入项目 Assets，再选择。");
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (!texture || texture.width != slot.width || texture.height != slot.height) throw new InvalidOperationException(slot.label + "：图片必须为 " + slot.width + "×" + slot.height + "，不自动拉伸。");
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Default && importer.textureType != TextureImporterType.Sprite) throw new InvalidOperationException("请使用普通颜色图片，不能使用法线图等特殊导入类型。");
                var pixels = Read(texture);
                if (pixels.Any(c => float.IsNaN(c.r) || float.IsNaN(c.g) || float.IsNaN(c.b) || float.IsInfinity(c.r) || float.IsInfinity(c.g) || float.IsInfinity(c.b))) throw new InvalidOperationException("替换图含无效颜色值。");
                inputs[pair.Key] = pixels;
            }
            session.matchedChoices = inputs.Count; session.savedInputs.Clear();
            foreach (var source in session.sources)
            {
                if (source.applied)
                {
                    var original = source.renderer.sharedMaterials; original[source.index] = source.material; source.renderer.sharedMaterials = original;
                    if (source.sprite) ((SpriteRenderer)source.renderer).color = source.originalSpriteColor;
                    if (source.mesh) source.renderer.GetComponent<MeshFilter>().sharedMesh = source.mesh;
                    source.applied = false;
                }
                source.effectivePixels = null;
                var active = source.slots.Where(s => inputs.ContainsKey(s.key)).ToArray(); if (active.Length == 0) continue;
                var pixels = (Color[])source.pixels.Clone();
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(pixels[i].r * source.factor.r, pixels[i].g * source.factor.g, pixels[i].b * source.factor.b, pixels[i].a);
                foreach (var slot in active)
                {
                    var input = inputs[slot.key]; var saved = new Color[slot.width * slot.height];
                    for (int y = 0; y < slot.height; y++) for (int x = 0; x < slot.width; x++)
                    {
                        int p = (y + slot.rect.y) * source.width + x + slot.rect.x, n = y * slot.width + x;
                        if (!slot.mask[p]) continue;
                        var c = input[n]; c.a = source.pixels[p].a; pixels[p] = c; saved[n] = c;
                    }
                    var privateInput = Texture(saved, slot.width, slot.height, "OverrideInput_" + Safe(slot.key), source.texture);
                    session.owned.Add(privateInput); session.savedInputs[slot.key] = privateInput;
                }
                var output = Texture(pixels, source.width, source.height, "OverrideRGB_" + Safe(source.path), source.texture); session.owned.Add(output);
                var mat = new Material(source.material) { name = source.material.name + "_PrivateImage" };
                if (source.sprite)
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/BadNorthReusable/Runtime/Shaders/ColorBlockSprite.shader");
                    if (!shader) throw new InvalidOperationException("缺少独立图片 Sprite shader。");
                    mat.shader = shader; mat.SetTexture("_BlockRGB", output); mat.SetFloat("_RespectVertexAlpha", source.respectAlpha ? 1 : 0);
                    var sr = (SpriteRenderer)source.renderer; sr.color = new Color(1, 1, 1, sr.color.a);
                }
                else mat.SetTexture(source.property, output);
                if (mat.HasProperty("_Tint")) mat.SetColor("_Tint", new Color(1, 1, 1, source.factor.a));
                if (source.projectedUV != null || (source.meshColors != null && source.meshColors.Any(c => c.r != 1 || c.g != 1 || c.b != 1)))
                {
                    var mesh = UnityEngine.Object.Instantiate(source.mesh); mesh.name = source.mesh.name + "_PrivateImageUV";
                    if (source.projectedUV != null) mesh.uv = source.projectedUV;
                    if (source.meshColors.Length > 0) mesh.colors = source.meshColors.Select(c => new Color(1, 1, 1, c.a)).ToArray();
                    source.renderer.GetComponent<MeshFilter>().sharedMesh = mesh; session.owned.Add(mesh);
                }
                var mats = source.renderer.sharedMaterials; mats[source.index] = mat; source.renderer.sharedMaterials = mats; session.owned.Add(mat);
                source.effectivePixels = pixels; source.applied = true;
            }
        }
        public static List<Choice> SavedChoices(Session session, List<Choice> choices)
        {
            var result = new List<Choice>();
            foreach (var c in choices ?? new List<Choice>())
            {
                if (c == null) continue;
                if (!session.savedInputs.TryGetValue(c.key, out var texture)) throw new InvalidOperationException("换图未应用，不能保存配方。");
                string path = AssetDatabase.GetAssetPath(texture), guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("请先将本作品的独立图片持久化，再保存换图配方。");
                result.Add(new Choice { key = c.key, sourceIdentity = c.sourceIdentity, textureGuid = guid });
            }
            return result;
        }
        public static Texture2D Preview(Slot slot)
        {
            var s = slot.source; var colors = new Color[slot.width * slot.height];
            for (int y = 0; y < slot.height; y++) for (int x = 0; x < slot.width; x++)
            {
                int p = (y + slot.rect.y) * s.width + x + slot.rect.x;
                if (slot.mask[p]) { var c = s.effectivePixels != null ? s.effectivePixels[p] : s.pixels[p]; colors[y * slot.width + x] = s.effectivePixels != null ? c : new Color(c.r * s.factor.r, c.g * s.factor.g, c.b * s.factor.b, c.a); }
            }
            var texture = Texture(colors, slot.width, slot.height, "ImageSlotPreview", s.texture); texture.hideFlags = HideFlags.HideAndDontSave; return texture;
        }
        public static void Export(Slot slot, string path)
        {
            if (slot == null || !slot.canReplace) throw new InvalidOperationException("此部件不能导出为安全可替换图片。");
            if (!string.Equals(System.IO.Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase) || File.Exists(path)) throw new IOException("请选择新的PNG文件名；不覆盖已有图片或共享素材。");
            var preview = Preview(slot);
            try
            {
                var png = new Texture2D(slot.width, slot.height, TextureFormat.RGBA32, false, true); png.SetPixels(preview.GetPixels()); png.Apply();
                try { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))); File.WriteAllBytes(path, png.EncodeToPNG()); }
                finally { UnityEngine.Object.DestroyImmediate(png); }
            }
            finally { UnityEngine.Object.DestroyImmediate(preview); }
        }
        static Texture2D Texture(Color[] pixels, int width, int height, string name, Texture2D source)
        { var t = new Texture2D(width, height, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = source.filterMode, wrapMode = source.wrapMode }; t.SetPixels(pixels); t.Apply(); return t; }
        static Color[] Read(Texture2D texture)
        {
            if (texture.isReadable) return texture.GetPixels();
            string extension = System.IO.Path.GetExtension(AssetDatabase.GetAssetPath(texture)).ToLowerInvariant();
            if (extension != ".png" && extension != ".jpg" && extension != ".jpeg") throw new InvalidOperationException("此纹理不可读且不是可读取的图片，请提供可读Texture2D资源。");
            string assetPath = AssetDatabase.GetAssetPath(texture);
            if (!assetPath.StartsWith("Assets/", StringComparison.Ordinal)) throw new InvalidOperationException("图片必须先导入项目Assets。");
            var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!ImageConversion.LoadImage(copy, File.ReadAllBytes(System.IO.Path.Combine(Application.dataPath, assetPath.Substring(7))), false)) throw new InvalidOperationException("图片无法解码：" + assetPath);
                return copy.GetPixels();
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }
        static Vector2[] Project(Mesh mesh)
        {
            var vertices = mesh.vertices; if (vertices.Length == 0) throw new InvalidOperationException("空网格没有纹理展开。");
            var size = mesh.bounds.size; var axes = new[] { 0, 1, 2 }.OrderByDescending(i => size[i]).ThenBy(i => i).Take(2).ToArray();
            if (size[axes[1]] <= 1e-8f) throw new InvalidOperationException("线段网格无法生成二维纹理展开。");
            var min = mesh.bounds.min;
            return vertices.Select(v => new Vector2((v[axes[0]] - min[axes[0]]) / size[axes[0]], (v[axes[1]] - min[axes[1]]) / size[axes[1]])).ToArray();
        }
        static string Identity(Source source, Slot slot)
        {
            using (var bytes = new MemoryStream()) using (var writer = new BinaryWriter(bytes))
            {
                writer.Write(source.width); writer.Write(source.height); writer.Write(source.property); writer.Write(slot.rect.x); writer.Write(slot.rect.y); writer.Write(slot.width); writer.Write(slot.height);
                for (int i = 0; i < source.pixels.Length; i++) { writer.Write(source.pixels[i].a); writer.Write(slot.mask[i]); }
                if (source.body)
                {
                    foreach (string p in new[] { "_PartOffset", "_PartTexTiling" }) { var v = source.material.GetVector(p); for (int n = 0; n < 4; n++) writer.Write(v[n]); }
                    foreach (var sprite in Sprites(source.root, source.path, (source.renderer as SpriteRenderer)?.sprite))
                    { AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long id); writer.Write(guid ?? ""); writer.Write(id); var rect = sprite.rect; writer.Write(rect.x); writer.Write(rect.y); writer.Write(rect.width); writer.Write(rect.height); writer.Write(sprite.pivot.x); writer.Write(sprite.pivot.y); writer.Write(sprite.pixelsPerUnit); }
                }
                if (source.mesh)
                {
                    foreach (var v in source.mesh.vertices) { writer.Write(v.x); writer.Write(v.y); writer.Write(v.z); }
                    foreach (int n in source.mesh.triangles) writer.Write(n);
                    foreach (var v in source.projectedUV ?? source.mesh.uv) { writer.Write(v.x); writer.Write(v.y); }
                }
                writer.Flush(); using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(bytes.ToArray())).Replace("-", "");
            }
        }
        static List<Sprite> Sprites(GameObject root, string path, Sprite initial)
        {
            var result = new HashSet<Sprite>(); if (initial) result.Add(initial);
            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
            {
                if (!animator.runtimeAnimatorController) continue;
                string prefix = Path(root.transform, animator.transform);
                foreach (var clip in animator.runtimeAnimatorController.animationClips.Distinct()) foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    string target = string.IsNullOrEmpty(prefix) ? binding.path : prefix + "/" + binding.path;
                    if (target == path && binding.type == typeof(SpriteRenderer) && binding.propertyName == "m_Sprite") foreach (var key in AnimationUtility.GetObjectReferenceCurve(clip, binding)) if (key.value is Sprite sprite) result.Add(sprite);
                }
            }
            return result.OrderBy(s => AssetDatabase.GetAssetPath(s), StringComparer.Ordinal).ThenBy(s => s.name, StringComparer.Ordinal).ToList();
        }
        static string Safe(string text) => text.Replace('/', '_').Replace('|', '_');
        static string Path(Transform root, Transform child) => child == root ? "" : Path(root, child.parent) + (child.parent == root ? "" : "/") + child.name;
        static string Label(string name)
        {
            if (name.IndexOf("Shield", StringComparison.OrdinalIgnoreCase) >= 0) return "盾牌图片";
            if (name.IndexOf("Grip", StringComparison.OrdinalIgnoreCase) >= 0) return "手套图片 · " + name;
            if (name.IndexOf("Wood", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Pole", StringComparison.OrdinalIgnoreCase) >= 0) return "武器 / 杖杆图片 · " + name;
            if (name.IndexOf("Stone", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Crystal", StringComparison.OrdinalIgnoreCase) >= 0) return "武器 / 杖头图片 · " + name;
            return "武器 / 部件图片 · " + name;
        }
    }
}
