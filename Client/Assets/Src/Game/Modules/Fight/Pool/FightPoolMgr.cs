using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 战斗内对象池（角色/子弹/飘字）。
/// </summary>
public class FightPoolMgr : BaseMgr<FightPoolMgr>
{
    private const int DEFAULT_MAX_ROLE = 64;
    private const int DEFAULT_MAX_BULLET = 128;
    private const int DEFAULT_MAX_FLOATING_TEXT = 64;

    private readonly Dictionary<string, Stack<GameObject>> pools = new Dictionary<string, Stack<GameObject>>(128);
    private Transform sceneRoot;
    private Transform uiRoot;
    private bool initialized;

    public static string MakeKey(string prefabPath, string tag)
    {
        if (string.IsNullOrEmpty(tag)) return prefabPath;
        return prefabPath + "@" + tag;
    }

    public void EnsureInit()
    {
        if (!initialized)
        {
            CreateRoots();
            initialized = true;
        }
        else
        {
            TryAttachUiRoot();
        }
    }

    private void CreateRoots()
    {
        GameObject root = new GameObject("FightPoolRoot");
        sceneRoot = root.transform;

        GameObject ui = new GameObject("FightPoolUIRoot");
        uiRoot = ui.transform;
        TryAttachUiRoot();
    }

    private void TryAttachUiRoot()
    {
        if (uiRoot == null) return;
        if (GameUI.Instance == null || GameUI.Instance.sceneTip == null) return;
        if (uiRoot.parent != GameUI.Instance.sceneTip.transform)
        {
            uiRoot.SetParent(GameUI.Instance.sceneTip.transform, false);
        }
    }

    private Transform GetRoot(FightPoolCategory category)
    {
        if (category == FightPoolCategory.FloatingText)
        {
            TryAttachUiRoot();
            return uiRoot != null ? uiRoot : sceneRoot;
        }
        return sceneRoot;
    }

    private static int GetDefaultMax(FightPoolCategory category)
    {
        switch (category)
        {
            case FightPoolCategory.Role:
                return DEFAULT_MAX_ROLE;
            case FightPoolCategory.Bullet:
                return DEFAULT_MAX_BULLET;
            case FightPoolCategory.FloatingText:
                return DEFAULT_MAX_FLOATING_TEXT;
            default:
                return -1;
        }
    }

    public GameObject Spawn(
        string poolKey,
        string prefabPath,
        Transform parent,
        FightPoolCategory category,
        bool worldPositionStays = false,
        int maxCache = -1,
        bool activate = true)
    {
        EnsureInit();
        if (string.IsNullOrEmpty(poolKey)) poolKey = prefabPath;

        if (!pools.TryGetValue(poolKey, out Stack<GameObject> stack))
        {
            stack = new Stack<GameObject>(8);
            pools[poolKey] = stack;
        }

        GameObject go = null;
        while (stack.Count > 0 && go == null)
        {
            go = stack.Pop();
        }

        if (go == null)
        {
            GameObject prefab = ResMgr.Instance.GetAssetCache<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError("[FightPoolMgr] Missing prefab: " + prefabPath);
                return null;
            }
            go = GameObject.Instantiate(prefab);
            go.name = prefab.name;
        }

        FightPoolToken token = go.GetComponent<FightPoolToken>();
        if (token == null) token = go.AddComponent<FightPoolToken>();
        token.poolKey = poolKey;
        token.category = category;
        token.maxCache = maxCache > 0 ? maxCache : GetDefaultMax(category);

        if (!token.hasInitialTransform)
        {
            token.hasInitialTransform = true;
            token.initialLocalPosition = go.transform.localPosition;
            token.initialLocalRotation = go.transform.localRotation;
            token.initialLocalScale = go.transform.localScale;
        }

        Transform tf = go.transform;
        if (parent != null)
        {
            tf.SetParent(parent, worldPositionStays);
        }
        else
        {
            tf.SetParent(GetRoot(category), false);
        }

        if (!worldPositionStays)
        {
            ResetToInitialTransform(tf, token);
        }

        // 先在“未激活”阶段把 Transform/骨骼兜底还原，避免 OnEnable/脚本在错误姿态下启动
        if (category == FightPoolCategory.Role)
        {
            // 角色：兜底重置 body 的初始姿态，避免上回合翻转/动画残留影响下一次复用
            ResetBodyIfNeeded(tf, token);
            // 骨骼兜底：die 动画可能写了 bone_1，但 idle 不写 => 仅 Rebind/Play idle 也恢复不了
            ResetBonesIfNeeded(tf, token);
        }
        else if (category == FightPoolCategory.Bullet)
        {
            // 子弹兜底：复用时可能残留 renderer/trail/particle 状态导致不可见
            ResetRenderState(tf);
        }

        // 再按需求激活/关闭（Animator.Update(0) 必须在激活对象上调用）
        go.SetActive(activate);

        // 角色：激活后立刻 Rebind + Update(0)，确保本帧姿态/参数落地（避免“躺地 idle”回归）
        if (activate && category == FightPoolCategory.Role)
        {
            ResetAnimators(tf);
            // Animator.Update(0) 可能不覆盖 bone_1（曲线缺失），再补一次骨骼兜底确保最终姿态正确
            ResetBonesIfNeeded(tf, token);
        }

        return go;
    }

    public void Despawn(GameObject go)
    {
        if (go == null) return;
        EnsureInit();

        // 关键兜底：战斗结束后（FightMgr.data.isStart=false），仍可能有“晚到”的回收回调触发 Despawn（例如死亡延迟回收）。
        // 若此时继续把对象塞回池，会导致下一局 Spawn 复用到上一局的实例，并且更容易出现依赖资源已卸载（AnimatorController=null）等问题。
        // 因此：战斗不在进行中时，直接销毁对象，不进入池。
        if (!IsFightRunning())
        {
            GameObject.Destroy(go);
            return;
        }

        FightPoolToken token = go.GetComponent<FightPoolToken>();
        if (token == null || string.IsNullOrEmpty(token.poolKey))
        {
            GameObject.Destroy(go);
            return;
        }

        if (!pools.TryGetValue(token.poolKey, out Stack<GameObject> stack))
        {
            stack = new Stack<GameObject>(8);
            pools[token.poolKey] = stack;
        }

        int maxCache = token.maxCache > 0 ? token.maxCache : GetDefaultMax(token.category);
        if (maxCache >= 0 && stack.Count >= maxCache)
        {
            GameObject.Destroy(go);
            return;
        }

        go.SetActive(false);
        Transform root = GetRoot(token.category);
        if (root != null)
        {
            go.transform.SetParent(root, false);
        }
        stack.Push(go);
    }

    private static bool IsFightRunning()
    {
        try
        {
            var fm = FightMgr.Instance;
            if (fm == null || fm.data == null) return false;
            return fm.data.isStart;
        }
        catch
        {
            return false;
        }
    }

    public void ClearAll(bool destroy = true)
    {
        foreach (var kv in pools)
        {
            Stack<GameObject> stack = kv.Value;
            while (stack.Count > 0)
            {
                GameObject go = stack.Pop();
                if (go == null) continue;
                if (destroy)
                {
                    GameObject.Destroy(go);
                }
                else
                {
                    go.SetActive(false);
                }
            }
        }
        pools.Clear();
    }

    private static void ResetToInitialTransform(Transform tf, FightPoolToken token)
    {
        if (token != null && token.hasInitialTransform)
        {
            tf.localPosition = token.initialLocalPosition;
            tf.localRotation = token.initialLocalRotation;
            tf.localScale = token.initialLocalScale;
        }
        else
        {
            tf.localPosition = Vector3.zero;
            tf.localRotation = Quaternion.identity;
            tf.localScale = Vector3.one;
        }
    }

    private static void ResetBodyIfNeeded(Transform root, FightPoolToken token)
    {
        if (root == null || token == null) return;
        Transform body = root.Find("body");
        if (body == null) return;

        if (!token.hasInitialBodyTransform)
        {
            token.hasInitialBodyTransform = true;
            token.initialBodyLocalScale = body.localScale;
            token.initialBodyLocalEulerAngles = body.localEulerAngles;
        }

        body.localScale = token.initialBodyLocalScale;
        body.localEulerAngles = token.initialBodyLocalEulerAngles;
    }

    private static void ResetAnimators(Transform root)
    {
        if (root == null) return;
        Animator[] anims = root.GetComponentsInChildren<Animator>(true);
        if (anims == null || anims.Length == 0) return;
        for (int i = 0; i < anims.Length; i++)
        {
            Animator a = anims[i];
            if (a == null) continue;
            if (a.runtimeAnimatorController == null) continue;
            try
            {
                a.Rebind();
                // 注意：Unity 不允许对 inactive 的 Animator 调用 Update，会直接报错（且不是异常，try/catch 挡不住）。
                if (a.isActiveAndEnabled)
                {
                    a.Update(0f);
                }
            }
            catch
            {
                // ignore
            }
        }
    }

    private static void ResetRenderState(Transform root)
    {
        if (root == null) return;

        // 1) Renderer：确保开启 + 恢复可见性
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers != null)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                r.enabled = true;
            }
        }

        // 2) SpriteRenderer：恢复 alpha（常见：被打成透明后不还原）
        var srs = root.GetComponentsInChildren<SpriteRenderer>(true);
        if (srs != null)
        {
            for (int i = 0; i < srs.Length; i++)
            {
                var sr = srs[i];
                if (sr == null) continue;
                Color c = sr.color;
                c.a = 1f;
                sr.color = c;
                sr.enabled = true;
            }
        }

        // 3) TrailRenderer：清空上一发的轨迹
        var trails = root.GetComponentsInChildren<TrailRenderer>(true);
        if (trails != null)
        {
            for (int i = 0; i < trails.Length; i++)
            {
                var tr = trails[i];
                if (tr == null) continue;
                tr.Clear();
                tr.emitting = true;
                tr.enabled = true;
            }
        }

        // 4) ParticleSystem：清空并重新播放（若 prefab 依赖粒子显示）
        var ps = root.GetComponentsInChildren<ParticleSystem>(true);
        if (ps != null)
        {
            for (int i = 0; i < ps.Length; i++)
            {
                var p = ps[i];
                if (p == null) continue;
                p.Clear(true);
                p.Play(true);
            }
        }
    }

    private static void ResetBonesIfNeeded(Transform root, FightPoolToken token)
    {
        if (root == null || token == null) return;

        CacheBonePoseIfNeeded(root, token);
        if (!token.hasInitialBonePose || token.boneTransforms == null) return;

        int n = token.boneTransforms.Length;
        for (int i = 0; i < n; i++)
        {
            Transform t = token.boneTransforms[i];
            if (t == null) continue;
            // 还原为初始姿态（local）
            t.localPosition = token.boneLocalPos[i];
            t.localRotation = token.boneLocalRot[i];
            t.localScale = token.boneLocalScale[i];
        }
    }

    private static void CacheBonePoseIfNeeded(Transform root, FightPoolToken token)
    {
        if (token.hasInitialBonePose) return;

        // 1) 找到 bone_1
        Transform bone1 = FindChildByName(root, "bone_1");
        if (bone1 == null)
        {
            // 没有骨骼节点就不缓存
            token.hasInitialBonePose = true;
            token.boneRoot = null;
            token.boneTransforms = null;
            token.boneLocalPos = null;
            token.boneLocalRot = null;
            token.boneLocalScale = null;
            return;
        }

        // 2) 约定：bone_1 就是 2D 骨骼根节点，以它为准（只缓存/还原其子树）
        Transform boneRoot = bone1;
        token.boneRoot = boneRoot;

        // 3) 缓存该子树下所有 Transform（含自身）
        Transform[] list = boneRoot.GetComponentsInChildren<Transform>(true);
        token.boneTransforms = list;
        int n = list != null ? list.Length : 0;
        token.boneLocalPos = new Vector3[n];
        token.boneLocalRot = new Quaternion[n];
        token.boneLocalScale = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            Transform t = list[i];
            if (t == null) continue;
            token.boneLocalPos[i] = t.localPosition;
            token.boneLocalRot[i] = t.localRotation;
            token.boneLocalScale[i] = t.localScale;
        }

        token.hasInitialBonePose = true;
    }

    private static Transform FindChildByName(Transform root, string name)
    {
        if (root == null || string.IsNullOrEmpty(name)) return null;
        // 先用 Find（直系路径），失败再递归
        Transform direct = root.Find(name);
        if (direct != null) return direct;

        int childCount = root.childCount;
        for (int i = 0; i < childCount; i++)
        {
            Transform c = root.GetChild(i);
            if (c == null) continue;
            if (c.name == name) return c;
            Transform r = FindChildByName(c, name);
            if (r != null) return r;
        }
        return null;
    }
}
