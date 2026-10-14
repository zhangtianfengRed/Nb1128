using System.Collections.Generic;
using System;
using System.IO;
using BuildTool.Core;
using BuildTool.Config;
using BuildTool.Entry;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Editor
{
    public sealed class BuildToolWindow : EditorWindow
    {
        private const string EditorPrefsActiveConfigPathKey = "BuildTool.ActiveConfigPath";

        private readonly List<BuildToolConfig> _configs = new List<BuildToolConfig>();
        private int _selectedIndex;
        private Vector2 _scroll;

        private UnityEditor.Editor _configEditor;

        private AliyunOssProfiles.Store _aliyunStore;
        private int _aliyunSelectedIndex;
        private bool _autoApplyAliyunProfile = true;

        private TencentCosProfiles.Store _tencentStore;
        private int _tencentSelectedIndex;
        private bool _autoApplyTencentProfile = true;

        private WeChatCiKeyProfiles.Store _wechatKeyStore;
        private int _wechatKeySelectedIndex;
        private bool _autoApplyWeChatKeyProfile = true;
        private bool _buildQueued;

        private BuildErrorCode? _lastResult;
        private DateTime _lastResultTimeUtc;
        private string _lastManifestPath;
        private string _lastPlatformProjectPath;
        private string _lastPlatformProjectType;
        private string _lastDouyinQrPath;
        private string _lastDouyinShortUrl;
        private Texture2D _douyinQrTexture;
        private string _douyinQrTexturePath;

        [MenuItem("Tools/BuildTool/构建窗口")]
        public static void Open()
        {
            var win = GetWindow<BuildToolWindow>("BuildTool");
            win.minSize = new Vector2(640, 420);
            win.RefreshConfigs();
            win.Show();
        }

        private void OnEnable()
        {
            RefreshConfigs();
            LoadAliyunProfiles();
            LoadTencentProfiles();
            LoadWeChatKeyProfiles();
        }

        private void OnDisable()
        {
            if (_configEditor != null)
            {
                DestroyImmediate(_configEditor);
                _configEditor = null;
            }

            if (_douyinQrTexture != null)
            {
                DestroyImmediate(_douyinQrTexture);
                _douyinQrTexture = null;
                _douyinQrTexturePath = null;
            }
        }

        private void RefreshConfigs()
        {
            _configs.Clear();
            var guids = AssetDatabase.FindAssets("t:BuildToolConfig");
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var cfg = AssetDatabase.LoadAssetAtPath<BuildToolConfig>(path);
                if (cfg != null) _configs.Add(cfg);
            }

            if (_selectedIndex >= _configs.Count) _selectedIndex = 0;
            Bind(_configs.Count > 0 ? _configs[_selectedIndex] : null);
            SaveActiveConfigPath();
        }

        private void LoadAliyunProfiles()
        {
            _aliyunStore = AliyunOssProfiles.LoadOrCreate();
            var activeName = AliyunOssProfiles.GetActiveProfileName();
            _aliyunSelectedIndex = 0;
            for (var i = 0; i < _aliyunStore.profiles.Count; i++)
            {
                if (string.Equals(_aliyunStore.profiles[i].name, activeName, StringComparison.OrdinalIgnoreCase))
                {
                    _aliyunSelectedIndex = i;
                    break;
                }
            }
        }

        private void LoadTencentProfiles()
        {
            _tencentStore = TencentCosProfiles.LoadOrCreate();
            var activeName = TencentCosProfiles.GetActiveProfileName();
            _tencentSelectedIndex = 0;
            for (var i = 0; i < _tencentStore.profiles.Count; i++)
            {
                if (string.Equals(_tencentStore.profiles[i].name, activeName, StringComparison.OrdinalIgnoreCase))
                {
                    _tencentSelectedIndex = i;
                    break;
                }
            }
        }

        private void LoadWeChatKeyProfiles()
        {
            _wechatKeyStore = WeChatCiKeyProfiles.LoadOrCreate();
            var activeName = WeChatCiKeyProfiles.GetActiveProfileName();
            _wechatKeySelectedIndex = 0;
            for (var i = 0; i < _wechatKeyStore.profiles.Count; i++)
            {
                if (string.Equals(_wechatKeyStore.profiles[i].name, activeName, StringComparison.OrdinalIgnoreCase))
                {
                    _wechatKeySelectedIndex = i;
                    break;
                }
            }
        }

        private void Bind(BuildToolConfig cfg)
        {
            if (_configEditor != null)
            {
                DestroyImmediate(_configEditor);
                _configEditor = null;
            }

            if (cfg != null)
                UnityEditor.Editor.CreateCachedEditor(cfg, null, ref _configEditor);
        }

        private void OnGUI()
        {
            DrawToolbar();
            EditorGUILayout.Space(6);

            DrawLastResultBanner();
            EditorGUILayout.Space(6);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            DrawAliyunCredentialsSection();
            DrawTencentCredentialsSection();
            DrawWeChatPrivateKeySection();
            EditorGUILayout.Space(8);

            if (_configEditor == null)
            {
                EditorGUILayout.HelpBox("未找到任何 BuildToolConfig。请点击“创建配置”。", MessageType.Info);
            }
            else
            {
                _configEditor.OnInspectorGUI();
            }

            EditorGUILayout.Space(10);
            DrawBottomButtons();
            EditorGUILayout.EndScrollView();
        }

        private void DrawLastResultBanner()
        {
            if (_lastResult == null) return;

            var r = _lastResult.Value;
            var time = _lastResultTimeUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

            var type = r == BuildErrorCode.Succeeded ? MessageType.Info : MessageType.Error;
            var text = r == BuildErrorCode.Succeeded
                ? $"上次构建成功（{time}）"
                : $"上次构建失败：{r}（{time}）";

            EditorGUILayout.HelpBox(text, type);

            if (!string.IsNullOrEmpty(_lastManifestPath))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (!string.IsNullOrEmpty(_lastPlatformProjectPath))
                    {
                        if (GUILayout.Button($"打开平台工程目录（{_lastPlatformProjectType ?? "Unknown"}）", GUILayout.Width(220)))
                        {
                            EditorUtility.RevealInFinder(_lastPlatformProjectPath);
                        }
                    }

                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("打开 build-manifest.json", GUILayout.Width(170)))
                    {
                        EditorUtility.RevealInFinder(_lastManifestPath);
                    }
                }
            }

            DrawDouyinQrIfAny();
        }

        private void DrawDouyinQrIfAny()
        {
            if (string.IsNullOrEmpty(_lastDouyinQrPath) && string.IsNullOrEmpty(_lastDouyinShortUrl))
                return;

            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField("抖音上传二维码", EditorStyles.boldLabel);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (!string.IsNullOrEmpty(_lastDouyinShortUrl))
                    {
                        EditorGUILayout.SelectableLabel(_lastDouyinShortUrl, GUILayout.Height(16));
                        if (GUILayout.Button("复制链接", GUILayout.Width(80)))
                            EditorGUIUtility.systemCopyBuffer = _lastDouyinShortUrl;
                    }
                    else
                    {
                        EditorGUILayout.LabelField("shortUrl：未解析（请查看 manifest 的 douyin.tmg.stdout）");
                    }
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (!string.IsNullOrEmpty(_lastDouyinQrPath))
                    {
                        EditorGUILayout.SelectableLabel(_lastDouyinQrPath, GUILayout.Height(16));
                        if (GUILayout.Button("复制路径", GUILayout.Width(80)))
                            EditorGUIUtility.systemCopyBuffer = _lastDouyinQrPath;
                        if (GUILayout.Button("复制图片", GUILayout.Width(80)))
                        {
                            TryCopyQrImageToClipboard(_lastDouyinQrPath);
                        }
                        if (GUILayout.Button("打开文件", GUILayout.Width(80)) && System.IO.File.Exists(_lastDouyinQrPath))
                            EditorUtility.RevealInFinder(_lastDouyinQrPath);
                    }
                }

                if (!string.IsNullOrEmpty(_lastDouyinQrPath) && System.IO.File.Exists(_lastDouyinQrPath))
                {
                    var tex = GetOrLoadQrTexture(_lastDouyinQrPath);
                    if (tex != null)
                    {
                        var max = 180f;
                        var w = Mathf.Min(max, tex.width);
                        var h = Mathf.Min(max, tex.height);
                        GUILayout.Label(tex, GUILayout.Width(w), GUILayout.Height(h));
                    }
                }
                else if (!string.IsNullOrEmpty(_lastDouyinQrPath))
                {
                    EditorGUILayout.HelpBox("二维码文件不存在（可能 tmg 没输出文件或路径无效）。请查看 Console/manifest 里的 tmg 输出。", MessageType.Warning);
                }
            }
        }

        private Texture2D GetOrLoadQrTexture(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path))
                    return null;

                if (_douyinQrTexture != null && string.Equals(_douyinQrTexturePath, path, StringComparison.OrdinalIgnoreCase))
                    return _douyinQrTexture;

                if (_douyinQrTexture != null)
                {
                    DestroyImmediate(_douyinQrTexture);
                    _douyinQrTexture = null;
                    _douyinQrTexturePath = null;
                }

                var bytes = System.IO.File.ReadAllBytes(path);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(tex, bytes))
                {
                    DestroyImmediate(tex);
                    return null;
                }

                _douyinQrTexture = tex;
                _douyinQrTexturePath = path;
                return _douyinQrTexture;
            }
            catch
            {
                return null;
            }
        }

        private void TryCopyQrImageToClipboard(string qrPngPath)
        {
            try
            {
                if (string.IsNullOrEmpty(qrPngPath) || !System.IO.File.Exists(qrPngPath))
                {
                    EditorUtility.DisplayDialog("BuildTool", "二维码文件不存在。", "OK");
                    return;
                }

                var bytes = System.IO.File.ReadAllBytes(qrPngPath);
                if (ClipboardUtil.TrySetImagePng(bytes, out var err))
                {
                    EditorUtility.DisplayDialog("BuildTool", "已复制二维码图片到系统剪贴板。", "OK");
                    return;
                }

                // Fallback: copy path so user can still paste something.
                EditorGUIUtility.systemCopyBuffer = qrPngPath;
                EditorUtility.DisplayDialog("BuildTool", $"复制图片失败，已回退为复制路径。\n原因：{err}", "OK");
            }
            catch (Exception ex)
            {
                EditorGUIUtility.systemCopyBuffer = qrPngPath ?? string.Empty;
                EditorUtility.DisplayDialog("BuildTool", $"复制图片异常，已回退为复制路径。\n原因：{ex.Message}", "OK");
            }
        }

        private void DrawAliyunCredentialsSection()
        {
            if (_configs.Count == 0) return;

            var cfg = _configs[_selectedIndex];
            var needsAliyun = cfg != null && string.Equals(cfg.cdnProvider, "Aliyun", StringComparison.OrdinalIgnoreCase);
            if (!needsAliyun) return;

            if (_aliyunStore == null) LoadAliyunProfiles();

            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField("阿里云 OSS AK/SK（构建前自动确保可用）", EditorStyles.boldLabel);

                var names = new string[_aliyunStore.profiles.Count];
                for (var i = 0; i < _aliyunStore.profiles.Count; i++)
                    names[i] = _aliyunStore.profiles[i].name;

                using (new EditorGUILayout.HorizontalScope())
                {
                    var next = EditorGUILayout.Popup("Profile", _aliyunSelectedIndex, names);
                    if (next != _aliyunSelectedIndex)
                    {
                        _aliyunSelectedIndex = next;
                        AliyunOssProfiles.SetActiveProfileName(_aliyunStore.profiles[_aliyunSelectedIndex].name);
                    }

                    _autoApplyAliyunProfile = EditorGUILayout.ToggleLeft("构建前自动应用到Unity进程", _autoApplyAliyunProfile, GUILayout.Width(200));

                    if (GUILayout.Button("打开管理器", GUILayout.Width(100)))
                    {
                        AliyunOssEnvVarWindow.Open();
                    }
                }

                var has = AliyunOssProfiles.HasProcessCredentials();
                EditorGUILayout.HelpBox(
                    has ? "当前 Unity 进程：AK/SK 已就绪。" : "当前 Unity 进程：AK/SK 未设置（构建时将尝试从所选 Profile 自动注入）。",
                    has ? MessageType.Info : MessageType.Warning);
            }
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("刷新", EditorStyles.toolbarButton, GUILayout.Width(60)))
                    RefreshConfigs();

                GUILayout.Space(8);

                using (new EditorGUI.DisabledScope(_configs.Count == 0))
                {
                    var names = new string[_configs.Count];
                    for (var i = 0; i < _configs.Count; i++)
                    {
                        var path = AssetDatabase.GetAssetPath(_configs[i]);
                        names[i] = $"{_configs[i].name}  ({path})";
                    }

                    var next = EditorGUILayout.Popup(_selectedIndex, names, GUILayout.MinWidth(300));
                    if (next != _selectedIndex)
                    {
                        _selectedIndex = next;
                        Bind(_configs[_selectedIndex]);
                        SaveActiveConfigPath();
                    }
                }

                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Ping", EditorStyles.toolbarButton, GUILayout.Width(50)))
                {
                    if (_configs.Count > 0)
                    {
                        var cfg = _configs[_selectedIndex];
                        EditorGUIUtility.PingObject(cfg);
                        Selection.activeObject = cfg;
                    }
                }

                if (GUILayout.Button("创建配置", EditorStyles.toolbarButton, GUILayout.Width(80)))
                    CreateConfig();
            }
        }

        private void DrawBottomButtons()
        {
            using (new EditorGUI.DisabledScope(_configs.Count == 0))
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("构建（完整流水线）", GUILayout.Height(30), GUILayout.Width(180)))
                    QueueBuild(resourcesOnly: false);

                GUILayout.Space(10);
                if (GUILayout.Button("只构建资源", GUILayout.Height(30), GUILayout.Width(120)))
                    QueueBuild(resourcesOnly: true);

                GUILayout.Space(10);
                if (GUILayout.Button("只上传（Deploy）", GUILayout.Height(30), GUILayout.Width(140)))
                    QueueDeployOnly();
                GUILayout.FlexibleSpace();
            }
        }

        private void QueueBuild(bool resourcesOnly)
        {
            // Avoid running heavy operations (dialogs/build/asset refresh) inside OnGUI; it can break layout.
            if (_buildQueued) return;
            _buildQueued = true;

            EditorApplication.delayCall += () =>
            {
                try
                {
                    RunSelected(resourcesOnly);
                }
                finally
                {
                    _buildQueued = false;
                }
            };
        }

        private void QueueDeployOnly()
        {
            // Avoid running heavy operations (dialogs/build/asset refresh) inside OnGUI; it can break layout.
            if (_buildQueued) return;
            _buildQueued = true;

            EditorApplication.delayCall += () =>
            {
                try
                {
                    RunSelectedDeployOnly();
                }
                finally
                {
                    _buildQueued = false;
                }
            };
        }

        private void CreateConfig()
        {
            var path = EditorUtility.SaveFilePanelInProject(
                "Create BuildToolConfig",
                "BuildToolConfig",
                "asset",
                "Choose where to save the config asset",
                "Assets/Editor/BuildTool");

            if (string.IsNullOrEmpty(path))
                return;

            var asset = CreateInstance<BuildToolConfig>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            RefreshConfigs();

            for (var i = 0; i < _configs.Count; i++)
            {
                if (_configs[i] == asset)
                {
                    _selectedIndex = i;
                    Bind(asset);
                    break;
                }
            }
        }

        private void RunSelected(bool resourcesOnly)
        {
            if (_configs.Count == 0) return;
            var cfg = _configs[_selectedIndex];
            var path = AssetDatabase.GetAssetPath(cfg);
            SaveActiveConfigPath();

            EnsureAliyunCredentialsIfNeeded(cfg, resourcesOnly);
            EnsureTencentCredentialsIfNeeded(cfg, resourcesOnly);
            EnsureWeChatPrivateKeyIfNeeded(cfg, resourcesOnly);

            var overrides = new Dictionary<string, string> { ["configPath"] = path };
            if (resourcesOnly) overrides["resourcesOnly"] = "true";

            var args = CommandLineArgs.ParseCurrentProcess().WithOverrides(overrides);
            var result = BuildEntry.RunForGui(args);

            _lastResult = result;
            _lastResultTimeUtc = DateTime.UtcNow;

            // Compute manifest path from resolved context (best effort).
            if (BuildConfigResolver.TryResolve(args, out var ctx, out _, out _))
                _lastManifestPath = System.IO.Path.Combine(ctx.OutputRootAbs ?? string.Empty, "build-manifest.json");
            else
                _lastManifestPath = null;

            TryLoadPlatformProjectInfoFromManifest();

            Repaint();
        }

        private void RunSelectedDeployOnly()
        {
            if (_configs.Count == 0) return;
            var cfg = _configs[_selectedIndex];
            var path = AssetDatabase.GetAssetPath(cfg);
            SaveActiveConfigPath();

            // Deploy-only: do NOT run Addressables/CDNUpload/PlayerBuild; skip Aliyun pre-check to avoid noisy prompts.
            // Preflight (BuildEntry) will validate Douyin tmg + credentials when needed.
            var overrides = new Dictionary<string, string>
            {
                ["configPath"] = path,
                ["steps"] = "Deploy",
                ["uploadToPlatform"] = "true"
            };

            var args = CommandLineArgs.ParseCurrentProcess().WithOverrides(overrides);
            var result = BuildEntry.RunForGui(args);

            _lastResult = result;
            _lastResultTimeUtc = DateTime.UtcNow;

            if (BuildConfigResolver.TryResolve(args, out var ctx, out _, out _))
                _lastManifestPath = System.IO.Path.Combine(ctx.OutputRootAbs ?? string.Empty, "build-manifest.json");
            else
                _lastManifestPath = null;

            TryLoadPlatformProjectInfoFromManifest();
            Repaint();
        }

        private void TryLoadPlatformProjectInfoFromManifest()
        {
            _lastPlatformProjectPath = null;
            _lastPlatformProjectType = null;
            _lastDouyinQrPath = null;
            _lastDouyinShortUrl = null;

            try
            {
                if (string.IsNullOrEmpty(_lastManifestPath) || !File.Exists(_lastManifestPath))
                    return;

                var json = File.ReadAllText(_lastManifestPath);
                if (string.IsNullOrEmpty(json)) return;

                var mf = JsonUtility.FromJson<BuildManifest>(json);
                if (mf?.meta == null) return;

                _lastPlatformProjectPath = FindMetaValue(mf.meta, "platform.projectPath");
                _lastPlatformProjectType = FindMetaValue(mf.meta, "platform.projectType");
                _lastDouyinQrPath = FindMetaValue(mf.meta, "douyin.tmg.qrcodePath");
                _lastDouyinShortUrl = FindMetaValue(mf.meta, "douyin.tmg.shortUrl");
            }
            catch
            {
                // ignore
            }
        }

        private static string FindMetaValue(List<BuildMetaRecord> meta, string key)
        {
            if (meta == null || string.IsNullOrEmpty(key)) return null;
            for (var i = 0; i < meta.Count; i++)
            {
                var r = meta[i];
                if (r == null) continue;
                if (string.Equals(r.key, key, StringComparison.OrdinalIgnoreCase))
                    return r.value;
            }
            return null;
        }

        private void EnsureAliyunCredentialsIfNeeded(BuildToolConfig cfg, bool resourcesOnly)
        {
            if (cfg == null) return;
            if (!string.Equals(cfg.cdnProvider, "Aliyun", StringComparison.OrdinalIgnoreCase)) return;

            // Determine whether CDNUpload will run (resourcesOnly forces it).
            var steps = resourcesOnly || cfg.resourcesOnly ? "Init,AddressablesBuild,CDNUpload" : (cfg.steps ?? string.Empty);
            if (!StepNameExists(steps, "CDNUpload"))
                return;

            if (AliyunOssProfiles.HasProcessCredentials())
                return;

            // Ensure OSS SDK is present (NuGet auto install) before we proceed, otherwise upload will fail.
            if (!AliyunOssSdkInstaller.IsInstalled())
            {
                AliyunOssSdkInstaller.EnsureInstalled("Aliyun.OSS.SDK", "2.14.1", showDialogs: true);
            }

            if (!_autoApplyAliyunProfile)
            {
                EditorUtility.DisplayDialog("BuildTool", "本次构建需要阿里云 AK/SK，但当前进程未设置。\n请在“阿里云/环境变量”里选择 Profile 并应用。", "OK");
                return;
            }

            if (_aliyunStore == null) LoadAliyunProfiles();
            if (_aliyunStore.profiles.Count == 0) return;

            _aliyunSelectedIndex = Mathf.Clamp(_aliyunSelectedIndex, 0, _aliyunStore.profiles.Count - 1);
            var profile = _aliyunStore.profiles[_aliyunSelectedIndex];
            AliyunOssProfiles.ApplyToProcess(profile);

            if (!AliyunOssProfiles.HasProcessCredentials())
            {
                EditorUtility.DisplayDialog("BuildTool", "已尝试从所选 Profile 注入 AK/SK，但仍为空。\n请检查该 Profile 是否填写完整。", "OK");
            }
        }

        private void DrawTencentCredentialsSection()
        {
            if (_configs.Count == 0) return;

            var cfg = _configs[_selectedIndex];
            var needsTencent = cfg != null && string.Equals(cfg.cdnProvider, "TencentCos", StringComparison.OrdinalIgnoreCase);
            if (!needsTencent) return;

            if (_tencentStore == null) LoadTencentProfiles();

            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField("腾讯云 COS SecretId/SecretKey（构建前自动确保可用）", EditorStyles.boldLabel);

                var names = new string[_tencentStore.profiles.Count];
                for (var i = 0; i < _tencentStore.profiles.Count; i++)
                    names[i] = _tencentStore.profiles[i].name;

                using (new EditorGUILayout.HorizontalScope())
                {
                    var next = EditorGUILayout.Popup("Profile", _tencentSelectedIndex, names);
                    if (next != _tencentSelectedIndex)
                    {
                        _tencentSelectedIndex = next;
                        TencentCosProfiles.SetActiveProfileName(_tencentStore.profiles[_tencentSelectedIndex].name);
                    }

                    _autoApplyTencentProfile = EditorGUILayout.ToggleLeft("构建前自动应用到Unity进程", _autoApplyTencentProfile, GUILayout.Width(200));

                    if (GUILayout.Button("打开管理器", GUILayout.Width(100)))
                    {
                        TencentCosEnvVarWindow.Open();
                    }
                }

                var has = TencentCosProfiles.HasProcessCredentials();
                EditorGUILayout.HelpBox(
                    has ? "当前 Unity 进程：SecretId/SecretKey 已就绪。" : "当前 Unity 进程：SecretId/SecretKey 未设置（构建时将尝试从所选 Profile 自动注入）。",
                    has ? MessageType.Info : MessageType.Warning);
            }
        }

        private void DrawWeChatPrivateKeySection()
        {
            if (_configs.Count == 0) return;

            var cfg = _configs[_selectedIndex];
            var isWeChat = cfg != null && string.Equals(cfg.targetPlatform, "WeChat", StringComparison.OrdinalIgnoreCase);
            if (!isWeChat) return;

            if (_wechatKeyStore == null) LoadWeChatKeyProfiles();

            using (new EditorGUILayout.VerticalScope("box"))
            {
                EditorGUILayout.LabelField("微信上传私钥（可选：用于 Deploy 自动上传）", EditorStyles.boldLabel);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("打开私钥管理器", GUILayout.Width(120)))
                        WeChatCiKeyWindow.Open();

                    GUILayout.FlexibleSpace();
                    _autoApplyWeChatKeyProfile = EditorGUILayout.ToggleLeft("构建前自动应用到Unity进程", _autoApplyWeChatKeyProfile, GUILayout.Width(200));
                }

                var has = WeChatCiKeyProfiles.HasProcessPrivateKeyPath();
                EditorGUILayout.HelpBox(
                    has ? "当前 Unity 进程：WECHAT_CI_PRIVATE_KEY_PATH 已设置。" : "当前 Unity 进程：WECHAT_CI_PRIVATE_KEY_PATH 未设置（可从私钥管理器一键注入）。",
                    has ? MessageType.Info : MessageType.Warning);
            }
        }

        private void EnsureTencentCredentialsIfNeeded(BuildToolConfig cfg, bool resourcesOnly)
        {
            if (cfg == null) return;
            if (!string.Equals(cfg.cdnProvider, "TencentCos", StringComparison.OrdinalIgnoreCase)) return;

            // Determine whether CDNUpload will run (resourcesOnly forces it).
            var steps = resourcesOnly || cfg.resourcesOnly ? "Init,AddressablesBuild,CDNUpload" : (cfg.steps ?? string.Empty);
            if (!StepNameExists(steps, "CDNUpload"))
                return;

            if (TencentCosProfiles.HasProcessCredentials())
                return;

            if (!TencentCosSdkInstaller.IsInstalled())
            {
                TencentCosSdkInstaller.EnsureInstalled("Tencent.QCloud.Cos.Sdk", "5.4.49", showDialogs: true);
            }

            if (!_autoApplyTencentProfile)
            {
                EditorUtility.DisplayDialog("BuildTool", "本次构建需要腾讯云 COS SecretId/SecretKey，但当前进程未设置。\n请在“腾讯云/环境变量”里选择 Profile 并应用。", "OK");
                return;
            }

            if (_tencentStore == null) LoadTencentProfiles();
            if (_tencentStore.profiles.Count == 0) return;

            _tencentSelectedIndex = Mathf.Clamp(_tencentSelectedIndex, 0, _tencentStore.profiles.Count - 1);
            var profile = _tencentStore.profiles[_tencentSelectedIndex];
            TencentCosProfiles.ApplyToProcess(profile);

            if (!TencentCosProfiles.HasProcessCredentials())
            {
                EditorUtility.DisplayDialog("BuildTool", "已尝试从所选 Profile 注入 SecretId/SecretKey，但仍为空。\n请检查该 Profile 是否填写完整。", "OK");
            }
        }

        private void EnsureWeChatPrivateKeyIfNeeded(BuildToolConfig cfg, bool resourcesOnly)
        {
            if (cfg == null) return;
            if (!string.Equals(cfg.targetPlatform, "WeChat", StringComparison.OrdinalIgnoreCase)) return;

            // Only needed when Deploy is enabled + uploadToPlatform=true.
            var steps = resourcesOnly || cfg.resourcesOnly ? "Init,AddressablesBuild,CDNUpload" : (cfg.steps ?? string.Empty);
            if (!StepNameExists(steps, "Deploy")) return;
            if (!cfg.uploadToPlatform) return;

            if (WeChatCiKeyProfiles.HasProcessPrivateKeyPath())
                return;

            if (!_autoApplyWeChatKeyProfile)
                return;

            if (_wechatKeyStore == null) LoadWeChatKeyProfiles();
            if (_wechatKeyStore.profiles.Count == 0) return;

            _wechatKeySelectedIndex = Mathf.Clamp(_wechatKeySelectedIndex, 0, _wechatKeyStore.profiles.Count - 1);
            var profile = _wechatKeyStore.profiles[_wechatKeySelectedIndex];
            WeChatCiKeyProfiles.ApplyToProcess(profile);
        }

        private static bool StepNameExists(string stepsCsv, string stepName)
        {
            if (string.IsNullOrWhiteSpace(stepsCsv)) return true;
            var parts = stepsCsv.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                if (string.Equals(p.Trim(), stepName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        // Douyin/tmg 的预检查统一放在 BuildEntry.Preflight 中，避免 GUI/无头行为分叉并保证 fail-fast。

        private void SaveActiveConfigPath()
        {
            if (_configs.Count == 0) return;
            var cfg = _configs[_selectedIndex];
            if (cfg == null) return;
            var path = AssetDatabase.GetAssetPath(cfg);
            if (!string.IsNullOrEmpty(path))
                EditorPrefs.SetString(EditorPrefsActiveConfigPathKey, path);
        }

        internal static string GetActiveConfigPathFromPrefs()
        {
            return EditorPrefs.GetString(EditorPrefsActiveConfigPathKey, string.Empty);
        }
    }
}

