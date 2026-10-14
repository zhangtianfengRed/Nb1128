using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-03-10 21:09
/// </summary>
public class PlayerRedMgr : BaseMgr<PlayerRedMgr>, IMgr
{
    public event System.Action ChangeMoneyRed;// 改变金币

    public override void Init()
    {

    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeMoneyRed()
    {
        this.ChangeMoneyRed();
    }
    public Transform OnChangeFlickerRedObj(GameObject obj, bool isRed, Vector2 offect)
    {
        Transform img = this.OnChangeRedObj(obj, isRed, offect);
        if (isRed)
        {
            UIFlicker flicker = img.gameObject.GetComponent<UIFlicker>();
            if (flicker == null)
            {
                flicker = img.gameObject.AddComponent<UIFlicker>();
                flicker.Init();
            }
            flicker.Show();
        }
        else
        {

        }
        return img;
    }
    /// <summary>
    /// 
    /// </summary>
    public Transform OnChangeRedObj(GameObject obj, bool isRed, Vector2 offect)
    {
        Transform img = obj.transform.Find("red");
        if (isRed)
        {
            if (img == null)
            {
                img = this.AddRedImg(obj, offect).transform;
            }
            else
            {
                img.gameObject.SetActive(true);
            }
        }
        else
        {
            if (img != null)
            {
                img.gameObject.SetActive(false);
            }
        }
        return img;
    }
    /// <summary>
    /// 
    /// </summary>
    private GameObject AddRedImg(GameObject parent, Vector2 offect)
    {
        string url = "GUI/Icon/Notify_Point_Red";
        GameObject obj = UIMgr.Instance.AddImage(url, parent);
        Vector2 vector2 = parent.GetComponent<RectTransform>().rect.size;

        Vector3Utils.UILocalPosition(obj, vector2 / 2 + offect);
        obj.name = "red";
        return obj;
    }


    // public Transform OnChangeTaskTabPrompt(GameObject obj, bool isRed, Vector2 offect)
    // {
    //     Transform img = obj.transform.Find("TaskTabPrompt");

    //     TaskTabPrompt taskTabPrompt = null;
    //     if (img != null)
    //     {
    //         taskTabPrompt = img.GetComponent<TaskTabPrompt>();
    //     }
    //     if (isRed)
    //     {
    //         if (img == null)
    //         {
    //             taskTabPrompt = this.AddTaskTabPrompt(obj, offect);
    //         }
    //         else
    //         {
    //             // img.gameObject.SetActive(true);
    //         }
    //         taskTabPrompt.Show();
    //     }
    //     else
    //     {
    //         if (taskTabPrompt != null)
    //         {
    //             // img.gameObject.SetActive(false);
    //             taskTabPrompt.Hide();
    //         }
    //     }
    //     return img;
    // }

    // private TaskTabPrompt AddTaskTabPrompt(GameObject parent, Vector2 offect)
    // {
    //     string url = "Prefab/UI/Com/Other/TaskTabPromptUI";
    //     GameObject obj = UIMgr.Instance.AddPrefab(url, parent);
    //     Vector2 vector2 = parent.GetComponent<RectTransform>().rect.size;
    //     Vector3Utils.UILocalPosition(obj, vector2 / 2 + offect);
    //     obj.name = "TaskTabPrompt";

    //     TaskTabPrompt taskTabPrompt = obj.AddComponent<TaskTabPrompt>();
    //     taskTabPrompt.Init();
    //     return taskTabPrompt;
    // }

    // public Transform OnChangeHandPrompt(GameObject obj, bool isRed, Vector2 offect)
    // {
    //     Transform img = obj.transform.Find("HandPrompt");

    //     HandPrompt baseUI = null;
    //     if (img != null)
    //     {
    //         baseUI = img.GetComponent<HandPrompt>();
    //     }
    //     if (isRed && PlaceMgr.Instance.GetAllPlaceIncome() < (20))
    //     {
    //         if (img == null)
    //         {
    //             baseUI = this.AddHandPrompt(obj, offect);
    //         }
    //         else
    //         {
    //             // img.gameObject.SetActive(true);
    //         }
    //         baseUI.Show();
    //     }
    //     else
    //     {
    //         if (baseUI != null)
    //         {
    //             // img.gameObject.SetActive(false);
    //             baseUI.Hide();
    //         }
    //     }
    //     return img;
    // }
    // private HandPrompt AddHandPrompt(GameObject parent, Vector2 offect)
    // {
    //     string url = "Prefab/UI/Com/Other/HandPromptUI";
    //     GameObject obj = UIMgr.Instance.AddPrefab(url, parent);
    //     Vector2 vector2 = parent.GetComponent<RectTransform>().rect.size;
    //     Vector3Utils.UILocalPosition(obj, vector2 / 2 + offect);
    //     obj.name = "HandPrompt";

    //     HandPrompt baseUI = obj.AddComponent<HandPrompt>();
    //     baseUI.Init();
    //     return baseUI;
    // }

}