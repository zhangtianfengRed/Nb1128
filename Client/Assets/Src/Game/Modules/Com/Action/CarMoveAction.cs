using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-09-26 12:39
/// </summary>
public class CarMoveAction : BaseRoleAction
{
    public Vector2 rotateSpeed = new Vector2(20f, 20f); // 
    private float rotateSpeedZ = 1f;
    private bool isStart = false;
    //

    void Awake()
    {
        // this.actionType = RoleActionType.Move;
    }
    void Start()
    {
        this.rotateSpeedZ = Random.Range(rotateSpeed.x, rotateSpeed.y);

    }
    // private float time;
    void Update()
    {
        // if (transform.position.y > movePos.y)
        // {
        //     //finish  
        //     Debug.Log("finish");
        //     return;
        // }
        // time += Time.deltaTime;
        // float test = verticalSpeed - g * time;
        // transform.Translate(transform.forward * speed * Time.deltaTime, Space.World);
        // transform.Translate(transform.up * test * Time.deltaTime, Space.World);
        if (!isStart)
        {
            // return;
        }
        transform.Rotate(new Vector3(0, 0, this.rotateSpeedZ));
    }

}