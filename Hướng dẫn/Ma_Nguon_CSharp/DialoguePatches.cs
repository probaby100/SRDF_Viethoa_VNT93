using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using isogame;

namespace ShadowrunDragonfallVietHoa
{
    /// <summary>
    /// Conversation dialogue patches (NPC/GM nodes + PC responses).
    /// Keying contract (NEVER uses link.idRef.id, NEVER mutates node.text or link.responseText):
    ///   - Node:     convo|<convoId>|n<nodeIndex>
    ///   - Response: convo|<convoId>|n<nodeIndex>|b<branchIndex>
    /// Selects Male/Female variants using `thisPlayer.thisGender`.
    /// Because raw DTO strings are never mutated, F9 / Ctrl+F10 EN/VI50/VI100 hot-swap is 100% reversible.
    /// </summary>
    internal static class DialoguePatches
    {
        private static readonly FieldInfo FThisConvoDef = AccessTools.Field(typeof(ConversationManager), "thisConvoDef");
        private static readonly FieldInfo FThisPlayer = AccessTools.Field(typeof(ConversationManager), "thisPlayer");
        private static readonly FieldInfo FThisOwnerPlayer = AccessTools.Field(typeof(ConversationManager), "thisOwnerPlayer");
        private static readonly FieldInfo FCurrentNode = AccessTools.Field(typeof(ConversationManager), "currentNode");

        private static readonly MethodInfo MAutoGMBrackets = AccessTools.Method(typeof(ConversationManager), "AutoGMBrackets", new Type[] { typeof(string) }, null);
        private static readonly MethodInfo MAutoCCBrackets = AccessTools.Method(typeof(ConversationManager), "AutoCCBrackets", new Type[] { typeof(string) }, null);
        private static readonly MethodInfo MParseSymbols = AccessTools.Method(typeof(ConversationManager), "ParseSymbols", new Type[] { typeof(string), typeof(int) }, null);

        // Active pending one-shot lookup state (consumed strictly on the matching ContentStrings.T call)
        private static string _pendingNodeKey;
        private static string _pendingNodeRawText;
        private static bool _pendingNodeIsFemale;

        private static string _pendingResponseKey;
        private static string _pendingResponseRawText;
        private static bool _pendingResponseIsFemale;

        // Track exact node currently being resolved in ResolveNode so ShowResponse always gets exact node.index
        private static readonly Stack<ConversationNode> ResolvingNodeStack = new Stack<ConversationNode>();

        // Snapshot of active conversation UI for live F9 / Ctrl+F10 hot-refresh (never mutating DTO!)
        private sealed class ActiveResponseRef
        {
            public ConversationResponse Widget;
            public ConversationLink Link;
            public Player Speaker;
            public int BranchIndex;
            public bool IsEnabled;
            public string Key;
        }

        private static ConversationManager _activeManager;
        private static ConversationNode _activeNode;
        private static Player _activeNodeSpeaker;
        private static string _activeNodeKey;
        private static readonly List<ActiveResponseRef> ActiveResponses = new List<ActiveResponseRef>();

        internal static string GetConvoId(ConversationManager mgr)
        {
            if (mgr == null || FThisConvoDef == null) return null;
            Conversation convo = FThisConvoDef.GetValue(mgr) as Conversation;
            if (convo == null) return null;
            if (convo.idRef != null && !string.IsNullOrEmpty(convo.idRef.id))
            {
                return convo.idRef.id;
            }
            return convo.ui_name;
        }

        internal static bool IsPlayerFemale(ConversationManager mgr)
        {
            if (mgr == null || FThisPlayer == null) return false;
            Player pc = FThisPlayer.GetValue(mgr) as Player;
            return pc != null && pc.thisGender == Player.Gender.FEMALE;
        }

        internal static Player GetActivePcPlayer()
        {
            if (_activeManager != null && FThisPlayer != null)
            {
                return FThisPlayer.GetValue(_activeManager) as Player;
            }
            if (ConversationManager.HasInstance())
            {
                ConversationManager inst = ConversationManager.Instance;
                if (inst != null) return inst.GetThisPlayer();
            }
            return null;
        }

        /// <summary>
        /// Called by LocalizationPatches.ContentStrings_T_Prefix.
        /// Consumes the pending node/response override on exact raw-text match so that
        /// subsequent ContentStrings.T calls inside ShowNodeText (e.g. speaker.actorName)
        /// fall through cleanly to the shared dictionary.
        /// </summary>
        internal static bool TryConsumePending(string rawMsg, out string result)
        {
            result = null;
            SdvhStore store = ModBootstrap.Store;

            if (_pendingResponseKey != null && string.Equals(rawMsg, _pendingResponseRawText, StringComparison.Ordinal))
            {
                string key = _pendingResponseKey;
                bool isFemale = _pendingResponseIsFemale;
                _pendingResponseKey = null;
                _pendingResponseRawText = null;

                if (ModConfig.Language == LanguageMode.En)
                {
                    result = rawMsg;
                    return true;
                }
                if (store != null && store.TryGetConversation(key, ModConfig.Language, isFemale, out result))
                {
                    return true;
                }
                return false;
            }

            if (_pendingNodeKey != null && string.Equals(rawMsg, _pendingNodeRawText, StringComparison.Ordinal))
            {
                string key = _pendingNodeKey;
                bool isFemale = _pendingNodeIsFemale;
                _pendingNodeKey = null;
                _pendingNodeRawText = null;

                if (ModConfig.Language == LanguageMode.En)
                {
                    result = rawMsg;
                    return true;
                }
                if (store != null && store.TryGetConversation(key, ModConfig.Language, isFemale, out result))
                {
                    return true;
                }
                return false;
            }

            return false;
        }

        /// <summary>
        /// Re-renders the currently visible dialogue node and response options when the user
        /// switches language mode (F9 / Ctrl+F10) or reloads the pack (F11) mid-conversation.
        /// </summary>
        internal static void RefreshActiveConversation()
        {
            try
            {
                if (_activeManager == null || !_activeManager.IsOn || _activeManager.thisAnchor == null)
                {
                    return;
                }

                SdvhStore store = ModBootstrap.Store;
                Player pc = FThisPlayer != null ? FThisPlayer.GetValue(_activeManager) as Player : null;
                Player owner = FThisOwnerPlayer != null ? FThisOwnerPlayer.GetValue(_activeManager) as Player : null;
                bool isFemale = pc != null && pc.thisGender == Player.Gender.FEMALE;

                // 1. Refresh current node text & speaker name
                if (_activeNode != null && _activeManager.thisAnchor.textLabel != null)
                {
                    string rawText = _activeNode.text ?? string.Empty;
                    string localized = rawText;
                    if (ModConfig.Language != LanguageMode.En && store != null)
                    {
                        string tr;
                        if (store.TryGetConversation(_activeNodeKey, ModConfig.Language, isFemale, out tr))
                        {
                            localized = tr;
                        }
                        else if (store.TryGetShared(rawText, ModConfig.Language, out tr))
                        {
                            localized = tr;
                        }
                    }

                    int nt = (int)_activeNode.nodeType;
                    if (nt == 4 || nt == 6 || nt == 7 || nt == 8)
                    {
                        localized = "{{GM}}" + localized + "{{/GM}}";
                    }

                    localized = RunConversationFormatting(_activeManager, localized, 2, pc, _activeNodeSpeaker);
                    _activeManager.thisAnchor.textLabel.text = localized;

                    if (_activeNodeSpeaker != null && _activeManager.thisAnchor.nameLabel != null && _activeManager.thisAnchor.nameLabel.enabled)
                    {
                        string actorRaw = _activeNodeSpeaker.actorName ?? string.Empty;
                        string actorDisp = actorRaw;
                        if (ModConfig.Language != LanguageMode.En && store != null)
                        {
                            string trName;
                            if (store.TryGetShared(actorRaw, ModConfig.Language, out trName))
                            {
                                actorDisp = trName;
                            }
                        }
                        _activeManager.thisAnchor.nameLabel.text = actorDisp;
                    }
                    _activeManager.RefreshTextPanel();
                }

                // 2. Refresh active response labels
                bool anyRespUpdated = false;
                for (int i = ActiveResponses.Count - 1; i >= 0; i--)
                {
                    ActiveResponseRef r = ActiveResponses[i];
                    if (r == null || r.Widget == null || r.Widget.text == null || r.Link == null)
                    {
                        ActiveResponses.RemoveAt(i);
                        continue;
                    }

                    string rawResp = r.Link.responseText ?? string.Empty;
                    string locResp = rawResp;
                    if (ModConfig.Language != LanguageMode.En && store != null)
                    {
                        string tr;
                        if (store.TryGetConversation(r.Key, ModConfig.Language, isFemale, out tr))
                        {
                            locResp = tr;
                        }
                        else if (store.TryGetShared(rawResp, ModConfig.Language, out tr))
                        {
                            locResp = tr;
                        }
                    }

                    int flags = r.IsEnabled ? 4 : 12;
                    locResp = RunConversationFormatting(_activeManager, locResp, flags, owner, r.Speaker);
                    r.Widget.text.text = locResp;
                    r.Widget.text.MarkAsChanged();
                    anyRespUpdated = true;
                }

                if (anyRespUpdated)
                {
                    _activeManager.RefreshResponsePanel();
                }
            }
            catch (Exception ex)
            {
                Doorstop.Entrypoint.Log("DialoguePatches.RefreshActiveConversation error: " + ex.Message);
            }
        }

        private static string RunConversationFormatting(ConversationManager mgr, string text, int flags, Player listener, Player speaker)
        {
            string s = text ?? string.Empty;
            if (MAutoGMBrackets != null)
            {
                s = (MAutoGMBrackets.Invoke(mgr, new object[] { s }) as string) ?? s;
            }
            if (MAutoCCBrackets != null)
            {
                s = (MAutoCCBrackets.Invoke(mgr, new object[] { s }) as string) ?? s;
            }
            s = Utilities.HideSymbols(s);
            if (MParseSymbols != null)
            {
                s = (MParseSymbols.Invoke(mgr, new object[] { s, flags }) as string) ?? s;
            }
            s = Utilities.TextExpansion(s, listener, speaker, null);
            return s;
        }

        [HarmonyPatch(typeof(ConversationManager), "ShowNodeText", new Type[] { typeof(ConversationNode), typeof(Player) })]
        internal static class ShowNodeTextPatch
        {
            private static void Prefix(ConversationManager __instance, ConversationNode node, Player thisSpeaker)
            {
                _pendingNodeKey = null;
                _pendingNodeRawText = null;
                ActiveResponses.Clear();

                if (__instance == null || node == null) return;

                string convoId = GetConvoId(__instance);
                if (string.IsNullOrEmpty(convoId)) return;

                string key = "convo|" + convoId + "|n" + node.index;
                _pendingNodeKey = key;
                _pendingNodeRawText = node.text;
                _pendingNodeIsFemale = IsPlayerFemale(__instance);

                _activeManager = __instance;
                _activeNode = node;
                _activeNodeSpeaker = thisSpeaker;
                _activeNodeKey = key;
            }

            private static void Finalizer()
            {
                _pendingNodeKey = null;
                _pendingNodeRawText = null;
            }
        }

        [HarmonyPatch(typeof(ConversationManager), "ResolveNode", new Type[] { typeof(ConversationNode), typeof(bool) })]
        internal static class ResolveNodePatch
        {
            private static void Prefix(ConversationNode node)
            {
                ResolvingNodeStack.Push(node);
            }

            private static void Finalizer()
            {
                if (ResolvingNodeStack.Count > 0)
                {
                    ResolvingNodeStack.Pop();
                }
            }
        }

        [HarmonyPatch(typeof(ConversationManager), "ShowResponse", new Type[] { typeof(ConversationLink), typeof(Player), typeof(int), typeof(bool) })]
        internal static class ShowResponsePatch
        {
            private static void Prefix(ConversationManager __instance, ConversationLink link, int index, out string __state)
            {
                _pendingResponseKey = null;
                _pendingResponseRawText = null;
                __state = null;

                if (__instance == null || link == null) return;

                string convoId = GetConvoId(__instance);
                if (string.IsNullOrEmpty(convoId)) return;

                ConversationNode activeNode = ResolvingNodeStack.Count > 0
                    ? ResolvingNodeStack.Peek()
                    : (FCurrentNode != null ? FCurrentNode.GetValue(__instance) as ConversationNode : null);
                int nodeIndex = activeNode != null ? activeNode.index : -1;

                // Strictly key by (convoId, nodeIndex, branchIndex) — NEVER link.idRef.id!
                string key = "convo|" + convoId + "|n" + nodeIndex + "|b" + index;
                _pendingResponseKey = key;
                _pendingResponseRawText = link.responseText;
                _pendingResponseIsFemale = IsPlayerFemale(__instance);
                __state = key;
            }

            private static void Postfix(ConversationLink link, Player thisSpeaker, int index, bool isEnabled, ConversationResponse __result, string __state)
            {
                _pendingResponseKey = null;
                _pendingResponseRawText = null;

                if (__result != null && link != null && !string.IsNullOrEmpty(__state))
                {
                    ActiveResponseRef r = new ActiveResponseRef();
                    r.Widget = __result;
                    r.Link = link;
                    r.Speaker = thisSpeaker;
                    r.BranchIndex = index;
                    r.IsEnabled = isEnabled;
                    r.Key = __state;
                    ActiveResponses.Add(r);
                }
            }

            private static void Finalizer()
            {
                _pendingResponseKey = null;
                _pendingResponseRawText = null;
            }
        }

        [HarmonyPatch(typeof(ConversationManager), "EndConversation", new Type[0])]
        internal static class EndConversationPatch
        {
            private static void Postfix()
            {
                _activeNode = null;
                _activeNodeSpeaker = null;
                _activeNodeKey = null;
                ActiveResponses.Clear();
            }
        }

        private static readonly Dictionary<string, string[]> InputKeywordAliases =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "humanis forever", new string[] { "humanis muon nam" } },
                { "forever", new string[] { "muon nam" } },
                { "humanisforever", new string[] { "humanismuonnam" } },
                { "phosgene gas", new string[] { "khi phosgene" } },
                { "project atlas", new string[] { "du an atlas" } },
                { "formula 17", new string[] { "cong thuc 17" } },
                { "vice president", new string[] { "pho chu tich", "pho chu tich cap cao" } },
                { "vp", new string[] { "pct" } },
                { "mkvi prototype", new string[] { "nguyen mau mkvi" } },
                { "ammonia", new string[] { "amoniac", "khi amoniac" } },
                { "wednesday", new string[] { "thu tu" } },
                { "purity", new string[] { "thuan khiet", "su thuan khiet" } },
                { "pride", new string[] { "niem tu hao", "tu hao" } },
                { "shark tank", new string[] { "be ca map" } },
                { "shark tank.", new string[] { "be ca map", "be ca map." } },
            };

        private static readonly Dictionary<char, char> VietnameseFoldMap = BuildVietnameseFoldMap();

        private static Dictionary<char, char> BuildVietnameseFoldMap()
        {
            Dictionary<char, char> map = new Dictionary<char, char>(140);
            string[] groups = new string[]
            {
                "aàáảãạăằắẳẵặâầấẩẫậÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬ",
                "eèéẻẽẹêềếểễệÈÉẺẼẸÊỀẾỂỄỆ",
                "iìíỉĩịÌÍỈĨỊ",
                "oòóỏõọôồốổỗộơờớởỡợÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢ",
                "uùúủũụưừứửữựÙÚỦŨỤƯỪỨỬỮỰ",
                "yỳýỷỹỵỲÝỶỸỴ",
                "dđĐ",
            };
            for (int g = 0; g < groups.Length; g++)
            {
                string grp = groups[g];
                char target = grp[0];
                for (int i = 1; i < grp.Length; i++)
                {
                    map[grp[i]] = target;
                }
            }
            return map;
        }

        // Pure .NET 3.5 / Mono 2.0 Vietnamese-to-ASCII folding (never calls string.Normalize).
        private static string NormalizeInputQuery(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            StringBuilder sb = new StringBuilder(raw.Length);
            bool prevSpace = true;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c >= '\u0300' && c <= '\u036F')
                {
                    continue;
                }
                if (char.IsWhiteSpace(c))
                {
                    if (!prevSpace)
                    {
                        sb.Append(' ');
                        prevSpace = true;
                    }
                    continue;
                }
                char folded;
                if (!VietnameseFoldMap.TryGetValue(c, out folded))
                {
                    folded = char.ToLowerInvariant(c);
                }
                sb.Append(folded);
                prevSpace = false;
            }
            if (sb.Length > 0 && sb[sb.Length - 1] == ' ')
            {
                sb.Length--;
            }
            return sb.ToString();
        }

        [HarmonyPatch(typeof(ConversationManager), "InputSubmit", new Type[] { typeof(string) })]
        internal static class InputSubmitPatch
        {
            private static void Prefix(ConversationManager __instance, ref string str)
            {
                if (ModConfig.Language == LanguageMode.En || __instance == null || string.IsNullOrEmpty(str))
                {
                    return;
                }

                ConversationNode activeNode = FCurrentNode != null ? FCurrentNode.GetValue(__instance) as ConversationNode : null;
                if (activeNode == null || activeNode.branches == null || activeNode.branches.Count == 0)
                {
                    return;
                }

                string trimmed = str.Trim();
                int count = activeNode.branches.Count;

                // 1. Preserve 100% vanilla behavior if raw input already matches any branch (case-insensitive).
                for (int i = 0; i < count; i++)
                {
                    ConversationLink link = activeNode.branches[i];
                    if (link == null || link.inputBypass || string.IsNullOrEmpty(link.responseText)) continue;
                    if (string.Equals(str, link.responseText, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(trimmed, link.responseText.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        str = link.responseText;
                        return;
                    }
                }

                // 2. Match normalized Vietnamese input (accented or unaccented) against aliases and localized store.
                string query = NormalizeInputQuery(trimmed);
                if (string.IsNullOrEmpty(query))
                {
                    return;
                }

                string convoId = GetConvoId(__instance);
                bool isFemale = IsPlayerFemale(__instance);
                SdvhStore store = ModBootstrap.Store;

                for (int i = 0; i < count; i++)
                {
                    ConversationLink link = activeNode.branches[i];
                    if (link == null || link.inputBypass || string.IsNullOrEmpty(link.responseText)) continue;

                    string rawTrim = link.responseText.Trim();
                    string[] aliases;
                    if (InputKeywordAliases.TryGetValue(rawTrim, out aliases))
                    {
                        for (int a = 0; a < aliases.Length; a++)
                        {
                            if (string.Equals(query, aliases[a], StringComparison.Ordinal))
                            {
                                str = link.responseText;
                                return;
                            }
                        }
                    }

                    if (store != null)
                    {
                        string localized;
                        if (!string.IsNullOrEmpty(convoId))
                        {
                            string key = "convo|" + convoId + "|n" + activeNode.index + "|b" + i;
                            if (store.TryGetConversation(key, LanguageMode.Vi100, isFemale, out localized) &&
                                string.Equals(query, NormalizeInputQuery(localized), StringComparison.Ordinal))
                            {
                                str = link.responseText;
                                return;
                            }
                            if (store.TryGetConversation(key, LanguageMode.Vi50, isFemale, out localized) &&
                                string.Equals(query, NormalizeInputQuery(localized), StringComparison.Ordinal))
                            {
                                str = link.responseText;
                                return;
                            }
                        }
                        if (store.TryGetShared(link.responseText, LanguageMode.Vi100, out localized) &&
                            string.Equals(query, NormalizeInputQuery(localized), StringComparison.Ordinal))
                        {
                            str = link.responseText;
                            return;
                        }
                    }
                }
            }
        }
    }
}
