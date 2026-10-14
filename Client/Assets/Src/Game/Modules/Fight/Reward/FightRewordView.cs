using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-28 16:36
/// </summary>
public class FightRewordView : BaseMaskView
{
    //
    private List<FightRewordItemData> rewordList;

    public override void Init()
    {
        base.Init();

        this.panelId = PanelId.FightReword;

        Button btn;

        Transform btnBox = this.transform.Find("Box");
        string[] btnNames = new string[] { "choice1", "choice2", "choice3" };
        // EJobType[] jobs = new EJobType[] { EJobType.Master, EJobType.Hunter, EJobType.Warrior, EJobType.Robber, EJobType.Priest };
        for (int i = 0; i < btnNames.Length; i++)
        {
            int index = i;
            btn = btnBox.Find(btnNames[i]).GetComponentInChildren<Button>();
            btn.onClick.AddListener(() =>
            {
                this.OnChoice(index);
            });
        }
        this.rewordList = new List<FightRewordItemData>();
        this.rewordList.Add(new FightRewordItemData());
        this.rewordList.Add(new FightRewordItemData());
        this.rewordList.Add(new FightRewordItemData());
    }

    public override void Show()
    {
        base.Show();
        this.ShowChoice();
    }
    public override void Hide()
    {
        base.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    private void ShowChoice()
    {
        Transform btnBox = this.transform.Find("Box");
        int length = btnBox.childCount;
        Transform child;
        FightRewordItemData itemData;

        this.InitAttributeData(length);

        Text txt;
        Text desTxt;
        for (int i = 0; i < length; i++)
        {
            itemData = this.rewordList[i];
            child = btnBox.GetChild(i);
            txt = child.Find("txtbg/txt").GetComponent<Text>();
            desTxt = child.Find("txtbg/desTxt").GetComponent<Text>();
            if (itemData.type == EFightRewordType.Skill)
            {
                txt.text = itemData.Ref.chineseName;
                desTxt.text = itemData.Ref.des;
            }
            else
            {
                desTxt.text = "";
                txt.text = PlayerEnum.GetJobName(itemData.roleType) + "属性+" + Mathf.FloorToInt(itemData.multiple * 100) + "%";
            }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitAttributeData(int length)
    {
        FightRewordItemData itemData;
        int[] types = NumberUtils.GetRangeArr(PlayerEnum.JobNum, length);

        for (int i = 0; i < length; i++)
        {
            itemData = this.rewordList[i];
            // itemData.Ref = skills[i];
            // itemData.type = EFightRewordType.Skill;
            itemData.roleType = types[i] + 1;
            itemData.multiple = 0.07f;
            itemData.type = EFightRewordType.Attribute;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    // private void InitSkillData(int length)
    // {
    //     FightRewordItemData itemData;

    //     List<SkillRef> skills = HeroMgr.Instance.GetFightRewordSkills(length);
    //     if (skills.Count == length)
    //     {
    //         for (int i = 0; i < length; i++)
    //         {
    //             itemData = this.rewordList[i];
    //             itemData.Ref = skills[i];
    //             itemData.type = EFightRewordType.Skill;
    //         }
    //     }
    //     else
    //     {
    //         int num = length - skills.Count;
    //         int[] types = NumberUtils.GetRangeArr(PlayerEnum.JobNum, num);
    //         for (int i = 0; i < length; i++)
    //         {
    //             itemData = this.rewordList[i];
    //             if (skills.Count > i)
    //             {
    //                 itemData.Ref = skills[i];
    //                 itemData.type = EFightRewordType.Skill;
    //             }
    //             else
    //             {
    //                 itemData.roleType = types[i - skills.Count] + 1;
    //                 // itemData.multiple = ((int)(NumberUtils.GetRange(1f, 1.3f) * 100)) / 100f;
    //                 itemData.multiple = 0.07f;
    //                 itemData.type = EFightRewordType.Attribute;
    //             }
    //         }
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    private void OnChoice(int index)
    {
        Debug.Log(index);
        FightRewordItemData itemData = this.rewordList[index];
        if (itemData.type == EFightRewordType.Skill)
        {
            // HeroMgr.Instance.OnChangeHeroSkill(HeroMgr.Instance.GetHero(itemData.Ref.roleType).GetData(), itemData.Ref, true);
            this.OnAddSkill(itemData.Ref);
        }
        else
        {
            // HeroMgr.Instance.OnChangeHeroMultiple(itemData.roleType, itemData.multiple);
        }
        // BlackCurtainView.HideView(3f, 0);
        // PanelOpen.Fight();
        // PanelMgr.Instance.HidePanel(PanelId.Main);
        // FightMgr.Instance.OnEnterLevelStep();

        this.OnClose();
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnAddSkill(SkillRef skillRef)
    {
        // Hero hero = HeroMgr.Instance.GetHero(skillRef.roleType);
        // BaseSkillData skillData;
        // skillData = new BaseSkillData();
        // skillData.fromCamp = hero.Camp;
        // skillData.fromTarget = hero;
        // skillData.SetRef(skillRef);
        // SkillMgr.Instance.OnAddSkill(skillData);
    }
}