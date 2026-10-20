using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KingsLeague.Editor {
    public sealed class KingsLeagueBrowserWindow : EditorWindow {
        KingsLeagueCharacterAsset[] catalog = new KingsLeagueCharacterAsset[0];
        KingsLeagueCharacterAsset selected;
        PreviewRenderUtility preview;
        GameObject previewObject;
        KingsLeagueCharacter character;
        string search = "", category = "All", error;
        string[] animations = new string[0], skins = new string[0];
        int animationIndex, skinIndex;
        bool paused, loop = true, mirror;
        float speed = 1, zoom = 1;
        Vector2 scroll;
        Bounds framing;
        double lastTime;

        [MenuItem("Tools/Kings League/角色动画浏览器")]
        public static void Open() { GetWindow<KingsLeagueBrowserWindow>("Kings League 角色库"); }
        void OnEnable() {
            minSize = new Vector2(860, 540);
            LoadCatalog();
            lastTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += UpdatePreview;
        }
        void OnDisable() { EditorApplication.update -= UpdatePreview; ClearPreview(); }
        void LoadCatalog() {
            catalog = AssetDatabase.FindAssets("t:KingsLeagueCharacterAsset", new[] { "Assets/KingsLeague/Library" })
                .Select(g => AssetDatabase.LoadAssetAtPath<KingsLeagueCharacterAsset>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a).OrderBy(a => a.characterId, StringComparer.Ordinal).ToArray();
        }
        void ClearPreview() {
            if (previewObject) DestroyImmediate(previewObject);
            previewObject = null; character = null;
            if (preview != null) preview.Cleanup();
            preview = null;
        }
        void Select(KingsLeagueCharacterAsset asset) {
            ClearPreview(); selected = asset; error = null;
            animationIndex = skinIndex = 0; zoom = 1;
            animations = skins = new string[0];
            try {
                var data = asset.GetSkeletonData();
                animations = data.Animations.Select(a => a.Name).ToArray();
                skins = data.Skins.Select(s => s.Name).ToArray();
                preview = new PreviewRenderUtility();
                preview.camera.orthographic = true;
                preview.camera.clearFlags = CameraClearFlags.Color;
                preview.camera.backgroundColor = new Color(.12f, .14f, .18f);
                preview.camera.nearClipPlane = .01f; preview.camera.farClipPlane = 100;
                previewObject = new GameObject("Kings League preview") { hideFlags = HideFlags.HideAndDontSave };
                character = previewObject.AddComponent<KingsLeagueCharacter>();
                character.definition = asset; character.playOnEnable = false; character.useUnscaledTime = true;
                character.Initialize();
                int idle = Array.FindIndex(animations, a => a == "idle" || a.EndsWith("_idle", StringComparison.OrdinalIgnoreCase));
                animationIndex = idle >= 0 ? idle : 0;
                if (animations.Length > 0) character.Play(animations[animationIndex], loop);
                character.TimeScale = speed;
                previewObject.transform.localScale = new Vector3(mirror ? -1 : 1, 1, 1);
                framing = previewObject.GetComponent<MeshFilter>().sharedMesh.bounds;
                FitAnimation();
                preview.AddSingleGO(previewObject);
            } catch (Exception ex) { error = ex.ToString(); ClearPreview(); }
            lastTime = EditorApplication.timeSinceStartup; Repaint();
        }
        void FitAnimation() {
            if (!character) return;
            var mesh = previewObject.GetComponent<MeshFilter>().sharedMesh;
            framing = mesh.bounds;
            if (animations.Length > 0) {
                string name = animations[animationIndex];
                var animation = character.Skeleton.Data.FindAnimation(name);
                float oldSpeed = character.TimeScale;
                character.TimeScale = 1;
                character.ResetPose();
                character.Play(name, false);
                framing = mesh.bounds;
                for (int i = 0; i < 24; i++) {
                    character.Tick(animation.Duration / 24f);
                    framing.Encapsulate(mesh.bounds);
                }
                character.TimeScale = oldSpeed;
                character.ResetPose();
                character.Play(name, loop);
            }
            zoom = 1;
        }
        void UpdatePreview() {
            double now = EditorApplication.timeSinceStartup;
            float delta = Mathf.Min(.1f, (float)(now - lastTime)); lastTime = now;
            if (character && !paused) {
                try { character.Tick(delta); }
                catch (Exception ex) { error = ex.ToString(); paused = true; }
                Repaint();
            }
        }
        void OnGUI() {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar)) {
                GUILayout.Label("Kings League  ·  " + catalog.Length + " 组", GUILayout.Width(190));
                search = GUILayout.TextField(search, EditorStyles.toolbarSearchField);
                if (GUILayout.Button("重新读取目录", EditorStyles.toolbarButton, GUILayout.Width(100))) LoadCatalog();
            }
            using (new EditorGUILayout.HorizontalScope()) {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(235))) {
                    var categories = new[] { "All" }.Concat(catalog.Select(a => a.category).Distinct().OrderBy(s => s)).ToArray();
                    int cat = Mathf.Max(0, Array.IndexOf(categories, category));
                    cat = EditorGUILayout.Popup("分类", cat, categories); category = categories[cat];
                    scroll = EditorGUILayout.BeginScrollView(scroll);
                    foreach (var item in catalog) {
                        if (category != "All" && item.category != category) continue;
                        if (!string.IsNullOrEmpty(search) && (item.characterId + " " + item.displayName).IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                        var label = (item == selected ? "▶ " : "") + item.displayName + "\n" + item.characterId;
                        if (GUILayout.Button(label, GUILayout.Height(42))) Select(item);
                    }
                    EditorGUILayout.EndScrollView();
                }
                using (new EditorGUILayout.VerticalScope()) {
                    if (!selected) {
                        EditorGUILayout.HelpBox("选择左侧角色，可直接预览其原始 Spine 3.6 动作与皮肤。无需进入 Play Mode。", MessageType.Info);
                        return;
                    }
                    EditorGUILayout.LabelField(selected.displayName + "  /  " + selected.characterId, EditorStyles.boldLabel);
                    EditorGUILayout.LabelField(selected.category + " · Spine 3.6 · " + animations.Length + " 个动作 · " + skins.Length + " 个皮肤");
                    if (!string.IsNullOrEmpty(error)) {
                        EditorGUILayout.HelpBox(error, MessageType.Error);
                        if (GUILayout.Button("重试加载")) Select(selected);
                        return;
                    }
                    using (new EditorGUILayout.HorizontalScope()) {
                        if (animations.Length > 0) {
                            int next = EditorGUILayout.Popup("动作", animationIndex, animations);
                            if (next != animationIndex) { animationIndex = next; character.Play(animations[next], loop); FitAnimation(); }
                        }
                        if (skins.Length > 0) {
                            int next = EditorGUILayout.Popup("皮肤", skinIndex, skins);
                            if (next != skinIndex) { skinIndex = next; character.SetSkin(skins[next]); FitAnimation(); }
                        }
                    }
                    using (new EditorGUILayout.HorizontalScope()) {
                        paused = GUILayout.Toggle(paused, "暂停", "Button", GUILayout.Width(56));
                        bool newLoop = GUILayout.Toggle(loop, "循环", "Button", GUILayout.Width(56));
                        if (newLoop != loop) { loop = newLoop; if (animations.Length > 0) character.Play(animations[animationIndex], loop); }
                        bool newMirror = GUILayout.Toggle(mirror, "镜像", "Button", GUILayout.Width(56));
                        if (newMirror != mirror) { mirror = newMirror; previewObject.transform.localScale = new Vector3(mirror ? -1 : 1, 1, 1); }
                        if (GUILayout.Button("重置", GUILayout.Width(56))) { paused = false; zoom = speed = 1; if (animations.Length > 0) character.Play(animations[animationIndex], loop); }
                        if (GUILayout.Button("定位资源", GUILayout.Width(80))) EditorGUIUtility.PingObject(selected);
                        if (GUILayout.Button("适应视图", GUILayout.Width(80))) FitAnimation();
                    }
                    speed = EditorGUILayout.Slider("播放速度", speed, 0, 3); character.TimeScale = speed;
                    zoom = EditorGUILayout.Slider("缩放", zoom, .25f, 3);
                    var rect = GUILayoutUtility.GetRect(200, 200, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                    if (Event.current.type == EventType.Repaint && preview != null) {
                        preview.BeginPreview(rect, GUIStyle.none);
                        var center = framing.center;
                        preview.camera.transform.position = new Vector3(mirror ? -center.x : center.x, center.y, -10);
                        preview.camera.transform.rotation = Quaternion.identity;
                        float aspect = Mathf.Max(.1f, rect.width / Mathf.Max(1, rect.height));
                        preview.camera.orthographicSize = Mathf.Max(.1f, Mathf.Max(framing.extents.y, framing.extents.x / aspect) * 1.25f / zoom);
                        preview.camera.Render();
                        GUI.DrawTexture(rect, preview.EndPreview(), ScaleMode.StretchToFill, false);
                    }
                    EditorGUILayout.HelpBox("动作与皮肤名称直接来自骨骼数据；这里预览的是新角色库，不会修改场景。", MessageType.None);
                }
            }
        }
    }
}
