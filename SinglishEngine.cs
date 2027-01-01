using System;
using System.Collections.Generic;
using System.Text;

namespace NovaType
{
    public enum OutputMode
    {
        Unicode = 0,
        FmAbhaya = 1
    }

    /// <summary>
    /// High-accuracy Sri Lankan Singlish -> Sinhala Unicode & FM Abhaya transliteration engine.
    /// Supports everyday natural Singlish (ee = ඒ/ේ, ii = ඊ/ී, oo = ඕ/ෝ, uu = ඌ/ූ, aa = ආ/ා, ae = ඇ/ැ, aae/aee = ඈ/ෑ)
    /// as well as UCSC backslash modifiers (e\ = ඒ, o\ = ඕ, a\ = ආ, i\ = ඊ, u\ = ඌ), Yansaya, Rakaransaya, and Sanyaka.
    /// </summary>
    public static class SinglishEngine
    {
        // Only unambiguous full words in fast-path dictionary (prefixes continue cleanly via tokenizer)
        private static readonly Dictionary<string, string> SpecialLookup;

        private static readonly KeyValuePair<string, string>[] SpecialWords = new KeyValuePair<string, string>[] {
            new KeyValuePair<string, string>("ayubowan", "ආයුබෝවන්"),
            new KeyValuePair<string, string>("sinhala", "සිංහල"),
            new KeyValuePair<string, string>("singhala", "සිංහල"),
            new KeyValuePair<string, string>("srilanka", "ශ්‍රී ලංකා"),
            new KeyValuePair<string, string>("lanka", "ලංකා"),
            new KeyValuePair<string, string>("lankawe", "ලංකාවේ"),
            new KeyValuePair<string, string>("stuthi", "ස්තුතියි"),
            new KeyValuePair<string, string>("sthuthi", "ස්තුතියි"),
            new KeyValuePair<string, string>("kohomada", "කොහොමද"),
            new KeyValuePair<string, string>("kohomadha", "කොහොමද"),
            new KeyValuePair<string, string>("machan", "මචං"),
            new KeyValuePair<string, string>("mokada", "මොකද"),
            new KeyValuePair<string, string>("mokakda", "මොකක්ද"),
            new KeyValuePair<string, string>("kawda", "කවුද"),
            new KeyValuePair<string, string>("kauda", "කවුද"),
            new KeyValuePair<string, string>("koheda", "කොහේද"),
            new KeyValuePair<string, string>("dannawa", "දන්නවා"),
            new KeyValuePair<string, string>("thiyenawa", "තියෙනවා"),
            new KeyValuePair<string, string>("thiyenwa", "තියෙනවා"),
            new KeyValuePair<string, string>("wenawa", "වෙනවා"),
            new KeyValuePair<string, string>("karanna", "කරන්න"),
            new KeyValuePair<string, string>("balanna", "බලන්න"),
            new KeyValuePair<string, string>("hadanna", "හදන්න"),
            new KeyValuePair<string, string>("denna", "දෙන්න"),
            new KeyValuePair<string, string>("ganna", "ගන්න"),
            new KeyValuePair<string, string>("yanna", "යන්න"),
            new KeyValuePair<string, string>("enna", "එන්න"),
            new KeyValuePair<string, string>("kanna", "කන්න"),
            new KeyValuePair<string, string>("bonna", "බොන්න"),
            new KeyValuePair<string, string>("puluwan", "පුළුවන්"),
            new KeyValuePair<string, string>("barida", "බැරිද"),
            new KeyValuePair<string, string>("barid", "බැරිද"),
            new KeyValuePair<string, string>("niyamai", "නියමයි"),
            new KeyValuePair<string, string>("supiri", "සුපිරි"),
            new KeyValuePair<string, string>("bohoma", "බොහොම"),
            new KeyValuePair<string, string>("ewanna", "එවන්න"),
            new KeyValuePair<string, string>("kiyanawa", "කියනවා"),
            new KeyValuePair<string, string>("kiyanna", "කියන්න"),
            new KeyValuePair<string, string>("hodai", "හොඳයි"),
            new KeyValuePair<string, string>("hondata", "හොඳට"),
            new KeyValuePair<string, string>("hodatama", "හොඳටම"),
            new KeyValuePair<string, string>("udasana", "උදෑසන"),
            new KeyValuePair<string, string>("udaesanak", "උදෑසනක්"),
            new KeyValuePair<string, string>("ratriyak", "රාත්‍රියක්"),
            new KeyValuePair<string, string>("sri", "ශ්‍රී"),
            new KeyValuePair<string, string>("shri", "ශ්‍රී"),
            new KeyValuePair<string, string>("oyata", "ඔයාට"),
            new KeyValuePair<string, string>("oyage", "ඔයාගේ"),
            new KeyValuePair<string, string>("neda", "නේද"),
            new KeyValuePair<string, string>("eeka", "ඒක"),
            new KeyValuePair<string, string>("eka", "එක"),
            new KeyValuePair<string, string>("eke", "එකේ"),
            new KeyValuePair<string, string>("naa", "නෑ"),
            new KeyValuePair<string, string>("nae", "නැ"),
            new KeyValuePair<string, string>("naee", "නෑ"),
            new KeyValuePair<string, string>("bae", "බැ"),
            new KeyValuePair<string, string>("baee", "බෑ"),
            new KeyValuePair<string, string>("nathi", "නැති"),
            new KeyValuePair<string, string>("honda", "හොඳ"),
            new KeyValuePair<string, string>("hoda", "හොඳ"),
            new KeyValuePair<string, string>("goda", "ගොඩ"),
            new KeyValuePair<string, string>("godak", "ගොඩක්"),
            new KeyValuePair<string, string>("wada", "වැඩ"),
            new KeyValuePair<string, string>("wade", "වැඩේ"),
            new KeyValuePair<string, string>("dan", "දැන්"),
            new KeyValuePair<string, string>("ada", "අද"),
            new KeyValuePair<string, string>("heta", "හෙට"),
            new KeyValuePair<string, string>("iye", "ඊයේ"),
            new KeyValuePair<string, string>("ow", "ඔව්"),
            new KeyValuePair<string, string>("hari", "හරි"),
            new KeyValuePair<string, string>("mama", "මම"),
            new KeyValuePair<string, string>("mage", "මගේ"),
            new KeyValuePair<string, string>("mata", "මට"),
            new KeyValuePair<string, string>("api", "අපි"),
            new KeyValuePair<string, string>("ape", "අපේ"),
            new KeyValuePair<string, string>("apita", "අපිට")
        };

        // Longest-match-first consonant table
        private static readonly string[] TokenConsEng = new string[] {
            "nndh", "nnd", "nng", "mmb", "chh", "GN", "KN", "Sh", "SH", "sh",
            "Th", "Dh", "th", "dh", "ph", "bh", "kh", "gh", "ch", "jh",
            "ng", "nd", "mb",
            "T", "D", "N", "L", "S", "K", "G", "C", "J", "P", "B", "H", "X",
            "t", "d", "n", "l", "s", "k", "g", "c", "j", "p", "b", "h",
            "m", "y", "r", "v", "w", "f", "x"
        };

        private static readonly string[] TokenConsUni = new string[] {
            "ඳ", "ඬ", "ඟ", "ඹ", "ඡ", "ඥ", "ඤ", "ෂ", "ෂ", "ශ",
            "ඨ", "ඪ", "ත", "ධ", "ඵ", "භ", "ඛ", "ඝ", "ච", "ඣ",
            "ං", "ඳ", "ඹ",
            "ට", "ඩ", "ණ", "ළ", "ශ", "ඛ", "ඝ", "ඡ", "ඣ", "ඵ", "භ", "ඃ", "ඃ",
            "ට", "ද", "න", "ල", "ස", "ක", "ග", "ච", "ජ", "ප", "බ", "හ",
            "ම", "ය", "ර", "ව", "ව", "ෆ", "ං"
        };

        // Fixed natural Singlish vowels (longest match first!)
        // CRITICAL FIX: ee -> ඒ/ේ (NOT ඊ/ී!), ii -> ඊ/ී, oo -> ඕ/ෝ, uu -> ඌ/ූ
        private static readonly string[] TokenVowelEng = new string[] {
            "aae", "aee", "aau", "ruu", "AE", "Ae",
            "aa", "a\\", "ae", "a'", "ii", "i\\", "ee", "e\\", "ea", "ei", "uu", "u\\", "oo", "o\\", "oe", "ai", "au", "ru",
            "a", "A", "i", "I", "u", "U", "e", "E", "o", "O"
        };

        private static readonly string[] TokenVowelSolo = new string[] {
            "ඈ", "ඈ", "ආඋ", "ඎ", "ඈ", "ඈ",
            "ආ", "ආ", "ඇ", "ඇ", "ඊ", "ඊ", "ඒ", "ඒ", "ඒ", "ඒ", "ඌ", "ඌ", "ඕ", "ඕ", "ඕ", "ඓ", "ඖ", "ඍ",
            "අ", "ඇ", "ඉ", "ඊ", "උ", "ඌ", "එ", "ඒ", "ඔ", "ඕ"
        };

        private static readonly string[] TokenVowelMod = new string[] {
            "ෑ", "ෑ", "ාඋ", "ෲ", "ෑ", "ෑ",
            "ා", "ා", "ැ", "ැ", "ී", "ී", "ේ", "ේ", "ේ", "ේ", "ූ", "ූ", "ෝ", "ෝ", "ෝ", "ෛ", "ෞ", "ෘ",
            "", "ැ", "ි", "ී", "ු", "ූ", "ෙ", "ේ", "ො", "ෝ"
        };

        static SinglishEngine()
        {
            SpecialLookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in SpecialWords)
            {
                if (!SpecialLookup.ContainsKey(kv.Key))
                    SpecialLookup[kv.Key] = kv.Value;
            }
        }

        public static string Convert(string input, OutputMode mode)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            string uni = ToUnicode(input);
            if (mode == OutputMode.FmAbhaya)
                return UnicodeToFmAbhaya(uni);
            return uni;
        }

        public static string ToUnicode(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;

            // Exact fast-path dictionary for common everyday words
            string special;
            if (SpecialLookup.TryGetValue(input, out special))
                return special;

            return TokenizeAndConvert(input);
        }

        private static int MatchPrefix(string s, int pos, string[] keys, out int matchIdx)
        {
            for (int k = 0; k < keys.Length; k++)
            {
                string key = keys[k];
                if (pos + key.Length <= s.Length && string.CompareOrdinal(s, pos, key, 0, key.Length) == 0)
                {
                    matchIdx = k;
                    return key.Length;
                }
            }
            matchIdx = -1;
            return 0;
        }

        private static string TokenizeAndConvert(string s)
        {
            var sb = new StringBuilder(s.Length * 2);
            int i = 0;
            int n = s.Length;

            while (i < n)
            {
                int cIdx = -1;
                int cLen = MatchPrefix(s, i, TokenConsEng, out cIdx);

                if (cLen > 0)
                {
                    string cUni = TokenConsUni[cIdx];
                    string cKey = TokenConsEng[cIdx];

                    // Anuswara / Visarga never take vowel modifiers
                    if (cKey == "x" || cKey == "H" || cKey == "X")
                    {
                        sb.Append(cUni);
                        i += cLen;
                        continue;
                    }
                    if (cKey == "ng")
                    {
                        int afterNg = i + cLen;
                        int vTest = -1;
                        bool vowelAfter = afterNg < n && MatchPrefix(s, afterNg, TokenVowelEng, out vTest) > 0;
                        if (vowelAfter)
                        {
                            // e.g. ganga -> ගංග (keep 'g' for the following vowel)
                            sb.Append("ං");
                            i += 1; // advance only past 'n', let 'g' consume the vowel!
                        }
                        else
                        {
                            sb.Append("ං");
                            i += cLen;
                        }
                        continue;
                    }

                    int nextPos = i + cLen;

                    // Rakaransaya: consonant + 'r' + vowel (e.g. pra -> ප්‍ර, kri -> ක්‍රි, shri -> ශ්‍රී)
                    if (nextPos < n && s[nextPos] == 'r' && cUni != "ර" && cUni != "ය" && cUni != "ල" && cUni != "ව" && cUni != "හ")
                    {
                        int afterR = nextPos + 1;
                        int vAfterR = -1;
                        int vAfterRLen = (afterR < n) ? MatchPrefix(s, afterR, TokenVowelEng, out vAfterR) : 0;
                        if (vAfterRLen > 0)
                        {
                            sb.Append(cUni).Append("\u0DCA\u200Dර").Append(TokenVowelMod[vAfterR]);
                            i = afterR + vAfterRLen;
                            continue;
                        }
                    }

                    // Yansaya: consonant + 'y' + vowel (e.g. kya -> ක්‍ය, vidya -> විද්‍යා)
                    if (nextPos < n && s[nextPos] == 'y' && cUni != "ය" && cUni != "ර" && cUni != "හ")
                    {
                        int afterY = nextPos + 1;
                        int vAfterY = -1;
                        int vAfterYLen = (afterY < n) ? MatchPrefix(s, afterY, TokenVowelEng, out vAfterY) : 0;
                        if (vAfterYLen > 0)
                        {
                            sb.Append(cUni).Append("\u0DCA\u200Dය").Append(TokenVowelMod[vAfterY]);
                            i = afterY + vAfterYLen;
                            continue;
                        }
                    }

                    // Standard vowel modifier after consonant
                    int vIdx = -1;
                    int vLen = (nextPos < n) ? MatchPrefix(s, nextPos, TokenVowelEng, out vIdx) : 0;
                    if (vLen > 0)
                    {
                        sb.Append(cUni).Append(TokenVowelMod[vIdx]);
                        i = nextPos + vLen;
                    }
                    else
                    {
                        // Do NOT place hal kirima (්) before anuswara (ng/x) or visarga (H/X)
                        bool nextIsSign = (nextPos < n) && (
                            s[nextPos] == 'x' || s[nextPos] == 'H' || s[nextPos] == 'X' ||
                            (nextPos + 1 < n && s[nextPos] == 'n' && s[nextPos + 1] == 'g')
                        );
                        sb.Append(cUni);
                        if (!nextIsSign)
                            sb.Append('\u0DCA'); // Hal kirima (්)
                        i = nextPos;
                    }
                    continue;
                }

                // Standalone vowel (beginning of word or after another vowel)
                int svIdx = -1;
                int svLen = MatchPrefix(s, i, TokenVowelEng, out svIdx);
                if (svLen > 0)
                {
                    sb.Append(TokenVowelSolo[svIdx]);
                    i += svLen;
                    continue;
                }

                sb.Append(s[i]);
                i++;
            }

            return sb.ToString();
        }

        /// <summary>
        /// Converts Sinhala Unicode to FM Abhaya / Legacy ANSI encoding (for Photoshop, Premiere, CapCut, Illustrator).
        /// </summary>
        public static string UnicodeToFmAbhaya(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            string s = text;

            // Normalize ZWJ clusters to single-char private-use tokens
            s = s.Replace("\u0DCA\u200Dර", "\uE001");
            s = s.Replace("\u0DCA\u200Dය", "\uE002");
            s = s.Replace("ර\u0DCA\u200D", "\uE001");

            var outSb = new StringBuilder(s.Length * 2);
            int i = 0;
            while (i < s.Length)
            {
                char ch = s[i];
                if (IsSinhalaConsonant(ch))
                {
                    string c = ch.ToString();
                    int next = i + 1;
                    string media = "";

                    if (next < s.Length && s[next] == '\uE001')
                    {
                        media = "%";
                        next += 1;
                    }
                    else if (next < s.Length && s[next] == '\uE002')
                    {
                        media = "H";
                        next += 1;
                    }

                    string mappedC = MapFmConsonant(c);
                    if (next < s.Length)
                    {
                        char mod = s[next];
                        switch (mod)
                        {
                            case 'ෙ': outSb.Append("f").Append(mappedC).Append(media); i = next + 1; continue;
                            case 'ේ': outSb.Append("f").Append(mappedC).Append(media).Append("a"); i = next + 1; continue;
                            case 'ෛ': outSb.Append("ff").Append(mappedC).Append(media); i = next + 1; continue;
                            case 'ො': outSb.Append("f").Append(mappedC).Append(media).Append("d"); i = next + 1; continue;
                            case 'ෝ': outSb.Append("f").Append(mappedC).Append(media).Append("da"); i = next + 1; continue;
                            case 'ෞ': outSb.Append("f").Append(mappedC).Append(media).Append("!"); i = next + 1; continue;
                            case 'ා': outSb.Append(mappedC).Append(media).Append("d"); i = next + 1; continue;
                            case 'ැ': outSb.Append(mappedC).Append(media).Append("e"); i = next + 1; continue;
                            case 'ෑ': outSb.Append(mappedC).Append(media).Append("E"); i = next + 1; continue;
                            case 'ි': outSb.Append(mappedC).Append(media).Append("s"); i = next + 1; continue;
                            case 'ී': outSb.Append(mappedC).Append(media).Append("S"); i = next + 1; continue;
                            case 'ු': outSb.Append(mappedC).Append(media).Append("q"); i = next + 1; continue;
                            case 'ූ': outSb.Append(mappedC).Append(media).Append("Q"); i = next + 1; continue;
                            case 'ෘ': outSb.Append(mappedC).Append(media).Append("D"); i = next + 1; continue;
                            case 'ෲ': outSb.Append(mappedC).Append(media).Append("DD"); i = next + 1; continue;
                            case '්': outSb.Append(mappedC).Append(media).Append("a"); i = next + 1; continue;
                        }
                    }
                    outSb.Append(mappedC).Append(media);
                    i = next;
                    continue;
                }

                outSb.Append(MapFmVowelOrSign(ch));
                i++;
            }

            return outSb.ToString();
        }

        private static bool IsSinhalaConsonant(char ch)
        {
            return ch >= '\u0D9A' && ch <= '\u0DC6';
        }

        private static string MapFmConsonant(string c)
        {
            switch (c)
            {
                case "ක": return "l"; case "ඛ": return "L"; case "ග": return "."; case "ඝ": return ">"; case "ඞ": return "X";
                case "ඟ": return "Õ"; case "ච": return "p"; case "ඡ": return "P"; case "ජ": return "c"; case "ඣ": return "C";
                case "ඤ": return "["; case "ඥ": return "{"; case "ඦ": return "Ì"; case "ට": return "g"; case "ඨ": return "G";
                case "ඩ": return "v"; case "ඪ": return "V"; case "ණ": return "K"; case "ඬ": return "Ë"; case "ත": return ";";
                case "ථ": return ":"; case "ද": return "o"; case "ධ": return "O"; case "න": return "k"; case "ඳ": return "|";
                case "ප": return "m"; case "ඵ": return "M"; case "බ": return "n"; case "භ": return "N"; case "ම": return "u";
                case "ඹ": return "U"; case "ය": return "h"; case "ර": return "r"; case "ල": return ","; case "ළ": return "<";
                case "ව": return "j"; case "ශ": return "Y"; case "ෂ": return "I"; case "ස": return "i"; case "හ": return "y";
                case "ෆ": return "*";
                default: return c;
            }
        }

        private static string MapFmVowelOrSign(char ch)
        {
            switch (ch)
            {
                case 'අ': return "w"; case 'ආ': return "wd"; case 'ඇ': return "we"; case 'ඈ': return "wE";
                case 'ඉ': return "b"; case 'ඊ': return "B"; case 'උ': return "W"; case 'ඌ': return "W!";
                case 'ඍ': return "R"; case 'ඎ': return "RR"; case 'එ': return "t"; case 'ඒ': return "ta";
                case 'ඓ': return "ft"; case 'ඔ': return "T"; case 'ඕ': return "Ta"; case 'ඖ': return "T!";
                case 'ං': return "x"; case 'ඃ': return "#";
                case 'ා': return "d"; case 'ැ': return "e"; case 'ෑ': return "E";
                case 'ි': return "s"; case 'ී': return "S"; case 'ු': return "q"; case 'ූ': return "Q";
                case '්': return "a";
                default: return ch.ToString();
            }
        }
    }
}
