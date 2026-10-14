using System;
using System.Threading.Tasks;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2025-05-14 23:44
/// </summary>
public class MainSoliderItem : BaseUI
{
    //
    public MainSoliderItemData itemData;
    //
    public Button upBtn;
    public event Action<MainSoliderItem> ClickItem;
    private GameObject roleObj;
    private int roleLoadToken;
    private int spineLoadToken;
    private Material defaultSpineMaterial;
    private Material straightSpineMaterial;
    private Button itemButton;

    // LockBox 保留在卡牌内部，以便界面复用时稳定刷新解锁状态。
    private RectTransform lockBox;
    private SkeletonGraphic mSke_Anima;

    // 多背景：普通/英雄
    private GameObject bgNormal;
    private GameObject bgHero;

    private Vector2 mOriginLocalPos;

    public override void Init()
    {
        base.Init();

        this.itemButton = this.GetComponent<Button>();
        this.itemButton.onClick.AddListener(this.OnShowInfo);
        this.upBtn = this.transform.Find("UpBtn").GetComponent<Button>();
        this.upBtn.onClick.AddListener(this.OnUp);

        this.lockBox = this.transform.Find("LockBox") as RectTransform;
        
        mSke_Anima = transform.Find("Ske_Anima").GetComponent<SkeletonGraphic>();
        // 两种 UI Spine 材质都显式从 Resources 取，不能依赖卡牌 prefab 在运行时
        // 保留下来的材质引用（它在 Addressables 重载后可能变成 null）。
        this.defaultSpineMaterial = Resources.Load<Material>("Spine/SkeletonGraphicDefault-PMA");
        if (this.defaultSpineMaterial == null)
        {
            this.defaultSpineMaterial = mSke_Anima.material;
        }
        mOriginLocalPos = mSke_Anima.transform.localPosition;
        
        // 背景节点（prefab 内已有）：
        // - Bg/Bg (1) -> img_yx_lb.png（普通）
        // - Bg/Bg (2) -> img_yx_lb02.png（英雄）
        // 说明：这里用 Find 自动绑定，避免每次改 prefab 都要手动拖引用
        Transform bgRoot = this.transform.Find("Bg");
        if (bgRoot != null)
        {
            this.bgNormal = bgRoot.Find("Bg (1)")?.gameObject;
            this.bgHero = bgRoot.Find("Bg (2)")?.gameObject;
        }
    }
    public override void Show<T>(T t)
    {
        this.itemData = t as MainSoliderItemData;
        base.Show(t);


        // if (!this.itemData.IsUnlock())
        // {
        //     this.gameObject.SetActive(false);
        //     return;
        // }
        this.gameObject.SetActive(true);
        this.InitData();
        this.InitRole();
    }
    public override void Hide()
    {
        // 对象池隐藏后，之前尚未结束的 Addressables 回调不允许再写入此卡。
        this.spineLoadToken++;
        this.roleLoadToken++;
        base.Hide();
        if (this.lockBox != null)
        {
            this.lockBox.gameObject.SetActive(false);
        }
        this.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        // 覆盖非 Hide 路径（切页、父节点失活、销毁）对对象池卡牌的隐藏。
        this.spineLoadToken++;
        this.roleLoadToken++;
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitRole()
    {
        if (this.roleObj != null)
        {
            // 兼容上一版曾创建的战斗预制体卡面：切回 UI Spine 前先移除它。
            GameObject.Destroy(this.roleObj);
            this.roleObj = null;
        }

        this.roleLoadToken++;
        this.spineLoadToken++;
        if (BadNorthUIPreview.IsMapped(this.itemData.currRef.soliderType))
        {
            mSke_Anima.Clear();
            mSke_Anima.gameObject.SetActive(false);
            this.LoadBadNorthCardAsync(this.itemData.currRef.link, this.roleLoadToken, this.itemData.currRef.id);
            return;
        }

        // 原角色继续使用 SkeletonGraphic，受 UI 遮罩裁切。
        if (this.InitHeroPortrait())
        {
            return;
        }

        string url = this.itemData.currRef.link;
        if (string.IsNullOrEmpty(url))
        {
            return;
        }

        this.roleLoadToken++;
        int token = this.roleLoadToken;
        this.InitRoleAsync(url, token);
    }

#if false
    // 英雄卡池使用 UI 立绘，避免复用战斗 Spine 预制体而影响局内单位。
    private bool InitHeroPortrait()
    {
        string portraitPath = this.GetHeroPortraitPath();
        if (string.IsNullOrEmpty(portraitPath))
        {
            return false;
        }

        Texture2D portraitTexture = Resources.Load<Texture2D>(portraitPath);
        RectTransform body = this.transform.Find("Body") as RectTransform;
        if (portraitTexture == null || body == null)
        {
            return false;
        }

        Sprite portraitSprite = Sprite.Create(
            portraitTexture,
            this.GetHeroPortraitVisibleRect(portraitTexture),
            new Vector2(0.5f, 0.5f),
            100f);

        GameObject portrait = new GameObject("HeroPortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = portrait.GetComponent<RectTransform>();
        rect.SetParent(body, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 0.2f);
        rect.sizeDelta = new Vector2(145f, 205f);
        // Body 是为战斗单位预制体保留的 200 倍缩放；UI 立绘需要抵消它。
        rect.localScale = Vector3.one / 200f;

        Image image = portrait.GetComponent<Image>();
        image.sprite = portraitSprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        this.roleObj = portrait;
        return true;
    }

#endif

    private async void LoadBadNorthCardAsync(string url, int token, int refId)
    {
        try
        {
            GameObject prefab = await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(url);
            if (this == null || token != this.roleLoadToken || !gameObject.activeInHierarchy
                || itemData == null || itemData.currRef == null || itemData.currRef.id != refId) return;
            roleObj = BadNorthUIPreview.Create(prefab, url, mSke_Anima.transform.parent,
                new Vector2(190f, 190f), new Vector2(mOriginLocalPos.x, 45f));
            if (roleObj != null) roleObj.transform.SetSiblingIndex(mSke_Anima.transform.GetSiblingIndex());
        }
        catch (Exception e) { Debug.LogError($"BadNorth card load failed url={url}, err={e}"); }
    }

    private async Task LoadSpine(int token, int refId, string spinePath)
    {
        try
        {
            SkeletonDataAsset asset = await ResMgr.Instance.GetOrLoadAddressableAsync<SkeletonDataAsset>(spinePath);
            if (this == null || mSke_Anima == null || !this.gameObject.activeInHierarchy
                || token != this.spineLoadToken
                || this.itemData == null || this.itemData.currRef == null
                || this.itemData.currRef.id != refId || this.itemData.currRef.spinePath != spinePath
                || asset == null)
            {
                return;
            }

            mSke_Anima.gameObject.SetActive(true);
            // 卡牌复用前清掉旧网格与纹理，避免上一次异步加载留下白色残片。
            mSke_Anima.Clear();
            this.ApplySpineAlphaMode(asset);
            mSke_Anima.skeletonDataAsset = asset;
            mSke_Anima.Initialize(true);
            mSke_Anima.transform.localScale =
                new Vector3(itemData.currRef.ScaleX, itemData.currRef.ScaleY, itemData.currRef.ScaleZ);

            if (mSke_Anima.IsValid && asset.GetSkeletonData(false).FindAnimation("idle") != null)
            {
                mSke_Anima.AnimationState.SetAnimation(0, "idle", true);
            }

            // 刷新整页卡池时，SkeletonGraphic 可能在异步回调中初始化，错过本帧
            // 自身的 Update/LateUpdate，从而留下空网格直到再次进入页面。这里直接
            // 生成并标脏 UI 网格，确保当前页面立刻可见。
            mSke_Anima.Update(0f);
            mSke_Anima.UpdateMesh();
            mSke_Anima.SetVerticesDirty();
            mSke_Anima.SetMaterialDirty();
            Canvas.ForceUpdateCanvases();
        }
        catch (Exception e)
        {
            Debug.LogError($"MainSoliderItem.LoadSpine 加载失败 spine={spinePath}, err={e}");
            if (this != null && mSke_Anima != null && this.gameObject.activeInHierarchy
                && token == this.spineLoadToken)
            {
                mSke_Anima.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// UI SkeletonGraphic 必须使用 UI Shader 才能被 Mask 裁切；不同 Spine 图集又分别
    /// 使用 PMA 或直通 Alpha。复制 UI 材质后仅切换 Alpha 参数，不能直接套战斗材质。
    /// </summary>
    private void ApplySpineAlphaMode(SkeletonDataAsset asset)
    {
        if (asset == null || asset.atlasAssets == null || asset.atlasAssets.Length == 0
            || asset.atlasAssets[0] == null || asset.atlasAssets[0].PrimaryMaterial == null)
        {
            return;
        }

        Material atlasMaterial = asset.atlasAssets[0].PrimaryMaterial;
        bool straightAlpha = atlasMaterial.HasProperty("_StraightAlphaInput")
            && atlasMaterial.GetFloat("_StraightAlphaInput") > 0.5f;

        // 不能把 PMA UI 材质运行时改成 Straight：Unity 会保留原材质变体，
        // 导致白块。两个变体均是 SkeletonGraphic UI Shader，因此遮罩仍然生效。
        if (straightAlpha)
        {
            if (this.straightSpineMaterial == null)
            {
                this.straightSpineMaterial = Resources.Load<Material>("Spine/SkeletonGraphicDefault-Straight");
            }

            if (this.straightSpineMaterial != null)
            {
                mSke_Anima.material = this.straightSpineMaterial;
            }
        }
        else
        {
            if (this.defaultSpineMaterial == null)
            {
                this.defaultSpineMaterial = Resources.Load<Material>("Spine/SkeletonGraphicDefault-PMA");
            }

            if (this.defaultSpineMaterial == null)
            {
                return;
            }

            mSke_Anima.material = this.defaultSpineMaterial;
        }
    }

    private bool InitHeroPortrait()
    {
        var currRef = itemData.currRef;
        mSke_Anima.transform.localPosition = new Vector2(mOriginLocalPos.x, currRef.OffsetY);
        this.spineLoadToken++;
        LoadSpine(this.spineLoadToken, currRef.id, currRef.spinePath);
        return true;
        string portraitPath = this.GetHeroPortraitPath();
        if (string.IsNullOrEmpty(portraitPath))
        {
            return false;
        }

        Texture2D portraitTexture = Resources.Load<Texture2D>(portraitPath);
        RectTransform body = this.transform.Find("Body") as RectTransform;
        if (portraitTexture == null || body == null)
        {
            return false;
        }

        GameObject portraitViewport = new GameObject("PortraitViewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(RectMask2D));
        RectTransform viewportRect = portraitViewport.GetComponent<RectTransform>();
        viewportRect.SetParent(body, false);
        viewportRect.anchorMin = new Vector2(0.5f, 0.5f);
        viewportRect.anchorMax = new Vector2(0.5f, 0.5f);
        viewportRect.pivot = new Vector2(0.5f, 0.5f);
        viewportRect.anchoredPosition = new Vector2(0f, 0.22f);
        viewportRect.sizeDelta = new Vector2(200f, 205f);
        viewportRect.localScale = Vector3.one / 200f;

        GameObject portrait = new GameObject("HeroPortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = portrait.GetComponent<RectTransform>();
        rect.SetParent(viewportRect, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = this.GetPortraitInnerOffset();
        rect.sizeDelta = Vector2.zero;

        Image image = portrait.GetComponent<Image>();
        image.sprite = Sprite.Create(
            portraitTexture,
            this.GetHeroPortraitVisibleRect(portraitTexture),
            new Vector2(0.5f, 0.5f),
            100f);
        image.preserveAspect = true;
        image.raycastTarget = false;

        this.roleObj = portrait;
        return true;
    }

    private string GetHeroPortraitPath()
    {
        switch (this.itemData.currRef.soliderType)
        {
            case 1011: return "GUI/HeroPortrait/zhaoyun";
            case 1012: return "GUI/HeroPortrait/guanyu";
            case 1013: return "GUI/HeroPortrait/caocao";
            case 1014: return "GUI/HeroPortrait/zhouyu";
            case 1015: return "GUI/HeroPortrait/lvbu";
            case 1016: return "GUI/HeroPortrait/jiaxu";
            default: return this.GetTroopPortraitPath(this.itemData.currRef.link);
        }
    }

    private string GetTroopPortraitPath(string unitPrefabPath)
    {
        if (string.IsNullOrEmpty(unitPrefabPath)) return null;
        if (unitPrefabPath.IndexOf("Blue_Sword", StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/TroopPortrait/sword";
        if (unitPrefabPath.IndexOf("Blue_Spear", StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/TroopPortrait/spear";
        if (unitPrefabPath.IndexOf("Blue_Bow", StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/TroopPortrait/bow";
        if (unitPrefabPath.IndexOf("Blue_Shield", StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/TroopPortrait/shield";
        if (unitPrefabPath.IndexOf("Blue_Assassin", StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/TroopPortrait/assassin";
        if (unitPrefabPath.IndexOf("Blue_Priest", StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/TroopPortrait/priest";
        if (unitPrefabPath.IndexOf("Blue_Mage", StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/TroopPortrait/mage";
        if (unitPrefabPath.IndexOf("Blue_Knight", StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/TroopPortrait/knight";
        if (unitPrefabPath.IndexOf("Blue_Tank", StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/TroopPortrait/tank";
        if (unitPrefabPath.IndexOf("Blue_Pao", StringComparison.OrdinalIgnoreCase) >= 0) return "GUI/TroopPortrait/pao";
        return null;
    }

#if false
    // 生成图的透明边缘留白不同；按实际人物边界创建 Sprite，卡牌内的位置和大小才会一致。
    private Rect GetHeroPortraitVisibleRect(Texture2D texture)
    {
        switch (this.itemData.currRef.soliderType)
        {
            case 1011: return new Rect(15f, 117f, 1023f, 1372f); // 赵云
            case 1012: return new Rect(15f, 13f, 1001f, 1510f);  // 关羽
            case 1013: return new Rect(22f, 119f, 994f, 1322f);  // 曹操
            case 1014: return new Rect(34f, 0f, 987f, 1537f);    // 周瑜
            case 1015: return new Rect(0f, 20f, 1024f, 1410f);   // 吕布
            case 1016: return new Rect(91f, 30f, 885f, 1438f);   // 贾诩
            default: return new Rect(0f, 0f, texture.width, texture.height);
        }
    }

#endif

    private Rect GetHeroPortraitVisibleRect(Texture2D texture)
    {
        switch (this.itemData.currRef.soliderType)
        {
            // 参数依次为：旧裁剪区域、原图宽、原图高
            case 1011:
                return ScaleCropRect(
                    texture,
                    new Rect(15f, 117f, 1023f, 1372f),
                    1038f,
                    1515f);

            case 1012:
                return ScaleCropRect(
                    texture,
                    new Rect(15f, 13f, 1001f, 1510f),
                    1023f,
                    1537f);

            case 1013:
                return ScaleCropRect(
                    texture,
                    new Rect(22f, 119f, 994f, 1322f),
                    1024f,
                    1536f);

            case 1014:
                return ScaleCropRect(
                    texture,
                    new Rect(34f, 0f, 987f, 1537f),
                    1023f,
                    1537f);

            case 1015:
                return ScaleCropRect(
                    texture,
                    new Rect(0f, 20f, 1024f, 1410f),
                    1024f,
                    1536f);

            case 1016:
                return ScaleCropRect(
                    texture,
                    new Rect(91f, 30f, 885f, 1438f),
                    1023f,
                    1537f);

            default:
                return this.GetTroopPortraitVisibleRect(texture);
        }
    }

    private static Rect ScaleCropRect(
        Texture2D texture,
        Rect originalRect,
        float originalWidth,
        float originalHeight)
    {
        float scaleX = texture.width / originalWidth;
        float scaleY = texture.height / originalHeight;

        float x = originalRect.x * scaleX;
        float y = originalRect.y * scaleY;
        float width = originalRect.width * scaleX;
        float height = originalRect.height * scaleY;

        // 防止浮点误差导致右边或上边超过纹理范围
        x = Mathf.Clamp(x, 0f, texture.width);
        y = Mathf.Clamp(y, 0f, texture.height);
        width = Mathf.Clamp(width, 0f, texture.width - x);
        height = Mathf.Clamp(height, 0f, texture.height - y);

        return new Rect(x, y, width, height);
    }

    private Rect GetTroopPortraitVisibleRect(Texture2D texture)
{
    string unitPrefabPath = this.itemData.currRef.link;

    if (string.IsNullOrEmpty(unitPrefabPath))
    {
        return new Rect(0f, 0f, texture.width, texture.height);
    }

    const float originalWidth = 1024f;
    const float originalHeight = 1536f;

    if (unitPrefabPath.IndexOf("Blue_Sword", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return ScaleCropRect(
            texture,
            new Rect(106f, 263f, 774f, 1105f),
            originalWidth,
            originalHeight);
    }

    if (unitPrefabPath.IndexOf("Blue_Spear", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return ScaleCropRect(
            texture,
            new Rect(216f, 206f, 625f, 1200f),
            originalWidth,
            originalHeight);
    }

    if (unitPrefabPath.IndexOf("Blue_Bow", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return ScaleCropRect(
            texture,
            new Rect(95f, 294f, 770f, 1071f),
            originalWidth,
            originalHeight);
    }

    if (unitPrefabPath.IndexOf("Blue_Shield", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return ScaleCropRect(
            texture,
            new Rect(35f, 343f, 962f, 958f),
            originalWidth,
            originalHeight);
    }

    if (unitPrefabPath.IndexOf("Blue_Assassin", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return ScaleCropRect(
            texture,
            new Rect(55f, 381f, 926f, 867f),
            originalWidth,
            originalHeight);
    }

    if (unitPrefabPath.IndexOf("Blue_Priest", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return ScaleCropRect(
            texture,
            new Rect(86f, 180f, 908f, 1217f),
            originalWidth,
            originalHeight);
    }

    if (unitPrefabPath.IndexOf("Blue_Mage", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return ScaleCropRect(
            texture,
            new Rect(80f, 204f, 857f, 1217f),
            originalWidth,
            originalHeight);
    }

    if (unitPrefabPath.IndexOf("Blue_Knight", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return ScaleCropRect(
            texture,
            new Rect(124f, 219f, 785f, 1180f),
            originalWidth,
            originalHeight);
    }

    if (unitPrefabPath.IndexOf("Blue_Tank", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return ScaleCropRect(
            texture,
            new Rect(60f, 342f, 939f, 910f),
            originalWidth,
            originalHeight);
    }

    if (unitPrefabPath.IndexOf("Blue_Pao", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        return ScaleCropRect(
            texture,
            new Rect(45f, 297f, 935f, 994f),
            originalWidth,
            originalHeight);
    }

    return new Rect(0f, 0f, texture.width, texture.height);
}

    private float GetPortraitYOffset()
    {
        switch (this.itemData.currRef.soliderType)
        {
            case 1011: return 0.19f;
            case 1012: return 0.18f;
            case 1013: return 0.19f;
            case 1014: return 0.18f;
            case 1015: return 0.19f;
            case 1016: return 0.20f;
        }

        string unitPrefabPath = this.itemData.currRef.link;
        if (string.IsNullOrEmpty(unitPrefabPath)) return 0.18f;
        if (unitPrefabPath.IndexOf("Blue_Sword", StringComparison.OrdinalIgnoreCase) >= 0) return 0.24f;
        if (unitPrefabPath.IndexOf("Blue_Spear", StringComparison.OrdinalIgnoreCase) >= 0) return 0.19f;
        if (unitPrefabPath.IndexOf("Blue_Bow", StringComparison.OrdinalIgnoreCase) >= 0) return 0.19f;
        if (unitPrefabPath.IndexOf("Blue_Shield", StringComparison.OrdinalIgnoreCase) >= 0) return 0.20f;
        if (unitPrefabPath.IndexOf("Blue_Assassin", StringComparison.OrdinalIgnoreCase) >= 0) return 0.20f;
        if (unitPrefabPath.IndexOf("Blue_Priest", StringComparison.OrdinalIgnoreCase) >= 0) return 0.19f;
        if (unitPrefabPath.IndexOf("Blue_Mage", StringComparison.OrdinalIgnoreCase) >= 0) return 0.19f;
        if (unitPrefabPath.IndexOf("Blue_Knight", StringComparison.OrdinalIgnoreCase) >= 0) return 0.18f;
        if (unitPrefabPath.IndexOf("Blue_Tank", StringComparison.OrdinalIgnoreCase) >= 0) return 0.20f;
        if (unitPrefabPath.IndexOf("Blue_Pao", StringComparison.OrdinalIgnoreCase) >= 0) return 0.20f;
        return 0.18f;
    }

    private Vector2 GetPortraitSize()
    {
        string unitPrefabPath = this.itemData.currRef.link;
        if (string.IsNullOrEmpty(unitPrefabPath)) return new Vector2(160f, 220f);
        if (unitPrefabPath.IndexOf("Blue_Sword", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(170f, 235f);
        if (unitPrefabPath.IndexOf("Blue_Shield", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(165f, 220f);
        if (unitPrefabPath.IndexOf("Blue_Assassin", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(170f, 220f);
        if (unitPrefabPath.IndexOf("Blue_Tank", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(165f, 220f);
        if (unitPrefabPath.IndexOf("Blue_Pao", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(170f, 220f);
        return new Vector2(160f, 220f);
    }

    private Vector2 GetPortraitInnerOffset()
    {
        string unitPrefabPath = this.itemData.currRef.link;
        if (string.IsNullOrEmpty(unitPrefabPath)) return Vector2.zero;
        if (unitPrefabPath.IndexOf("Blue_Sword", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(0f, 10f);
        if (unitPrefabPath.IndexOf("Blue_Spear", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(0f, 10f);
        if (unitPrefabPath.IndexOf("Blue_Bow", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(0f, 10f);
        if (unitPrefabPath.IndexOf("Blue_Shield", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(0f, 10f);
        if (unitPrefabPath.IndexOf("Blue_Priest", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(0f, 10f);
        if (unitPrefabPath.IndexOf("Blue_Knight", StringComparison.OrdinalIgnoreCase) >= 0) return new Vector2(0f, 10f);
        return Vector2.zero;
    }

    private async void InitRoleAsync(string url, int token)
    {
        try
        {
            // 展示页允许 await：先确保 Addressables/Resources 资源已写入 ResMgr 缓存，再走原有 AddPrefab
            await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(url);
            if (token != this.roleLoadToken || this == null || this.gameObject == null || !this.gameObject.activeInHierarchy)
            {
                return;
            }
            // 数据一致性：加载期间若已被换成其他英雄的 Show（currRef.link 变了），
            // 本次结果作废——否则会把上一个英雄的模型挂上来（"换脸"）。
            if (this.itemData == null || this.itemData.currRef == null || this.itemData.currRef.link != url)
            {
                return;
            }

            if (this.roleObj != null)
            {
                return;
            }

            GameObject obj = UIMgr.Instance.AddPrefab(url, this.transform.Find("Body").gameObject);
        // obj.transform.localScale = Vector3.one * 100;
        // obj.transform.localScale *= 100;

        obj.transform.localPosition = new Vector3(0, this.GetPreviewOffsetY(), 300);
        obj.transform.localScale = Vector3.Scale(obj.transform.localScale, this.GetPreviewScale());
        // 详情面板（soliderInfo）下不加 SortingGroup：面板根已有 SortingGroup(500)
        // 统一把整棵树顶到列表 spriteMask 的 custom range(-100~100) 之外；
        // 这里若再嵌套内层组（order 落在范围内），内层组会重新参与 mask 判定，
        // 面板的 500 就失效了。卡片路径维持 order=10 在 mask 内被列表正常裁剪。
        bool inDetailPanel = this.GetComponentInParent<soliderInfo>(true) != null;
        if (!inDetailPanel)
        {
            obj.AddComponent<SortingGroup>().sortingOrder = 10;
        }

        FunctionUtils.SetLayerContainsChildren(obj.transform, FightEnum.SceneUI);

        SpriteRenderer[] sprites = obj.GetComponentsInChildren<SpriteRenderer>();
        foreach (var item in sprites)
        {
            // 详情面板立绘不参与任何 spriteMask；卡片立绘保持在 mask 内被列表裁剪
            item.maskInteraction = inDetailPanel
                ? SpriteMaskInteraction.None
                : SpriteMaskInteraction.VisibleInsideMask;
        }
        this.roleObj = obj;
        }
        catch (Exception e)
        {
            Debug.LogError($"MainSoliderItem.InitRoleAsync 加载失败 url={url}, err={e}");
        }
    }

    /// <summary>
    /// 新增普通兵的卡面预览可直接由 Unit 表调节；旧兵维持原预制体表现，
    /// 避免历史表内的 Scale 字段改变既有卡面尺寸。
    /// </summary>
    private Vector3 GetPreviewScale()
    {
        if (this.itemData == null || this.itemData.currRef == null || this.itemData.currRef.soliderType < 1017)
        {
            return Vector3.one;
        }

        return new Vector3(this.itemData.currRef.ScaleX, this.itemData.currRef.ScaleY, this.itemData.currRef.ScaleZ);
    }

    private float GetPreviewOffsetY()
    {
        return this.itemData != null && this.itemData.currRef != null && this.itemData.currRef.soliderType >= 1017
            ? this.itemData.currRef.OffsetY
            : 0f;
    }
    //
    /// <summary>
    /// 
    /// </summary>
    public void InitData()
    {
        this.transform.Find("nameTxt").GetComponent<TextMeshProUGUI>().text = itemData.currRef.name;

        // 多背景：普通角色=背景0，英雄角色=背景1
        bool isHero = false;
        try { isHero = this.itemData != null && this.itemData.currRef != null && this.itemData.currRef.isHero; } catch { isHero = false; }
        if (this.bgNormal != null) this.bgNormal.SetActive(!isHero);
        if (this.bgHero != null) this.bgHero.SetActive(isHero);

        // this.transform.Find("lvBox/txt").GetComponent<TextMeshProUGUI>().text = "Lv" + itemData.currRef.level;

        // Transform InfoBox = this.transform.Find("InfoBox");
        // if (this.itemData.nextRef != null)
        // {
        //     this.InitInfo(InfoBox.Find("Att"), this.itemData.currRef.att, this.itemData.nextRef.att);
        //     this.InitInfo(InfoBox.Find("Hp"), this.itemData.currRef.hp, this.itemData.nextRef.hp);
        // }
        // else
        // {
        //     this.InitInfo(InfoBox.Find("Att"), this.itemData.currRef.att, 0);
        //     this.InitInfo(InfoBox.Find("Hp"), this.itemData.currRef.hp, 0);
        // }
        bool unlock = this.itemData.IsUnlock();
        if (this.lockBox != null)
        {
            this.lockBox.gameObject.SetActive(!unlock);
        }
        if (unlock)
        {
            // bool flag = this.itemData.IsCanUpgrade();
            // if (flag)
            // {
            //     this.upBtn.GetComponentInChildren<TextMeshProUGUI>().text = NumberUtils.FormatNumber(this.itemData.coinNum);
            // }
            // this.upBtn.gameObject.SetActive(flag);
            // this.OnChangeMoney();
        }
        else
        {
            // this.upBtn.gameObject.SetActive(false);
        }
        this.OnChangeUpgrade();
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnChangeMoney()
    {
        int val = this.itemData.currRef.coinNum;
        this.upBtn.GetComponentInChildren<TextMeshProUGUI>().color = PlayerMgr.Instance.HasMoney(val, false) ? Color.green : Color.red;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeUpgrade()
    {
        Transform sliderTrans = this.transform.Find("Slider");
        if (sliderTrans == null)
        {
            return;
        }

        // 不再使用 Slider.value 驱动进度，而是使用 Slider/FillArea/Fill 的 Image.fillAmount
        Image fillImage = null;
        Transform fillNode = sliderTrans.Find("FillArea/Fill");
        if (fillNode != null)
        {
            fillImage = fillNode.GetComponent<Image>();
        }

        Image Icon_Up = sliderTrans.Find("Icon_Up").GetComponent<Image>();
        // Image Icon_Fragment = slider.transform.Find("Icon_Fragment").GetComponent<Image>();
        int currNum = this.itemData.GetCurrFragmentNum();
        int maxNum = this.itemData.fragmentNum;
        if (this.itemData.IsCanUpgrade())
        {
            if (fillImage != null) fillImage.fillAmount = 1f;
            Icon_Up.gameObject.SetActive(false);
            // Icon_Fragment.gameObject.SetActive(false);
        }
        else
        {
            float amount = maxNum > 0 ? (currNum / (float)maxNum) : 0f;
            if (fillImage != null) fillImage.fillAmount = amount;

            Icon_Up.gameObject.SetActive(false);
            // Icon_Fragment.gameObject.SetActive(true);
        }
        sliderTrans.Find("txt").GetComponent<TextMeshProUGUI>().text = currNum.ToString() + "/" + maxNum.ToString();
        sliderTrans.Find("LvBox/txt").GetComponent<TextMeshProUGUI>().text = itemData.currRef.level.ToString();

    }

    /// <summary>
    /// 
    /// </summary>
    private void OnUp()
    {
        if (!this.itemData.IsCanUpgradeByFragment())
        {
            PromptMgr.Instance.ShowRollPrompt("请先升级基地");
            return;
        }

        int val = this.itemData.currRef.coinNum;
        if (!PlayerMgr.Instance.HasMoney(val))
        {
            return;
        }
        PlayerMgr.Instance.UpdataMoney(-val);
        PropMgr.Instance.OnChangeItemNum(this.itemData.itemId, -this.itemData.fragmentNum);
        TencentAdsMgr.Instance.TrackSoldierUpgrade(val, this.itemData.fragmentNum);

        SoliderMgr.Instance.OnUpSolider(this.itemData);

        SoundMgr.Instance.Play(SoundId.SoliderUp);
        this.OnEffect();


        // if (
        //     GuideMgr.Instance.data.itemData.id == (int)EGuideId.ID_20005
        // || GuideMgr.Instance.data.itemData.id == (int)EGuideId.ID_30001)
        //     GuideMgr.Instance.OnChangeGuide(GuideMgr.Instance.data.itemData.id);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnShowInfo()
    {
        if (this.ClickItem != null)
        {
            this.ClickItem.Invoke(this);
            return;
        }
        SoliderMgr.Instance.OnShowSoliderInfo(this.itemData);

    }

    /// <summary>
    /// 候选卡在缩放后可能与相邻槽位的原生 Button Rect 相交。此时根 Button
    /// 由槽位输入代理替代，只允许槽位范围内的点击继续沿用原有选卡链路。
    /// </summary>
    public void OnSelectedDeckSlotClick()
    {
        this.OnShowInfo();
    }

    public bool IsSelectedDeckUpgradeTarget(Transform target)
    {
        return this.upBtn != null && target != null && target.IsChildOf(this.upBtn.transform);
    }

    public void SetSelectedDeckSlotInputMode(bool enabled)
    {
        if (this.itemButton == null) this.itemButton = this.GetComponent<Button>();
        if (this.itemButton != null) this.itemButton.enabled = !enabled;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnEffect()
    {
        string url = "Effect/Upgrate";
        Transform body = this.roleObj != null ? this.roleObj.transform.Find("body") : null;
        if (body == null) return;
        _ = UIMgr.Instance.AddPrefabAsync(url, body.gameObject);
    }
    public void OnChangeRed()
    {
        this.transform.Find("Red").gameObject.SetActive(SoliderMgr.Instance.IsSoliderRed(this.itemData));
    }

}
