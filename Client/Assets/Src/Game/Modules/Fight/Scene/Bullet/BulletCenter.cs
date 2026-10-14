using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 子弹中心
/// 长工
/// 2022-10-03 16:29
/// </summary>
public class BulletCenter : BaseFightCenter
{
    private GameObject bulletObj;
    private List<BaseBullet> bulletList;

    public override void Init()
    {
        base.Init();
        // this.bulletObj = new GameObject();
        // this.bulletObj.transform.SetParent(this.transform);
        // this.bulletObj.name = "bullets";
        this.bulletObj = this.transform.Find("Bullets").gameObject;

        this.bulletList = new List<BaseBullet>();
    }
    public override void Show()
    {
        base.Show();

        BulletMgr.Instance.AddBullet += this.OnAddBullet;
        BulletMgr.Instance.RemoveBullet += this.OnRemoveBullet;
    }
    public override void Hide()
    {
        base.Hide();

        BulletMgr.Instance.AddBullet -= this.OnAddBullet;
        BulletMgr.Instance.RemoveBullet -= this.OnRemoveBullet;

        this.ClearAll();
        // FunctionUtils.DestroyChild(this.bulletObj);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddBullet(BulletData data)
    {
        // data.type = EBulletType.Group;
        switch (data.type)
        {
            // case EBulletType.Thunderbolt:
            //     this.AddBullet<ThunderboltBullet>(data);
            //     break;
            case EBulletType.Linear:
                this.AddBullet<LinearBullet>(data);
                break;
            case EBulletType.Puncture:
                this.AddBullet<PunctureTrackBullet>(data);
                break;
            // case EBulletType.Group:
            //     this.AddBullet<AreaTrackBullet>(data);
            //     break;
            // case EBulletType.Multishot:
            //     this.AddBullet<MultishotBullet>(data);
            //     break;
            case EBulletType.ParabolaPao:
                this.AddBullet<ParabolaBullet>(data);
                // this.AddBullet<ParabolicTrackerBullet>(data);
                // this.AddBullet<LinearBullet>(data);
                break;
        }
    }
    private void AddBullet<T>(BulletData data) where T : BaseBullet
    {
        // string url = "Prefab/Ship/bullet";
        string url = data.url;
        //"Particles/MageOrb";
        string poolKey = FightPoolMgr.MakeKey(url, typeof(T).Name);
        Transform parent = this.bulletObj != null ? this.bulletObj.transform : null;
        GameObject obj = FightPoolMgr.Instance.Spawn(poolKey, url, parent, FightPoolCategory.Bullet);
        if (obj == null) return;
        BaseBullet bullet = obj.GetComponent<T>();
        if (bullet == null) bullet = obj.AddComponent<T>();
        bullet.Init();
        bullet.Show(data);
        this.bulletList.Add(bullet);
    }
    /// <summary>
    /// 
    /// </summary>
    private void ClearAll()
    {
        int len = this.bulletList.Count;
        for (int i = 0; i < len; i++)
        {
            this.bulletList[i].Hide();
        }
        this.bulletList.Clear();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRemoveBullet(BaseBullet bullet)
    {
        this.bulletList.Remove(bullet);
        bullet.Hide();
    }

    public override void OnStopAttack()
    {
        base.OnStopAttack();
        this.ClearAll();
    }
    /// <summary>
    /// 
    /// </summary>
    public override void OnStartFight()
    {

    }
    public override void OnEndFight()
    {
        this.ClearAll();
    }
}