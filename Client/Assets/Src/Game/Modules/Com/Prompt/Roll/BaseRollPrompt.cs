using DG.Tweening;
using UnityEngine;
/// <summary>
/// 滚动提示基类
/// 长工
/// 2023-07-13 18:08
/// </summary>
public class BaseRollPrompt : BaseUI
{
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
        this.Dispose();
    }
    protected void DOTweenObj(Transform transform, float _floatTime = 1f)
    {
        Vector3 pos = new Vector3(GameConfig.Instance.halfUIWidth, GameConfig.Instance.halfUIHeight, 0);

        transform.position = Vector3Utils.UIToScenesPoint(pos);
        pos = transform.localPosition;

        transform.localScale = Vector3.one * 0.5f;
        transform.DOScale(Vector3.one, 0.5f);
        transform.DOLocalMove(new Vector3(pos.x, pos.y + 100, pos.z), 0.5f);

        // float timeCount = 0.0f;
        // DOTween.To(() => timeCount, a => timeCount = a, 0.5f, 1.0f).OnComplete(() =>
        {
            // word.DOMoveX(toPos.x, _floatTime);
            transform.DOLocalMoveY(pos.y + 200, 1).OnComplete(() =>
            {
                // Debug.Log(transform);
                // GameObject.Destroy(transform.gameObject);
                this.Hide();
                //优化-使用管理池回收
            }).SetDelay(_floatTime);
        }
        // );
    }

}