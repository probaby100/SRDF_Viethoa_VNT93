using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using HarmonyLib;

namespace ShadowrunDragonfallVietHoa
{
    public static class ModBootstrap
    {
        public const string HarmonyId = "vn.vnt93.shadowrundragonfall.viethoa";
        public const string PackFileName = "srdf_viethoa.sdvh";

        private static bool _initialized;
        private static string _modDir;
        private static Harmony _harmony;

        public static SdvhStore Store { get; private set; }

        public static void Initialize(string modDir)
        {
            if (_initialized) return;
            _initialized = true;
            _modDir = modDir;

            try
            {
                ModConfig.Load(_modDir);
                Doorstop.Entrypoint.Log("Config loaded: lang=" + ModConfig.LanguageToCode(ModConfig.Language) +
                    ", font=" + ModConfig.FontPack +
                    ", banner=" + ModConfig.ShowMainMenuCredit +
                    ", firstLaunchDone=" + ModConfig.FirstLaunchDone);

                LoadPackInternal();

                // Ensure engine stays on EN-US so legacy SRR .mo files are never loaded
                Settings.Language = Constants.LANGUAGE_ENGLISH_US;

                _harmony = new Harmony(HarmonyId);
                _harmony.PatchAll(Assembly.GetExecutingAssembly());
                Doorstop.Entrypoint.Log("Harmony patches applied cleanly via PatchAll.");
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ModBootstrap.Initialize error: " + ex);
            }
        }

        internal static void EnsureRuntimeObject()
        {
            try
            {
                OverlayUI.CreateIfNeeded();
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("EnsureRuntimeObject error: " + ex);
            }
        }

        private static bool LoadPackInternal()
        {
            string packPath = Path.Combine(_modDir, PackFileName);
            if (!File.Exists(packPath))
            {
                Doorstop.Entrypoint.Log("WARNING: Pack file not found: " + packPath);
                Store = null;
                return false;
            }

            try
            {
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                SdvhStore loaded = SdvhStore.Load(packPath);
                sw.Stop();
                Store = loaded;
                Doorstop.Entrypoint.Log(string.Format(
                    "Loaded {0} ({1}, {2}) in {3} ms: convos={4}, shared={5}, dynAllow={6}, dynEntries={7}, baked={8}, fontPacks={9}, helpSlides={10}",
                    PackFileName,
                    loaded.PackVersion,
                    loaded.PackKind,
                    sw.ElapsedMilliseconds,
                    loaded.Conversations.Count,
                    loaded.SharedStrings.Count,
                    loaded.DynamicVarAllowlist.Count,
                    loaded.DynamicVarEntries.Count,
                    loaded.BakedUiLabels.Count,
                    loaded.FontPacks.Count,
                    loaded.HelpSlides.Count));
                return true;
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ERROR loading " + packPath + ": " + ex);
                return false;
            }
        }

        internal static void SetLanguageMode(LanguageMode mode, bool showToast)
        {
            ModConfig.Language = mode;
            if (mode == LanguageMode.Vi100 || mode == LanguageMode.Vi50)
            {
                ModConfig.LastVietnameseLanguage = mode;
            }
            ModConfig.Save();

            FontAndVisualPatches.ApplyActiveFonts();
            LocalizationPatches.RefreshAllBakedLabels();
            if (MainMenuScene.HasInstance() && MainMenuScene.Instance != null)
            {
                MainMenuScene.Instance.Refresh();
            }
            DialoguePatches.RefreshActiveConversation();
            FontAndVisualPatches.RefreshActiveHelpScreen();
            OverlayUI.OnConfigOrStoreChanged();

            if (showToast)
            {
                OverlayUI.ShowToast("Ngôn ngữ: " + ModConfig.LanguageDisplayName(mode));
            }
        }

        internal static void SetFontPack(string packId, bool showToast)
        {
            if (string.Equals(packId, ModConfig.FontPackBeVietnamPro, StringComparison.OrdinalIgnoreCase))
            {
                ModConfig.FontPack = ModConfig.FontPackBeVietnamPro;
            }
            else
            {
                ModConfig.FontPack = ModConfig.FontPackCyberpunk;
            }
            ModConfig.Save();

            FontAndVisualPatches.ApplyActiveFonts();
            OverlayUI.OnConfigOrStoreChanged();

            if (showToast)
            {
                OverlayUI.ShowToast("Phông chữ: " + ModConfig.FontDisplayName(ModConfig.FontPack));
            }
        }

        internal static void SetShowMainMenuCredit(bool show, bool showToast)
        {
            ModConfig.ShowMainMenuCredit = show;
            ModConfig.Save();
            OverlayUI.OnConfigOrStoreChanged();

            if (showToast)
            {
                OverlayUI.ShowToast(show
                    ? "Đã bật dòng giới thiệu Việt Hóa ở Menu chính"
                    : "Đã tắt dòng giới thiệu Việt Hóa ở Menu chính");
            }
        }

        internal static void ReloadStore(bool showToast)
        {
            FontAndVisualPatches.ClearRuntimeCachesForReload();
            bool ok = LoadPackInternal();

            FontAndVisualPatches.ApplyActiveFonts();
            LocalizationPatches.RefreshAllBakedLabels();
            if (MainMenuScene.HasInstance() && MainMenuScene.Instance != null)
            {
                MainMenuScene.Instance.Refresh();
            }
            DialoguePatches.RefreshActiveConversation();
            FontAndVisualPatches.RefreshActiveHelpScreen();
            OverlayUI.OnConfigOrStoreChanged();

            if (showToast)
            {
                OverlayUI.ShowToast(ok
                    ? "Đã tải lại gói Việt Hóa (" + Store.PackVersion + ")"
                    : "Lỗi tải lại srdf_viethoa.sdvh (xem srdf_viethoa.log)");
            }
        }
    }
}
