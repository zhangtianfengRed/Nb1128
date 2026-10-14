using UnityEngine;
using DG.Tweening;
public class BezierMove : MonoBehaviour
{

    // Start is called before the first frame update    
    private float _times = 3f;
    private int _pointCount = 10;
    private float speed = 2f;
    // public GameObject obj;
    // public GameObject startObj;
    public GameObject controlObj;
    public Vector3 starPos;
    public Vector3 controlPos;
    public Vector3 endPos;
    // public GameObject endObj;

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.A))
        {
            // DoAnim();
        }
    }
    void Start()
    {
        // this.DoAnim();
    }
    /// <summary>
    /// 
    /// </summary>
    private void Hide()
    {
        GameObject.Destroy(this.gameObject);
    }
    public void DoAnim()
    {
        // obj.transform.position = startObj.transform.position;

        starPos = this.transform.position;
        float dic = Vector3.Distance(starPos, endPos);
        // float dic = 0;
        Vector3[] pathvec = Bezier2Path(starPos, controlPos, endPos);
        // for (int i = 1; i < pathvec.Length ; i++)
        // {
        //     dic += Vector3.Distance(pathvec[i - 1], pathvec[i]);
        // }
        _times = dic / speed;

        this.transform.DOPath(pathvec, _times, PathType.Linear).OnComplete(() =>
        {
            this.Hide();
        });
        // this.transform.DOPath(pathvec, _times, PathType.Linear).OnComplete(() =>
        // {
        //     this.Hide();
        // });
    }
    // public void DoAnim2()
    // {
    //     // obj.transform.position = startObj.transform.position;

    //     starPos = this.transform.position;
    //     float dic = Vector3.Distance(starPos, endPos);
    //     _times = dic / speed;
    //     Vector3[] pathvec = Bezier2Path(starPos, controlPos, endPos);
    //     this.transform.DOPath(pathvec, _times).SetSpeedBased().OnComplete(() =>
    //     {
    //         this.Hide();
    //     });
    // }

    //获取二阶贝塞尔曲线路径数组
    private Vector3[] Bezier2Path(Vector3 startPos, Vector3 controlPos, Vector3 endPos)
    {
        Vector3[] path = new Vector3[(int)_pointCount];
        for (int i = 1; i <= _pointCount; i++)
        {
            float t = (float)i / _pointCount;
            path[i - 1] = Bezier_2(startPos, controlPos, endPos, t);
        }
        return path;
    }
    // 2阶贝塞尔曲线
    public static Vector3 Bezier_2(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        return (1 - t) * ((1 - t) * p0 + t * p1) + t * ((1 - t) * p1 + t * p2);
    }
    // 2阶贝塞尔曲线
    // public static Vector3 Bezier2(Vector3 startPos, Vector3 controlPos, Vector3 endPos, float t)
    // {
    //     return (1 - t) * (1 - t) * startPos + 2 * t * (1 - t) * controlPos + t * t * endPos;
    // }

    // 3阶贝塞尔曲线
    public static Vector3 Bezier3(Vector3 startPos, Vector3 controlPos1, Vector3 controlPos2, Vector3 endPos, float t)
    {
        float t2 = 1 - t;
        return t2 * t2 * t2 * startPos
            + 3 * t * t2 * t2 * controlPos1
            + 3 * t * t * t2 * controlPos2
            + t * t * t * endPos;
    }
}

