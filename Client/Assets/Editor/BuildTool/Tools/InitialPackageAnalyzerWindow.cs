using System.IO;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Tools
{
    public class InitialPackageAnalyzerWindow : OdinEditorWindow
    {
        [MenuItem("Tools/BuildTool/首包依赖分析（查看器）")]
        public static void Open()
        {
            var w = GetWindow<InitialPackageAnalyzerWindow>();
            w.titleContent = new GUIContent("Initial Package Analyzer");
            w.minSize = new Vector2(980, 640);
            w.Show();
            w.TryLoadLatest();
        }

        [Title("Actions")]
        [PropertyOrder(-100)]
        [Button(ButtonSizes.Large)]
        public void RunAnalysis()
        {
            report = InitialPackageDependencyAnalyzer.RunAndSave(maxAssetRows: maxAssetRows, revealInProject: false);
        }

        [PropertyOrder(-99)]
        [Button(ButtonSizes.Medium)]
        public void LoadLatestReport()
        {
            TryLoadLatest();
        }

        [PropertyOrder(-98)]
        [Button(ButtonSizes.Medium)]
        public void RevealReportsFolder()
        {
            var p = Path.GetFullPath("Assets/Editor/BuildTool/Reports");
            EditorUtility.RevealInFinder(p);
        }

        [PropertyOrder(-97)]
        [Button(ButtonSizes.Medium)]
        public void PingCurrentReportAsset()
        {
            if (report == null) return;
            EditorGUIUtility.PingObject(report);
            Selection.activeObject = report;
        }

        [Title("Settings")]
        [PropertyOrder(-50)]
        [MinValue(100)]
        [MaxValue(20000)]
        public int maxAssetRows = 5000;

        [Title("Current Report")]
        [InlineEditor(InlineEditorModes.FullEditor)]
        public InitialPackageReportAsset report;

        private void TryLoadLatest()
        {
            report = InitialPackageDependencyAnalyzer.FindLatestReportAsset();
        }
    }
}

