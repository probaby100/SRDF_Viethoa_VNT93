using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ShadowrunDragonfallVietHoa
{
    /// <summary>
    /// Click/hover receiver for native NGUI overlay buttons (dispatched by UICamera).
    /// </summary>
    internal sealed class OverlayButton : MonoBehaviour
    {
        public UITexture Background;
        public Color NormalColor;
        public Color HoverColor;
        public Color ActiveColor;
        public bool IsSelected;
        public Action Clicked;

        public void ApplyVisual(bool hovered)
        {
            if (Background == null) return;
            if (IsSelected)
            {
                Background.color = hovered ? HoverColor : ActiveColor;
            }
            else
            {
                Background.color = hovered ? HoverColor : NormalColor;
            }
        }

        private void OnHover(bool isOver)
        {
            ApplyVisual(isOver);
        }

        private void OnClick()
        {
            if (Clicked != null)
            {
                Clicked();
            }
        }
    }

    /// <summary>
    /// 100% Native NGUI overlay (Camera + UICamera + UIPanel + UITexture + UILabel + BoxCollider)
    /// backed directly by our live Vietnamese UIFont (with safe vanilla fallback).
    /// Uses ZERO `new UnityEngine.Font(path)` and ZERO OnGUI().
    /// Provides:
    ///   - First-launch language picker (TIẾNG VIỆT 100 / TIẾNG VIỆT 50 / ENGLISH)
    ///   - Ctrl+F10 settings panel (Language, Font Cyberpunk / Be Vietnam Pro, Main Menu credit toggle)
    ///   - F9 quick toggle (EN <-> last VI edition) & F11 live .sdvh reload
    ///   - Auto-fading Toast notifications
    ///   - Toggleable Main Menu credit banner
    /// </summary>
    internal sealed class OverlayUI : MonoBehaviour
    {
        public const string ObjectNamePrefix = "SRDF_VH_";
        private const float VirtualHeight = 768f;
        private const float ToastDurationSeconds = 3.2f;

        private static OverlayUI _instance;
        private static readonly Dictionary<int, bool> OverlayObjectIds = new Dictionary<int, bool>();

        // Palette: Cyberpunk Berlin dark slate + amber/cyan highlights
        private static readonly Color ColBackdrop = new Color(0.03f, 0.04f, 0.06f, 0.72f);
        private static readonly Color ColPanelBg = new Color(0.07f, 0.09f, 0.12f, 0.96f);
        private static readonly Color ColBorder = new Color(0.88f, 0.58f, 0.16f, 0.95f);
        private static readonly Color ColDivider = new Color(0.24f, 0.30f, 0.36f, 0.85f);
        private static readonly Color ColBtnNormal = new Color(0.14f, 0.18f, 0.23f, 0.96f);
        private static readonly Color ColBtnHover = new Color(0.24f, 0.34f, 0.42f, 1.00f);
        private static readonly Color ColBtnActive = new Color(0.76f, 0.47f, 0.12f, 1.00f);
        private static readonly Color ColBtnClose = new Color(0.32f, 0.14f, 0.14f, 0.96f);
        private static readonly Color ColBtnCloseHover = new Color(0.52f, 0.20f, 0.20f, 1.00f);
        private static readonly Color ColTextTitle = new Color(0.98f, 0.82f, 0.38f, 1.00f);
        private static readonly Color ColTextPrimary = new Color(0.93f, 0.95f, 0.97f, 1.00f);
        private static readonly Color ColTextMuted = new Color(0.68f, 0.74f, 0.80f, 1.00f);
        private static readonly Color ColToastBg = new Color(0.06f, 0.08f, 0.11f, 0.92f);
        private static readonly Color ColBannerBg = new Color(0.05f, 0.07f, 0.10f, 0.78f);

        private int _overlayLayer = 31;
        private Transform _scaleRoot;
        private UIPanel _panel;
        private Texture2D _whiteTex;
        private Material _solidMat;

        private readonly List<UILabel> _regularLabels = new List<UILabel>();
        private readonly List<UILabel> _boldLabels = new List<UILabel>();
        private readonly List<UILabel> _largeLabels = new List<UILabel>();

        // First-launch picker
        private GameObject _firstLaunchRoot;
        private bool _mainMenuShownOnce;
        private bool _mainMenuVisible;

        // Settings panel (Ctrl+F10)
        private GameObject _settingsRoot;
        private bool _settingsOpen;
        private OverlayButton _btnLangVi100;
        private OverlayButton _btnLangVi50;
        private OverlayButton _btnLangEn;
        private OverlayButton _btnFontCyber;
        private OverlayButton _btnFontBeVn;
        private OverlayButton _btnToggleCredit;
        private UILabel _lblToggleCredit;
        private UILabel _lblStatusInfo;

        // Toast
        private GameObject _toastRoot;
        private UILabel _toastLabel;
        private float _toastExpireRealtime;

        // Main menu credit banner
        private GameObject _bannerRoot;
        private UILabel _bannerLabel;

        private bool _uiBuilt;
        private int _lastScreenW;
        private int _lastScreenH;

        internal static bool IsOverlayObject(GameObject go)
        {
            if (go == null) return false;
            if (OverlayObjectIds.ContainsKey(go.GetInstanceID())) return true;
            string n = go.name;
            return !string.IsNullOrEmpty(n) && n.StartsWith(ObjectNamePrefix, StringComparison.Ordinal);
        }

        internal static void CreateIfNeeded()
        {
            if (_instance != null) return;

            GameObject root = new GameObject(ObjectNamePrefix + "OverlayRoot");
            UnityEngine.Object.DontDestroyOnLoad(root);
            root.hideFlags = HideFlags.HideAndDontSave;
            OverlayObjectIds[root.GetInstanceID()] = true;
            _instance = root.AddComponent<OverlayUI>();
        }

        internal static void ShowToast(string message)
        {
            if (_instance == null) return;
            _instance.ShowToastInternal(message);
        }

        internal static void OnFontsUpdated()
        {
            if (_instance == null) return;
            _instance.RefreshOverlayFonts();
        }

        internal static void OnConfigOrStoreChanged()
        {
            if (_instance == null) return;
            _instance.RefreshOverlayFonts();
            _instance.UpdateSettingsVisuals();
            _instance.UpdateMainMenuBannerVisibility();
        }

        internal static void NotifyMainMenuShown()
        {
            if (_instance == null) return;
            _instance._mainMenuShownOnce = true;
            _instance._mainMenuVisible = true;
            FontAndVisualPatches.ApplyActiveFonts();
            _instance.EnsureUiBuilt();
            _instance.UpdateMainMenuBannerVisibility();
            if (!ModConfig.FirstLaunchDone && _instance._firstLaunchRoot != null && !_instance._firstLaunchRoot.activeSelf)
            {
                Doorstop.Entrypoint.Log("Opening first-launch language picker on Main Menu.");
                _instance.RefreshOverlayFonts();
                _instance._firstLaunchRoot.SetActive(true);
            }
        }

        internal static void NotifyMainMenuHidden()
        {
            if (_instance == null) return;
            _instance._mainMenuVisible = false;
            _instance.UpdateMainMenuBannerVisibility();
        }

        private void Awake()
        {
            _overlayLayer = PickUnusedLayer();
            BuildCameraAndPanel();
        }

        private void Start()
        {
            FontAndVisualPatches.ApplyActiveFonts();
            EnsureUiBuilt();
            LocalizationPatches.RefreshAllBakedLabels();
            UpdateMainMenuBannerVisibility();
        }

        private void OnLevelWasLoaded(int level)
        {
            if (!MainMenuScene.HasInstance())
            {
                _mainMenuVisible = false;
            }
            FontAndVisualPatches.ApplyActiveFonts();
            FontAndVisualPatches.ApplyLargeBoldFontsOnSceneLoad();
            LocalizationPatches.RefreshAllBakedLabels();
            RefreshOverlayFonts();
            UpdateMainMenuBannerVisibility();
        }

        private void Update()
        {
            if (!_uiBuilt)
            {
                EnsureUiBuilt();
            }

            if (!ModConfig.FirstLaunchDone && _mainMenuShownOnce && _uiBuilt && _firstLaunchRoot != null && !_firstLaunchRoot.activeSelf && !_settingsOpen)
            {
                Doorstop.Entrypoint.Log("Opening deferred first-launch language picker on Main Menu.");
                RefreshOverlayFonts();
                _firstLaunchRoot.SetActive(true);
            }

            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH)
            {
                _lastScreenW = Screen.width;
                _lastScreenH = Screen.height;
                UpdateBannerPosition();
            }

            HandleHotkeys();
            UpdateToastTimer();
        }

        private void HandleHotkeys()
        {
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

            if (ctrl && Input.GetKeyDown(KeyCode.F10))
            {
                ToggleSettingsPanel();
                return;
            }

            // Use Ctrl+F9 for quick EN/VI toggle so vanilla F9 (Settings.KEY_QUICK_LOAD_GAME = Quickload) stays 100% intact!
            if (ctrl && Input.GetKeyDown(KeyCode.F9))
            {
                if (ModConfig.Language == LanguageMode.En)
                {
                    ModBootstrap.SetLanguageMode(ModConfig.LastVietnameseLanguage, true);
                }
                else
                {
                    ModBootstrap.SetLanguageMode(LanguageMode.En, true);
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.F11))
            {
                ModBootstrap.ReloadStore(true);
                return;
            }

            if (_settingsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                SetSettingsOpen(false);
            }
        }

        internal static bool IsModalOpen
        {
            get
            {
                if (_instance == null) return false;
                if (_instance._settingsOpen) return true;
                if (_instance._firstLaunchRoot != null && _instance._firstLaunchRoot.activeSelf) return true;
                return false;
            }
        }

        private void UpdateToastTimer()
        {
            if (_toastRoot != null && _toastRoot.activeSelf && Time.realtimeSinceStartup >= _toastExpireRealtime)
            {
                _toastRoot.SetActive(false);
            }
        }

        private static int PickUnusedLayer()
        {
            for (int layer = 31; layer >= 8; layer--)
            {
                string name = LayerMask.LayerToName(layer);
                if (string.IsNullOrEmpty(name))
                {
                    return layer;
                }
            }
            return 31;
        }

        private void BuildCameraAndPanel()
        {
            gameObject.layer = _overlayLayer;

            // Dedicated orthographic Camera + UICamera at high depth (100) so overlay always renders & clicks on top
            GameObject camGo = CreateChild(gameObject, "Camera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Depth;
            cam.cullingMask = 1 << _overlayLayer;
            cam.orthographic = true;
            cam.orthographicSize = 1f;
            cam.nearClipPlane = -10f;
            cam.farClipPlane = 10f;
            cam.depth = 100f;

            UICamera uiCam = camGo.AddComponent<UICamera>();
            uiCam.useMouse = true;
            uiCam.useTouch = false;
            uiCam.useKeyboard = false;
            uiCam.useController = false;
            uiCam.eventReceiverMask = 1 << _overlayLayer;

            // Scale root maps VirtualHeight (768) pixels into ortho [-1..1] without joining UIRoot.list
            GameObject scaleGo = CreateChild(gameObject, "ScaleRoot");
            _scaleRoot = scaleGo.transform;
            float s = 2f / VirtualHeight;
            _scaleRoot.localScale = new Vector3(s, s, s);

            GameObject panelGo = CreateChild(scaleGo, "Panel");
            _panel = panelGo.AddComponent<UIPanel>();
            _panel.depthPass = false;

            // Shared 4x4 white Texture2D + Unlit/Transparent Colored Material for solid UI boxes
            _whiteTex = new Texture2D(4, 4, TextureFormat.ARGB32, false);
            _whiteTex.name = ObjectNamePrefix + "WhiteTex";
            _whiteTex.hideFlags = HideFlags.HideAndDontSave;
            Color[] pixels = new Color[16];
            for (int i = 0; i < 16; i++) pixels[i] = Color.white;
            _whiteTex.SetPixels(pixels);
            _whiteTex.Apply();

            Shader sh = Shader.Find("Unlit/Transparent Colored");
            _solidMat = new Material(sh);
            _solidMat.name = ObjectNamePrefix + "SolidMat";
            _solidMat.mainTexture = _whiteTex;
            _solidMat.hideFlags = HideFlags.HideAndDontSave;
        }

        private void EnsureUiBuilt()
        {
            if (_uiBuilt) return;
            UIFont regular = FontAndVisualPatches.GetOverlayFont(false, false);
            if (regular == null) return; // Wait until either our pack or ScreenManager has a valid UIFont

            _uiBuilt = true;
            BuildFirstLaunchPicker();
            BuildSettingsPanel();
            BuildToast();
            BuildMainMenuBanner();

            RefreshOverlayFonts();
            UpdateSettingsVisuals();
            UpdateBannerPosition();
            UpdateMainMenuBannerVisibility();

            if (!ModConfig.FirstLaunchDone && _mainMenuShownOnce && _firstLaunchRoot != null)
            {
                _firstLaunchRoot.SetActive(true);
            }
        }

        private void BuildFirstLaunchPicker()
        {
            _firstLaunchRoot = CreateChild(_panel.gameObject, "FirstLaunch");
            _firstLaunchRoot.transform.localPosition = new Vector3(0f, 0f, -4f);

            // Fullscreen click-blocking backdrop
            CreateSolidBox(_firstLaunchRoot, "Backdrop", 0f, 0f, 0f, 2400f, 1400f, ColBackdrop, 50, true);

            // Center card + accent border
            CreateSolidBox(_firstLaunchRoot, "Border", 0f, 0f, -0.2f, 566f, 366f, ColBorder, 51, false);
            CreateSolidBox(_firstLaunchRoot, "CardBg", 0f, 0f, -0.4f, 560f, 360f, ColPanelBg, 52, false);

            CreateLabel(_firstLaunchRoot, "Title", 0f, 134f, -0.6f, 22, 520,
                "SHADOWRUN: DRAGONFALL - VIỆT HÓA", ColTextTitle, 53, true, true);
            CreateSolidBox(_firstLaunchRoot, "Div", 0f, 102f, -0.6f, 510f, 2f, ColDivider, 53, false);

            CreateLabel(_firstLaunchRoot, "Subtitle", 0f, 70f, -0.6f, 16, 510,
                "Chọn chế độ ngôn ngữ hiển thị (đổi lại bất cứ lúc nào bằng Ctrl+F10 hoặc Ctrl+F9):",
                ColTextPrimary, 53, false, false);

            CreateButton(_firstLaunchRoot, "PickVi100", 0f, 12f, -0.8f, 480f, 46f, 54,
                "TIẾNG VIỆT 100  —  Việt hóa trọn vẹn hội thoại, giao diện & thuật ngữ",
                15, ColBtnNormal, ColBtnHover, ColBtnActive, delegate
                {
                    ModConfig.FirstLaunchDone = true;
                    ModBootstrap.SetLanguageMode(LanguageMode.Vi100, true);
                    _firstLaunchRoot.SetActive(false);
                });

            CreateButton(_firstLaunchRoot, "PickVi50", 0f, -46f, -0.8f, 480f, 46f, 54,
                "TIẾNG VIỆT 50  —  Hội thoại Tiếng Việt, giữ thuật ngữ game Tiếng Anh",
                15, ColBtnNormal, ColBtnHover, ColBtnActive, delegate
                {
                    ModConfig.FirstLaunchDone = true;
                    ModBootstrap.SetLanguageMode(LanguageMode.Vi50, true);
                    _firstLaunchRoot.SetActive(false);
                });

            CreateButton(_firstLaunchRoot, "PickEn", 0f, -104f, -0.8f, 480f, 46f, 54,
                "ENGLISH  —  Ngôn ngữ gốc Tiếng Anh",
                15, ColBtnNormal, ColBtnHover, ColBtnActive, delegate
                {
                    ModConfig.FirstLaunchDone = true;
                    ModBootstrap.SetLanguageMode(LanguageMode.En, true);
                    _firstLaunchRoot.SetActive(false);
                });

            CreateLabel(_firstLaunchRoot, "Hint", 0f, -152f, -0.6f, 14, 510,
                "Phím tắt:  Ctrl+F10 Cài đặt  |  Ctrl+F9 Việt/Anh  |  F11 Tải lại gói Việt Hóa",
                ColTextMuted, 53, false, false);

            _firstLaunchRoot.SetActive(false);
        }

        private void BuildSettingsPanel()
        {
            _settingsRoot = CreateChild(_panel.gameObject, "Settings");
            _settingsRoot.transform.localPosition = new Vector3(0f, 0f, -3f);

            CreateSolidBox(_settingsRoot, "Backdrop", 0f, 0f, 0f, 2400f, 1400f, ColBackdrop, 30, true);
            CreateSolidBox(_settingsRoot, "Border", 0f, 0f, -0.2f, 596f, 426f, ColBorder, 31, false);
            CreateSolidBox(_settingsRoot, "CardBg", 0f, 0f, -0.4f, 590f, 420f, ColPanelBg, 32, false);

            CreateLabel(_settingsRoot, "Header", 0f, 174f, -0.6f, 22, 550,
                "CÀI ĐẶT VIỆT HÓA - SHADOWRUN: DRAGONFALL", ColTextTitle, 33, true, true);
            CreateSolidBox(_settingsRoot, "DivTop", 0f, 144f, -0.6f, 540f, 2f, ColDivider, 33, false);

            // Section 1: Language Mode
            CreateLabel(_settingsRoot, "SecLang", -265f, 114f, -0.6f, 16, 530,
                "CHẾ ĐỘ NGÔN NGỮ:", ColTextTitle, 33, true, false, UIWidget.Pivot.Left);

            _btnLangVi100 = CreateButton(_settingsRoot, "LangVi100", -180f, 74f, -0.8f, 170f, 40f, 34,
                "TIẾNG VIỆT 100", 15, ColBtnNormal, ColBtnHover, ColBtnActive, delegate
                {
                    ModBootstrap.SetLanguageMode(LanguageMode.Vi100, true);
                });
            _btnLangVi50 = CreateButton(_settingsRoot, "LangVi50", 0f, 74f, -0.8f, 170f, 40f, 34,
                "TIẾNG VIỆT 50", 15, ColBtnNormal, ColBtnHover, ColBtnActive, delegate
                {
                    ModBootstrap.SetLanguageMode(LanguageMode.Vi50, true);
                });
            _btnLangEn = CreateButton(_settingsRoot, "LangEn", 180f, 74f, -0.8f, 170f, 40f, 34,
                "ENGLISH", 15, ColBtnNormal, ColBtnHover, ColBtnActive, delegate
                {
                    ModBootstrap.SetLanguageMode(LanguageMode.En, true);
                });

            // Section 2: Font Pack
            CreateLabel(_settingsRoot, "SecFont", -265f, 24f, -0.6f, 16, 530,
                "PHÔNG CHỮ TIẾNG VIỆT:", ColTextTitle, 33, true, false, UIWidget.Pivot.Left);

            _btnFontCyber = CreateButton(_settingsRoot, "FontCyberpunk", -136f, -16f, -0.8f, 258f, 40f, 34,
                "Cyberpunk (Gốc cách điệu)", 15, ColBtnNormal, ColBtnHover, ColBtnActive, delegate
                {
                    ModBootstrap.SetFontPack(ModConfig.FontPackCyberpunk, true);
                });
            _btnFontBeVn = CreateButton(_settingsRoot, "FontBeVn", 136f, -16f, -0.8f, 258f, 40f, 34,
                "Be Vietnam Pro (Dễ đọc)", 15, ColBtnNormal, ColBtnHover, ColBtnActive, delegate
                {
                    ModBootstrap.SetFontPack(ModConfig.FontPackBeVietnamPro, true);
                });

            // Section 3: Main Menu Credit Banner Toggle
            CreateLabel(_settingsRoot, "SecBanner", -265f, -66f, -0.6f, 16, 530,
                "HIỂN THỊ MENU CHÍNH:", ColTextTitle, 33, true, false, UIWidget.Pivot.Left);

            _btnToggleCredit = CreateButton(_settingsRoot, "ToggleCredit", 0f, -104f, -0.8f, 530f, 38f, 34,
                "Dòng giới thiệu Việt Hóa ở Menu chính: ĐANG BẬT", 15, ColBtnNormal, ColBtnHover, ColBtnActive, delegate
                {
                    ModBootstrap.SetShowMainMenuCredit(!ModConfig.ShowMainMenuCredit, true);
                });
            _lblToggleCredit = _btnToggleCredit.GetComponentInChildren<UILabel>();

            // Status line + Footer buttons
            _lblStatusInfo = CreateLabel(_settingsRoot, "StatusInfo", 0f, -142f, -0.6f, 14, 540,
                "Ctrl+F9: Chuyển nhanh Việt/Anh  |  F11: Tải lại gói Việt Hóa  |  Ctrl+F10 / Esc: Đóng",
                ColTextMuted, 33, false, false);

            CreateButton(_settingsRoot, "ReloadBtn", -110f, -178f, -0.8f, 200f, 36f, 34,
                "TẢI LẠI DỮ LIỆU (F11)", 14, ColBtnNormal, ColBtnHover, ColBtnActive, delegate
                {
                    ModBootstrap.ReloadStore(true);
                });

            CreateButton(_settingsRoot, "CloseBtn", 110f, -178f, -0.8f, 200f, 36f, 34,
                "ĐÓNG (ESC)", 14, ColBtnClose, ColBtnCloseHover, ColBtnClose, delegate
                {
                    SetSettingsOpen(false);
                });

            _settingsRoot.SetActive(false);
        }

        private void BuildToast()
        {
            _toastRoot = CreateChild(_panel.gameObject, "Toast");
            _toastRoot.transform.localPosition = new Vector3(0f, 326f, -5f);

            CreateSolidBox(_toastRoot, "ToastBorder", 0f, 0f, 0f, 524f, 44f, ColBorder, 70, false);
            CreateSolidBox(_toastRoot, "ToastBg", 0f, 0f, -0.2f, 520f, 40f, ColToastBg, 71, false);
            _toastLabel = CreateLabel(_toastRoot, "ToastLabel", 0f, 0f, -0.4f, 16, 500,
                string.Empty, ColTextTitle, 72, true, false);

            _toastRoot.SetActive(false);
        }

        private void BuildMainMenuBanner()
        {
            _bannerRoot = CreateChild(_panel.gameObject, "MainMenuBanner");
            _bannerRoot.transform.localPosition = new Vector3(0f, -356f, -1f);

            CreateSolidBox(_bannerRoot, "BannerBg", 0f, 0f, 0f, 640f, 30f, ColBannerBg, 10, false);
            _bannerLabel = CreateLabel(_bannerRoot, "BannerLabel", 0f, 0f, -0.2f, 14, 620,
                "Việt Hóa Shadowrun: Dragonfall — VNT93  |  Ctrl+F10: Cài đặt  |  Ctrl+F9: Việt/Anh",
                ColTextTitle, 11, false, false);

            _bannerRoot.SetActive(false);
        }

        private void ToggleSettingsPanel()
        {
            SetSettingsOpen(!_settingsOpen);
        }

        private void SetSettingsOpen(bool open)
        {
            EnsureUiBuilt();
            _settingsOpen = open;
            if (open && _firstLaunchRoot != null && _firstLaunchRoot.activeSelf)
            {
                _firstLaunchRoot.SetActive(false);
            }
            if (_settingsRoot != null)
            {
                _settingsRoot.SetActive(open);
                if (open)
                {
                    UpdateSettingsVisuals();
                    RefreshOverlayFonts();
                }
            }
        }

        private void ShowToastInternal(string message)
        {
            EnsureUiBuilt();
            if (_toastRoot == null || _toastLabel == null) return;
            _toastLabel.text = message ?? string.Empty;
            _toastLabel.MarkAsChanged();
            _toastExpireRealtime = Time.realtimeSinceStartup + ToastDurationSeconds;
            _toastRoot.SetActive(true);
        }

        private void UpdateSettingsVisuals()
        {
            if (_btnLangVi100 != null)
            {
                _btnLangVi100.IsSelected = (ModConfig.Language == LanguageMode.Vi100);
                _btnLangVi100.ApplyVisual(false);
            }
            if (_btnLangVi50 != null)
            {
                _btnLangVi50.IsSelected = (ModConfig.Language == LanguageMode.Vi50);
                _btnLangVi50.ApplyVisual(false);
            }
            if (_btnLangEn != null)
            {
                _btnLangEn.IsSelected = (ModConfig.Language == LanguageMode.En);
                _btnLangEn.ApplyVisual(false);
            }
            if (_btnFontCyber != null)
            {
                _btnFontCyber.IsSelected = string.Equals(ModConfig.FontPack, ModConfig.FontPackCyberpunk, StringComparison.OrdinalIgnoreCase);
                _btnFontCyber.ApplyVisual(false);
            }
            if (_btnFontBeVn != null)
            {
                _btnFontBeVn.IsSelected = string.Equals(ModConfig.FontPack, ModConfig.FontPackBeVietnamPro, StringComparison.OrdinalIgnoreCase);
                _btnFontBeVn.ApplyVisual(false);
            }
            if (_btnToggleCredit != null)
            {
                _btnToggleCredit.IsSelected = ModConfig.ShowMainMenuCredit;
                _btnToggleCredit.ApplyVisual(false);
            }
            if (_lblToggleCredit != null)
            {
                _lblToggleCredit.text = ModConfig.ShowMainMenuCredit
                    ? "Dòng giới thiệu Việt Hóa ở Menu chính: ĐANG BẬT"
                    : "Dòng giới thiệu Việt Hóa ở Menu chính: ĐANG TẮT";
                _lblToggleCredit.MarkAsChanged();
            }
            if (_lblStatusInfo != null)
            {
                SdvhStore store = ModBootstrap.Store;
                string ver = (store != null && !string.IsNullOrEmpty(store.PackVersion)) ? store.PackVersion : "N/A";
                _lblStatusInfo.text = "Gói: " + ver + "  |  Ctrl+F9: Việt/Anh  |  F11: Tải lại  |  Ctrl+F10 / Esc: Đóng";
                _lblStatusInfo.MarkAsChanged();
            }
            if (_bannerLabel != null)
            {
                _bannerLabel.text = "Việt Hóa Shadowrun: Dragonfall (" + ModConfig.LanguageDisplayName(ModConfig.Language) +
                    ") — VNT93  |  Ctrl+F10: Cài đặt  |  Ctrl+F9: Việt/Anh";
                _bannerLabel.MarkAsChanged();
            }
        }

        private void UpdateMainMenuBannerVisibility()
        {
            if (_bannerRoot == null) return;
            bool inMainMenu = MainMenuScene.HasInstance() && _mainMenuVisible;
            _bannerRoot.SetActive(inMainMenu && ModConfig.ShowMainMenuCredit);
        }

        private void UpdateBannerPosition()
        {
            if (_bannerRoot != null)
            {
                _bannerRoot.transform.localPosition = new Vector3(0f, -(VirtualHeight * 0.5f) + 22f, -1f);
            }
            if (_toastRoot != null)
            {
                _toastRoot.transform.localPosition = new Vector3(0f, (VirtualHeight * 0.5f) - 42f, -5f);
            }
        }

        private void RefreshOverlayFonts()
        {
            UIFont reg = FontAndVisualPatches.GetOverlayFont(false, false);
            UIFont bold = FontAndVisualPatches.GetOverlayFont(true, false) ?? reg;
            UIFont large = FontAndVisualPatches.GetOverlayFont(true, true) ?? bold;

            ApplyFontList(_regularLabels, reg);
            ApplyFontList(_boldLabels, bold);
            ApplyFontList(_largeLabels, large);
        }

        private static void ApplyFontList(List<UILabel> labels, UIFont font)
        {
            if (font == null) return;
            for (int i = 0; i < labels.Count; i++)
            {
                UILabel lbl = labels[i];
                if (lbl == null) continue;
                if (lbl.font != font)
                {
                    lbl.font = font;
                }
                lbl.MarkAsChanged();
            }
        }

        private GameObject CreateChild(GameObject parent, string suffix)
        {
            GameObject go = new GameObject(ObjectNamePrefix + suffix);
            go.layer = _overlayLayer;
            go.transform.parent = parent.transform;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            OverlayObjectIds[go.GetInstanceID()] = true;
            return go;
        }

        private UITexture CreateSolidBox(
            GameObject parent,
            string name,
            float x,
            float y,
            float z,
            float width,
            float height,
            Color color,
            int depth,
            bool blockClicks)
        {
            GameObject go = CreateChild(parent, name);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(width, height, 1f);

            UITexture tex = go.AddComponent<UITexture>();
            tex.material = _solidMat;
            tex.pivot = UIWidget.Pivot.Center;
            tex.color = color;
            tex.depth = depth;

            if (blockClicks)
            {
                BoxCollider col = go.AddComponent<BoxCollider>();
                col.center = Vector3.zero;
                col.size = new Vector3(1f, 1f, 0.2f);
            }

            return tex;
        }

        private UILabel CreateLabel(
            GameObject parent,
            string name,
            float x,
            float y,
            float z,
            int pixelSize,
            int maxWidth,
            string text,
            Color color,
            int depth,
            bool bold,
            bool large)
        {
            return CreateLabel(parent, name, x, y, z, pixelSize, maxWidth, text, color, depth, bold, large, UIWidget.Pivot.Center);
        }

        private UILabel CreateLabel(
            GameObject parent,
            string name,
            float x,
            float y,
            float z,
            int pixelSize,
            int maxWidth,
            string text,
            Color color,
            int depth,
            bool bold,
            bool large,
            UIWidget.Pivot pivot)
        {
            GameObject go = CreateChild(parent, name);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localScale = new Vector3(pixelSize, pixelSize, 1f);

            UILabel lbl = go.AddComponent<UILabel>();
            lbl.font = FontAndVisualPatches.GetOverlayFont(bold, large);
            lbl.pivot = pivot;
            lbl.color = color;
            lbl.depth = depth;
            lbl.lineWidth = maxWidth;
            lbl.multiLine = true;
            lbl.supportEncoding = false;
            lbl.effectStyle = UILabel.Effect.Shadow;
            lbl.effectColor = new Color(0f, 0f, 0f, 0.85f);
            lbl.text = text;

            if (large) _largeLabels.Add(lbl);
            else if (bold) _boldLabels.Add(lbl);
            else _regularLabels.Add(lbl);

            return lbl;
        }

        private OverlayButton CreateButton(
            GameObject parent,
            string name,
            float x,
            float y,
            float z,
            float width,
            float height,
            int baseDepth,
            string text,
            int fontPx,
            Color normalColor,
            Color hoverColor,
            Color activeColor,
            Action onClick)
        {
            GameObject btnGo = CreateChild(parent, name);
            btnGo.transform.localPosition = new Vector3(x, y, z);

            BoxCollider col = btnGo.AddComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(width, height, 0.5f);

            UITexture bg = CreateSolidBox(btnGo, name + "_BG", 0f, 0f, 0f, width, height, normalColor, baseDepth, false);
            CreateLabel(btnGo, name + "_Lbl", 0f, 0f, -0.2f, fontPx, (int)(width - 16f), text, ColTextPrimary, baseDepth + 1, true, false);

            OverlayButton btn = btnGo.AddComponent<OverlayButton>();
            btn.Background = bg;
            btn.NormalColor = normalColor;
            btn.HoverColor = hoverColor;
            btn.ActiveColor = activeColor;
            btn.Clicked = onClick;
            return btn;
        }

        [HarmonyPatch(typeof(MainMenuScene), "Awake", new Type[0])]
        internal static class MainMenuAwakePatch
        {
            private static void Postfix()
            {
                ModBootstrap.EnsureRuntimeObject();
            }
        }

        /// <summary>
        /// Fires on BOTH cold boot (via OnSplashFadeOutComplete -> StartSlideIn right as Main Menu
        /// slides onto screen) AND return from gameplay (Start coroutine -> StartSlideIn).
        /// MainMenuScene.ShowMainMenu() is only called when closing submenus, NOT on cold boot.
        /// </summary>
        [HarmonyPatch(typeof(MainMenuScene), "StartSlideIn", new Type[0])]
        internal static class MainMenuStartSlideInPatch
        {
            private static void Postfix()
            {
                ModBootstrap.EnsureRuntimeObject();
                NotifyMainMenuShown();
            }
        }

        [HarmonyPatch(typeof(MainMenuScene), "ShowMainMenu", new Type[0])]
        internal static class MainMenuShowPatch
        {
            private static void Postfix()
            {
                ModBootstrap.EnsureRuntimeObject();
                NotifyMainMenuShown();
            }
        }

        [HarmonyPatch(typeof(MainMenuScene), "HideMainMenu", new Type[0])]
        internal static class MainMenuHidePatch
        {
            private static void Postfix()
            {
                NotifyMainMenuHidden();
            }
        }

        /// <summary>
        /// Blocks game keyboard shortcuts while our modal Settings / First-Launch Picker is open,
        /// and prevents Ctrl+F9 / Ctrl+F10 / F11 from leaking into vanilla InputManager bindings
        /// (notably Settings.KEY_QUICK_LOAD_GAME = KeyCode.F9!).
        /// </summary>
        [HarmonyPatch(typeof(InputManager), "OnGUI", new Type[0])]
        internal static class InputManagerOnGuiGuardPatch
        {
            private static bool Prefix()
            {
                if (IsModalOpen) return false;

                Event ev = Event.current;
                if (ev != null && (ev.type == EventType.KeyDown || ev.type == EventType.KeyUp))
                {
                    if (ev.control && (ev.keyCode == KeyCode.F9 || ev.keyCode == KeyCode.F10 || ev.keyCode == KeyCode.F11))
                    {
                        return false;
                    }
                    if (!Settings.DevMode && ev.keyCode == KeyCode.F11)
                    {
                        return false;
                    }
                }
                return true;
            }
        }
    }
}
