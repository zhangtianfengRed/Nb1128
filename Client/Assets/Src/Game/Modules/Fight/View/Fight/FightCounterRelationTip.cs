using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FightCounterRelationTip : BaseUI
{
    private const float SquadCenterOffsetY = 0.18f;
    private const string ArtPath = "GUI/Fight/HandDrawnBattle/";
    private static Sprite meleeSprite;
    private static Sprite rangedSprite;
    private static Sprite assassinSprite;

    [SerializeField] private Image atkIcon;
    [SerializeField] private Image defIcon;
    [SerializeField] private TextMeshProUGUI counterGreenText;
    [SerializeField] private TextMeshProUGUI counterRedText;

    private BaseLiving target;
    private FightBgItemData squadData;
    private bool initialized;

    public BaseLiving Target => this.target;

    public override void Init()
    {
        if (this.initialized)
        {
            return;
        }

        base.Init();
        this.initialized = true;

        if (this.atkIcon == null)
        {
            this.atkIcon = this.FindImage("AtkIcon", "SourceIcon", "LeftIcon", "IconA", "Icon");
        }
        if (this.defIcon == null)
        {
            this.defIcon = this.FindImage("DefIcon", "TargetIcon", "RightIcon", "IconB");
        }
        if (this.counterGreenText == null)
        {
            this.counterGreenText = this.FindText("CounterGreenText", "GreenText", "GreenCounterText", "GreenCounter", "KeGreen");
        }
        if (this.counterRedText == null)
        {
            this.counterRedText = this.FindText("CounterRedText", "RedText", "RedCounterText", "RedCounter", "KeRed");
        }

        if (this.counterGreenText != null && string.IsNullOrEmpty(this.counterGreenText.text))
        {
            this.counterGreenText.text = "克";
        }
        if (this.counterRedText != null && string.IsNullOrEmpty(this.counterRedText.text))
        {
            this.counterRedText.text = "克";
        }
    }

    public void BindRelation(BaseLiving target, FightBgItemData squadData, string atkIconKey, string defIconKey, bool sourceAdvantage)
    {
        this.target = target;
        this.squadData = squadData;
        this.ApplyIcon(this.atkIcon, atkIconKey, true);
        this.ApplyIcon(this.defIcon, defIconKey, true);
        this.SetTextVisible(this.counterGreenText, sourceAdvantage);
        this.SetTextVisible(this.counterRedText, !sourceAdvantage);
        this.gameObject.SetActive(true);
        this.RefreshPosition();
    }

    public void BindSingleIcon(BaseLiving target, FightBgItemData squadData, string iconKey)
    {
        this.target = target;
        this.squadData = squadData;
        this.ApplyIcon(this.atkIcon, iconKey, true);
        this.ApplyIcon(this.defIcon, string.Empty, false);
        this.SetTextVisible(this.counterGreenText, false);
        this.SetTextVisible(this.counterRedText, false);
        this.gameObject.SetActive(true);
        this.RefreshPosition();
    }

    public bool RefreshPosition()
    {
        if (this.target == null || !this.target.gameObject.activeInHierarchy || this.target.State == EFightRoleState.Die)
        {
            return false;
        }

        Vector3 pos = this.TryGetSquadCenterPosition(out Vector3 squadCenter) ? squadCenter : this.target.GetHpPos();
        pos.y += SquadCenterOffsetY;
        this.transform.position = Vector3Utils.ScenesToUIPoint(pos);
        return true;
    }

    private bool TryGetSquadCenterPosition(out Vector3 center)
    {
        center = Vector3.zero;
        FightBgItemData currentSquadData = this.GetCurrentSquadData();
        if (currentSquadData == null || currentSquadData.roles == null || currentSquadData.roles.Count == 0)
        {
            return false;
        }

        int count = 0;
        for (int i = 0; i < currentSquadData.roles.Count; i++)
        {
            Solider role = currentSquadData.roles[i];
            if (role == null || !role.gameObject.activeInHierarchy || role.State == EFightRoleState.Die)
            {
                continue;
            }

            center += role.GetHpPos();
            count++;
        }

        if (count <= 0)
        {
            return false;
        }

        center /= count;
        return true;
    }

    private FightBgItemData GetCurrentSquadData()
    {
        if (this.target is Solider solider && solider.ItemData != null && solider.ItemData.bgItemData != null)
        {
            return solider.ItemData.bgItemData;
        }

        return this.squadData;
    }

    private void ApplyIcon(Image image, string iconKey, bool visible)
    {
        if (image == null)
        {
            return;
        }

        image.gameObject.SetActive(visible);
        if (!visible)
        {
            image.sprite = null;
            image.enabled = false;
            return;
        }

        Sprite sprite = GetRelationSprite(iconKey);
        if (sprite != null)
        {
            image.sprite = sprite;
            image.enabled = true;
            return;
        }

        SpriteLoader.SetSpriteAsync(image, iconKey, toggleEnabled: true);
    }

    internal static Sprite GetRelationSprite(string iconKey)
    {
        switch (iconKey)
        {
            case FightCounterAddressables.Group1:
                if (meleeSprite == null) meleeSprite = Resources.Load<Sprite>(ArtPath + "RelationMelee");
                return meleeSprite;
            case FightCounterAddressables.Group2:
                if (rangedSprite == null) rangedSprite = Resources.Load<Sprite>(ArtPath + "RelationRanged");
                return rangedSprite;
            case FightCounterAddressables.Group3:
                if (assassinSprite == null) assassinSprite = Resources.Load<Sprite>(ArtPath + "RelationAssassin");
                return assassinSprite;
            default:
                return null;
        }
    }

    private void SetTextVisible(TextMeshProUGUI text, bool visible)
    {
        if (text == null)
        {
            return;
        }

        text.gameObject.SetActive(visible);
    }

    private Image FindImage(params string[] names)
    {
        Transform tf = this.FindTransform(names);
        return tf != null ? tf.GetComponent<Image>() : null;
    }

    private TextMeshProUGUI FindText(params string[] names)
    {
        Transform tf = this.FindTransform(names);
        return tf != null ? tf.GetComponent<TextMeshProUGUI>() : null;
    }

    private Transform FindTransform(params string[] names)
    {
        for (int i = 0; i < names.Length; i++)
        {
            Transform tf = this.transform.Find(names[i]);
            if (tf != null)
            {
                return tf;
            }
        }

        return null;
    }
}
