using TMPro;
using UnityEngine;

/// <summary>
/// 兵种详情词缀行：未解锁时由 UIGrayGroup 置灰，并单独显示锁图标；展示解锁等级与描述（无词缀名称行）。
/// </summary>
public class SoliderAffixItem : MonoBehaviour
{
    [SerializeField] private UIGrayGroup grayGroup;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private TMP_Text unlockLvTxt;
    [SerializeField] private TMP_Text descTxt;

    /// <param name="unlockAtLevel">unit 表该行等级，达到且品质满足后解锁本词缀（品质由外部算好 <paramref name="unlocked"/>）</param>
    public void SetData(int unlockAtLevel, AffixRef affixRef, bool unlocked, string soliderName)
    {
        string affixDesc = string.Empty;
        if (affixRef != null)
        {
            if (!string.IsNullOrEmpty(affixRef.desc))
            {
                affixDesc = affixRef.desc;
            }
            else if (!string.IsNullOrEmpty(affixRef.name))
            {
                affixDesc = affixRef.name;
            }
        }

        affixDesc = ReplaceRoleName(affixDesc, soliderName);
        if (this.unlockLvTxt != null)
        {
            this.unlockLvTxt.text = string.Format("等级{0}", unlockAtLevel);
        }

        if (this.descTxt != null)
        {
            this.descTxt.text = affixDesc;
        }

        if (this.grayGroup != null)
        {
            this.grayGroup.IsGray = !unlocked;
        }

        if (this.lockIcon != null)
        {
            this.lockIcon.SetActive(!unlocked);
        }
    }

    private static string ReplaceRoleName(string text, string soliderName)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(soliderName))
        {
            return text;
        }

        // 普通兵共用一套词缀 ID；面板按当前兵种替换旧的职业占位名，
        // 使陌刀、射声士等兵种显示自己的名称，而不是“剑士”“弓兵”等旧称。
        string[] roleNames = { "剑士", "枪兵", "弓兵", "刺客", "盾兵", "牧师", "法师", "骑兵", "投石机" };
        for (int i = 0; i < roleNames.Length; i++)
        {
            text = text.Replace(roleNames[i], soliderName);
        }

        return text;
    }
}
