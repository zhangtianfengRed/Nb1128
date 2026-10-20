using System;
using System.IO;
using System.Linq;
using UnityEngine;
using KingsLeague.Spine36;

namespace KingsLeague {
    [CreateAssetMenu(menuName = "Kings League/Character")]
    public sealed class KingsLeagueCharacterAsset : ScriptableObject {
        public string characterId;
        public string displayName;
        public string category;
        public TextAsset skeletonBinary;
        public TextAsset[] atlasFiles;
        public Texture2D[] textures;
        public Material material;
        public float scale = .01f;
        [NonSerialized] SkeletonData cachedData;
        void OnValidate() { cachedData = null; }
        public string[] AnimationNames { get { return GetSkeletonData().Animations.Select(a => a.Name).ToArray(); } }
        public string[] SkinNames { get { return GetSkeletonData().Skins.Select(s => s.Name).ToArray(); } }

        public SkeletonData GetSkeletonData() {
            if (cachedData != null) return cachedData;
            if (!skeletonBinary || atlasFiles == null || atlasFiles.Length == 0)
                throw new InvalidOperationException(name + ": skeleton binary or atlas is missing.");
            var loader = new UnityTextureLoader(textures);
            var atlases = atlasFiles.Select(a => new Atlas(new StringReader(a.text), "", loader)).ToArray();
            var binary = new SkeletonBinary(new AtlasAttachmentLoader(atlases)) { Scale = scale };
            using (var stream = new MemoryStream(skeletonBinary.bytes, false)) {
                string version = SkeletonBinary.GetVersionString(stream);
                if (!version.StartsWith("3.6", StringComparison.Ordinal))
                    throw new InvalidOperationException(name + ": expected Spine 3.6, got " + version);
                stream.Position = 0;
                cachedData = binary.ReadSkeletonData(stream);
            }
            if (cachedData.Version == null || !cachedData.Version.StartsWith("3.6"))
                throw new InvalidOperationException(name + ": expected Spine 3.6, got " + cachedData.Version);
            return cachedData;
        }

        sealed class UnityTextureLoader : TextureLoader {
            readonly Texture2D[] textures;
            public UnityTextureLoader(Texture2D[] textures) { this.textures = textures ?? new Texture2D[0]; }
            public void Load(AtlasPage page, string path) {
                string stem = Path.GetFileNameWithoutExtension(path);
                var texture = textures.FirstOrDefault(t => t && string.Equals(t.name, stem, StringComparison.OrdinalIgnoreCase));
                if (!texture) throw new FileNotFoundException("Atlas texture is missing: " + path);
                page.rendererObject = texture;
                page.width = texture.width;
                page.height = texture.height;
            }
            public void Unload(object texture) { }
        }
    }
}
