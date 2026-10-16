using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BadNorthReusable.Editor
{
    // UI only: source-region discovery and replacement belong to ColorBlocks.
    internal sealed class BadNorthPalettePanel
    {
        readonly Dictionary<string,bool> expanded=new Dictionary<string,bool>();
        string selectedKey;
        Texture2D regionPreview;
        internal void ClearPreview(){if(regionPreview)Object.DestroyImmediate(regionPreview);regionPreview=null;}
        internal bool Draw(BadNorthColorBlocks.Session session,List<BadNorthColorBlocks.Choice> choices)
        {
            if(session==null)return false;
            bool changed=false;
            EditorGUILayout.LabelField("身体与装备分区颜色",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("左侧色票是原配色。每个色块独立替换，不叠乘原底色；部分色块需切换对应动作查看。旗帜颜色在上方单独设置。",MessageType.None);
            foreach(string warning in session.warnings)EditorGUILayout.HelpBox(warning,MessageType.Warning);
            var selected=session.slots.FirstOrDefault(s=>s.key==selectedKey);
            if(selected!=null)
            {
                if(!regionPreview)regionPreview=BadNorthColorBlocks.RegionPreview(selected);
                EditorGUILayout.LabelField("定位："+selected.label);
                var regionRect=GUILayoutUtility.GetRect(160,130,GUILayout.ExpandWidth(true));
                if(regionPreview)GUI.DrawTexture(regionRect,regionPreview,ScaleMode.ScaleToFit,true);
                EditorGUILayout.HelpBox("部件原图中的选区定位，其余区域已压暗；这不是人物姿态预览。",MessageType.None);
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("还原原配色")){choices.Clear();changed=true;}
                if(GUILayout.Button("色块全部变白"))
                {
                    choices.Clear();foreach(var slot in session.slots)choices.Add(new BadNorthColorBlocks.Choice{key=slot.key,color=Color.white});changed=true;
                }
            }
            foreach(var group in session.slots.GroupBy(s=>s.kind))
            {
                string kind=group.Key??"";
                if(!expanded.ContainsKey(kind))expanded[kind]=true;
                string label=kind=="身体"||kind.ToLowerInvariant().Contains("body")?"身体":"装备";
                expanded[kind]=EditorGUILayout.Foldout(expanded[kind],label+" · "+group.Count()+" 个色块",true);
                if(!expanded[kind])continue;
                string details=kind+"_details";
                if(!expanded.ContainsKey(details))expanded[details]=false;
                var small=group.Where(s=>s.pixelCount<8).ToList();
                foreach(var slot in group.Where(s=>s.pixelCount>=8))changed|=DrawSlot(slot,choices);
                if(small.Count>0)
                {
                    expanded[details]=EditorGUILayout.Foldout(expanded[details],"小色块 / 细节 · "+small.Count()+" 个",true);
                    if(expanded[details])
                    {
                        EditorGUILayout.HelpBox("按原图覆盖面积归类，可能包含眼睛、细饰和边缘；所有色块仍可单独修改。",MessageType.None);
                        foreach(var slot in small)changed|=DrawSlot(slot,choices);
                    }
                }
            }
            var keys=new HashSet<string>(session.slots.Select(s=>s.key));int inactive=choices.Count(c=>!keys.Contains(c.key));
            if(inactive>0)EditorGUILayout.HelpBox(inactive+" 个已保存颜色属于其他外观，当前未应用；切换回对应外观时恢复。",MessageType.Info);
            if(session.slots.Count==0)EditorGUILayout.HelpBox("当前外观没有识别到可替换色块。",MessageType.Info);
            return changed;
        }
        bool DrawSlot(BadNorthColorBlocks.Slot slot,List<BadNorthColorBlocks.Choice> choices)
        {
                    bool changed=false;
                    var existing=choices.LastOrDefault(c=>c.key==slot.key);Color current=existing==null?slot.originalColor:existing.color;
                    EditorGUILayout.LabelField(slot.label,EditorStyles.miniLabel);
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        var swatch=GUILayoutUtility.GetRect(18,18,GUILayout.Width(18));EditorGUI.DrawRect(swatch,slot.originalColor);
                        EditorGUI.BeginChangeCheck();Color value=EditorGUILayout.ColorField(GUIContent.none,current,true,false,false);
                        if(EditorGUI.EndChangeCheck())
                        {
                            value.a=1;choices.RemoveAll(c=>c.key==slot.key);
                            choices.Add(new BadNorthColorBlocks.Choice{key=slot.key,color=value});changed=true;
                        }
                        if(GUILayout.Button("定位",GUILayout.Width(38))){selectedKey=slot.key;ClearPreview();}
                        if(GUILayout.Button("白",GUILayout.Width(25))){choices.RemoveAll(c=>c.key==slot.key);choices.Add(new BadNorthColorBlocks.Choice{key=slot.key,color=Color.white});changed=true;}
                        using(new EditorGUI.DisabledScope(existing==null))if(GUILayout.Button("原",GUILayout.Width(25))){choices.RemoveAll(c=>c.key==slot.key);changed=true;}
                    }
                    return changed;
        }
    }
}
