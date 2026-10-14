/// <summary>
/// 宝石 / 背包相关 UI 的 Addressables key（与 UIMgr.URL_UI + Panel 相对路径 或 InitView 最终 key 一致）。
/// </summary>
public static class GemAddressables
{
    public const string SoliderAffixItemUI = "Prefab/Main/Unit/SoliderAffixItemUI";
    /// <summary>单格短版槽位（如兵种列表卡片），逻辑同 <see cref="GemSlotItem"/>。</summary>
    public const string GemSlotItemCompactUI = "Prefab/Gem/GemSlotItemCompactUI";
    public const string GemSelectItemUI = "Prefab/Gem/GemSelectItemUI";
    public const string GemSelectUI = "Prefab/Gem/GemSelectUI";
    public const string BagUI = "Prefab/Bag/BagUI";
    /// <summary>通用道具信息弹窗（与 BagUI 同属 Gem_UI Addressables 组）。</summary>
    public const string ItemInfoUI = "Prefab/Bag/ItemInfo";
    public const string GemWashUI = "Prefab/Gem/GemWashUI";
    public const string GemSynthUI = "Prefab/Gem/GemSynthUI";

    public static readonly string[] AllKeys =
    {
        SoliderAffixItemUI,
        GemSlotItemCompactUI,
        GemSelectItemUI,
        GemSelectUI,
        BagUI,
        ItemInfoUI,
        GemWashUI,
        GemSynthUI,
    };
}