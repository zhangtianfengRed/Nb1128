using System;
using System.Collections.Generic;
using BuildTool.Addressables;
using BuildTool.Core;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace BuildTool.Steps
{
    /// <summary>
    /// 性能相关预处理：
    /// - 临时断开静态 TMP_FontAsset 对 ttf/otf(Font) 的引用（sourceFontFile = null），避免源字体被打入包体。
    ///   构建结束会自动还原引用（通过 PipelineRunner 的 Finalizers）。
    /// </summary>
    internal sealed class PerformancePreprocessStep : IBuildStep
    {
        public string Name => "PerfPreprocess";

        public bool IsEnabled(BuildContext context) => StepUtility.IsEnabled(context, Name);

        public StepResult Execute(BuildContext context)
        {
            var start = DateTime.UtcNow;
            try
            {
                if (context?.Config == null)
                    return StepResult.Success(Name, DateTime.UtcNow - start, "No config.");

                // 1) Strip TMP ttf references (optional)
                if (context.Config.stripTtfReferenceFromStaticTmpFonts)
                {
                    var fonts = context.Config.staticTmpFontsToStripTtf ?? Array.Empty<TMP_FontAsset>();
                    if (fonts.Length > 0)
                    {
                        // Record & restore
                        var before = new Dictionary<string, UnityEngine.Object>(StringComparer.OrdinalIgnoreCase);

                        int changed = 0;
                        int skipped = 0;
                        for (int i = 0; i < fonts.Length; i++)
                        {
                            var fa = fonts[i];
                            if (fa == null)
                            {
                                skipped++;
                                continue;
                            }

                            string faPath = AssetDatabase.GetAssetPath(fa) ?? fa.name ?? $"<FontAsset#{i}>";
                            if (before.ContainsKey(faPath))
                            {
                                skipped++;
                                continue;
                            }

                            var src = GetSourceFontFile(fa);
                            before[faPath] = src;

                            if (src == null)
                            {
                                skipped++;
                                continue;
                            }

                            if (TrySetSourceFontFile(fa, null))
                            {
                                changed++;
                                EditorUtility.SetDirty(fa);
                            }
                            else
                            {
                                // 如果无法修改，就保持不动；仍然记录 before 以便输出诊断
                                skipped++;
                            }
                        }

                        if (changed > 0)
                        {
                            AssetDatabase.SaveAssets();
                            AssetDatabase.Refresh();
                        }

                        context.Meta["perf.stripTtf.enabled"] = "true";
                        context.Meta["perf.stripTtf.fonts.total"] = fonts.Length.ToString();
                        context.Meta["perf.stripTtf.fonts.changed"] = changed.ToString();
                        context.Meta["perf.stripTtf.fonts.skipped"] = skipped.ToString();

                        // Finalizer: restore no matter success/failure afterwards.
                        context.Finalizers.Add(ctx =>
                        {
                            try
                            {
                                int restored = 0;
                                foreach (var kv in before)
                                {
                                    var path = kv.Key;
                                    var original = kv.Value as Font;

                                    // We stored by asset path for readability; we need to re-load font asset by the original TMP_FontAsset reference.
                                    // Best-effort: load TMP_FontAsset again by path if possible.
                                    TMP_FontAsset fa = null;
                                    if (!string.IsNullOrEmpty(path) && path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                                        fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);

                                    // If path lookup failed (e.g., name-only), skip.
                                    if (fa == null) continue;

                                    if (TrySetSourceFontFile(fa, original))
                                    {
                                        EditorUtility.SetDirty(fa);
                                        restored++;
                                    }
                                }

                                if (restored > 0)
                                {
                                    AssetDatabase.SaveAssets();
                                    AssetDatabase.Refresh();
                                }

                                if (ctx != null)
                                    ctx.Meta["perf.stripTtf.restored"] = restored.ToString();
                            }
                            catch (Exception ex)
                            {
                                if (ctx != null)
                                    ctx.Meta["perf.stripTtf.restoreError"] = ex.Message;
                            }
                        });
                    }
                }

                // 2) Strip platform UI nodes (optional, Addressables + Build Scenes + Resources Prefabs)
                if (context.Config.stripPlatformUiNodes)
                {
                    var settings = AddressableAssetSettingsDefaultObject.Settings;
                    if (settings != null)
                    {
                        var platform = ResolveUiPlatform(context.TargetPlatform);
                        TemporaryPlatformUiStripOverride.Apply(context, settings, platform);
                    }
                    else
                    {
                        context.Meta["uiStrip.skipReason"] = "Addressables settings not found.";
                    }
                }

                return StepResult.Success(Name, DateTime.UtcNow - start, "OK (auto-restore scheduled where needed).");
            }
            catch (Exception ex)
            {
                return StepResult.Fail(Name, BuildErrorCode.UnhandledException, DateTime.UtcNow - start, ex.Message);
            }
        }

        private static TemporaryPlatformUiStripOverride.UiPlatform ResolveUiPlatform(string targetPlatform)
        {
            if (string.Equals(targetPlatform, "Douyin", StringComparison.OrdinalIgnoreCase))
                return TemporaryPlatformUiStripOverride.UiPlatform.Douyin;
            if (string.Equals(targetPlatform, "WeChat", StringComparison.OrdinalIgnoreCase))
                return TemporaryPlatformUiStripOverride.UiPlatform.Wechat;
            return TemporaryPlatformUiStripOverride.UiPlatform.Other;
        }

        private static Font GetSourceFontFile(TMP_FontAsset fa)
        {
            if (fa == null) return null;

            // TMP 不同版本字段名可能不同，优先使用公开属性/字段。
            try
            {
                // TMP_FontAsset.sourceFontFile
                var p = typeof(TMP_FontAsset).GetProperty("sourceFontFile");
                if (p != null && p.PropertyType == typeof(Font))
                    return p.GetValue(fa) as Font;
            }
            catch { /* ignore */ }

            // Serialized fallback
            try
            {
                var so = new SerializedObject(fa);
                var sp = so.FindProperty("m_SourceFontFile");
                if (sp != null)
                    return sp.objectReferenceValue as Font;
            }
            catch { /* ignore */ }

            return null;
        }

        private static bool TrySetSourceFontFile(TMP_FontAsset fa, Font value)
        {
            if (fa == null) return false;

            // Try public property first.
            try
            {
                var p = typeof(TMP_FontAsset).GetProperty("sourceFontFile");
                if (p != null && p.CanWrite && p.PropertyType == typeof(Font))
                {
                    p.SetValue(fa, value);
                    return true;
                }
            }
            catch { /* ignore */ }

            // Serialized fallback for internal/private backing field.
            try
            {
                var so = new SerializedObject(fa);
                var sp = so.FindProperty("m_SourceFontFile");
                if (sp == null) return false;
                sp.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
