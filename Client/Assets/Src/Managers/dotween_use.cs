using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening; // 添加这个DOTween所在的名字空间

public class dotween_use : MonoBehaviour
{

    //开始播放前所调用的函数
    void on_tween_start()
    {
        Debug.Log("on_tween_start");
    }

    //结束播放后所调用的函数
    void on_tween_end()
    {
        Debug.Log("on_tween_end");
    }

    // Use this for initialization
    void Start()
    {
        // 创建一个补间动画，在5秒之内移动到目标点，会慢慢停下来，不会很生硬的那种
        //Tweener t = this.transform.DOMove(new Vector3(0, 0, 10), 5.0f);//对象t会自动删除

        //创建一个补间动画，在5秒之内不断缩小，缩小到没有
        //t = this.transform.DOScale(new Vector3(0, 0, 0), 5.0f);

        //创建一个补间动画，在3秒之内绕Y轴旋转145度
        Tweener t = this.transform.DORotate(new Vector3(0, 145, 0), 3.0f);//这个Vector3(0, 145, 0)是欧拉角，和Unity编辑器里面是一样的
                                                                          //也有用四元素作为参数的旋转函数

        t.SetLoops(4); //循环播放4次， -1无限制循环播放，每次播放都是重头开始
        // this.transform.DOPause(); // 暂停播放;
        // this.transform.DOPlay(); // 开始播放;
        // this.transform.DOKill(); // 移除补间动画;

        t.OnStart(this.on_tween_start); // 在动画播放前调用事件

        t.OnComplete(this.on_tween_end); // 大写（一般用这个），在动画播放后调用事件
        //t.onComplete += this.on_tween_end;//小写，是委托，也是在动画播放后调用事件，效果一样

    }

    // Update is called once per frame
    void Update()
    {

    }
}