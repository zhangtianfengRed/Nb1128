using UnityEditor;
using BuildTool.Config;

#if ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BuildTool.Editor
{
#if ODIN_INSPECTOR
    [CustomEditor(typeof(BuildToolConfig))]
    internal sealed class BuildToolConfigOdinEditor : UnityEditor.Editor
    {
        private PropertyTree _tree;

        private void OnEnable()
        {
            _tree = PropertyTree.Create(target);
        }

        private void OnDisable()
        {
            _tree?.Dispose();
            _tree = null;
        }

        public override void OnInspectorGUI()
        {
            // Avoid Unity warning:
            // "The serializedObject should not be used inside OnSceneGUI or OnPreviewGUI"
            // by NOT relying on OdinEditor (which accesses serializedObject internally).
            if (_tree == null)
                _tree = PropertyTree.Create(target);

            _tree.UpdateTree();
            _tree.Draw();
            _tree.ApplyChanges();
        }
    }
#else
    // Fallback (no Odin): Unity default inspector.
    [CustomEditor(typeof(BuildToolConfig))]
    internal sealed class BuildToolConfigOdinEditor : UnityEditor.Editor
    {
    }
#endif
}

