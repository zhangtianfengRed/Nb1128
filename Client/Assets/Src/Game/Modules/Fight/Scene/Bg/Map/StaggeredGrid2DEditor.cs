#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(StaggeredGrid2D))]
public class StaggeredGrid2DEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        StaggeredGrid2D grid = (StaggeredGrid2D)target;
        
        GUILayout.Space(10);
        if (GUILayout.Button("生成网格"))
        {
            grid.GenerateGrid();
        }
        
        if (GUILayout.Button("清理网格"))
        {
            grid.ClearGrid();
        }
        
        GUILayout.Space(10);
        EditorGUILayout.HelpBox("2D错位网格系统\n- 使用XY轴控制\n- 奇数行向右偏移半格\n- 每个格子记录6个邻居", MessageType.Info);
    }
}
#endif