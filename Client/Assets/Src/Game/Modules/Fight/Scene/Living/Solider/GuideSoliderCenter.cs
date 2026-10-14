using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-12-06 23:49
/// </summary>
public class GuideSoliderCenter : SoliderCenter
{
    private const int TutorialStarterSoliderType = 1001;
    private const int TutorialStarterSoliderQuality = 1;
    private const int TutorialStarterSoliderLevel = 1;

    //
    private bool isFirstFight;

    public override void Init()
    {
        base.Init();

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    private void OnChangeCards()
    {
        List<FightBgItemData> itemDatas = this.mapData.fightBgData.itemDatasA;
        List<FightBgItemData> oldBgs = new List<FightBgItemData>();
        List<FightBgItemData> newBgs = new List<FightBgItemData>();
        List<Vector2Int> poss = new List<Vector2Int>();
        poss.AddRange(GuideEnum.CardPoss);

        // poss.Add(new Vector2Int(4, 1));
        // poss.Add(new Vector2Int(4, 2));
        // poss.Add(new Vector2Int(4, 3));
        foreach (var item in itemDatas)
        {
            if (item.HasCard())
            {
                item.SetCardRef(TouchBallMgr.Instance.GetBuildingRef(3003));
                oldBgs.Add(item);
            }
        }

        int roleLen = oldBgs.Count;
        FightBgItemData newBg;
        FightBgItemData oldBg;

        for (int i = 0; i < roleLen; i++)
        {
            oldBg = oldBgs[i];
            foreach (var pos in poss)
            {
                if (oldBg.IsMy(pos))
                {
                    poss.Remove(pos);
                    oldBgs.Remove(oldBg);
                    i--;
                    roleLen--;
                    break;
                }
            }
        }
        foreach (var item in itemDatas)
        {
            foreach (var pos in poss)
            {
                if (item.IsMy(pos))
                {
                    newBgs.Add(item);
                    break;
                }
            }
        }
        // 使用两个列表的最小长度，避免索引越界
        int minLen = Math.Min(oldBgs.Count, newBgs.Count);
        for (int i = 0; i < minLen; i++)
        {
            oldBg = oldBgs[i];
            newBg = newBgs[i];
            newBg.SetCardRef(oldBg.cardRef);
            oldBg.SetCardRef(null);
            // newBg.CopyAndReset(oldBg);
        }
    }

    private void OnChangeRolePoss()
    {
        List<FightBgItemData> itemDatas = this.mapData.fightBgData.itemDatasA;

        // Guide10003 uses the upper source position; Guide10004 uses the lower source position.
        Vector2Int requiredRolePos = GuideMgr.Instance.IsGuideById(EGuideId.ID_10003)
            ? GuideEnum.RolePoss[GuideEnum.RolePoss.Length - 1]
            : GuideEnum.RolePoss[0];

        FightBgItemData targetBg = itemDatas.Find(item => item.IsMy(requiredRolePos));
        if (targetBg == null || targetBg.IsEmpty()) return;

        // In this project IsEmpty() is true when roleDatas has entries.
        FightBgItemData sourceBg = itemDatas.Find(item => item.IsEmpty() && !item.IsMy(requiredRolePos));
        if (sourceBg == null) return;

        targetBg.CopyAndReset(sourceBg);
    }

    public override void OnStartArrange()
    {
        base.OnStartArrange();

        // this.OnAddPets(ERoleCamp.A, this.mapData.enemyData.choiceNumsRef.petNum);
        // this.OnResetRoles(this.mapData.enemyData.soliderDatasA);
        // this.OnAddCards(ERoleCamp.A);
        if (isFirstFight)
        {
            this.isFirstFight = false;
            this.EnsureTutorialPlayerSoldiers();
            this.OnChangeCards();
            this.OnChangeRolePoss();


        }

    }

    /// <summary>
    /// The tutorial's configured initial player-unit count is zero.  The normal
    /// arrange path therefore creates no A-camp SoliderData, while the guide
    /// prompt still asks the player to drag a soldier.  Seed one complete
    /// swordsman squad (the same three-unit visual used by the enemy tutorial
    /// squad) before the guide repositions the player cells.
    /// </summary>
    private void EnsureTutorialPlayerSoldiers()
    {
        if (this.mapData == null || this.mapData.enemyData == null) return;
        if (this.mapData.enemyData.soliderDatasA != null && this.mapData.enemyData.soliderDatasA.Count > 0) return;

        try
        {
            SoliderRef starter = SoliderMgr.Instance.GetSoliderRefByTypeQualityLv(
                TutorialStarterSoliderType,
                TutorialStarterSoliderQuality,
                TutorialStarterSoliderLevel);
            if (starter == null) return;

            this.AddPetsByRefs(ERoleCamp.A, new List<SoliderRef> { starter });
            this.OnResetRoles(this.mapData.enemyData.soliderDatasA);
            Debug.Log("[GuideSoliderCenter] Added tutorial player swordsmen.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[GuideSoliderCenter] Failed to add tutorial player soldiers: {e.Message}");
        }
    }
    public override void OnStartFight()
    {
        base.OnStartFight();
        this.isFirstFight = GuideMgr.Instance.IsFirstFight();
        // this.InitWayPointss();
        // this.OnStartBrush();
        // this.mapData.campA.Show();

    }

    public override void OnEndFight()
    {
        base.OnEndFight();
        // StopAllCoroutines();

    }

}
