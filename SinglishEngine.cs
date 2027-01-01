using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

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
            // Two-key letters, and the pairs whose key differs after these letters
            FmLetter["ඟ"] = "`."; FmLetter["ඦ"] = "`P";
            FmPair["රු"] = "re"; FmPair["රූ"] = "rE";
            foreach (string c in new[] { "ක", "ග", "ත", "භ", "ශ" }) { FmPair[c + "ු"] = FmLetter[c] + "="; FmPair[c + "ූ"] = FmLetter[c] + "+"; }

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
        /// Converts Sinhala Unicode to the key codes of the FM Abhaya fonts (Photoshop, Premiere, CapCut, Illustrator).
        /// The tables are the same ones the NovaLab website uses. The key table follows the open mapping by akuruAI
        /// (pandukabhaya), Open-SL and UCSC, all MIT licensed.
        /// </summary>
        public static string UnicodeToFmAbhaya(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            string ready = text.Normalize(NormalizationForm.FormD).Replace("ක්ෂ", "ක" + Join + "ෂ");
            var sb = new StringBuilder(ready.Length * 2);
            int last = 0;
            foreach (Match m in Syllable.Matches(ready))
            {
                AppendPlain(sb, ready.Substring(last, m.Index - last));
                last = m.Index + m.Length;

                string repaya = m.Groups[1].Success ? "_" : "";
                string[] letters = m.Groups[2].Value.Split(new[] { Join }, StringSplitOptions.None);
                string front = m.Groups[3].Success ? "f" : "";
                string signs = m.Groups[4].Value;
                string body = "", lone = letters[0], hit;
                if (signs.StartsWith("ෛ", StringComparison.Ordinal)) { front = "ff"; signs = signs.Substring(1); }

                for (int i = 0; i < letters.Length; i++)
                {
                    if (i + 1 < letters.Length && FmLigature.TryGetValue(letters[i] + letters[i + 1], out hit)) { body += hit; lone = null; i++; }
                    else if (i > 0 && letters[i] == "ය") { body += "H"; lone = null; }
                    else if (i > 0 && letters[i] == "ර") { body += "%"; lone = null; }
                    else
                    {
                        // A join the font has no shape for is written with the plain hal sign
                        if (i > 0) { body += "a"; lone = null; }
                        body += FmLetter.TryGetValue(letters[i], out hit) ? hit : letters[i];
                    }
                }

                string first = signs.Length > 0 ? signs.Substring(0, 1) : "";
                sb.Append(front);
                if (first != "" && lone != null && repaya == "" && FmPair.TryGetValue(lone + first, out hit)) sb.Append(hit);
                else sb.Append(body).Append(repaya).Append(FmSign.TryGetValue(first, out hit) ? hit : first);
                for (int i = 1; i < signs.Length; i++) sb.Append(FmSign.TryGetValue(signs.Substring(i, 1), out hit) ? hit : signs.Substring(i, 1));
            }
            AppendPlain(sb, ready.Substring(last));
            return sb.ToString();
        }

        /// <summary>The FM key that prints a punctuation mark, or null when the mark needs no change.</summary>
        public static string FmPunctuation(char mark)
        {
            string code;
            return FmMark.TryGetValue(mark.ToString(), out code) ? code : null;
        }

        private static void AppendPlain(StringBuilder sb, string s)
        {
            foreach (char ch in s)
            {
                string c = ch.ToString(), hit;
                if (FmVowel.TryGetValue(c, out hit) || FmMark.TryGetValue(c, out hit) || FmSign.TryGetValue(c, out hit)) sb.Append(hit);
                else if (ch != '\u200D' && ch != '\u200C') sb.Append(ch);
            }
        }

        private const string Join = "\u0DCA\u200D";
        private static readonly Regex Syllable = new Regex(
            "(ර\u0DCA\u200D(?=[\u0D9A-\u0DC6]))?([\u0D9A-\u0DC6](?:\u0DCA\u200D[\u0D9A-\u0DC6])*)(\u0DD9)?([\u0DCA\u0DCF-\u0DF3]*)",
            RegexOptions.CultureInvariant);

        private static readonly Dictionary<string, string> FmLetter = KeyFirst("lක Lඛ .ග >ඝ Xඞ Õඟ pච Pඡ cජ ®ඣ [ඤ {ඥ gට Gඨ vඩ Vඪ Kණ ~ඬ ;ත :ථ oද Oධ kන |ඳ mප Mඵ nබ Nභ uම Uඹ hය rර ,ල jව Yශ Iෂ iස yහ <ළ *ෆ");
        /// <summary>One key that prints a letter together with its sign.</summary>
        private static readonly Dictionary<string, string> FmPair = KeyFirst("¢ඳි £ඳී §දී ¨ලු ªඳූ ¯ඣි °ඣී Àඨි Áඨී Âඡී Äඛ් Åඛි Æලූ Çඛී Èදි Éච් Êජ් Íරී Îඪි Ðඪී Ñචි Òථී Óථි Ôජී Öචී Ùඞ් Úඵී Üට් Ýඵි ßරි àටී áටි âඩ් ãඞී äඩි åඬ් çඬි èධ් éඬී êධි ëධී ìබි íබ් îබී ïම් ðජි ñමි òඹ් óමී ôඹි õව් öඹී ÷ඳු ùවී úවි ûඤු üඤූ ýඡි þඡ් ÿදු Œණී ‚ණි ¿ළු ¾ර් ?රෑ /රැ");
        private static readonly Dictionary<string, string> FmVowel = Table("අ", "w", "ආ", "wd", "ඇ", "we", "ඈ", "wE", "ඉ", "b", "ඊ", "B", "උ", "W", "ඌ", "W!", "ඍ", "R", "ඎ", "RD", "ඏ", "Ì", "ඐ", "Ï", "එ", "t", "ඒ", "ta", "ඓ", "ft", "ඔ", "T", "ඕ", "´", "ඖ", "T!", "ං", "x", "ඃ", "#");
        private static readonly Dictionary<string, string> FmSign = Table("ා", "d", "ැ", "e", "ෑ", "E", "ි", "s", "ී", "S", "ු", "q", "ූ", "Q", "ෘ", "D", "ෲ", "DD", "ෟ", "!", "්", "a");
        private static readonly Dictionary<string, string> FmLigature = Table("කෂ", "CI", "තථ", "†", "තව", "…", "නද", "‡", "නධ", "JO", "දව", "„", "දධ", "Š", "ටඨ", "`G", "දර", "ø");
        private static readonly Dictionary<string, string> FmMark = Table(".", "'", ",", "\"", "/", "$", ")", "&", ":", "(", "*", ")", "?", "@", "%", "]", "(", "^", "=", "}", ";", "¦", "!", "æ", "+", "¬", "×", "«", "•", "¡", "–", "¤", "’", "Z", "‘", "z", "{", "™", "}", "š", "“", "˜", "”", "—", "'", "Z", "\"", "—");

        /// <summary>"lක" means the key l prints ක.</summary>
        private static Dictionary<string, string> KeyFirst(string list)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string p in list.Split(' ')) d[p.Substring(1).Normalize(NormalizationForm.FormD)] = p.Substring(0, 1);
            return d;
        }

        private static Dictionary<string, string> Table(params string[] pairs)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < pairs.Length; i += 2) d[pairs[i]] = pairs[i + 1];
            return d;
        }
    }
}
