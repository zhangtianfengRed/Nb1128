using UnityEngine;

public class FollowRotate : MonoBehaviour
{
    public GameObject target;
    public GameObject m_this;
    public float speed = 100;
    float progress = 0;
    float distance = 0.1f;
    public float x = 0.5f;
    public float z = 0.7f;
    private void Awake()
    {
        m_this = this.gameObject;
    }
    private void Start()
    {
        // distance = Vector3.Distance(target.transform.position, m_this.transform.position);
    }
    private void Update()
    {
        OvalRotate();
    }
    //绕圆形旋转
    void RoundnessRotate()
    {
        progress += Time.deltaTime * speed;
        Vector3 p = new Vector3(Mathf.Cos(progress * Mathf.Deg2Rad), 0, Mathf.Sin(progress * Mathf.Deg2Rad)) * distance;
        m_this.transform.position = target.transform.position + p;
    }
    //绕椭圆形旋转
    void OvalRotate()
    {
        progress += Time.deltaTime * speed;
        Vector3 p = new Vector3(x * Mathf.Cos(progress * Mathf.Deg2Rad), 0, z * Mathf.Sin(progress * Mathf.Deg2Rad)) * distance;
        m_this.transform.position = target.transform.position + p;
    }
}

