using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Ionic.Zlib;

namespace ShadowrunDragonfallVietHoa
{
    public sealed class ConvoEntry
    {
        public string Vi100Male;
        public string Vi100Female;
        public string Vi50Male;
        public string Vi50Female;
    }

    public sealed class DualStringEntry
    {
        public string Vi100;
        public string Vi50;
    }

    public sealed class BmGlyphData
    {
        public int Index;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public int OffsetX;
        public int OffsetY;
        public int Advance;
        public int Channel;
    }

    public sealed class BmKerningData
    {
        public int First;
        public int Second;
        public int Amount;
    }

    public sealed class BmFontVariantData
    {
        public string Key;
        public int RefSlot;
        public string Scale;
        public string[] OriginalNames;
        public int CharSize;
        public int BaseOffset;
        public int TexWidth;
        public int TexHeight;
        public BmGlyphData[] Glyphs;
        public BmKerningData[] Kernings;
        public byte[] PngBytes;
    }

    public sealed class BmFontPackData
    {
        public string PackId;
        public string DisplayName;
        public string License;
        public List<BmFontVariantData> Variants = new List<BmFontVariantData>();
    }

    /// <summary>
    /// Binary `.sdvh` loader and in-RAM translation/asset store.
    /// Uses pure managed Ionic.Zlib.GZipStream (bundled in Dragonfall_Data\Managed\Ionic.Zip.CF.dll)
    /// to avoid Mono 2.0's missing MonoPosixHelper native dependency on Windows.
    /// Has ZERO UnityEngine dependencies so it can be exercised directly by the standalone C# roundtrip test.
    /// </summary>
    public sealed class SdvhStore
    {
        public const uint FormatMagic = 0x48564453; // "SDVH" little-endian
        public const ushort SupportedVersion = 1;

        public string PackVersion { get; private set; }
        public string PackKind { get; private set; }
        public uint BuildTimestamp { get; private set; }
        public uint UncompressedSize { get; private set; }
        public uint CompressedSize { get; private set; }
        public uint UncompressedCrc32 { get; private set; }
        public uint CompressedCrc32 { get; private set; }

        public Dictionary<string, ConvoEntry> Conversations { get; private set; }
        public Dictionary<string, DualStringEntry> SharedStrings { get; private set; }
        public Dictionary<string, bool> DynamicVarAllowlist { get; private set; }
        public Dictionary<string, ConvoEntry> DynamicVarEntries { get; private set; }
        public Dictionary<string, DualStringEntry> BakedUiLabels { get; private set; }
        public Dictionary<string, BmFontPackData> FontPacks { get; private set; }
        public Dictionary<string, byte[]> HelpSlides { get; private set; }

        private static readonly uint[] Crc32Table = BuildCrc32Table();

        private SdvhStore()
        {
            Conversations = new Dictionary<string, ConvoEntry>(StringComparer.Ordinal);
            SharedStrings = new Dictionary<string, DualStringEntry>(StringComparer.Ordinal);
            DynamicVarAllowlist = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            DynamicVarEntries = new Dictionary<string, ConvoEntry>(StringComparer.Ordinal);
            BakedUiLabels = new Dictionary<string, DualStringEntry>(StringComparer.Ordinal);
            FontPacks = new Dictionary<string, BmFontPackData>(StringComparer.OrdinalIgnoreCase);
            HelpSlides = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        }

        public static SdvhStore Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                throw new FileNotFoundException("SDVH pack file not found.", path);
            }

            byte[] fileBytes = File.ReadAllBytes(path);
            return LoadFromBytes(fileBytes);
        }

        public static SdvhStore LoadFromBytes(byte[] fileBytes)
        {
            if (fileBytes == null || fileBytes.Length < 28)
            {
                throw new IOException("SDVH file too short.");
            }

            using (MemoryStream ms = new MemoryStream(fileBytes, false))
            using (BinaryReader hdr = new BinaryReader(ms, Encoding.UTF8))
            {
                uint magic = hdr.ReadUInt32();
                if (magic != FormatMagic)
                {
                    throw new IOException(string.Format("Invalid SDVH magic: 0x{0:X8}", magic));
                }

                ushort version = hdr.ReadUInt16();
                if (version != SupportedVersion)
                {
                    throw new IOException("Unsupported SDVH format version: " + version);
                }

                /* ushort flags = */ hdr.ReadUInt16();
                uint timestamp = hdr.ReadUInt32();
                uint uncompressedLen = hdr.ReadUInt32();
                uint expectedUncompressedCrc = hdr.ReadUInt32();
                uint compressedLen = hdr.ReadUInt32();
                uint expectedCompressedCrc = hdr.ReadUInt32();

                if (28L + compressedLen != fileBytes.Length)
                {
                    throw new IOException(string.Format(
                        "SDVH size mismatch: header compressedLen={0}, actual={1}",
                        compressedLen, fileBytes.Length - 28));
                }

                byte[] compressed = hdr.ReadBytes((int)compressedLen);
                uint actualCompressedCrc = ComputeCrc32(compressed, 0, compressed.Length);
                if (actualCompressedCrc != expectedCompressedCrc)
                {
                    throw new IOException(string.Format(
                        "SDVH compressed CRC32 mismatch: expected=0x{0:X8}, actual=0x{1:X8}",
                        expectedCompressedCrc, actualCompressedCrc));
                }

                byte[] payload = GZipStream.UncompressBuffer(compressed);
                if (payload == null || (uint)payload.Length != uncompressedLen)
                {
                    throw new IOException(string.Format(
                        "SDVH uncompressed size mismatch: expected={0}, actual={1}",
                        uncompressedLen, payload == null ? -1 : payload.Length));
                }

                uint actualUncompressedCrc = ComputeCrc32(payload, 0, payload.Length);
                if (actualUncompressedCrc != expectedUncompressedCrc)
                {
                    throw new IOException(string.Format(
                        "SDVH payload CRC32 mismatch: expected=0x{0:X8}, actual=0x{1:X8}",
                        expectedUncompressedCrc, actualUncompressedCrc));
                }

                SdvhStore store = ParsePayload(payload);
                store.BuildTimestamp = timestamp;
                store.UncompressedSize = uncompressedLen;
                store.CompressedSize = compressedLen;
                store.UncompressedCrc32 = actualUncompressedCrc;
                store.CompressedCrc32 = actualCompressedCrc;
                return store;
            }
        }

        private static SdvhStore ParsePayload(byte[] payload)
        {
            SdvhStore store = new SdvhStore();
            using (MemoryStream ms = new MemoryStream(payload, false))
            using (BinaryReader br = new BinaryReader(ms, Encoding.UTF8))
            {
                store.PackVersion = ReadUtf8String(br);
                store.PackKind = ReadUtf8String(br);

                // Section 1: Conversations
                uint convoCount = br.ReadUInt32();
                store.Conversations = new Dictionary<string, ConvoEntry>((int)convoCount, StringComparer.Ordinal);
                for (uint i = 0; i < convoCount; i++)
                {
                    string key = ReadUtf8String(br);
                    byte flags = br.ReadByte();
                    ConvoEntry entry = new ConvoEntry();
                    entry.Vi100Male = ReadUtf8String(br);
                    entry.Vi100Female = (flags & 1) != 0 ? ReadUtf8String(br) : entry.Vi100Male;
                    entry.Vi50Male = ReadUtf8String(br);
                    entry.Vi50Female = (flags & 2) != 0 ? ReadUtf8String(br) : entry.Vi50Male;
                    store.Conversations[key] = entry;
                }

                // Section 2: Shared Strings (Strings.T + ContentStrings.T)
                uint sharedCount = br.ReadUInt32();
                store.SharedStrings = new Dictionary<string, DualStringEntry>((int)sharedCount, StringComparer.Ordinal);
                for (uint i = 0; i < sharedCount; i++)
                {
                    string enKey = ReadUtf8String(br);
                    DualStringEntry entry = new DualStringEntry();
                    entry.Vi100 = ReadUtf8String(br);
                    entry.Vi50 = ReadUtf8String(br);
                    store.SharedStrings[enKey] = entry;
                }

                // Section 3: Dynamic Display Vars (Allowlist + Value Map)
                uint allowCount = br.ReadUInt32();
                store.DynamicVarAllowlist = new Dictionary<string, bool>((int)allowCount, StringComparer.OrdinalIgnoreCase);
                for (uint i = 0; i < allowCount; i++)
                {
                    string varKey = ReadUtf8String(br);
                    if (!string.IsNullOrEmpty(varKey))
                    {
                        store.DynamicVarAllowlist[varKey.ToLowerInvariant()] = true;
                    }
                }

                uint dynEntryCount = br.ReadUInt32();
                store.DynamicVarEntries = new Dictionary<string, ConvoEntry>((int)dynEntryCount, StringComparer.Ordinal);
                for (uint i = 0; i < dynEntryCount; i++)
                {
                    string varKey = ReadUtf8String(br).ToLowerInvariant();
                    string enValue = ReadUtf8String(br);
                    byte flags = br.ReadByte();
                    ConvoEntry entry = new ConvoEntry();
                    entry.Vi100Male = ReadUtf8String(br);
                    entry.Vi100Female = (flags & 1) != 0 ? ReadUtf8String(br) : entry.Vi100Male;
                    entry.Vi50Male = ReadUtf8String(br);
                    entry.Vi50Female = (flags & 2) != 0 ? ReadUtf8String(br) : entry.Vi50Male;
                    store.DynamicVarEntries[varKey + "\0" + enValue] = entry;
                }

                // Section 4: Baked UI Labels
                uint bakedCount = br.ReadUInt32();
                store.BakedUiLabels = new Dictionary<string, DualStringEntry>((int)bakedCount, StringComparer.Ordinal);
                for (uint i = 0; i < bakedCount; i++)
                {
                    string enText = ReadUtf8String(br);
                    DualStringEntry entry = new DualStringEntry();
                    entry.Vi100 = ReadUtf8String(br);
                    entry.Vi50 = ReadUtf8String(br);
                    store.BakedUiLabels[enText] = entry;
                }

                // Section 5: BMFont Packs
                uint packCount = br.ReadUInt32();
                for (uint p = 0; p < packCount; p++)
                {
                    BmFontPackData pack = new BmFontPackData();
                    pack.PackId = ReadUtf8String(br);
                    pack.DisplayName = ReadUtf8String(br);
                    pack.License = ReadUtf8String(br);
                    uint variantCount = br.ReadUInt32();
                    for (uint v = 0; v < variantCount; v++)
                    {
                        BmFontVariantData variant = new BmFontVariantData();
                        variant.Key = ReadUtf8String(br);
                        variant.RefSlot = br.ReadInt32();
                        variant.Scale = ReadUtf8String(br);

                        uint origNameCount = br.ReadUInt32();
                        variant.OriginalNames = new string[origNameCount];
                        for (uint n = 0; n < origNameCount; n++)
                        {
                            variant.OriginalNames[n] = ReadUtf8String(br);
                        }

                        variant.CharSize = br.ReadInt32();
                        variant.BaseOffset = br.ReadInt32();
                        variant.TexWidth = br.ReadInt32();
                        variant.TexHeight = br.ReadInt32();

                        uint glyphCount = br.ReadUInt32();
                        variant.Glyphs = new BmGlyphData[glyphCount];
                        for (uint g = 0; g < glyphCount; g++)
                        {
                            BmGlyphData gd = new BmGlyphData();
                            gd.Index = br.ReadInt32();
                            gd.X = br.ReadInt32();
                            gd.Y = br.ReadInt32();
                            gd.Width = br.ReadInt32();
                            gd.Height = br.ReadInt32();
                            gd.OffsetX = br.ReadInt32();
                            gd.OffsetY = br.ReadInt32();
                            gd.Advance = br.ReadInt32();
                            gd.Channel = br.ReadInt32();
                            variant.Glyphs[g] = gd;
                        }

                        uint kernCount = br.ReadUInt32();
                        variant.Kernings = new BmKerningData[kernCount];
                        for (uint k = 0; k < kernCount; k++)
                        {
                            BmKerningData kd = new BmKerningData();
                            kd.First = br.ReadInt32();
                            kd.Second = br.ReadInt32();
                            kd.Amount = br.ReadInt32();
                            variant.Kernings[k] = kd;
                        }

                        uint pngLen = br.ReadUInt32();
                        variant.PngBytes = br.ReadBytes((int)pngLen);
                        if (variant.PngBytes.Length != (int)pngLen)
                        {
                            throw new EndOfStreamException("Truncated font PNG bytes for " + variant.Key);
                        }
                        pack.Variants.Add(variant);
                    }
                    store.FontPacks[pack.PackId] = pack;
                }

                // Section 6: Help Slides
                uint slideCount = br.ReadUInt32();
                for (uint s = 0; s < slideCount; s++)
                {
                    string edition = ReadUtf8String(br).ToLowerInvariant();
                    int slideNumber = br.ReadInt32();
                    uint pngLen = br.ReadUInt32();
                    byte[] pngBytes = br.ReadBytes((int)pngLen);
                    if (pngBytes.Length != (int)pngLen)
                    {
                        throw new EndOfStreamException("Truncated helpSlide PNG bytes for " + edition + "#" + slideNumber);
                    }
                    store.HelpSlides[MakeHelpSlideKey(edition, slideNumber)] = pngBytes;
                }

                if (ms.Position != payload.Length)
                {
                    throw new IOException(string.Format(
                        "Trailing unconsumed bytes in SDVH payload: pos={0}, len={1}",
                        ms.Position, payload.Length));
                }
            }
            return store;
        }

        public bool TryGetConversation(string key, LanguageMode mode, bool isFemale, out string translated)
        {
            translated = null;
            if (mode == LanguageMode.En || string.IsNullOrEmpty(key)) return false;

            ConvoEntry entry;
            if (!Conversations.TryGetValue(key, out entry) || entry == null) return false;

            translated = SelectConvoVariant(entry, mode, isFemale);
            return !string.IsNullOrEmpty(translated);
        }

        public bool TryGetShared(string enText, LanguageMode mode, out string translated)
        {
            translated = null;
            if (mode == LanguageMode.En || string.IsNullOrEmpty(enText)) return false;

            DualStringEntry entry;
            if (!SharedStrings.TryGetValue(enText, out entry) || entry == null) return false;

            translated = (mode == LanguageMode.Vi50) ? entry.Vi50 : entry.Vi100;
            return !string.IsNullOrEmpty(translated);
        }

        public bool IsDynamicVarAllowlisted(string scope, string varNameLower)
        {
            if (string.IsNullOrEmpty(varNameLower)) return false;
            string scoped = string.IsNullOrEmpty(scope) ? varNameLower : (scope + "." + varNameLower);
            if (DynamicVarAllowlist.ContainsKey(scoped)) return true;
            if (DynamicVarAllowlist.ContainsKey(varNameLower)) return true;
            return false;
        }

        public bool TryGetDynamicVar(string scope, string varNameLower, string rawEnglishValue, LanguageMode mode, bool isFemale, out string translated)
        {
            translated = null;
            if (mode == LanguageMode.En || string.IsNullOrEmpty(rawEnglishValue) || string.IsNullOrEmpty(varNameLower))
            {
                return false;
            }
            if (!IsDynamicVarAllowlisted(scope, varNameLower))
            {
                return false;
            }

            string scoped = string.IsNullOrEmpty(scope) ? varNameLower : (scope + "." + varNameLower);
            ConvoEntry entry;
            if (DynamicVarEntries.TryGetValue(scoped + "\0" + rawEnglishValue, out entry) && entry != null)
            {
                translated = SelectConvoVariant(entry, mode, isFemale);
                if (!string.IsNullOrEmpty(translated)) return true;
            }
            if (DynamicVarEntries.TryGetValue(varNameLower + "\0" + rawEnglishValue, out entry) && entry != null)
            {
                translated = SelectConvoVariant(entry, mode, isFemale);
                if (!string.IsNullOrEmpty(translated)) return true;
            }
            if (DynamicVarEntries.TryGetValue("*\0" + rawEnglishValue, out entry) && entry != null)
            {
                translated = SelectConvoVariant(entry, mode, isFemale);
                if (!string.IsNullOrEmpty(translated)) return true;
            }

            // Safe fallback to shared strings ONLY because varKey passed DynamicVarAllowlist above.
            return TryGetShared(rawEnglishValue, mode, out translated);
        }

        public bool ContainsBakedLabel(string enText)
        {
            return !string.IsNullOrEmpty(enText) && BakedUiLabels.ContainsKey(enText);
        }

        public bool TryGetBakedLabel(string enText, LanguageMode mode, out string translated)
        {
            translated = null;
            if (mode == LanguageMode.En || string.IsNullOrEmpty(enText)) return false;

            DualStringEntry entry;
            if (!BakedUiLabels.TryGetValue(enText, out entry) || entry == null) return false;

            translated = (mode == LanguageMode.Vi50) ? entry.Vi50 : entry.Vi100;
            return !string.IsNullOrEmpty(translated);
        }

        public bool TryGetHelpSlidePng(LanguageMode mode, int slideNumber, out byte[] pngBytes)
        {
            pngBytes = null;
            if (mode == LanguageMode.En) return false;
            string ed = (mode == LanguageMode.Vi50) ? "vi50" : "vi100";
            if (HelpSlides.TryGetValue(MakeHelpSlideKey(ed, slideNumber), out pngBytes) && pngBytes != null && pngBytes.Length > 0)
            {
                return true;
            }
            return false;
        }

        public static string MakeHelpSlideKey(string edition, int slideNumber)
        {
            return edition.ToLowerInvariant() + "|" + slideNumber.ToString();
        }

        private static string SelectConvoVariant(ConvoEntry entry, LanguageMode mode, bool isFemale)
        {
            if (mode == LanguageMode.Vi50)
            {
                return isFemale ? entry.Vi50Female : entry.Vi50Male;
            }
            return isFemale ? entry.Vi100Female : entry.Vi100Male;
        }

        private static string ReadUtf8String(BinaryReader br)
        {
            uint len = br.ReadUInt32();
            if (len == 0) return string.Empty;
            byte[] buf = br.ReadBytes((int)len);
            if (buf.Length != (int)len)
            {
                throw new EndOfStreamException("Unexpected end of stream reading UTF-8 string.");
            }
            return Encoding.UTF8.GetString(buf);
        }

        private static uint[] BuildCrc32Table()
        {
            uint[] table = new uint[256];
            const uint poly = 0xEDB88320u;
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int bit = 0; bit < 8; bit++)
                {
                    c = ((c & 1u) != 0) ? (poly ^ (c >> 1)) : (c >> 1);
                }
                table[i] = c;
            }
            return table;
        }

        public static uint ComputeCrc32(byte[] data, int offset, int count)
        {
            uint crc = 0xFFFFFFFFu;
            int end = offset + count;
            for (int i = offset; i < end; i++)
            {
                crc = Crc32Table[(crc ^ data[i]) & 0xFFu] ^ (crc >> 8);
            }
            return crc ^ 0xFFFFFFFFu;
        }
    }
}
