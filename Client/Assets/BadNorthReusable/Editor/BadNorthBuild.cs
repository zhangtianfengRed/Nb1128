using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BadNorthReusable.Editor
{
    public static class BadNorthBuild
    {
        const string Root = "Assets/BadNorthReusable";
        static readonly List<string> Failures = new List<string>();
        static readonly List<string> Notes = new List<string>();
        static readonly Dictionary<string, string[]> ClipPaths = new Dictionary<string, string[]>();
        [Serializable] class Manifest { public CharacterEntry[] characters; }
        [Serializable] class CharacterEntry { public string name; public string[] clips; public string[] controllers; }
        [Serializable] class BindingMap { public BindingMapEntry[] paths; }
        [Serializable] class BindingMapEntry { public string source; public string target; }
        static Manifest sourceManifest;
        [Serializable] class PcCatalog { public PcEntry[] characters; }
        [Serializable] class PcEntry { public string name; public string prefab; public PcAction[] animations; }
        [Serializable] class PcAction { public string name; public string path; public int layer; public string state; }
        static PcCatalog pcCatalog;
        static readonly Dictionary<string, string> ResolvedPaths = new Dictionary<string, string>();
        static bool batchRun;

        [MenuItem("Tools/Bad North/Prepare and Open Preview")]
        public static void PrepareAndOpenPreview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            batchRun = false;
            Build();
        }

        public static void BuildAndValidate()
        {
            batchRun = true;
            Build();
        }

        static void Build()
        {
            Failures.Clear(); Notes.Clear(); ClipPaths.Clear();
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                string manifestPath = Root + "/Editor/AnimationSources.json";
                sourceManifest = File.Exists(manifestPath) ? JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath)) : null;
                pcCatalog = File.Exists(Root + "/PCCharacterCatalog.json") ? JsonUtility.FromJson<PcCatalog>(File.ReadAllText(Root + "/PCCharacterCatalog.json")) : null;
                ResolvedPaths.Clear();
                string bindingMapPath = Root + "/AnimationPathMap.json";
                if (File.Exists(bindingMapPath))
                {
                    var bindingMap = JsonUtility.FromJson<BindingMap>(File.ReadAllText(bindingMapPath));
                    if (bindingMap != null && bindingMap.paths != null)
                        foreach (var item in bindingMap.paths) ResolvedPaths[item.source] = item.target;
                }
                foreach (string texturePath in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }).Select(AssetDatabase.GUIDToAssetPath))
                {
                    if (!Path.GetFileName(texturePath).Contains("ETC2-Main-")) continue;
                    var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
                    if (importer && importer.sRGBTexture) { importer.sRGBTexture = false; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport(); }
                }
                if (!AssetDatabase.LoadAssetAtPath<Material>(Root + "/Shared/PreviewSprite.mat"))
                    AssetDatabase.CreateAsset(new Material(Shader.Find("Sprites/Default")), Root + "/Shared/PreviewSprite.mat");
                var paths = AssetDatabase.FindAssets("t:Prefab", new[] { Root })
                    .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
                var chars = new List<string>();
                foreach (string path in paths)
                {
                    var go = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        // Priest is an authored RGBA rig, not an extracted APK
                        // character. Keep its material, clips and controller intact.
                        if (path == Root + "/Characters/Priest/Prefabs/Priest.prefab")
                        {
                            RegisterAuthoredPriest(go, path);
                            chars.Add(path);
                            continue;
                        }
                        var pcEntry = pcCatalog != null && pcCatalog.characters != null ? pcCatalog.characters.FirstOrDefault(c => Root + "/" + c.prefab == path) : null;
                        if (pcEntry != null)
                        {
                            RegisterPreparedPc(go, path, pcEntry);
                            chars.Add(path);
                            continue;
                        }
                        if (BadNorthHeroCreator.IsAuthoredSourcePath(path))
                        {
                            var authored = go.GetComponent<BadNorthCharacter>();
                            if (!authored || !authored.animator || !authored.animator.runtimeAnimatorController) throw new InvalidOperationException(path + ": authored source is not animated");
                            continue; // Editable source, not a browser entry or generic conversion input.
                        }
                        if (path.StartsWith(Root + "/GeneratedHeroes/", StringComparison.Ordinal) && path.EndsWith("_Animated.prefab", StringComparison.Ordinal))
                        {
                            var generated = go.GetComponent<BadNorthCharacter>();
                            if (!generated || !generated.animator || !generated.animator.runtimeAnimatorController) throw new InvalidOperationException(path + ": generated hero is not animated");
                            ClipPaths[path] = GetControllerClips(generated.animator.runtimeAnimatorController).Select(AssetDatabase.GetAssetPath).ToArray();
                            chars.Add(path);
                            continue;
                        }
                        PrepareMaterials(go, path);
                        var animator = go.GetComponentInChildren<Animator>(true);
                        bool expectedCharacter = go.name.StartsWith("English_", StringComparison.Ordinal) || go.name.StartsWith("Viking_", StringComparison.Ordinal) || go.name.StartsWith("Longship_", StringComparison.Ordinal);
                        if (expectedCharacter && !animator) throw new InvalidOperationException(path + ": expected character/ship has no Animator");
                        if (animator && expectedCharacter)
                        {
                            if (go.name.StartsWith("English_", StringComparison.Ordinal) || go.name.StartsWith("Viking_", StringComparison.Ordinal))
                            {
                                var fabricatedBlood = go.transform.Find("Blood");
                                if (fabricatedBlood) { UnityEngine.Object.DestroyImmediate(fabricatedBlood.gameObject); Notes.Add(go.name + ": removed previously fabricated root Blood node (absent from original prefab)"); }
                            }
                            var sources = GetSourceClips(go.name);
                            var clips = sources.Select(c => AdaptClip(go, path, c)).Where(c => c).OrderBy(c => c.name).ToArray();
                            if (clips.Length == 0) throw new InvalidOperationException(path + ": no supported canonical Shared clips remain (see AnimationSources.json and unsupported action notes)");
                            ClipPaths[path] = clips.Select(AssetDatabase.GetAssetPath).ToArray();
                            PrepareMaterials(go, path);
                            var cp = Path.GetDirectoryName(path).Replace('\\', '/') + "/" + go.name + "_Preview.controller";
                            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
                            // A rerun may already reference this controller. Deleting it invalidates
                            // live/native references and changes its GUID. Rebuild the graph in place.
                            var controller = existing ? existing : AnimatorController.CreateAnimatorControllerAtPath(cp);
                            Dictionary<string, int> actionLayers;
                            Dictionary<string, string> statePaths;
                            string defaultAction = BuildPreviewLayers(controller, GetSourceController(go.name), clips, out actionLayers, out statePaths);
                            animator.runtimeAnimatorController = controller;
                            animator.applyRootMotion = false;
                            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                            var helper = go.GetComponent<BadNorthCharacter>();
                            if (!helper) helper = go.AddComponent<BadNorthCharacter>();
                            helper.animator = animator;
                            helper.actions = clips.Select(c => c.name).ToArray();
                            helper.actionLayers = clips.Select(c => actionLayers[c.name]).ToArray();
                            helper.actionStatePaths = clips.Select(c => statePaths[c.name]).ToArray();
                            helper.defaultLayerWeights = GetSourceController(go.name).layers.Select((l, i) => i == 0 ? 1f : l.defaultWeight).ToArray();
                            helper.defaultAction = defaultAction;
                            helper.playDefaultOnEnable = true;
                            if (clips.Any(c => c.name == "Archer_Shoot_Shoot" || c.name == "Spearman_Attack"))
                            {
                                var attack = go.GetComponent<BadNorthAttackPreview>();
                                if (!attack) attack = go.AddComponent<BadNorthAttackPreview>();
                                attack.arrowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Environment/Arrow/Prefabs/Arrow.prefab");
                                attack.worldAttackDirection = Vector3.right;
                                var draw = clips.FirstOrDefault(c => c.name == "Archer_Shoot_Draw");
                                var release = clips.FirstOrDefault(c => c.name == "Archer_Shoot_Shoot");
                                var spear = clips.FirstOrDefault(c => c.name == "Spearman_Attack");
                                if (draw) attack.drawDuration = draw.length;
                                if (release) attack.releaseDuration = release.length;
                                if (spear) { attack.spearDuration = spear.length; attack.spearHitTime = .3f; }
                                if (release && !attack.arrowPrefab) throw new InvalidOperationException(go.name + ": arrow visual prefab missing");
                                Notes.Add(go.name + ": portable attack preview configured; procedural aiming/projectile motion is a replacement helper, not recovered game combat code");
                            }
                            chars.Add(path);
                            Notes.Add(go.name + ": " + clips.Length + " actions");
                        }
                        var saved = PrefabUtility.SaveAsPrefabAsset(go, path);
                        if (!saved) throw new InvalidOperationException(path + ": Unity did not save the prepared prefab");
                    }
                    finally { PrefabUtility.UnloadPrefabContents(go); }
                }
                AssetDatabase.SaveAssets();
                // SaveAsPrefabAsset updates disk immediately; explicitly import dependencies
                // before reloading instances, including when this runs from an editor menu.
                foreach (string path in chars)
                {
                    string cp = Path.GetDirectoryName(path).Replace('\\', '/') + "/" + Path.GetFileNameWithoutExtension(path) + "_Preview.controller";
                    AssetDatabase.ImportAsset(cp, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Validate(chars);
                if (Failures.Count == 0) CreateDemo(chars);
                string report = string.Join("\n", Notes) + "\nFAILURES:\n" + string.Join("\n", Failures);
                string reportPath = batchRun ? "validation.txt" : Root + "/Validation.txt";
                File.WriteAllText(reportPath, report);
                if (Failures.Count > 0) throw new Exception("Resource validation failures: " + Failures.Count);
                if (batchRun) AssetDatabase.ExportPackage(Root, "BadNorthReusable.unitypackage", ExportPackageOptions.Recurse);
                Debug.Log("BADNORTH_VALIDATION_PASS characters=" + chars.Count);
                if (batchRun) EditorApplication.Exit(0);
                else { EditorSceneManager.OpenScene(Root + "/BadNorthPreview.unity"); EditorApplication.isPlaying = true; }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                File.WriteAllText(batchRun ? "validation.txt" : Root + "/Validation.txt", string.Join("\n", Notes) + "\n" + string.Join("\n", Failures) + "\n" + ex);
                if (batchRun) EditorApplication.Exit(1);
                else EditorUtility.DisplayDialog("Bad North preview", "Preparation encountered validation errors. See Console and Assets/BadNorthReusable/Validation.txt.", "OK");
            }
        }

        static Vector2 PartOffset(string name)
        {
            if (name.StartsWith("English_")) return new Vector2(0, 128);
            if (name.Contains("TankArcher")) return new Vector2(128, 128);
            if (name.Contains("AxeThrower")) return new Vector2(192, 128);
            if (name.Contains("Berserker")) return new Vector2(64, 0);
            if (name.Contains("SwordShield")) return new Vector2(128, 0);
            if (name.Contains("Tank")) return new Vector2(64, 128);
            if (name.Contains("Archer")) return new Vector2(256, 128);
            return new Vector2(192, 0);
        }

        static void RegisterAuthoredPriest(GameObject go, string path)
        {
            var helper = go.GetComponent<BadNorthCharacter>();
            var animator = go.GetComponent<Animator>();
            if (go.name != "Priest" || !helper || !animator || helper.animator != animator || !animator.runtimeAnimatorController)
                throw new InvalidOperationException(path + ": authored Priest rig/helper/controller is missing");
            var clips = GetControllerClips(animator.runtimeAnimatorController);
            string[] required = { "Priest_Idle", "Priest_Run", "Priest_Walk", "Priest_Cast", "Priest_Heal", "Priest_Hit", "Priest_Death" };
            if (required.Any(name => !clips.Any(clip => clip.name == name)))
                throw new InvalidOperationException(path + ": authored Priest action inventory is incomplete");
            foreach (var clip in clips)
                if (!AssetDatabase.GetAssetPath(clip).StartsWith(Root + "/Characters/Priest/Animations/", StringComparison.Ordinal))
                    throw new InvalidOperationException(path + ": authored Priest clip is outside its owned animation folder");
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    if (!material || !material.shader || material.shader.name != "BadNorthReusable/Priest/SpriteRGBA" || material.renderQueue != 3000)
                        throw new InvalidOperationException(path + ": authored Priest requires an ordinary RGBA transparent material");
            ClipPaths[path] = clips.Select(AssetDatabase.GetAssetPath).ToArray();
            Notes.Add(go.name + ": preserved authored RGBA rig and " + clips.Length + " authored actions; canonical APK adaptation skipped");
        }

        static void RegisterPreparedPc(GameObject go, string path, PcEntry entry)
        {
            var helper = go.GetComponent<BadNorthCharacter>();
            if (!helper || !helper.animator || !helper.animator.runtimeAnimatorController) throw new InvalidOperationException(path + ": prepared PC controller missing");
            foreach (var action in entry.animations)
            {
                if (!AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "/" + action.path)) throw new InvalidOperationException(path + ": PC clip missing " + action.name);
                var controller = helper.animator.runtimeAnimatorController as AnimatorController;
                if (!helper.actions.Contains(action.name) || !controller || action.layer >= controller.layers.Length || !controller.layers[action.layer].stateMachine.states.Any(s => s.state.name == action.name)) throw new InvalidOperationException(path + ": PC action registration missing " + action.name);
            }
            ClipPaths[path] = entry.animations.Select(a => Root + "/" + a.path).ToArray();
            Notes.Add(go.name + ": preserved prepared PC hierarchy and " + entry.animations.Length + " complete source actions");
        }

        // Updates only the serialized catalog; does not open a scene or enter Play Mode.
        // Hero creator calls this after saving an animated prefab.
        [MenuItem("Tools/Bad North/Refresh Preview Catalog")]
        public static void RefreshPreviewCatalog()
        {
            string scenePath = Root + "/BadNorthPreview.unity";
            if (!File.Exists(scenePath)) throw new FileNotFoundException(scenePath);
            var paths = new List<string> { Root + "/Characters/Priest/Prefabs/Priest.prefab" };
            if (File.Exists(Root + "/PCCharacterCatalog.json"))
            {
                var catalog = JsonUtility.FromJson<PcCatalog>(File.ReadAllText(Root + "/PCCharacterCatalog.json"));
                paths.AddRange(catalog.characters.Select(c => Root + "/" + c.prefab));
            }
            if (AssetDatabase.IsValidFolder(Root + "/GeneratedHeroes"))
                paths.AddRange(AssetDatabase.FindAssets("t:Prefab", new[] { Root + "/GeneratedHeroes" }).Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => p.EndsWith("_Animated.prefab", StringComparison.Ordinal)).OrderBy(p => p));
            var prefabs = paths.Distinct().Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            var loaded = SceneManager.GetSceneByPath(scenePath);
            if (loaded.IsValid() && loaded.isLoaded)
            {
                var viewers = loaded.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BadNorthPreview>(true)).ToArray();
                if (viewers.Length != 1) throw new InvalidOperationException(scenePath + ": expected one preview viewer");
                Undo.RecordObject(viewers[0], "Refresh Bad North preview catalog");
                viewers[0].prefabs = prefabs;
                EditorUtility.SetDirty(viewers[0]);
                EditorSceneManager.MarkSceneDirty(loaded);
                Debug.Log("Bad North preview catalog updated in the loaded scene. Save the scene to persist alongside your other edits.");
                return;
            }
            string refs = "  prefabs:\n";
            foreach (string path in paths.Distinct())
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab || !prefab.GetComponent<BadNorthCharacter>()) throw new InvalidOperationException(path + ": preview character missing");
                string assetGuid; long localId;
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab, out assetGuid, out localId)) throw new InvalidOperationException(path + ": prefab identity missing");
                refs += "  - {fileID: " + localId + ", guid: " + assetGuid + ", type: 3}\n";
            }
            string original = File.ReadAllText(scenePath);
            string changed = Regex.Replace(original, @"(?m)^  prefabs:\r?\n(?:  - \{fileID:[^\r\n]*\}\r?\n)*", refs);
            if (changed != original) { File.WriteAllText(scenePath, changed); AssetDatabase.ImportAsset(scenePath); }
        }

        static void PrepareMaterials(GameObject go, string path)
        {
            var offset = PartOffset(go.name);
            string dir = Path.GetDirectoryName(path).Replace('\\', '/');
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    if (!mat) continue;
                    if (mat.shader && mat.shader.name.Contains("ColoredCharacter"))
                    {
                        string mp = dir + "/" + go.name + "_Body.mat";
                        var variant = AssetDatabase.LoadAssetAtPath<Material>(mp);
                        if (!variant)
                        {
                            variant = new Material(mat);
                            variant.SetVector("_PartOffset", new Vector4(offset.x, offset.y, 0, 0));
                            AssetDatabase.CreateAsset(variant, mp);
                        }
                        mats[i] = variant;
                    }
                }
                renderer.sharedMaterials = mats;
                var sr = renderer as SpriteRenderer;
                if (sr) sr.color = Color.white;
            }
        }

        static AnimationClip[] GetSourceClips(string character)
        {
            var entry = sourceManifest != null && sourceManifest.characters != null ? sourceManifest.characters.FirstOrDefault(c => c.name == character) : null;
            if (entry == null || entry.clips == null) throw new InvalidOperationException(character + ": missing canonical clip inventory in Editor/AnimationSources.json");
            return entry.clips.Where(p => !Path.GetFileName(p).StartsWith("Longship_Ui_", StringComparison.Ordinal)).Select(p =>
            {
                if (!p.StartsWith("Shared/", StringComparison.Ordinal)) throw new InvalidOperationException(character + ": canonical clip is outside Shared: " + p);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "/" + p);
                if (!clip) throw new InvalidOperationException(character + ": canonical clip cannot be loaded: " + p);
                return clip;
            }).Distinct().ToArray();
        }

        static AnimationClip AdaptClip(GameObject go, string prefabPath, AnimationClip source)
        {
            var floats = AnimationUtility.GetCurveBindings(source);
            var objects = AnimationUtility.GetObjectReferenceCurveBindings(source);
            var unknown = floats.Concat(objects).Where(b => b.path.StartsWith("path_0x", StringComparison.Ordinal) && ResolvePath(go.transform, b.path) == null).Select(b => b.path).Distinct().ToArray();
            if (unknown.Length > 0)
            {
                Notes.Add("UNSUPPORTED " + go.name + "/" + source.name + ": omitted entire action because original hashed paths are unresolved: " + string.Join(", ", unknown) + "; original Shared clip preserved");
                return null;
            }
            string dir = Path.GetDirectoryName(Path.GetDirectoryName(prefabPath)).Replace('\\', '/') + "/Animations";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Path.GetDirectoryName(dir).Replace('\\', '/'), "Animations");
            string assetPath = dir + "/" + source.name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            if (!clip) { clip = UnityEngine.Object.Instantiate(source); AssetDatabase.CreateAsset(clip, assetPath); }
            else EditorUtility.CopySerialized(source, clip);
            clip.name = source.name;
            AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
            // Resolve every binding first, so a remap never overwrites a still-unread curve.
            var mappings = new Dictionary<EditorCurveBinding, EditorCurveBinding?>();
            var occupied = new HashSet<string>();
            foreach (var binding in floats.Concat(objects))
            {
                string resolved = ResolvePath(go.transform, binding.path);
                if (resolved == null)
                {
                    if (IsOptionalBinding(binding.path))
                    {
                        Notes.Add("PARTIAL " + go.name + "/" + source.name + ": excluded absent recipient equipment binding " + binding.path + " [" + binding.propertyName + "]");
                        mappings[binding] = null;
                        continue;
                    }
                    Failures.Add(go.name + "/" + source.name + ": cannot resolve required animation binding " + binding.path + " [" + binding.propertyName + "]");
                    mappings[binding] = binding;
                    continue;
                }
                var mapped = binding; mapped.path = resolved;
                string key = resolved + "|" + binding.type + "|" + binding.propertyName;
                if (!occupied.Add(key))
                {
                    Failures.Add(go.name + "/" + source.name + ": two source bindings map to " + key);
                    mappings[binding] = binding;
                }
                else mappings[binding] = mapped;
                if (resolved != binding.path) Notes.Add(go.name + "/" + source.name + ": mapped " + binding.path + " -> " + resolved);
            }
            foreach (var b in floats) AnimationUtility.SetEditorCurve(clip, b, null);
            foreach (var b in objects) AnimationUtility.SetObjectReferenceCurve(clip, b, null);
            foreach (var b in floats)
                if (mappings[b].HasValue) AnimationUtility.SetEditorCurve(clip, mappings[b].Value, AnimationUtility.GetEditorCurve(source, b));
            foreach (var b in objects)
                if (mappings[b].HasValue) AnimationUtility.SetObjectReferenceCurve(clip, mappings[b].Value, AnimationUtility.GetObjectReferenceCurve(source, b));
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static bool IsOptionalBinding(string path)
        {
            return path == "Blood" || path.StartsWith("Blood/", StringComparison.Ordinal) || path == "BounceAnim" || path.StartsWith("BounceAnim/", StringComparison.Ordinal) || path == "BodyAnim/BodySprite/Weapon" || path.StartsWith("BodyAnim/BodySprite/Weapon/", StringComparison.Ordinal);
        }

        static AnimatorController GetSourceController(string character)
        {
            var entry = sourceManifest.characters.FirstOrDefault(c => c.name == character);
            if (entry == null || entry.controllers == null || entry.controllers.Length == 0)
                throw new InvalidOperationException(character + ": canonical controller inventory is missing");
            var source = AssetDatabase.LoadAssetAtPath<AnimatorController>(Root + "/" + entry.controllers[0]);
            if (!source) throw new InvalidOperationException(character + ": source controller cannot be loaded: " + entry.controllers[0]);
            return source;
        }

        static string BuildPreviewLayers(AnimatorController target, AnimatorController source, AnimationClip[] clips,
            out Dictionary<string, int> actionLayers, out Dictionary<string, string> statePaths)
        {
            actionLayers = new Dictionary<string, int>();
            statePaths = new Dictionary<string, string>();
            var old = target.layers;
            var layers = new List<AnimatorControllerLayer>();
            string defaultAction = null;
            for (int i = 0; i < source.layers.Length; i++)
            {
                var original = source.layers[i];
                var sourceClips = new List<AnimationClip>();
                CollectStateMachineClips(original.stateMachine, sourceClips);
                var names = new HashSet<string>(sourceClips.Select(c => c.name));
                var available = clips.Where(c => names.Contains(c.name)).ToArray();
                var machine = i < old.Length && old[i].stateMachine ? old[i].stateMachine : new AnimatorStateMachine { name = original.name };
                if (!AssetDatabase.Contains(machine)) AssetDatabase.AddObjectToAsset(machine, target);
                var states = new Dictionary<string, AnimatorState>();
                var wanted = new HashSet<string>(available.Select(c => c.name));
                foreach (var child in machine.states.ToArray())
                {
                    if (!child.state) continue;
                    if (!wanted.Contains(child.state.name) || states.ContainsKey(child.state.name)) machine.RemoveState(child.state);
                    else states[child.state.name] = child.state;
                }
                foreach (var child in machine.stateMachines.ToArray()) machine.RemoveStateMachine(child.stateMachine);
                foreach (var transition in machine.anyStateTransitions.ToArray()) machine.RemoveAnyStateTransition(transition);
                foreach (var transition in machine.entryTransitions.ToArray()) machine.RemoveEntryTransition(transition);
                foreach (var clip in available)
                {
                    AnimatorState state;
                    if (!states.TryGetValue(clip.name, out state)) states[clip.name] = state = machine.AddState(clip.name);
                    state.motion = clip;
                    state.writeDefaultValues = true;
                    foreach (var transition in state.transitions.ToArray()) state.RemoveTransition(transition);
                    if (!actionLayers.ContainsKey(clip.name))
                    {
                        actionLayers[clip.name] = i;
                        statePaths[clip.name] = original.name + "." + clip.name;
                    }
                }
                var defaultMotions = new List<AnimationClip>();
                if (original.stateMachine && original.stateMachine.defaultState)
                    CollectMotionClips(original.stateMachine.defaultState.motion, defaultMotions);
                var defaults = available.Where(c => defaultMotions.Any(d => d.name == c.name)).ToArray();
                var chosen = defaults.FirstOrDefault(c => c.name.EndsWith("_Idle", StringComparison.Ordinal) && c.name.Split('_').Length == 2)
                    ?? defaults.FirstOrDefault(c => c.name.EndsWith("_Idle", StringComparison.Ordinal))
                    ?? defaults.FirstOrDefault()
                    ?? available.FirstOrDefault(c => c.name.EndsWith("_Idle", StringComparison.Ordinal) && c.name.Split('_').Length == 2)
                    ?? available.FirstOrDefault(c => c.name.EndsWith("_Idle", StringComparison.Ordinal))
                    ?? available.FirstOrDefault();
                machine.defaultState = chosen ? states[chosen.name] : null;
                if (i == 0 && chosen) defaultAction = chosen.name;
                layers.Add(new AnimatorControllerLayer {
                    name = original.name, stateMachine = machine, avatarMask = original.avatarMask,
                    blendingMode = original.blendingMode, defaultWeight = i == 0 ? 1f : original.defaultWeight,
                    iKPass = original.iKPass, syncedLayerIndex = -1
                });
                Notes.Add(target.name + ": restored layer " + i + " " + original.name + " / " + original.blendingMode +
                    " / weight=" + (i == 0 ? 1f : original.defaultWeight) + " / default=" + (chosen ? chosen.name : "none") +
                    "; " + available.Length + " compatible actions; original blend trees/transitions are simplified for manual preview");
                EditorUtility.SetDirty(machine);
            }
            target.layers = layers.ToArray();
            EditorUtility.SetDirty(target);
            foreach (var clip in clips)
                if (!actionLayers.ContainsKey(clip.name)) throw new InvalidOperationException(target.name + ": clip has no original layer membership: " + clip.name);
            if (string.IsNullOrEmpty(defaultAction)) throw new InvalidOperationException(target.name + ": no supported base-layer default motion");
            return defaultAction;
        }

        static string ResolvePath(Transform root, string original)
        {
            if (string.IsNullOrEmpty(original)) return "";
            string candidate;
            if (ResolvedPaths.TryGetValue(original, out candidate) && root.Find(candidate)) return candidate;
            if (root.Find(original)) return original;
            if (original.StartsWith("path_0x", StringComparison.Ordinal)) return null;
            // Recipient hierarchies differ intentionally. Never guess a different weapon
            // or body transform based solely on a matching leaf name.
            return null;
        }

        static AnimationClip[] GetControllerClips(RuntimeAnimatorController runtime)
        {
            if (!runtime) return new AnimationClip[0];
            var clips = new List<AnimationClip>();
            var controller = runtime as AnimatorController;
            if (controller)
            {
                foreach (var layer in controller.layers)
                    CollectStateMachineClips(layer.stateMachine, clips);
            }
            else
            {
                var overrides = runtime as AnimatorOverrideController;
                if (overrides)
                {
                    var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                    overrides.GetOverrides(pairs);
                    clips.AddRange(pairs.Select(p => p.Value ? p.Value : p.Key));
                }
                else clips.AddRange(runtime.animationClips ?? new AnimationClip[0]);
            }
            return clips.Where(c => c).Distinct().ToArray();
        }

        static void CollectStateMachineClips(AnimatorStateMachine machine, List<AnimationClip> clips)
        {
            if (!machine) return;
            foreach (var state in machine.states)
                if (state.state) CollectMotionClips(state.state.motion, clips);
            foreach (var child in machine.stateMachines) CollectStateMachineClips(child.stateMachine, clips);
        }

        static void CollectMotionClips(Motion motion, List<AnimationClip> clips)
        {
            var clip = motion as AnimationClip;
            if (clip) { clips.Add(clip); return; }
            var tree = motion as BlendTree;
            if (tree) foreach (var child in tree.children) CollectMotionClips(child.motion, clips);
        }

        static void Validate(List<string> paths)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var validationRoot = new GameObject("Bad North validation (inactive)");
            validationRoot.SetActive(false);
            foreach (string path in paths)
            {
                GameObject go = null;
                try
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!asset) { Failures.Add(path + ": prepared prefab cannot be loaded after import"); continue; }
                    go = (GameObject)PrefabUtility.InstantiatePrefab(asset, validationRoot.transform);
                    if (!go) { Failures.Add(path + ": prepared prefab cannot be instantiated"); continue; }
                    if (go.GetComponentsInChildren<Component>(true).Any(c => c == null)) Failures.Add(path + ": missing component");
                    var helper = go.GetComponent<BadNorthCharacter>();
                    if (!helper) { Failures.Add(path + ": missing BadNorthCharacter helper"); continue; }
                    var animator = helper.animator;
                    if (!animator) { Failures.Add(path + ": helper.animator is missing after prefab serialization"); continue; }
                    if (!animator.runtimeAnimatorController) { Failures.Add(path + ": animator controller is missing after prefab serialization/import"); continue; }
                    string[] expected;
                    if (!ClipPaths.TryGetValue(path, out expected) || expected.Length == 0) { Failures.Add(path + ": no prepared clip inventory"); continue; }
                    var actual = new HashSet<string>(GetControllerClips(animator.runtimeAnimatorController).Select(AssetDatabase.GetAssetPath));
                    foreach (var missing in expected.Where(p => !actual.Contains(p)))
                        Failures.Add(path + ": generated controller is missing motion " + missing);
                    foreach (var clipPath in expected)
                    {
                        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                        if (!clip) { Failures.Add(path + ": prepared clip cannot be loaded: " + clipPath); continue; }
                        foreach (var b in AnimationUtility.GetCurveBindings(clip).Concat(AnimationUtility.GetObjectReferenceCurveBindings(clip)))
                        {
                            var node = string.IsNullOrEmpty(b.path) ? go.transform : go.transform.Find(b.path);
                            if (!node) Failures.Add(path + ": missing animation path " + b.path);
                            else if (b.type != null && b.type != typeof(GameObject) && !node.GetComponent(b.type))
                                Failures.Add(path + ": animation target has no " + b.type.Name + " component at " + b.path);
                            if (b.type != typeof(BadNorthPcVisualMotion) && (b.type == typeof(MonoBehaviour) || (b.type != null && typeof(MonoBehaviour).IsAssignableFrom(b.type)))) Failures.Add(path + ": unsupported original script animation " + b.propertyName);
                        }
                        clip.SampleAnimation(go, 0f);
                        clip.SampleAnimation(go, clip.length * .5f);
                        foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                        foreach (var frame in AnimationUtility.GetObjectReferenceCurve(clip, b))
                            if (!frame.value) Failures.Add(path + ": missing sprite frame in " + clip.name);
                    }
                    foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
                        foreach (var mat in renderer.sharedMaterials)
                        {
                            if (!mat || !mat.shader) Failures.Add(path + ": missing material/shader");
                            else if (ShaderUtil.ShaderHasError(mat.shader)) Failures.Add(path + ": shader compile error " + mat.shader.name);
                        }
                    Notes.Add("Sampled " + expected.Length + " clips and sprite references: " + go.name);
                }
                catch (Exception ex) { Failures.Add(path + ": validation exception: " + ex); }
                finally { if (go) UnityEngine.Object.DestroyImmediate(go); }
            }
            UnityEngine.Object.DestroyImmediate(validationRoot);
        }

        static void CreateDemo(List<string> paths)
        {
            paths = paths.OrderBy(p => p.Contains("/Priest/") ? 0 : 1).ThenBy(p => p).ToList();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Preview Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 1, -10);
            camera.orthographic = true;
            camera.orthographicSize = 2.5f;
            camera.backgroundColor = new Color(.15f, .19f, .24f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            var viewer = new GameObject("Bad North Preview").AddComponent<BadNorthPreview>();
            viewer.prefabs = paths.Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Root + "/BadNorthPreview.unity");
            var cam = camera;
            if (!batchRun) return;
            foreach (string path in paths.Where(p => p.Contains("English_") || p.Contains("Viking_") || p.Contains("/Priest/")))
            {
                var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    var helper = go.GetComponent<BadNorthCharacter>();
                var clip = GetControllerClips(helper.animator.runtimeAnimatorController).FirstOrDefault(c => c.name.EndsWith("_Idle"));
                if (clip) clip.SampleAnimation(go, 0f);
                var renderers = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    cam.transform.position = bounds.center + new Vector3(0, 1.8f, -6f);
                    cam.transform.LookAt(bounds.center);
                    cam.orthographicSize = Mathf.Max(.35f, bounds.size.y * .7f);
                    var rt = new RenderTexture(320, 320, 24);
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    var image = new Texture2D(320, 320, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, 320, 320), 0, 0);
                    image.Apply();
                    Directory.CreateDirectory("PreviewImages");
                    File.WriteAllBytes("PreviewImages/" + go.name.Replace("(Clone)", "") + ".png", image.EncodeToPNG());
                    cam.targetTexture = null; RenderTexture.active = null;
                    UnityEngine.Object.DestroyImmediate(image); UnityEngine.Object.DestroyImmediate(rt);
                }
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
