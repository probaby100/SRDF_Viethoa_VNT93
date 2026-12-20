using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ShadowrunDragonfallVietHoa
{
    /// <summary>
    /// Manages runtime Vietnamese NGUI BMFont construction (8 slots: 7 ScreenManager.ReferenceFonts 1x/2x + LargeBold),
    /// protects custom Materials/Textures/UIFonts/GameObjects via HideFlags.HideAndDontSave + strong static references,
    /// prevents ScreenManager.UpdateCheck from reverting refFont.replacement or calling Resources.UnloadAsset on our material,
    /// and swaps HelpScreen.helpSlide.material.mainTexture cleanly without ever touching HelpScreen.slideTex.
    /// </summary>
    internal static class FontAndVisualPatches
    {
        private sealed class RuntimeFontBundle
        {
            public string PackId;
            public readonly Dictionary<string, UIFont> ByKey = new Dictionary<string, UIFont>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<int, UIFont> Slot1x = new Dictionary<int, UIFont>();
            public readonly Dictionary<int, UIFont> Slot2x = new Dictionary<int, UIFont>();
            public UIFont LargeBold1x;
            public readonly List<UnityEngine.Object> StrongRefs = new List<UnityEngine.Object>();
        }

        private static readonly FieldInfo FLastHeight = AccessTools.Field(typeof(ScreenManager), "lastHeight");
        private static readonly FieldInfo FLastWidth = AccessTools.Field(typeof(ScreenManager), "lastWidth");
        private static readonly FieldInfo FLastRootCount = AccessTools.Field(typeof(ScreenManager), "lastRootCount");
        private static readonly FieldInfo FFontMFont = AccessTools.Field(typeof(UIFont), "mFont");
        private static readonly FieldInfo FHelpSlideTex = AccessTools.Field(typeof(HelpScreen), "slideTex");
        private static readonly FieldInfo FWidgetMTex = AccessTools.Field(typeof(UIWidget), "mTex");

        private static readonly Dictionary<string, RuntimeFontBundle> BuiltPacks = new Dictionary<string, RuntimeFontBundle>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<int, UIFont> CustomFontByInstanceId = new Dictionary<int, UIFont>();
        private static readonly Dictionary<int, UIFont> SavedVanillaReplacements = new Dictionary<int, UIFont>();
        private static readonly Dictionary<int, UIFont> SavedLargeBoldOriginals = new Dictionary<int, UIFont>();

        // Cached localized HelpSlide Texture2Ds ("vi100|1" .. "vi50|14"), HideFlags.HideAndDontSave + strong static ref
        private static readonly Dictionary<string, Texture2D> HelpSlideTextures = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        private static HelpScreen _activeHelpScreen;
        private static int _activeHelpTabIndex = -1;

        internal static bool IsCustomFont(UIFont font)
        {
            return font != null && CustomFontByInstanceId.ContainsKey(font.GetInstanceID());
        }

        internal static void ClearRuntimeCachesForReload()
        {
            // Detach custom fonts from ScreenManager and LargeBold first so nothing references destroyed materials
            RestoreAllVanillaFonts();

            foreach (RuntimeFontBundle bundle in BuiltPacks.Values)
            {
                if (bundle == null) continue;
                for (int i = 0; i < bundle.StrongRefs.Count; i++)
                {
                    if (bundle.StrongRefs[i] != null)
                    {
                        UnityEngine.Object.Destroy(bundle.StrongRefs[i]);
                    }
                }
                bundle.StrongRefs.Clear();
            }
            BuiltPacks.Clear();
            CustomFontByInstanceId.Clear();

            foreach (Texture2D tex in HelpSlideTextures.Values)
            {
                if (tex != null)
                {
                    UnityEngine.Object.Destroy(tex);
                }
            }
            HelpSlideTextures.Clear();
        }

        /// <summary>
        /// Returns a live Vietnamese UIFont for OverlayUI rendering (never uses new UnityEngine.Font(path)!).
        /// Prefers active pack's MediumNormal1x / MediumBold1x / LargeNormal1x, falling back safely to other pack
        /// or an existing ScreenManager reference font if the pack has no fonts yet.
        /// </summary>
        internal static UIFont GetOverlayFont(bool bold, bool large)
        {
            RuntimeFontBundle bundle = EnsurePackBuilt(ModConfig.FontPack);
            if (bundle == null)
            {
                string alt = string.Equals(ModConfig.FontPack, ModConfig.FontPackBeVietnamPro, StringComparison.OrdinalIgnoreCase)
                    ? ModConfig.FontPackCyberpunk
                    : ModConfig.FontPackBeVietnamPro;
                bundle = EnsurePackBuilt(alt);
            }

            if (bundle != null)
            {
                UIFont chosen = null;
                if (large)
                {
                    if (bundle.ByKey.TryGetValue("LargeNormal1x", out chosen) && chosen != null) return chosen;
                    if (bundle.Slot1x.TryGetValue(1, out chosen) && chosen != null) return chosen;
                }
                if (bold)
                {
                    if (bundle.ByKey.TryGetValue("MediumBold1x", out chosen) && chosen != null) return chosen;
                    if (bundle.Slot1x.TryGetValue(3, out chosen) && chosen != null) return chosen;
                }
                if (bundle.ByKey.TryGetValue("MediumNormal1x", out chosen) && chosen != null) return chosen;
                if (bundle.Slot1x.TryGetValue(4, out chosen) && chosen != null) return chosen;

                foreach (UIFont anyFont in bundle.ByKey.Values)
                {
                    if (anyFont != null) return anyFont;
                }
            }

            // Safe fallback if SDVH font pack is unavailable
            ScreenManager sm = ScreenManager.Instance;
            if (sm != null && sm.ReferenceFonts != null && sm.ReferenceFonts.Count > 0)
            {
                int idx = large ? 1 : (bold ? 3 : 4);
                if (idx >= sm.ReferenceFonts.Count) idx = 0;
                return sm.ReferenceFonts[idx];
            }

            return null;
        }

        private static RuntimeFontBundle EnsurePackBuilt(string packId)
        {
            if (string.IsNullOrEmpty(packId)) packId = ModConfig.FontPackCyberpunk;

            RuntimeFontBundle existing;
            if (BuiltPacks.TryGetValue(packId, out existing) && existing != null)
            {
                return existing;
            }

            SdvhStore store = ModBootstrap.Store;
            if (store == null || store.FontPacks == null || store.FontPacks.Count == 0)
            {
                return null;
            }

            BmFontPackData packData;
            if (!store.FontPacks.TryGetValue(packId, out packData) || packData == null)
            {
                // Fallback to first available pack in store
                foreach (BmFontPackData candidate in store.FontPacks.Values)
                {
                    if (candidate != null && candidate.Variants.Count > 0)
                    {
                        packData = candidate;
                        packId = candidate.PackId;
                        break;
                    }
                }
                if (packData == null) return null;
            }

            Shader shader = Shader.Find("Unlit/Transparent Colored");
            if (shader == null)
            {
                Doorstop.Entrypoint.Log("ERROR: Shader 'Unlit/Transparent Colored' not found!");
                return null;
            }

            RuntimeFontBundle bundle = new RuntimeFontBundle();
            bundle.PackId = packData.PackId;

            for (int i = 0; i < packData.Variants.Count; i++)
            {
                BmFontVariantData vd = packData.Variants[i];
                if (vd == null || vd.PngBytes == null || vd.PngBytes.Length == 0) continue;

                try
                {
                    UIFont uiFont = CreateRuntimeUIFont(packData.PackId, vd, shader, bundle.StrongRefs);
                    if (uiFont == null) continue;

                    bundle.ByKey[vd.Key] = uiFont;
                    CustomFontByInstanceId[uiFont.GetInstanceID()] = uiFont;

                    bool is2x = string.Equals(vd.Scale, "2x", StringComparison.OrdinalIgnoreCase);
                    if (vd.RefSlot >= 0)
                    {
                        if (is2x) bundle.Slot2x[vd.RefSlot] = uiFont;
                        else bundle.Slot1x[vd.RefSlot] = uiFont;
                    }
                    else if (vd.RefSlot == -1 || vd.Key.IndexOf("LargeBold", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        bundle.LargeBold1x = uiFont;
                    }
                }
                catch (Exception ex)
                {
                    Doorstop.Entrypoint.Log("Failed building runtime UIFont '" + vd.Key + "': " + ex);
                }
            }

            BuiltPacks[packData.PackId] = bundle;
            Doorstop.Entrypoint.Log("Built runtime NGUI BMFont pack '" + packData.PackId + "' (" + bundle.ByKey.Count + " variants).");
            return bundle;
        }

        private static UIFont CreateRuntimeUIFont(
            string packId,
            BmFontVariantData vd,
            Shader shader,
            List<UnityEngine.Object> strongRefs)
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            tex.name = "SRDF_VH_Tex_" + packId + "_" + vd.Key;
            tex.hideFlags = HideFlags.HideAndDontSave;
            if (!tex.LoadImage(vd.PngBytes))
            {
                UnityEngine.Object.Destroy(tex);
                Doorstop.Entrypoint.Log("Texture2D.LoadImage failed for " + vd.Key);
                return null;
            }
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.anisoLevel = 0;

            Material mat = new Material(shader);
            mat.name = "SRDF_VH_Mat_" + packId + "_" + vd.Key;
            mat.mainTexture = tex;
            mat.hideFlags = HideFlags.HideAndDontSave;

            GameObject go = new GameObject("SRDF_VH_Font_" + packId + "_" + vd.Key);
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;

            UIFont uiFont = go.AddComponent<UIFont>();
            uiFont.hideFlags = HideFlags.HideAndDontSave;

            BMFont bm = uiFont.bmFont;
            if (bm == null)
            {
                bm = new BMFont();
                if (FFontMFont != null) FFontMFont.SetValue(uiFont, bm);
            }
            bm.Clear();
            bm.charSize = vd.CharSize;
            bm.baseOffset = vd.BaseOffset;
            bm.texWidth = vd.TexWidth > 0 ? vd.TexWidth : tex.width;
            bm.texHeight = vd.TexHeight > 0 ? vd.TexHeight : tex.height;

            if (vd.Glyphs != null)
            {
                for (int g = 0; g < vd.Glyphs.Length; g++)
                {
                    BmGlyphData gd = vd.Glyphs[g];
                    BMGlyph glyph = bm.GetGlyph(gd.Index, true);
                    glyph.x = gd.X;
                    glyph.y = gd.Y;
                    glyph.width = gd.Width;
                    glyph.height = gd.Height;
                    glyph.offsetX = gd.OffsetX;
                    glyph.offsetY = gd.OffsetY;
                    glyph.advance = gd.Advance;
                    glyph.channel = gd.Channel;
                }
            }

            if (vd.Kernings != null)
            {
                for (int k = 0; k < vd.Kernings.Length; k++)
                {
                    BmKerningData kd = vd.Kernings[k];
                    // NGUI UIFont.Print calls secondGlyph.GetKerning(prevChar)
                    BMGlyph secondGlyph = bm.GetGlyph(kd.Second, false);
                    if (secondGlyph != null)
                    {
                        secondGlyph.SetKerning(kd.First, kd.Amount);
                    }
                }
            }

            uiFont.atlas = null;
            uiFont.material = mat;
            uiFont.uvRect = new Rect(0f, 0f, 1f, 1f);
            uiFont.horizontalSpacing = 0;
            uiFont.verticalSpacing = 0;

            strongRefs.Add(tex);
            strongRefs.Add(mat);
            strongRefs.Add(uiFont);
            strongRefs.Add(go);
            return uiFont;
        }

        internal static void ApplyActiveFonts()
        {
            ScreenManager sm = ScreenManager.Instance;
            if (ModConfig.Language == LanguageMode.En)
            {
                RestoreAllVanillaFonts();
                return;
            }

            RuntimeFontBundle bundle = EnsurePackBuilt(ModConfig.FontPack);
            if (bundle == null) return;

            // 1. Apply 7 ScreenManager.ReferenceFonts slots (1x or 2x matching ScreenManager.FontScale)
            if (sm != null && sm.ReferenceFonts != null)
            {
                bool use2x = sm.FontScale >= 2;
                for (int slot = 0; slot < sm.ReferenceFonts.Count; slot++)
                {
                    UIFont refFont = sm.ReferenceFonts[slot];
                    if (refFont == null) continue;

                    CaptureVanillaReplacement(refFont);

                    UIFont target = null;
                    if (use2x)
                    {
                        bundle.Slot2x.TryGetValue(slot, out target);
                    }
                    if (target == null)
                    {
                        bundle.Slot1x.TryGetValue(slot, out target);
                    }

                    if (target != null && refFont.replacement != target)
                    {
                        refFont.replacement = target;
                    }
                }
            }

            // 2. Sweep LargeBold in sharedassets2.assets (and any other loaded UIFont matching LargeBold)
            ApplyLargeBoldFonts(bundle);
        }

        internal static void ApplyLargeBoldFontsOnSceneLoad()
        {
            if (ModConfig.Language == LanguageMode.En)
            {
                RestoreLargeBoldVanillaFonts();
                return;
            }

            RuntimeFontBundle bundle = EnsurePackBuilt(ModConfig.FontPack);
            if (bundle == null) return;
            ApplyLargeBoldFonts(bundle);
        }

        private static void ApplyLargeBoldFonts(RuntimeFontBundle bundle)
        {
            if (bundle == null || bundle.LargeBold1x == null) return;

            try
            {
                UIFont[] allFonts = Resources.FindObjectsOfTypeAll(typeof(UIFont)) as UIFont[];
                if (allFonts == null) return;

                for (int i = 0; i < allFonts.Length; i++)
                {
                    UIFont f = allFonts[i];
                    if (f == null || IsCustomFont(f)) continue;

                    string name = f.name ?? string.Empty;
                    if (string.Equals(name, "LargeBold", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "LargeBold1x", StringComparison.OrdinalIgnoreCase))
                    {
                        int id = f.GetInstanceID();
                        if (!SavedLargeBoldOriginals.ContainsKey(id))
                        {
                            UIFont origRep = f.replacement;
                            SavedLargeBoldOriginals[id] = IsCustomFont(origRep) ? null : origRep;
                        }

                        if (f.replacement != bundle.LargeBold1x)
                        {
                            f.replacement = bundle.LargeBold1x;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ApplyLargeBoldFonts error: " + ex.Message);
            }
        }

        private static void CaptureVanillaReplacement(UIFont refFont)
        {
            if (refFont == null) return;
            UIFont rep = refFont.replacement;
            if (rep != null && !IsCustomFont(rep))
            {
                SavedVanillaReplacements[refFont.GetInstanceID()] = rep;
            }
        }

        private static void RestoreAllVanillaFonts()
        {
            ScreenManager sm = ScreenManager.Instance;
            if (sm != null && sm.ReferenceFonts != null)
            {
                for (int i = 0; i < sm.ReferenceFonts.Count; i++)
                {
                    UIFont refFont = sm.ReferenceFonts[i];
                    if (refFont == null) continue;
                    if (IsCustomFont(refFont.replacement))
                    {
                        UIFont vanilla;
                        if (SavedVanillaReplacements.TryGetValue(refFont.GetInstanceID(), out vanilla) && vanilla != null)
                        {
                            refFont.replacement = vanilla;
                        }
                        else
                        {
                            refFont.replacement = null;
                        }
                    }
                }
            }

            RestoreLargeBoldVanillaFonts();
        }

        private static void RestoreLargeBoldVanillaFonts()
        {
            try
            {
                UIFont[] allFonts = Resources.FindObjectsOfTypeAll(typeof(UIFont)) as UIFont[];
                if (allFonts == null) return;

                for (int i = 0; i < allFonts.Length; i++)
                {
                    UIFont f = allFonts[i];
                    if (f == null || IsCustomFont(f)) continue;
                    if (IsCustomFont(f.replacement))
                    {
                        UIFont orig;
                        if (SavedLargeBoldOriginals.TryGetValue(f.GetInstanceID(), out orig))
                        {
                            f.replacement = orig;
                        }
                        else
                        {
                            f.replacement = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("RestoreLargeBoldVanillaFonts error: " + ex.Message);
            }
        }

        private static Texture2D GetOrCreateHelpSlideTexture(LanguageMode mode, int slideNumber)
        {
            if (mode == LanguageMode.En) return null;
            SdvhStore store = ModBootstrap.Store;
            if (store == null) return null;

            string edition = (mode == LanguageMode.Vi50) ? "vi50" : "vi100";
            string key = SdvhStore.MakeHelpSlideKey(edition, slideNumber);

            Texture2D cached;
            if (HelpSlideTextures.TryGetValue(key, out cached) && cached != null)
            {
                return cached;
            }

            byte[] pngBytes;
            if (!store.TryGetHelpSlidePng(mode, slideNumber, out pngBytes))
            {
                return null;
            }

            Texture2D tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            tex.name = "SRDF_VH_HelpSlide_" + edition + "_" + slideNumber.ToString("00");
            tex.hideFlags = HideFlags.HideAndDontSave;
            if (!tex.LoadImage(pngBytes))
            {
                UnityEngine.Object.Destroy(tex);
                return null;
            }
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            HelpSlideTextures[key] = tex;
            return tex;
        }

        internal static void RefreshActiveHelpScreen()
        {
            if (_activeHelpScreen == null || _activeHelpTabIndex < 0) return;
            ApplyHelpSlideTexture(_activeHelpScreen, _activeHelpTabIndex);
        }

        private static void ApplyHelpSlideTexture(HelpScreen screen, int index)
        {
            if (screen == null || screen.helpSlide == null || screen.helpSlide.material == null) return;

            try
            {
                if (ModConfig.Language == LanguageMode.En)
                {
                    if (FHelpSlideTex != null)
                    {
                        Texture2D vanillaTex = FHelpSlideTex.GetValue(screen) as Texture2D;
                        if (vanillaTex != null)
                        {
                            screen.helpSlide.material.mainTexture = vanillaTex;
                            if (FWidgetMTex != null) FWidgetMTex.SetValue(screen.helpSlide, null);
                            screen.helpSlide.MarkAsChanged();
                        }
                    }
                    return;
                }

                // NEVER assign our custom texture to screen.slideTex (OnTabClick calls Resources.UnloadAsset(this.slideTex)!)
                Texture2D customTex = GetOrCreateHelpSlideTexture(ModConfig.Language, index + 1);
                if (customTex != null)
                {
                    screen.helpSlide.material.mainTexture = customTex;
                    if (FWidgetMTex != null) FWidgetMTex.SetValue(screen.helpSlide, null);
                    screen.helpSlide.MarkAsChanged();
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("ApplyHelpSlideTexture error: " + ex.Message);
            }
        }

        [HarmonyPatch(typeof(ScreenManager), "Awake", new Type[0])]
        internal static class ScreenManagerAwakePatch
        {
            private static void Postfix()
            {
                ModBootstrap.EnsureRuntimeObject();
            }
        }

        /// <summary>
        /// Intercepts ScreenManager.UpdateCheck so:
        ///   1) Before vanilla runs its font-swap loop, we temporarily detach any custom UIFont
        ///      so vanilla NEVER calls Resources.UnloadAsset(ourCustomMaterial)!
        ///   2) After vanilla finishes updating UIRoot scaling, fontScale (1x/2x), and ReferenceTextures,
        ///      we capture the fresh vanilla font replacement and immediately re-apply our Vietnamese pack + LargeBold.
        /// </summary>
        [HarmonyPatch(typeof(ScreenManager), "UpdateCheck", new Type[0])]
        internal static class ScreenManagerUpdateCheckPatch
        {
            private static void Prefix(ScreenManager __instance, out bool __state)
            {
                __state = false;
                if (__instance == null) return;

                int lastH = FLastHeight != null ? (int)FLastHeight.GetValue(__instance) : 0;
                int lastW = FLastWidth != null ? (int)FLastWidth.GetValue(__instance) : 0;
                int lastRoots = FLastRootCount != null ? (int)FLastRootCount.GetValue(__instance) : 0;
                int curRoots = (UIRoot.list != null) ? UIRoot.list.Count : 0;

                if (Screen.height == lastH && Screen.width == lastW && lastRoots == curRoots)
                {
                    return;
                }

                __state = true;
                if (__instance.ReferenceFonts == null) return;

                // Detach custom replacements before vanilla calls Resources.UnloadAsset(prev.material)
                for (int i = 0; i < __instance.ReferenceFonts.Count; i++)
                {
                    UIFont refFont = __instance.ReferenceFonts[i];
                    if (refFont == null) continue;
                    if (IsCustomFont(refFont.replacement))
                    {
                        UIFont vanilla;
                        if (SavedVanillaReplacements.TryGetValue(refFont.GetInstanceID(), out vanilla) && vanilla != null)
                        {
                            refFont.replacement = vanilla;
                        }
                        else
                        {
                            refFont.replacement = null;
                        }
                    }
                }
            }

            private static void Postfix(ScreenManager __instance, bool __state)
            {
                if (!__state || __instance == null) return;

                if (__instance.ReferenceFonts != null)
                {
                    for (int i = 0; i < __instance.ReferenceFonts.Count; i++)
                    {
                        CaptureVanillaReplacement(__instance.ReferenceFonts[i]);
                    }
                }

                ApplyActiveFonts();
                OverlayUI.OnFontsUpdated();
            }
        }

        [HarmonyPatch(typeof(HelpScreen), "OnTabClick", new Type[] { typeof(int) })]
        internal static class HelpScreenOnTabClickPatch
        {
            private static void Postfix(HelpScreen __instance, int index)
            {
                _activeHelpScreen = __instance;
                _activeHelpTabIndex = index;
                ApplyHelpSlideTexture(__instance, index);
            }
        }

        [HarmonyPatch(typeof(HelpScreen), "Uninitialize", new Type[0])]
        internal static class HelpScreenUninitializePatch
        {
            private static void Postfix(HelpScreen __instance)
            {
                if (_activeHelpScreen == __instance)
                {
                    _activeHelpScreen = null;
                    _activeHelpTabIndex = -1;
                }
            }
        }
    }
}
