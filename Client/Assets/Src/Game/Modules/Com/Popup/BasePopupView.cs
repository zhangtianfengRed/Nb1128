using UnityEngine;
using TMPro;
using UnityEngine.UI;
/// <summary>
/// 
/// 长工
/// 2023-06-28 10:38
/// </summary>
public class BasePopupView : BaseMaskView
{
    protected PopupData data;

    [Header("Optional layout root (new prefab hierarchy)")]
    [SerializeField] private Transform btnRoot; // e.g. "BtnRoot" (contains okBtn/allBtn/closeBtn). closeBtnLit stays outside.

    private Transform GetBtnRoot()
    {
        if (this.btnRoot != null) return this.btnRoot;
        this.btnRoot = this.transform.Find("BtnRoot");
        return this.btnRoot;
    }

    protected Transform FindButtonNode(string path)
    {
        // Backward compatible: try old hierarchy first
        Transform t = this.transform.Find(path);
        if (t != null) return t;

        // Only fallback to BtnRoot for the 3 normal buttons (exclude closeBtnLit which is outside)
        string first = path;
        int slash = path.IndexOf('/');
        if (slash >= 0) first = path.Substring(0, slash);

        if (first != "okBtn" && first != "allBtn" && first != "closeBtn")
        {
            return null;
        }

        Transform root = this.GetBtnRoot();
        if (root == null) return null;
        return root.Find(path);
    }

    public override void Init()
    {
        base.Init();

        this.BindButton("okBtn", this.OnOK);
        // 关闭按钮（与 okBtn/allBtn 同层级：closeBtn / 或 BtnRoot/closeBtn）
        this.BindButton("closeBtn", this.OnCancel);
        // 新增：closeBtnLit（若 prefab 存在则绑定；功能与原关闭按钮一致）
        this.BindButton("closeBtnLit", this.OnCancel);
        this.BindButton("allBtn", this.OnAll);
    }

    private void BindButton(string path, UnityEngine.Events.UnityAction onClick)
    {
        Transform t = this.FindButtonNode(path);
        if (t == null) return;

        Button btn = t.GetComponent<Button>();
        if (btn == null) btn = t.GetComponentInChildren<Button>(true);
        if (btn == null) return;

        btn.onClick.RemoveListener(onClick);
        btn.onClick.AddListener(onClick);
    }
    public override void Show<T>(T t)
    {
        base.Show(t);
        this.data = t as PopupData;
        this.InitText();
        // this.gameObject.SetActive(true);
    }
    public override void Hide()
    {
        base.Hide();
        // this.gameObject.SetActive(false);
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void InitText()
    {
        // desc（desTxt）建议使用 TMP_Text：支持富文本与图文混排，例如：<sprite name="GUI/Icon/Coin/gold">。
        // 前提：对应 TMP_Text 上已配置 SpriteAsset（或 TMP_Settings.DefaultSpriteAsset），且可通过 FallbackSpriteAssets 找到目标 sprite。
        this.SetText("desTxt", this.data.doc);
        this.SetText("bg/tlile", this.data.tlile);
        // txt = this.transform.Find("okBtn").GetComponentInChildren<Text>();
        // txt.text = this.data.okStr;
        // txt = this.transform.Find("cancelBtn").GetComponentInChildren<Text>();
        // txt.text = this.data.cancelStr;
    }

    protected void SetText(string path, string text)
    {
        Transform t = this.transform.Find(path);
        if (t == null)
        {
            // If the text is under okBtn/allBtn/closeBtn and those buttons moved into BtnRoot, fallback accordingly.
            t = this.FindButtonNode(path);
        }
        if (t == null)
        {
            return;
        }

        TMP_Text tmp = t.GetComponent<TMP_Text>();
        if (tmp == null)
        {
            tmp = t.GetComponentInChildren<TMP_Text>(true);
        }
        if (tmp != null)
        {
            // TMP 富文本默认开启，这里显式打开，确保支持 <sprite> 等标签（图文混排）。
            tmp.richText = true;
            tmp.text = text ?? "";
            return;
        }

        Text uiText = t.GetComponent<Text>();
        if (uiText == null)
        {
            uiText = t.GetComponentInChildren<Text>(true);
        }
        if (uiText != null)
        {
            // 旧 Text 也打开富文本（不支持 TMP sprite，但至少不吞标签）。
            uiText.supportRichText = true;
            uiText.text = text ?? "";
        }
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnOK()
    {
        if (data.okHandler != null)
        {
            data.okHandler();
        }
        this.Hide();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnCancel()
    {
        if (data.cancelHandler != null)
        {
            data.cancelHandler();
        }
        this.Hide();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnAll()
    {
        if (data.allHandler != null)
        {
            data.allHandler();
        }
        this.Hide();

    }
}