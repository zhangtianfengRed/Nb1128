using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-11-16 10:40
/// </summary>
public class HeroCenter : BaseFightCenter
{
    //
    // private List<BaseHero> roles;
    private Dictionary<int, BaseHero> roleDic;
    private Transform box;
    private BaseHero roleA;
    // private CinemachineVirtualCamera cinemachine;
    // private CinemachineConfiner2D confiner2D;

    public override void Init()
    {
        base.Init();
        this.box = this.transform.Find("Roles");
        // this.roles = new List<BaseHero>();
        this.roleDic = new Dictionary<int, BaseHero>();
        // this.cinemachine = this.transform.parent.Find("Virtual").GetComponent<CinemachineVirtualCamera>();

    }
    public override void Show()
    {
        base.Show();
    }
    public override void Hide()
    {
        base.Hide();
        this.RemoveRoles();
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitList()
    {
        // this.roleA = this.InitRole<Hero>(this.mapData.enemyData.AHero, ERoleCamp.A);
        // int length = 10;
        // BaseHero hero;
        // for (int i = 0; i < length; i++)
        // {
        //     hero = this.InitRole<Hero>(this.mapData.enemyData.BHero, ERoleCamp.A);
        //     this.roleDic[i] = hero;
        // }

        // this.cinemachine.Follow = this.roleA.transform;

    }
    /// <summary>
    /// 
    /// </summary>
    private BaseHero InitRole<T>(HeroData heroData, ERoleCamp camp) where T : BaseHero
    {
        // string url = "Prefab/Fight/Role/Role01";
        string url = heroData.url;
        string poolKey = FightPoolMgr.MakeKey(url, typeof(T).Name);
        Transform parent = this.box != null ? this.box.transform : null;
        GameObject obj = FightPoolMgr.Instance.Spawn(poolKey, url, parent, FightPoolCategory.Role);
        if (obj == null) return null;
        BaseHero role = obj.GetComponent<T>();
        if (role == null) role = obj.AddComponent<T>();
        // role.transform.position = pos;
        // role.transform.localScale = heroData.currRef.scale * Vector3.one;
        role.Camp = camp;
        role.Init(heroData);
        // role.SetSkillItems(this.mapData.fightUIData.skillItems);
        return role;
    }
    /// <summary>
    /// 
    /// </summary>
    private void RemoveRoles()
    {
        foreach (var item in this.roleDic.Values)
        {

            item.Hide();
            if (item != null && item.gameObject != null)
            {
                FightPoolMgr.Instance.Despawn(item.gameObject);
            }
        }
        this.roleDic.Clear();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRemoveHero(BaseHero baseHero)
    {
        this.roleDic.Remove(baseHero.ItemData.id);
        baseHero.Hide();
        if (baseHero != null && baseHero.gameObject != null)
        {
            FightPoolMgr.Instance.Despawn(baseHero.gameObject);
        }
    }
    public override void OnEnterLevelResult(bool flag)
    {
        base.OnEnterLevelResult(flag);
    }
    /// <summary>
    /// 
    /// </summary>
    public override void OnStartNextLevelStep()
    {
        base.OnStartNextLevelStep();
    }
    public override void OnChangeJoyStick(Vector2 vector2)
    {
        base.OnChangeJoyStick(vector2);
        // this.monsterCenter.OnChangeJoyStick(vector2);

        // this.roleA.OnMove(vector2);
        // foreach (var item in this.roleDic.Values)
        // {
        //     item.OnMove(vector2);
        // }

    }

    public override void OnStartAttack()
    {
        base.OnStartAttack();
    }
    public override void OnStopAttack()
    {
        base.OnStopAttack();

    }

    public override void OnLevelStepEnd()
    {
        base.OnLevelStepEnd();
    }
    public override void OnStartFight()
    {
        base.OnStartFight();
        // this.InitList();
    }

    public override void OnEndFight()
    {
        base.OnEndFight();
        StopAllCoroutines();

    }
}