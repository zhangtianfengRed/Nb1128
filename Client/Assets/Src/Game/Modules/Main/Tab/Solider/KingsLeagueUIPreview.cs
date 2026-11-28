using System.Collections.Generic;
using KingsLeague;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Renders the actual replacement visual into a Canvas graphic. Shared by address so
/// repeated cards use one animated preview, and Mask/RectMask2D work normally.
/// No combat prefab or gameplay component is instantiated in the preview stage.
/// </summary>
public sealed class KingsLeagueUIPreview : MonoBehaviour
{
    private sealed class Stage
    {
        public GameObject root;
        public Camera camera;
        public RenderTexture texture;
        public int users;
        public int lastFrame = -1;
        public float nextRender;
        public int slot = -1;
        public bool reservedSlot;
        public bool failed;
        public bool disposed;
        public Vector2 cardVisibleSize;
        public float cardImageSize;
    }

    private static readonly Dictionary<string, Stage> stages = new Dictionary<string, Stage>();
    private static readonly HashSet<int> occupiedSlots = new HashSet<int>();
    private string key;
    private GameObject source;
    private RawImage image;
    private Stage stage;
    private bool cardProfile;
    private bool centerCard;
    private Vector2 cardArea;
    private Vector2 cardOrigin;

    public static bool IsMapped(int type)
    {
        return type >= 1001 && type <= 1026;
    }

    public static bool PrepareWorldPreview(GameObject root)
    {
        if (!KingsLeagueBattleAnimator.PreparePreview(root)) return false;
        foreach (var adapter in root.GetComponentsInChildren<KingsLeagueBattleAnimator>(true))
            adapter.SetTeam(true);
        return true;
    }

    public static GameObject Create(GameObject prefab, string address, Transform parent, Vector2 size, Vector2 offset, bool fitCard = false, bool centerCard = false, string cardLayoutKey = null)
    {
        if (prefab == null || parent == null) return null;
        var character = prefab.GetComponentInChildren<KingsLeagueCharacter>(true);
        if (character == null) return null;
        GameObject result = new GameObject("KingsLeagueUIPreview", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        try
        {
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
            if (fitCard)
            {
                // Card coordinates must inherit the card's own layout scale.
                rect.localScale = Vector3.one;
                rect.anchoredPosition = offset;
            }
            RawImage graphic = result.GetComponent<RawImage>();
            graphic.raycastTarget = false;
            // An unbound RawImage draws Unity's white fallback texture.
            graphic.enabled = false;
            KingsLeagueUIPreview preview = result.AddComponent<KingsLeagueUIPreview>();
            preview.key = fitCard ? address + (centerCard ? "|card-portrait-centered-v2" : "|card-portrait-v1") : address;
            if (fitCard && !string.IsNullOrEmpty(cardLayoutKey)) preview.key += "|" + cardLayoutKey;
            preview.cardProfile = fitCard;
            preview.centerCard = centerCard;
            preview.cardArea = size;
            preview.cardOrigin = offset;
            preview.source = character.gameObject;
            preview.image = graphic;
            // Inactive pooled views acquire when their parent is shown.
            if (preview.isActiveAndEnabled && !preview.Acquire())
            {
                result.SetActive(false);
                Destroy(result);
                return null;
            }
            return result;
        }
        catch
        {
            result.SetActive(false);
            Destroy(result);
            throw;
        }
    }

    // One readback per shared card stage, never per frame or card instance.
    // Camera-space alpha bounds discard the large transparent sprite quads.
    private static void FitCardStage(Stage target, Vector2 size)
    {
        target.cardImageSize = Mathf.Min(size.x, size.y);
        target.cardVisibleSize = Vector2.one * target.cardImageSize;
        RenderTexture previous = RenderTexture.active;
        Texture2D probe = null;
        try
        {
            target.camera.Render();
            RenderTexture.active = target.texture;
            probe = new Texture2D(256, 256, TextureFormat.RGBA32, false);
            probe.ReadPixels(new Rect(0f, 0f, 256f, 256f), 0, 0, false);
            probe.Apply(false, false);
            Color32[] pixels = probe.GetPixels32();
            int left = 256, right = -1, bottom = 256, top = -1;
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    if (pixels[y * 256 + x].a < 8) continue;
                    left = Mathf.Min(left, x); right = Mathf.Max(right, x);
                    bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y);
                }
            if (right < left || top < bottom) return;
            // One pixel outside each sampled edge accounts for raster quantization.
            float xMin = Mathf.Max(0, left - 1) / 256f;
            float yMin = Mathf.Max(0, bottom - 1) / 256f;
            float width = (Mathf.Min(256, right + 2) / 256f) - xMin;
            float height = (Mathf.Min(256, top + 2) / 256f) - yMin;
            float fit = Mathf.Min(size.x / 1.08f / width, size.y / 1.08f / height);
            float span = Mathf.Max(width, height) * 1.08f;
            float oldSpan = target.camera.orthographicSize * 2f;
            target.camera.transform.position += target.camera.transform.right * ((xMin + width * .5f - .5f) * oldSpan)
                + target.camera.transform.up * ((yMin + height * .5f - .5f) * oldSpan);
            target.camera.orthographicSize *= span;
            target.cardVisibleSize = new Vector2(width, height) * fit;
            target.cardImageSize = span * fit;
        }
        catch (System.Exception exception)
        {
            throw new System.InvalidOperationException("Role preview card framing failed.", exception);
        }
        finally
        {
            RenderTexture.active = previous;
            if (probe != null) Destroy(probe);
        }
    }

    private void OnEnable() { Acquire(); }
    private void OnDisable() { Release(); }
    private void OnDestroy() { Release(); }

    private Stage BuildStage()
    {
        Stage target = new Stage();
        try
        {
            // Validate the full skeleton/atlas before cloning enabled components.
            var definition = source.GetComponent<KingsLeagueCharacter>();
            if (definition != null) definition.Definition.GetSkeletonData();
            // Isolated from every live scene/UI camera without modifying project layers.
            target.root = new GameObject("__KingsLeaguePreviewStage");
            target.slot = 0;
            while (occupiedSlots.Contains(target.slot)) target.slot++;
            occupiedSlots.Add(target.slot);
            target.reservedSlot = true;
            target.root.transform.position = new Vector3(10000f + target.slot * 20f, 10000f, 0f);
            GameObject visual = Instantiate(source, target.root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            visual.SetActive(true);
            KingsLeagueBattleAnimator.PreparePreview(visual);
            foreach (var adapter in visual.GetComponentsInChildren<KingsLeagueBattleAnimator>(true))
            {
                adapter.SetTeam(key.IndexOf("Red_", System.StringComparison.OrdinalIgnoreCase) < 0);
                adapter.enabled = false;
            }
            SetLayer(visual.transform, 31);
            foreach (Animator animator in visual.GetComponentsInChildren<Animator>(true))
            {
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (animator.isActiveAndEnabled) animator.Update(0f);
            }
            if (cardProfile)
            {
                // The card portrait has its own frame; world ambience must not
                // determine its alpha bounds or cover neighboring UI elements.
                foreach (Renderer decoration in visual.GetComponentsInChildren<Renderer>(true))
                    if (decoration.name == "Shadow" || decoration.name == "Godray") decoration.enabled = false;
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
            cameraObject.transform.SetParent(target.root.transform, false);
            target.camera = cameraObject.GetComponent<Camera>();
            target.camera.enabled = false;
            target.camera.orthographic = true;
            target.camera.clearFlags = CameraClearFlags.SolidColor;
            target.camera.backgroundColor = Color.clear;
            target.camera.cullingMask = 1 << 31;
            target.camera.nearClipPlane = .01f;
            target.camera.farClipPlane = 20f;
            target.camera.allowHDR = false;
            target.camera.allowMSAA = false;
            target.camera.transform.position = bounds.center + new Vector3(0f, 0f, -6f);
            target.camera.transform.LookAt(bounds.center);
            target.camera.orthographicSize = Mathf.Max(.4f, Mathf.Max(bounds.size.y, bounds.size.x) * .72f);
            target.texture = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
            target.texture.name = "Kings League UI " + key;
            target.texture.Create();
            if (!target.texture.IsCreated()) throw new System.InvalidOperationException("Preview RenderTexture creation failed.");
            target.camera.targetTexture = target.texture;
            if (cardProfile) FitCardStage(target, size: cardArea);
            // Clear/render successfully before a shared stage or RawImage can see it.
            target.camera.Render();
            return target;
        }
        catch
        {
            DisposeStage(target);
            throw;
        }
    }

    private bool Acquire()
    {
        if (stage != null) return !stage.failed;
        if (source == null || image == null || !isActiveAndEnabled) return false;
        image.enabled = false;
        image.texture = null;
        Stage ready = null;
        if (!stages.TryGetValue(key, out ready))
        {
            try
            {
                ready = BuildStage();
                stages.Add(key, ready);
            }
            catch (System.Exception exception)
            {
                DisposeStage(ready);
                Debug.LogError("Role preview creation failed for " + key + ": " + exception);
                return false;
            }
        }
        if (ready.failed || ready.camera == null || ready.texture == null || !ready.texture.IsCreated())
        {
            ready.failed = true;
            stages.Remove(key);
            if (ready.users == 0) DisposeStage(ready);
            return false;
        }
        stage = ready;
        stage.users++;
        image.texture = stage.texture;
        if (cardProfile && stage.cardImageSize > 0f)
        {
            RectTransform rect = image.rectTransform;
            rect.sizeDelta = Vector2.one * stage.cardImageSize;
            rect.anchoredPosition = centerCard ? cardOrigin : cardOrigin + new Vector2(0f, stage.cardVisibleSize.y * .5f);
        }
        image.enabled = true;
        RenderStage();
        return stage != null;
    }

    private void LateUpdate() { RenderStage(); }

    private void RenderStage()
    {
        if (stage == null) return;
        if (stage.failed || stage.camera == null || stage.texture == null || !stage.texture.IsCreated())
        {
            stage.failed = true;
            Release();
            return;
        }
        if (stage.lastFrame == Time.frameCount || Time.unscaledTime < stage.nextRender) return;
        stage.lastFrame = Time.frameCount;
        stage.nextRender = Time.unscaledTime + 1f / 12f;
        try { stage.camera.Render(); }
        catch (System.Exception exception)
        {
            // Invalidate the shared stage once. Other users detach next frame.
            stage.failed = true;
            Debug.LogError("Role preview rendering failed for " + key + ": " + exception);
            Release();
        }
    }

    private void Release()
    {
        if (image != null)
        {
            image.enabled = false;
            image.texture = null;
        }
        if (stage == null) return;
        Stage old = stage;
        stage = null;
        if (--old.users > 0) return;
        Stage cached;
        if (stages.TryGetValue(key, out cached) && object.ReferenceEquals(cached, old)) stages.Remove(key);
        DisposeStage(old);
    }

    private static void DisposeStage(Stage target)
    {
        if (target == null || target.disposed) return;
        target.disposed = true;
        if (target.reservedSlot) occupiedSlots.Remove(target.slot);
        if (target.camera != null) target.camera.targetTexture = null;
        if (target.texture != null) { target.texture.Release(); Destroy(target.texture); }
        // Deactivate immediately: Destroy is deferred until end of frame.
        if (target.root != null) { target.root.SetActive(false); Destroy(target.root); }
    }

    private static void SetLayer(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++) SetLayer(root.GetChild(i), layer);
    }
}
