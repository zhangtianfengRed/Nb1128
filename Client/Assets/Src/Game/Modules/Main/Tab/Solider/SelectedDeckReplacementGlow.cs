using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>
/// 候选卡进入替换态时的蓝色轮廓与真实 UI 粒子环绕。
/// 轮廓采样卡框 Sprite Alpha；两组独立 Image 粒子沿拟合卡框的闭合路径持续移动。
/// </summary>
public sealed class SelectedDeckReplacementGlow : MonoBehaviour
{
    private const string GlowRootName = "SelectedDeckReplacementGlow";
    private const string ParticleRootName = "ParticleRoot";
    private const string GlowMaterialPath = "Material/SelectedDeckReplacementGlow";
    private const string ParticleShaderPath = "Material/SelectedDeckGlowParticle";
    private const float GlowPadding = 16f;
    private const float OrbitSpeed = 0.34f;
    private const float TailPhaseLag = 0.014f;
    private const int TrailCount = 5;
    private const int ParticleGroupCount = 2;
    private const int ParticleCount = ParticleGroupCount * (TrailCount + 1);

    // 顺时针拟合 img_yx_lb.png 的 Alpha 外形。路径按实际 UI 宽高重新计算段长，
    // 因此普通卡和英雄卡即使 RectTransform 尺寸不同也保持匀速。
    private static readonly Vector2[] NormalizedPath =
    {
        new Vector2(0.50f, 1.00f), new Vector2(0.54f, 0.98f),
        new Vector2(0.63f, 0.96f), new Vector2(0.71f, 0.94f),
        new Vector2(0.76f, 0.92f), new Vector2(0.83f, 0.88f),
        new Vector2(0.93f, 0.85f), new Vector2(0.985f, 0.81f),
        new Vector2(1.00f, 0.76f), new Vector2(1.00f, 0.13f),
        new Vector2(0.99f, 0.06f), new Vector2(0.93f, 0.00f),
        new Vector2(0.07f, 0.00f), new Vector2(0.01f, 0.06f),
        new Vector2(0.00f, 0.13f), new Vector2(0.00f, 0.76f),
        new Vector2(0.015f, 0.81f), new Vector2(0.07f, 0.85f),
        new Vector2(0.17f, 0.88f), new Vector2(0.24f, 0.92f),
        new Vector2(0.29f, 0.94f), new Vector2(0.37f, 0.96f),
        new Vector2(0.46f, 0.98f)
    };

    private sealed class ParticleState
    {
        public RectTransform Rect;
        public Image Image;
        public float BasePhase;
        public float Speed;
        public float Size;
        public float Stretch;
        public float Alpha;
        public float OutwardOffset;
        public float FlickerSpeed;
        public float FlickerPhase;
    }

    private readonly ParticleState[] particles = new ParticleState[ParticleCount];
    private readonly float[] segmentLengths = new float[NormalizedPath.Length];
    private CanvasGroup canvasGroup;
    private Image glowImage;
    private Material runtimeMaterial;
    private Material runtimeParticleMaterial;
    private RectTransform glowRect;
    private RectTransform particleRoot;
    private RectTransform cardFrameRect;
    private Image cardFrameImage;
    private Vector2 cachedPathSize = new Vector2(-1f, -1f);
    private float totalPathLength;
    private bool loggedMissingCardFrame;
    private bool loggedMissingGlowMaterial;
    private bool loggedMissingParticleShader;
    private bool requestedActive;

    private void Awake()
    {
        this.BuildIfNeeded();
        this.SetActive(false);
    }

    private void Update()
    {
        this.BuildIfNeeded();
        this.RefreshCardFrameBinding();
        if (this.canvasGroup == null || !this.canvasGroup.gameObject.activeSelf) return;

        this.SyncToCardFrame();
        if (this.runtimeMaterial != null) this.runtimeMaterial.SetFloat("_GlowTime", Time.unscaledTime);
        this.UpdateParticles(Time.unscaledTime);
    }

    private void OnDestroy()
    {
        if (this.runtimeMaterial != null)
        {
            Destroy(this.runtimeMaterial);
            this.runtimeMaterial = null;
        }

        if (this.runtimeParticleMaterial != null)
        {
            Destroy(this.runtimeParticleMaterial);
            this.runtimeParticleMaterial = null;
        }
    }

    public void SetActive(bool active)
    {
        // 先保存调用方意图：Resources 暂时不可用时先隐藏，后续构建成功会自动恢复请求态。
        this.requestedActive = active;
        this.BuildIfNeeded();
        // 对象池刷新英雄/兵种状态时会切换 Bg (2) / Bg (1)，必须在本帧重绑。
        this.RefreshCardFrameBinding();
        this.SyncToCardFrame();
        this.ApplyRequestedVisibility(true);
    }

    private void BuildIfNeeded()
    {
        if (this.IsBuildReady()) return;

        Image activeFrame = this.ResolveActiveCardFrame();
        if (activeFrame != null)
        {
            this.cardFrameImage = activeFrame;
            this.cardFrameRect = activeFrame.rectTransform;
        }
        if (this.cardFrameRect == null)
        {
            if (!this.loggedMissingCardFrame)
            {
                Debug.LogError("SelectedDeckReplacementGlow 找不到 Bg/Bg (1) 卡框。");
                this.loggedMissingCardFrame = true;
            }
            return;
        }
        this.loggedMissingCardFrame = false;

        if (this.glowRect == null)
        {
            Transform old = this.transform.Find(GlowRootName) ?? this.cardFrameRect.parent.Find(GlowRootName);
            GameObject rootObject = old != null
                ? old.gameObject
                : new GameObject(GlowRootName, typeof(RectTransform), typeof(CanvasRenderer), typeof(CanvasGroup), typeof(Image));
            this.glowRect = rootObject.GetComponent<RectTransform>();
        }
        GameObject root = this.glowRect.gameObject;
        if (this.glowRect.parent != this.cardFrameRect.parent) this.glowRect.SetParent(this.cardFrameRect.parent, false);

        this.RemoveLegacyRectangleEdges(root.transform);
        if (this.canvasGroup == null) this.canvasGroup = root.GetComponent<CanvasGroup>() ?? root.AddComponent<CanvasGroup>();
        this.canvasGroup.blocksRaycasts = false;
        this.canvasGroup.interactable = false;
        if (this.glowImage == null) this.glowImage = root.GetComponent<Image>() ?? root.AddComponent<Image>();
        this.glowImage.sprite = this.cardFrameImage.sprite;
        this.glowImage.type = Image.Type.Simple;
        this.glowImage.preserveAspect = false;
        this.glowImage.raycastTarget = false;
        this.glowImage.color = Color.white;
        this.glowImage.maskable = true;

        if (this.runtimeMaterial == null)
        {
            Material template = Resources.Load<Material>(GlowMaterialPath);
            if (template == null)
            {
                if (!this.loggedMissingGlowMaterial)
                {
                    Debug.LogError("SelectedDeckReplacementGlow 缺少 Resources/Material/SelectedDeckReplacementGlow 材质。");
                    this.loggedMissingGlowMaterial = true;
                }
                this.glowImage.enabled = false;
                return;
            }

            this.loggedMissingGlowMaterial = false;
            this.runtimeMaterial = new Material(template)
            {
                name = "SelectedDeckReplacementGlow (Runtime)",
                hideFlags = HideFlags.DontSave
            };
        }
        this.glowImage.material = this.runtimeMaterial;

        if (this.runtimeParticleMaterial == null)
        {
            Shader particleShader = Resources.Load<Shader>(ParticleShaderPath);
            if (particleShader == null)
            {
                if (!this.loggedMissingParticleShader)
                {
                    Debug.LogError("SelectedDeckReplacementGlow 缺少 Resources/Material/SelectedDeckGlowParticle Shader。");
                    this.loggedMissingParticleShader = true;
                }
                return;
            }

            this.loggedMissingParticleShader = false;
            this.runtimeParticleMaterial = new Material(particleShader)
            {
                name = "SelectedDeckGlowParticle (Runtime Shared)",
                hideFlags = HideFlags.DontSave
            };
        }

        if (!this.IsParticlePoolReady()) this.BuildParticlePool(root.transform);
        if (!this.IsParticlePoolReady()) return;

        for (int i = 0; i < this.particles.Length; i++)
        {
            if (this.particles[i].Image.material != this.runtimeParticleMaterial)
            {
                this.particles[i].Image.material = this.runtimeParticleMaterial;
            }
        }

        this.glowImage.enabled = true;
        this.SyncToCardFrame();
        // 仅在本次由未完成转为完整 ready 时自动兑现之前保存的显示请求；
        // ready 后 BuildIfNeeded 会直接早退，不会每帧重复切换 GameObject 激活状态。
        this.ApplyRequestedVisibility(false);
    }

    private void ApplyRequestedVisibility(bool updateParticles)
    {
        if (this.canvasGroup == null) return;

        bool ready = this.glowImage != null && this.glowImage.sprite != null && this.IsBuildReady();
        bool shouldBeActive = this.requestedActive && ready;
        GameObject root = this.canvasGroup.gameObject;
        if (root.activeSelf != shouldBeActive) root.SetActive(shouldBeActive);
        if (shouldBeActive && updateParticles) this.UpdateParticles(Time.unscaledTime);
    }

    private bool IsBuildReady()
    {
        return this.canvasGroup != null
            && this.glowImage != null
            && this.runtimeMaterial != null
            && this.runtimeParticleMaterial != null
            && this.IsParticlePoolReady();
    }

    private bool IsParticlePoolReady()
    {
        if (this.particleRoot == null) return false;
        for (int i = 0; i < this.particles.Length; i++)
        {
            ParticleState particle = this.particles[i];
            if (particle == null || particle.Rect == null || particle.Image == null) return false;
        }
        return true;
    }

    private void BuildParticlePool(Transform root)
    {
        Transform existingRoot = root.Find(ParticleRootName);
        GameObject particleRootObject = existingRoot != null
            ? existingRoot.gameObject
            : new GameObject(ParticleRootName, typeof(RectTransform), typeof(CanvasGroup));
        this.particleRoot = particleRootObject.GetComponent<RectTransform>();
        this.particleRoot.SetParent(root, false);
        this.particleRoot.anchorMin = Vector2.zero;
        this.particleRoot.anchorMax = Vector2.one;
        this.particleRoot.pivot = Vector2.one * 0.5f;
        this.particleRoot.offsetMin = Vector2.zero;
        this.particleRoot.offsetMax = Vector2.zero;
        this.particleRoot.localScale = Vector3.one;
        this.particleRoot.localRotation = Quaternion.identity;
        this.particleRoot.SetAsLastSibling();

        CanvasGroup particleCanvasGroup = particleRootObject.GetComponent<CanvasGroup>() ?? particleRootObject.AddComponent<CanvasGroup>();
        particleCanvasGroup.blocksRaycasts = false;
        particleCanvasGroup.interactable = false;

        for (int group = 0; group < ParticleGroupCount; group++)
        {
            for (int trailIndex = 0; trailIndex <= TrailCount; trailIndex++)
            {
                int particleIndex = group * (TrailCount + 1) + trailIndex;
                string particleName = "OrbitParticle_" + particleIndex;
                Transform existingParticle = this.particleRoot.Find(particleName);
                GameObject particleObject = existingParticle != null
                    ? existingParticle.gameObject
                    : new GameObject(particleName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                RectTransform rect = particleObject.GetComponent<RectTransform>();
                rect.SetParent(this.particleRoot, false);
                rect.anchorMin = Vector2.one * 0.5f;
                rect.anchorMax = Vector2.one * 0.5f;
                rect.pivot = Vector2.one * 0.5f;
                rect.localScale = Vector3.one;

                Image particleImage = particleObject.GetComponent<Image>() ?? particleObject.AddComponent<Image>();
                particleImage.sprite = null;
                particleImage.type = Image.Type.Simple;
                particleImage.raycastTarget = false;
                particleImage.maskable = true;
                particleImage.material = this.runtimeParticleMaterial;

                bool isHead = trailIndex == 0;
                float fade = 1f - trailIndex / (TrailCount + 0.5f);
                float seed = group * 11.7f + trailIndex * 3.91f;
                this.particles[particleIndex] = new ParticleState
                {
                    Rect = rect,
                    Image = particleImage,
                    BasePhase = group * 0.5f - trailIndex * TailPhaseLag,
                    Speed = OrbitSpeed,
                    Size = isHead ? 22f : Mathf.Lerp(7f, 16f, fade),
                    Stretch = isHead ? 1.15f : Mathf.Lerp(1.15f, 1.75f, fade),
                    Alpha = isHead ? 1f : 0.74f * fade * fade,
                    OutwardOffset = isHead ? 3.5f : Mathf.Lerp(1.5f, 3f, fade),
                    FlickerSpeed = 4.2f + Mathf.Repeat(seed * 0.37f, 1.4f),
                    FlickerPhase = seed
                };
            }
        }
    }

    private Image ResolveActiveCardFrame()
    {
        Image heroFrame = this.transform.Find("Bg/Bg (2)")?.GetComponent<Image>();
        if (heroFrame != null && heroFrame.gameObject.activeSelf) return heroFrame;

        Image normalFrame = this.transform.Find("Bg/Bg (1)")?.GetComponent<Image>();
        return normalFrame != null && normalFrame.gameObject.activeSelf ? normalFrame : null;
    }

    private void RefreshCardFrameBinding()
    {
        Image activeFrame = this.ResolveActiveCardFrame();
        if (activeFrame == null || this.glowRect == null) return;

        bool frameChanged = activeFrame != this.cardFrameImage;
        bool parentChanged = this.glowRect.parent != activeFrame.rectTransform.parent;
        bool spriteChanged = this.glowImage != null && this.glowImage.sprite != activeFrame.sprite;
        this.cardFrameImage = activeFrame;
        this.cardFrameRect = activeFrame.rectTransform;
        if (parentChanged) this.glowRect.SetParent(this.cardFrameRect.parent, false);
        if (this.glowImage != null && (frameChanged || spriteChanged)) this.glowImage.sprite = activeFrame.sprite;
        if (frameChanged || spriteChanged || parentChanged) this.SyncToCardFrame();
    }

    private void SyncToCardFrame()
    {
        if (this.glowRect == null || this.cardFrameRect == null) return;

        this.glowRect.anchorMin = this.cardFrameRect.anchorMin;
        this.glowRect.anchorMax = this.cardFrameRect.anchorMax;
        this.glowRect.pivot = this.cardFrameRect.pivot;
        Vector2 padding = Vector2.one * GlowPadding;
        this.glowRect.anchoredPosition = this.cardFrameRect.anchoredPosition
            + Vector2.Scale(this.cardFrameRect.pivot * 2f - Vector2.one, padding);
        this.glowRect.sizeDelta = this.cardFrameRect.sizeDelta + padding * 2f;
        this.glowRect.localScale = this.cardFrameRect.localScale;
        this.glowRect.localRotation = this.cardFrameRect.localRotation;
        this.UpdateMaterialGeometry();
        this.EnsurePathLengths(this.cardFrameRect.rect.size);
        this.glowRect.SetSiblingIndex(this.cardFrameRect.GetSiblingIndex() + 1);
        if (this.particleRoot != null) this.particleRoot.SetAsLastSibling();
    }

    private void UpdateMaterialGeometry()
    {
        Sprite sprite = this.cardFrameImage != null ? this.cardFrameImage.sprite : null;
        if (this.runtimeMaterial == null || sprite == null || this.cardFrameRect == null) return;

        Vector4 outerUv = DataUtility.GetOuterUV(sprite);
        this.runtimeMaterial.SetVector("_SpriteUVRect", new Vector4(outerUv.x, outerUv.y, outerUv.z - outerUv.x, outerUv.w - outerUv.y));
        Vector2 spritePixels = sprite.rect.size;
        this.runtimeMaterial.SetVector("_SourceSize", new Vector4(Mathf.Max(1f, spritePixels.x), Mathf.Max(1f, spritePixels.y), 0f, 0f));

        Vector2 sourceUiSize = this.cardFrameRect.rect.size;
        sourceUiSize.x = Mathf.Max(1f, sourceUiSize.x);
        sourceUiSize.y = Mathf.Max(1f, sourceUiSize.y);
        Vector2 uvScale = new Vector2((sourceUiSize.x + GlowPadding * 2f) / sourceUiSize.x, (sourceUiSize.y + GlowPadding * 2f) / sourceUiSize.y);
        Vector2 uvOffset = new Vector2(-GlowPadding / sourceUiSize.x, -GlowPadding / sourceUiSize.y);
        this.runtimeMaterial.SetVector("_GlowUVScaleOffset", new Vector4(uvScale.x, uvScale.y, uvOffset.x, uvOffset.y));
    }

    private void EnsurePathLengths(Vector2 pathSize)
    {
        pathSize.x = Mathf.Max(1f, pathSize.x);
        pathSize.y = Mathf.Max(1f, pathSize.y);
        if (Mathf.Abs(pathSize.x - this.cachedPathSize.x) < 0.01f && Mathf.Abs(pathSize.y - this.cachedPathSize.y) < 0.01f) return;

        this.cachedPathSize = pathSize;
        this.totalPathLength = 0f;
        for (int i = 0; i < NormalizedPath.Length; i++)
        {
            Vector2 start = Vector2.Scale(NormalizedPath[i], pathSize);
            Vector2 end = Vector2.Scale(NormalizedPath[(i + 1) % NormalizedPath.Length], pathSize);
            float length = Vector2.Distance(start, end);
            this.segmentLengths[i] = length;
            this.totalPathLength += length;
        }
    }

    private void UpdateParticles(float time)
    {
        if (this.particleRoot == null || this.cardFrameRect == null) return;

        Vector2 pathSize = this.cardFrameRect.rect.size;
        this.EnsurePathLengths(pathSize);
        if (this.totalPathLength <= 0f) return;
        for (int i = 0; i < this.particles.Length; i++)
        {
            ParticleState particle = this.particles[i];
            if (particle == null || particle.Rect == null) continue;

            Vector2 position;
            Vector2 tangent;
            this.EvaluatePath(Mathf.Repeat(particle.BasePhase + time * particle.Speed, 1f), pathSize, out position, out tangent);
            Vector2 outward = new Vector2(-tangent.y, tangent.x);
            particle.Rect.anchoredPosition = position + outward * particle.OutwardOffset;
            particle.Rect.sizeDelta = new Vector2(particle.Size * particle.Stretch, particle.Size);
            particle.Rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);

            float flicker = 0.86f + 0.14f * Mathf.Sin(time * particle.FlickerSpeed + particle.FlickerPhase);
            // RGB 保持白色，蓝色 halo / 白色核心完全由共享粒子 Shader 控制；这里只驱动透明度闪烁。
            if (particle.Image != null) particle.Image.color = new Color(1f, 1f, 1f, particle.Alpha * flicker);
        }
    }

    private void EvaluatePath(float phase, Vector2 pathSize, out Vector2 position, out Vector2 tangent)
    {
        float distance = phase * this.totalPathLength;
        for (int i = 0; i < NormalizedPath.Length; i++)
        {
            float segmentLength = this.segmentLengths[i];
            if (distance > segmentLength && i < NormalizedPath.Length - 1)
            {
                distance -= segmentLength;
                continue;
            }

            Vector2 start = Vector2.Scale(NormalizedPath[i] - Vector2.one * 0.5f, pathSize);
            Vector2 end = Vector2.Scale(NormalizedPath[(i + 1) % NormalizedPath.Length] - Vector2.one * 0.5f, pathSize);
            tangent = (end - start).normalized;
            position = Vector2.LerpUnclamped(start, end, segmentLength > 0f ? distance / segmentLength : 0f);
            return;
        }

        position = Vector2.zero;
        tangent = Vector2.right;
    }

    private void RemoveLegacyRectangleEdges(Transform root)
    {
        string[] edgeNames = { "Top", "Bottom", "Left", "Right" };
        foreach (string edgeName in edgeNames)
        {
            Transform edge = root.Find(edgeName);
            if (edge == null) continue;
            edge.gameObject.SetActive(false);
            Destroy(edge.gameObject);
        }
    }
}
