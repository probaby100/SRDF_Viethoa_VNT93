using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using isogame;
using Localize;
using UnityEngine;

namespace ShadowrunDragonfallVietHoa
{
    /// <summary>
    /// Localization hooks for:
    ///   - Locking Settings.Language = "EN-US" (disabling legacy SRR .mo files)
    ///   - Localize.Strings.T (both overloads)
    ///   - Localize.ContentStrings.T (both overloads, cooperating with DialoguePatches)
    ///   - Utilities.ParseTextExpansion (display-time translation strictly for DYNAMIC_VAR_ALLOWLIST; NEVER Set Variable!)
    ///   - UILabel.OnStart (baked UILabels with per-instance original EN cache for live F9/Ctrl+F10 hot-swap)
    /// </summary>
    internal static class LocalizationPatches
    {
        private sealed class BakedLabelRecord
        {
            public UILabel Label;
            public string OriginalEnglish;
        }

        private static readonly Dictionary<int, BakedLabelRecord> TrackedBakedLabels = new Dictionary<int, BakedLabelRecord>();
        private static bool _applyingBakedLabel;

        private static readonly FieldInfo FTeamFocusTitle = AccessTools.Field(typeof(TeamAdvancementScreen), "focusDescriptionTitle");
        private static readonly FieldInfo FTeamLastNode = AccessTools.Field(typeof(TeamAdvancementScreen), "lastClickedNode");
        private static readonly FieldInfo FTeamLastVariant = AccessTools.Field(typeof(TeamAdvancementScreen), "lastClickedVariant");

        internal static void RefreshAllBakedLabels()
        {
            SdvhStore store = ModBootstrap.Store;
            LanguageMode mode = ModConfig.Language;

            // Sweep active scene UILabels to pick up any label created before initial sweep
            try
            {
                UILabel[] sceneLabels = UnityEngine.Object.FindObjectsOfType(typeof(UILabel)) as UILabel[];
                if (sceneLabels != null)
                {
                    for (int i = 0; i < sceneLabels.Length; i++)
                    {
                        RegisterIfBaked(sceneLabels[i]);
                    }
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("RefreshAllBakedLabels sweep error: " + ex.Message);
            }

            List<int> deadIds = null;
            _applyingBakedLabel = true;
            try
            {
                foreach (KeyValuePair<int, BakedLabelRecord> kv in TrackedBakedLabels)
                {
                    BakedLabelRecord rec = kv.Value;
                    if (rec == null || rec.Label == null)
                    {
                        if (deadIds == null) deadIds = new List<int>();
                        deadIds.Add(kv.Key);
                        continue;
                    }

                    string targetText = rec.OriginalEnglish;
                    if (mode != LanguageMode.En && store != null)
                    {
                        string tr;
                        if (store.TryGetBakedLabel(rec.OriginalEnglish, mode, out tr))
                        {
                            targetText = tr;
                        }
                    }

                    if (!string.Equals(rec.Label.text, targetText, StringComparison.Ordinal))
                    {
                        rec.Label.text = targetText;
                        rec.Label.MarkAsChanged();
                    }
                }
            }
            finally
            {
                _applyingBakedLabel = false;
            }

            if (deadIds != null)
            {
                for (int i = 0; i < deadIds.Count; i++)
                {
                    TrackedBakedLabels.Remove(deadIds[i]);
                }
            }
        }

        private static void RegisterIfBaked(UILabel label)
        {
            if (label == null || OverlayUI.IsOverlayObject(label.gameObject)) return;

            int id = label.GetInstanceID();
            if (TrackedBakedLabels.ContainsKey(id)) return;

            SdvhStore store = ModBootstrap.Store;
            if (store == null) return;

            string raw = label.text;
            if (string.IsNullOrEmpty(raw)) return;

            if (store.ContainsBakedLabel(raw))
            {
                BakedLabelRecord rec = new BakedLabelRecord();
                rec.Label = label;
                rec.OriginalEnglish = raw;
                TrackedBakedLabels[id] = rec;
            }
        }

        private static string SafeFormat(string translatedFmt, string originalFmt, object[] args)
        {
            if (args == null || args.Length == 0) return translatedFmt;
            try
            {
                return string.Format(translatedFmt, args);
            }
            catch (FormatException)
            {
                try
                {
                    return string.Format(originalFmt, args);
                }
                catch
                {
                    return translatedFmt;
                }
            }
        }

        private static string ApplyExpansionCase(string value, int typeVal)
        {
            if (string.IsNullOrEmpty(value)) return value ?? string.Empty;
            switch (typeVal)
            {
                case 1: return value.ToUpper();
                case 2: return Utilities.UppercaseFirst(value);
                case 3: return value.ToLower();
                default: return value;
            }
        }

        private static string ResolveStringVariableValue(
            string scope,
            string varNameLower,
            Dictionary<string, TsVariant> storyVars,
            out bool isStringType)
        {
            isStringType = false;

            if (scope == "story")
            {
                if (storyVars == null && FileLoader.HasInstance() && RunManager.storyVariables != null)
                {
                    string projId = FileLoader.Instance.ActiveProjectId;
                    if (!string.IsNullOrEmpty(projId) && RunManager.storyVariables.ContainsKey(projId))
                    {
                        storyVars = RunManager.storyVariables[projId];
                    }
                }
                if (storyVars == null) return null;
                foreach (KeyValuePair<string, TsVariant> kv in storyVars)
                {
                    if (kv.Key != null && string.Equals(kv.Key.ToLowerInvariant(), varNameLower, StringComparison.Ordinal))
                    {
                        TsVariant v = kv.Value;
                        if (v == null) return null;
                        string typeName = (v.variableref_value != null) ? v.variableref_value.typeName : null;
                        if (string.IsNullOrEmpty(typeName) && FileLoader.HasInstance() && FileLoader.Instance.activeStory != null)
                        {
                            List<TsParam> storyParams = FileLoader.Instance.activeStory.variables;
                            if (storyParams != null)
                            {
                                for (int i = 0; i < storyParams.Count; i++)
                                {
                                    TsParam tp = storyParams[i];
                                    if (tp != null && tp.name != null && string.Equals(tp.name.ToLowerInvariant(), varNameLower, StringComparison.Ordinal))
                                    {
                                        typeName = tp.typeName;
                                        break;
                                    }
                                }
                            }
                        }
                        if (string.Equals(typeName, "string", StringComparison.Ordinal))
                        {
                            isStringType = true;
                            return v.string_value;
                        }
                        return null;
                    }
                }
                return null;
            }

            if (scope == "scene")
            {
                if (!RunManager.HasInstance() || RunManager.Instance == null || RunManager.Instance.sceneVariables == null)
                {
                    return null;
                }
                foreach (KeyValuePair<string, TsVariant> kv in RunManager.Instance.sceneVariables)
                {
                    if (kv.Key != null && string.Equals(kv.Key.ToLowerInvariant(), varNameLower, StringComparison.Ordinal))
                    {
                        TsVariant v = kv.Value;
                        if (v == null || v.variableref_value == null) return null;
                        if (string.Equals(v.variableref_value.typeName, "string", StringComparison.Ordinal))
                        {
                            isStringType = true;
                            return v.string_value;
                        }
                        return null;
                    }
                }
            }

            return null;
        }

        [HarmonyPatch(typeof(Localize.Strings), "SetCultureFromString", new Type[] { typeof(string) })]
        internal static class LockEnglishCulturePatch
        {
            private static void Prefix(ref string str)
            {
                // Keep engine on EN-US so legacy SRR .mo catalogs are never loaded.
                Settings.Language = Constants.LANGUAGE_ENGLISH_US;
                str = Constants.LANGUAGE_ENGLISH_US;
            }
        }

        [HarmonyPatch(typeof(Localize.Strings), "T", new Type[] { typeof(string) })]
        internal static class StringsTPatch1
        {
            private static bool Prefix(string msg, ref string __result)
            {
                if (msg == null)
                {
                    __result = string.Empty;
                    return false;
                }

                SdvhStore store = ModBootstrap.Store;
                if (ModConfig.Language != LanguageMode.En && store != null)
                {
                    string tr;
                    if (store.TryGetShared(msg, ModConfig.Language, out tr))
                    {
                        __result = tr;
                        return false;
                    }
                }

                __result = msg;
                return false;
            }
        }

        [HarmonyPatch(typeof(Localize.Strings), "T", new Type[] { typeof(string), typeof(object[]) })]
        internal static class StringsTPatch2
        {
            private static bool Prefix(string msg, object[] args, ref string __result)
            {
                if (msg == null)
                {
                    __result = string.Empty;
                    return false;
                }

                string fmt = msg;
                SdvhStore store = ModBootstrap.Store;
                if (ModConfig.Language != LanguageMode.En && store != null)
                {
                    string tr;
                    if (store.TryGetShared(msg, ModConfig.Language, out tr))
                    {
                        fmt = tr;
                    }
                }

                __result = SafeFormat(fmt, msg, args);
                return false;
            }
        }

        [HarmonyPatch(typeof(Localize.ContentStrings), "T", new Type[] { typeof(string) })]
        internal static class ContentStringsTPatch1
        {
            private static bool Prefix(string msg, ref string __result)
            {
                if (msg == null)
                {
                    __result = string.Empty;
                    return false;
                }

                string convoResult;
                if (DialoguePatches.TryConsumePending(msg, out convoResult))
                {
                    __result = convoResult;
                    return false;
                }

                SdvhStore store = ModBootstrap.Store;
                if (ModConfig.Language != LanguageMode.En && store != null)
                {
                    string tr;
                    if (store.TryGetShared(msg, ModConfig.Language, out tr))
                    {
                        __result = tr;
                        return false;
                    }
                }

                __result = msg;
                return false;
            }
        }

        [HarmonyPatch(typeof(Localize.ContentStrings), "T", new Type[] { typeof(string), typeof(object[]) })]
        internal static class ContentStringsTPatch2
        {
            private static bool Prefix(string msg, object[] args, ref string __result)
            {
                if (msg == null)
                {
                    __result = string.Empty;
                    return false;
                }

                string fmt = msg;
                SdvhStore store = ModBootstrap.Store;
                if (ModConfig.Language != LanguageMode.En && store != null)
                {
                    string tr;
                    if (store.TryGetShared(msg, ModConfig.Language, out tr))
                    {
                        fmt = tr;
                    }
                }

                __result = SafeFormat(fmt, msg, args);
                return false;
            }
        }

        /// <summary>
        /// Translates dynamic display variables AT DISPLAY TIME only, strictly gated by DYNAMIC_VAR_ALLOWLIST.
        /// Never mutates RunManager.sceneVariables or RunManager.storyVariables so Compare String triggers remain 100% intact.
        /// </summary>
        [HarmonyPatch]
        internal static class ParseTextExpansionPatch
        {
            internal static MethodBase TargetMethod()
            {
                return AccessTools.Method(typeof(Utilities), "ParseTextExpansion", null, null);
            }

            private static bool Prefix(
                string text,
                int startIndex,
                Player listener,
                Player speaker,
                object type,
                Dictionary<string, TsVariant> storyVars,
                ref string __result)
            {
                if (ModConfig.Language == LanguageMode.En || string.IsNullOrEmpty(text))
                {
                    return true;
                }

                SdvhStore store = ModBootstrap.Store;
                if (store == null || store.DynamicVarAllowlist.Count == 0)
                {
                    return true;
                }

                int typeVal = 0;
                try { typeVal = Convert.ToInt32(type); }
                catch { typeVal = 0; }

                int prefixLen;
                switch (typeVal)
                {
                    case 0: prefixLen = 1; break; // $(
                    case 1: prefixLen = 3; break; // $++(
                    case 2: prefixLen = 2; break; // $+(
                    case 3: prefixLen = 2; break; // $-(
                    default: return true;
                }

                int openPos = startIndex + prefixLen;
                if (openPos < 0 || openPos + 8 > text.Length)
                {
                    return true;
                }

                string lower = text.ToLowerInvariant();
                string scope = null;
                if (lower.IndexOf("(story.", openPos, 7) == openPos)
                {
                    scope = "story";
                }
                else if (lower.IndexOf("(scene.", openPos, 7) == openPos)
                {
                    scope = "scene";
                }
                else
                {
                    return true;
                }

                int nameStart = openPos + 7;
                if (nameStart >= text.Length) return true;

                int closeParen = lower.IndexOf(")", nameStart);
                if (closeParen <= nameStart) return true;

                string varNameLower = lower.Substring(nameStart, closeParen - nameStart);
                if (!store.IsDynamicVarAllowlisted(scope, varNameLower))
                {
                    return true;
                }

                bool isStringType;
                string rawValue = ResolveStringVariableValue(scope, varNameLower, storyVars, out isStringType);
                if (!isStringType || string.IsNullOrEmpty(rawValue))
                {
                    return true;
                }

                Player pc = DialoguePatches.GetActivePcPlayer();
                if (pc == null)
                {
                    if (listener != null && !listener.isNPC) pc = listener;
                    else if (speaker != null && !speaker.isNPC) pc = speaker;
                }
                bool isFemale = pc != null && pc.thisGender == Player.Gender.FEMALE;

                string translated;
                if (!store.TryGetDynamicVar(scope, varNameLower, rawValue, ModConfig.Language, isFemale, out translated))
                {
                    return true;
                }

                string formatted = ApplyExpansionCase(translated, typeVal);
                string removed = text.Remove(startIndex, (closeParen - startIndex) + 1);
                __result = removed.Insert(startIndex, formatted);
                return false;
            }
        }

        [HarmonyPatch(typeof(UILabel), "OnStart", new Type[0])]
        internal static class UILabelOnStartPatch
        {
            private static void Postfix(UILabel __instance)
            {
                if (_applyingBakedLabel || __instance == null) return;
                if (OverlayUI.IsOverlayObject(__instance.gameObject)) return;

                SdvhStore store = ModBootstrap.Store;
                if (store == null) return;

                string raw = __instance.text;
                if (string.IsNullOrEmpty(raw) || !store.ContainsBakedLabel(raw)) return;

                int id = __instance.GetInstanceID();
                BakedLabelRecord rec;
                if (!TrackedBakedLabels.TryGetValue(id, out rec))
                {
                    rec = new BakedLabelRecord();
                    rec.Label = __instance;
                    rec.OriginalEnglish = raw;
                    TrackedBakedLabels[id] = rec;
                }
                else
                {
                    rec.Label = __instance;
                }

                if (ModConfig.Language != LanguageMode.En)
                {
                    string tr;
                    if (store.TryGetBakedLabel(rec.OriginalEnglish, ModConfig.Language, out tr) && !string.Equals(raw, tr, StringComparison.Ordinal))
                    {
                        _applyingBakedLabel = true;
                        try
                        {
                            __instance.text = tr;
                            __instance.MarkAsChanged();
                        }
                        finally
                        {
                            _applyingBakedLabel = false;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// TeamAdvancementScreen.OnHover assigns focusDescriptionTitle.text = "{0} // {1}" (node.name, variant.name)
        /// WITHOUT calling Localize.Strings.T. Localize both parts cleanly in Postfix.
        /// </summary>
        [HarmonyPatch(typeof(TeamAdvancementScreen), "OnHover", new Type[] { typeof(bool), typeof(CrewNode), typeof(CharacterVariant) })]
        internal static class TeamAdvancementOnHoverPatch
        {
            private static void Postfix(TeamAdvancementScreen __instance, bool hoverOn, CrewNode node, CharacterVariant variant)
            {
                if (__instance == null || FTeamFocusTitle == null) return;
                UILabel titleLabel = FTeamFocusTitle.GetValue(__instance) as UILabel;
                if (titleLabel == null) return;

                CrewNode activeNode = hoverOn ? node : (FTeamLastNode != null ? FTeamLastNode.GetValue(__instance) as CrewNode : null);
                CharacterVariant activeVariant = hoverOn ? variant : (FTeamLastVariant != null ? FTeamLastVariant.GetValue(__instance) as CharacterVariant : null);
                if (activeNode == null || activeVariant == null) return;

                string nName = Localize.Strings.T(activeNode.name ?? string.Empty);
                string vName = Localize.Strings.T(activeVariant.name ?? string.Empty);
                titleLabel.text = string.Format("{0} // {1}", nName, vName);
                titleLabel.MarkAsChanged();
            }
        }

        /// <summary>
        /// KarmaEntry.Initialize passes raw Utilities.FromEnumToString(name) directly to nameText.text
        /// WITHOUT calling Localize.Strings.T. We patch KarmaEntry.Initialize Postfix instead of
        /// Utilities.FromEnumToString so PlayerFactory prefab/asset lookups remain 100% untouched.
        /// </summary>
        [HarmonyPatch(typeof(KarmaEntry), "Initialize", new Type[] { typeof(KarmaScreen), typeof(KarmaScreen.KarmaEntryData), typeof(string), typeof(string) })]
        internal static class KarmaEntryInitializePatch
        {
            private static void Postfix(KarmaEntry __instance)
            {
                if (__instance == null || __instance.nameText == null) return;
                string raw = __instance.nameText.text;
                if (string.IsNullOrEmpty(raw)) return;

                bool hasDash = raw.Length > 1 && raw[0] == '-';
                string core = hasDash ? raw.Substring(1) : raw;
                string localizedCore = Localize.Strings.T(core);
                string finalText = hasDash ? ("-" + localizedCore) : localizedCore;

                if (!string.Equals(raw, finalText, StringComparison.Ordinal))
                {
                    _applyingBakedLabel = true;
                    try
                    {
                        __instance.nameText.text = finalText;
                        __instance.nameText.MakePixelPerfect();
                    }
                    finally
                    {
                        _applyingBakedLabel = false;
                    }
                }
            }
        }

        private sealed class ScreenLabelCounterRule
        {
            public readonly string Prefix;
            public readonly string Suffix;
            public readonly string TemplateKey;

            public ScreenLabelCounterRule(string prefix, string suffix, string templateKey)
            {
                Prefix = prefix;
                Suffix = suffix;
                TemplateKey = templateKey;
            }
        }

        private static readonly ScreenLabelCounterRule[] ScreenLabelCounterRules = new ScreenLabelCounterRule[]
        {
            new ScreenLabelCounterRule("High Threat Response Team Arrival: ", " turns", "High Threat Response Team Arrival: {0} turns"),
            new ScreenLabelCounterRule("Generator Overload in ", " turns", "Generator Overload in {0} turns"),
            new ScreenLabelCounterRule("Turns Until Reinforcements Arrive: ", string.Empty, "Turns Until Reinforcements Arrive: {0}"),
            new ScreenLabelCounterRule("Magnifiker Amulets Collected: ", string.Empty, "Magnifiker Amulets Collected: {0}"),
            new ScreenLabelCounterRule("Rounds to Drone Self Destruct: ", string.Empty, "Rounds to Drone Self Destruct: {0}"),
            new ScreenLabelCounterRule("Control Bits Held: ", string.Empty, "Control Bits Held: {0}"),
        };

        private static bool TryTranslateScreenLabelCounter(SdvhStore store, string raw, LanguageMode mode, out string formatted)
        {
            formatted = null;
            if (store == null || string.IsNullOrEmpty(raw)) return false;

            for (int i = 0; i < ScreenLabelCounterRules.Length; i++)
            {
                ScreenLabelCounterRule rule = ScreenLabelCounterRules[i];
                if (!raw.StartsWith(rule.Prefix, StringComparison.Ordinal)) continue;
                if (rule.Suffix.Length > 0 && !raw.EndsWith(rule.Suffix, StringComparison.Ordinal)) continue;

                int valLen = raw.Length - rule.Prefix.Length - rule.Suffix.Length;
                if (valLen <= 0) continue;

                string numPart = raw.Substring(rule.Prefix.Length, valLen);
                string templateTr;
                if (store.TryGetShared(rule.TemplateKey, mode, out templateTr))
                {
                    formatted = SafeFormat(templateTr, rule.TemplateKey, new object[] { numPart });
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// TScript.Ops.Shadowrun::DisplayTextInPopup / DisplayImageWithCaptionInPopup / DisplayImageInPopup
        /// pass trigger header & infoText directly into FullscreenPopup.ShowImagePopup without ContentStrings.T.
        /// Translates header & infoText via ContentStrings.T (unlocks Kreuzbasar hub tutorial popups).
        /// </summary>
        [HarmonyPatch(typeof(FullscreenPopup), "ShowImagePopup", new Type[]
        {
            typeof(string), typeof(string), typeof(string), typeof(FullscreenPopup.PopupType),
            typeof(int), typeof(int), typeof(int), typeof(GameObject), typeof(int)
        })]
        internal static class FullscreenPopupShowImagePopupPatch
        {
            private static void Prefix(ref string header, ref string infoText)
            {
                if (ModConfig.Language == LanguageMode.En) return;
                if (!string.IsNullOrEmpty(header))
                {
                    header = Localize.ContentStrings.T(header);
                }
                if (!string.IsNullOrEmpty(infoText))
                {
                    infoText = Localize.ContentStrings.T(infoText);
                }
            }
        }

        /// <summary>
        /// AOEMarker.Initialize assigns coverWarning.text = "{0} COVER\nINTERVENING" without Strings.T.
        /// </summary>
        [HarmonyPatch(typeof(AOEMarker), "Initialize", new Type[0])]
        internal static class AOEMarkerInitializePatch
        {
            private static void Postfix(AOEMarker __instance)
            {
                SdvhStore store = ModBootstrap.Store;
                if (ModConfig.Language == LanguageMode.En || store == null || __instance == null || __instance.coverWarning == null)
                {
                    return;
                }
                string raw = __instance.coverWarning.text;
                if (string.IsNullOrEmpty(raw)) return;

                string lookup = raw.StartsWith("IN_", StringComparison.Ordinal) ? raw.Substring(3) : raw;
                string tr;
                if (store.TryGetShared(lookup, ModConfig.Language, out tr) && !string.Equals(raw, tr, StringComparison.Ordinal))
                {
                    __instance.coverWarning.text = tr;
                    __instance.coverWarning.MarkAsChanged();
                }
            }
        }

        /// <summary>
        /// Player.OnAvatarDead passes "Deck Destroyed!" directly to Player.AddFloatie without Strings.T.
        /// Safe lookup against SharedStrings (already-localized Vietnamese floaties will not match EN keys).
        /// </summary>
        [HarmonyPatch(typeof(Player), "AddFloatie", new Type[] { typeof(string), typeof(Color), typeof(float), typeof(bool) })]
        internal static class PlayerAddFloatiePatch
        {
            private static void Prefix(ref string message)
            {
                SdvhStore store = ModBootstrap.Store;
                if (ModConfig.Language == LanguageMode.En || store == null || string.IsNullOrEmpty(message)) return;

                string tr;
                if (store.TryGetShared(message, ModConfig.Language, out tr))
                {
                    message = tr;
                }
            }
        }

        /// <summary>
        /// Player.OnPopupResurrectionItemSelected passes item.def.uirep.name directly to SetPickupText
        /// without ContentStrings.T (unlocks BuMoNA / DocWagon trauma kit names already in SharedStrings).
        /// </summary>
        [HarmonyPatch(typeof(FullscreenPopup), "SetPickupText", new Type[] { typeof(string) })]
        internal static class FullscreenPopupSetPickupTextPatch
        {
            private static void Prefix(ref string text)
            {
                SdvhStore store = ModBootstrap.Store;
                if (ModConfig.Language == LanguageMode.En || store == null || string.IsNullOrEmpty(text)) return;

                string tr;
                if (store.TryGetShared(text, ModConfig.Language, out tr))
                {
                    text = tr;
                }
            }
        }

        /// <summary>
        /// Translates 6 dynamic integer mission HUD counters constructed via TScript Append (string)
        /// before ScreenLabel.Set calls ContentStrings.T. Exact matches pass through untouched.
        /// </summary>
        [HarmonyPatch(typeof(ScreenLabel), "Set", new Type[] { typeof(string), typeof(string), typeof(bool), typeof(float), typeof(float) })]
        internal static class ScreenLabelSetPatch
        {
            private static void Prefix(ref string displayedText)
            {
                SdvhStore store = ModBootstrap.Store;
                if (ModConfig.Language == LanguageMode.En || store == null || string.IsNullOrEmpty(displayedText)) return;

                string exact;
                if (store.TryGetShared(displayedText, ModConfig.Language, out exact)) return;

                string formatted;
                if (TryTranslateScreenLabelCounter(store, displayedText, ModConfig.Language, out formatted))
                {
                    displayedText = formatted;
                }
            }
        }
    }
}
