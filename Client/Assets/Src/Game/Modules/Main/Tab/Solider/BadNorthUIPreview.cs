using System.Collections.Generic;
using BadNorthReusable;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Renders the actual replacement visual into a Canvas graphic. Shared by address so
/// repeated cards use one animated preview, and Mask/RectMask2D work normally.
/// No combat prefab or gameplay component is instantiated in the preview stage.
/// </summary>
public sealed class BadNorthUIPreview : MonoBehaviour
{
    private sealed class Stage
    {
        public GameObject root;
        public Camera camera;
        public RenderTexture texture;
        public int users;
        public int lastFrame = -1;
        public float nextRender;
        public int slot;
    }

    private static readonly Dictionary<string, Stage> stages = new Dictionary<string, Stage>();
    private static readonly HashSet<int> occupiedSlots = new HashSet<int>();
    private string key;
    private GameObject source;
    private RawImage image;
    private Stage stage;

    public static bool IsMapped(int type)
    {
        return type >= 1001 && type <= 1026;
    }

    public static bool PrepareWorldPreview(GameObject root)
    {
        if (KingsLeague.KingsLeagueBattleAnimator.PreparePreview(root))
        {
            foreach (var adapter in root.GetComponentsInChildren<KingsLeague.KingsLeagueBattleAnimator>(true))
                adapter.SetTeam(true);
            return true;
        }
        if (!BadNorthBattleAnimator.PreparePreview(root)) return false;
        BattleUnitTint tint = root.GetComponent<BattleUnitTint>();
        if (tint == null) tint = root.AddComponent<BattleUnitTint>();
        tint.Apply(true);
        foreach (BadNorthBattleAnimator adapter in root.GetComponentsInChildren<BadNorthBattleAnimator>(true))
            adapter.enabled = false;
        foreach (Animator animator in root.GetComponentsInChildren<Animator>(true))
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            if (animator.isActiveAndEnabled) animator.Update(0f);
        }
        return true;
    }

    public static GameObject Create(GameObject prefab, string address, Transform parent, Vector2 size, Vector2 offset)
    {
        if (prefab == null || parent == null) return null;
        BadNorthCharacter character = prefab.GetComponentInChildren<BadNorthCharacter>(true);
        var kingsLeagueCharacter = prefab.GetComponentInChildren<KingsLeague.KingsLeagueCharacter>(true);
        if (character == null && kingsLeagueCharacter == null) return null;
        GameObject result = new GameObject("BadNorthUIPreview", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        result.layer = parent.gameObject.layer;
        RectTransform rect = result.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
        // Callers pass pixels even where the legacy world-model slot is scaled 150/200x.
        Vector3 parentScale = parent.lossyScale;
        Canvas canvas = parent.GetComponentInParent<Canvas>();
        Vector3 canvasScale = canvas != null ? canvas.transform.lossyScale : Vector3.one;
        rect.localScale = new Vector3(canvasScale.x / Mathf.Max(.00001f, Mathf.Abs(parentScale.x)),
            canvasScale.y / Mathf.Max(.00001f, Mathf.Abs(parentScale.y)), 1f);
        rect.anchoredPosition = Vector2.Scale(offset, new Vector2(rect.localScale.x, rect.localScale.y));
        RawImage graphic = result.GetComponent<RawImage>();
        graphic.raycastTarget = false;
        BadNorthUIPreview preview = result.AddComponent<BadNorthUIPreview>();
        preview.key = address;
        preview.source = kingsLeagueCharacter != null ? kingsLeagueCharacter.gameObject : character.gameObject;
        preview.image = graphic;
        preview.Acquire();
        return result;
    }

    private void OnEnable() { Acquire(); }
    private void OnDisable() { Release(); }
    private void OnDestroy() { Release(); }

    private void Acquire()
    {
        if (stage != null || source == null || image == null || !isActiveAndEnabled) return;
        if (!stages.TryGetValue(key, out stage))
        {
            stage = new Stage();
            // Isolated from every live scene/UI camera without modifying project layers.
            stage.root = new GameObject("__BadNorthPreviewStage");
            while (occupiedSlots.Contains(stage.slot)) stage.slot++;
            occupiedSlots.Add(stage.slot);
            stage.root.transform.position = new Vector3(10000f + stage.slot * 20f, 10000f, 0f);
            GameObject visual = Instantiate(source, stage.root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = source.GetComponent<BadNorthCuratedVisual>() != null
                ? source.transform.localScale / BadNorthCuratedVisual.BattleNormalization : Vector3.one;
            visual.SetActive(true);
            bool kingsLeague = KingsLeague.KingsLeagueBattleAnimator.PreparePreview(visual);
            if (!kingsLeague) BadNorthBattleAnimator.PreparePreview(visual);
            foreach (var adapter in visual.GetComponentsInChildren<KingsLeague.KingsLeagueBattleAnimator>(true))
            {
                adapter.SetTeam(key.IndexOf("Red_", System.StringComparison.OrdinalIgnoreCase) < 0);
                adapter.enabled = false;
            }
            // Preview has no combat owner. Its adapter must never tick choreography.
            foreach (BadNorthBattleAnimator adapter in visual.GetComponentsInChildren<BadNorthBattleAnimator>(true))
                adapter.enabled = false;
            BattleUnitTint tint = visual.GetComponent<BattleUnitTint>();
            if (tint == null) tint = visual.AddComponent<BattleUnitTint>();
            tint.Apply(key.IndexOf("Red_", System.StringComparison.OrdinalIgnoreCase) < 0);
            SetLayer(visual.transform, 31);
            foreach (Animator animator in visual.GetComponentsInChildren<Animator>(true))
            {
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (animator.isActiveAndEnabled) animator.Update(0f);
            }
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
            Bounds bounds = new Bounds(visual.transform.position, Vector3.one);
            bool found = false;
            foreach (Renderer renderer in renderers)
            {
                if (!renderer.enabled) continue;
                if (!found) { bounds = renderer.bounds; found = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            GameObject cameraObject = new GameObject("PreviewCamera", typeof(Camera));
            cameraObject.transform.SetParent(stage.root.transform, false);
            stage.camera = cameraObject.GetComponent<Camera>();
            stage.camera.enabled = false;
            stage.camera.orthographic = true;
            stage.camera.clearFlags = CameraClearFlags.SolidColor;
            stage.camera.backgroundColor = Color.clear;
            stage.camera.cullingMask = 1 << 31;
            stage.camera.nearClipPlane = .01f;
            stage.camera.farClipPlane = 20f;
            stage.camera.allowHDR = false;
            stage.camera.allowMSAA = false;
            stage.camera.transform.position = bounds.center + new Vector3(0f, kingsLeague ? 0f : 1.8f, -6f);
            stage.camera.transform.LookAt(bounds.center);
            stage.camera.orthographicSize = Mathf.Max(.4f, Mathf.Max(bounds.size.y, bounds.size.x) * .72f);
            stage.texture = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
            stage.texture.name = "BadNorth UI " + key;
            stage.texture.Create();
            stage.camera.targetTexture = stage.texture;
            stages.Add(key, stage);
        }
        stage.users++;
        image.texture = stage.texture;
        RenderStage();
    }

    private void LateUpdate() { RenderStage(); }

    private void RenderStage()
    {
        if (stage == null || stage.lastFrame == Time.frameCount || Time.unscaledTime < stage.nextRender) return;
        stage.lastFrame = Time.frameCount;
        stage.nextRender = Time.unscaledTime + 1f / 12f;
        stage.camera.Render();
    }

    private void Release()
    {
        if (stage == null) return;
        Stage old = stage;
        stage = null;
        if (image != null) image.texture = null;
        if (--old.users > 0) return;
        stages.Remove(key);
        occupiedSlots.Remove(old.slot);
        if (old.camera != null) old.camera.targetTexture = null;
        if (old.texture != null) { old.texture.Release(); Destroy(old.texture); }
        // Deactivate immediately: Destroy is deferred until end of frame.
        if (old.root != null) { old.root.SetActive(false); Destroy(old.root); }
    }

    private static void SetLayer(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++) SetLayer(root.GetChild(i), layer);
    }
}
