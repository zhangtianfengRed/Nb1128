
using UnityEngine;

public class JsonMgr : Singleton<JsonMgr>
{
    // private readonly string mPath = "crops";//路径

    //读取json
    public T ReadJsonData<T>(string JsonPath)
    {
        //获取json文件
        // string ta = GetTextForStreamingAssets(JsonPath);

        if (ResMgr.Instance == null)
        {
            Debug.LogError($"JsonMgr.ReadJsonData: ResMgr.Instance is null, path={JsonPath}");
            return default;
        }
        TextAsset ta = ResMgr.Instance.GetAssetCache<TextAsset>(JsonPath, "");
        if (ta == null)
        {
            Debug.LogError($"JsonMgr.ReadJsonData: TextAsset not found under Resources (path={JsonPath}). Add the json under Assets/Resources/{JsonPath}.json");
            return default;
        }
        if (string.IsNullOrEmpty(ta.text))
        {
            Debug.LogWarning($"JsonMgr.ReadJsonData: empty TextAsset, path={JsonPath}");
            return default;
        }

        T jsonDatas = JsonUtility.FromJson<T>(ta.text);
        //   Debug.Log(jsonDatas);
        // foreach (var item in jsonDatas.datas)
        // {
        //     Debug.Log(item.ModelPath);
        // }
        return jsonDatas;
        // MeteoriteVO[] MeteoriteVOs = JsonUtility.FromJson<MeteoriteVO[]>(JsonUtility.ToJson(ta));
        // GameLog.Log(MeteoriteVOs);
    }
}

