using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using NovaType;

/// <summary>Types into a pretend text box. No real key is pressed and no hook is installed.</summary>
public static class TypingTests
{
    private static int _run, _bad;

    public static void Check(string name, string got, string want)
    {
        _run++;
        if (got == want) return;
        _bad++;
        Console.WriteLine("FAIL " + name + ": got [" + got + "], expected [" + want + "]");
    }

    // '<' is Backspace and '|' is a press of Shift alone. Everything else is the key that prints it on a US keyboard.
    private static string Type(string keys, OutputMode mode)
    {
        var typist = new Typist { Mode = mode };
        var box = new StringBuilder();
        foreach (char c in keys)
        {
            bool shift;
            Keys key = KeyOf(c, out shift);
            int back;
            string text;
            bool taken = typist.Press(key, shift, false, c == '<' || c == '|' ? '\0' : c, out back, out text);
            if (taken) { box.Length -= back; box.Append(text); }
            else if (c == '<') { if (box.Length > 0) box.Length--; }
            else if (c != '|') box.Append(c);
        }
        return box.ToString();
    }

    private static Keys KeyOf(char c, out bool shift)
    {
        shift = char.IsUpper(c) || "!?:\"()+%_".IndexOf(c) >= 0;
        if (char.IsLetter(c)) return (Keys)char.ToUpperInvariant(c);
        if (char.IsDigit(c)) return (Keys)c;
        switch (c)
        {
            case '<': return Keys.Back;
            case '|': shift = true; return Keys.LShiftKey;
            case ' ': return Keys.Space;
            case '.': return Keys.OemPeriod;
            case ',': return Keys.Oemcomma;
            case '-': case '_': return Keys.OemMinus;
            case '+': return Keys.Oemplus;
            case '?': case '/': return Keys.OemQuestion;
            case ':': case ';': return Keys.OemSemicolon;
            case '\'': case '"': return Keys.OemQuotes;
            case '\\': return Keys.Oem5;
            case '[': return Keys.OemOpenBrackets;
            case '!': return Keys.D1;
            case '%': return Keys.D5;
            case '(': return Keys.D9;
            case ')': return Keys.D0;
        }
        throw new ArgumentException("No key for " + c);
    }

    public static int Main()
    {
        const OutputMode U = OutputMode.Unicode, F = OutputMode.FmAbhaya;

        foreach (string[] p in new[] {
            new[] { "machan kohomada", "මචං කොහොමද" },
            new[] { "eeka prashnayak nemei.", "ඒක ප්‍රශ්නයක් නෙමේ." },
            new[] { "heta-ada", "හෙට-අද" },             // the hyphen used to be deleted
            new[] { "mama[oyaa", "මම[ඔයා" },
            new[] { "hari+mama", "හරි+මම" },
            new[] { "gee<", "ගෙ" }, new[] { "mama<<<<<", "" }, new[] { "mama <<a", "මඅ" },
            new[] { "k|N|aa", "ක්ණා" },                  // Shift alone does not end a word
            new[] { "e\\ka", "ඒක" }, new[] { "mama 25, hari!", "මම 25, හරි!" },
        }) Check("Unicode " + p[0], Type(p[0], U), p[1]);

        foreach (string[] p in new[] {
            new[] { "ayubowan srilanka", "wdhqfndajka Y%S ,xld" },
            new[] { "raeya raeeya", "/h ?h" }, new[] { "jha", "®" }, new[] { "nnda", "~" },
            new[] { "garu kuda", ".re l=o" },
            new[] { "hari, mama.", "yß\" uu'" }, new[] { "hari? ow!", "yß@ Tõ æ".Replace(" æ", "æ") },
            new[] { "heta-ada", "fyg-wo" }, new[] { "(25%)", "^25]&" }, new[] { "mama:", "uu(" },
            new[] { "mama.<", "uu" },
        }) Check("FM " + p[0], Type(p[0], F), p[1]);

        foreach (string[] p in new[] {
            new[] { "ශ්‍රී ලංකා", "Y%S ,xld" }, new[] { "ආයුබෝවන්", "wdhqfndajka" }, new[] { "සිංහල", "isxy," },
            new[] { "කොළඹ", "fld<U" }, new[] { "අන්තර්ජාලය", "wka;¾cd,h" }, new[] { "විද්‍යාලය", "úoHd,h" },
            new[] { "පාසල", "mdi," }, new[] { "මිල", "ñ," }, new[] { "මේ", "fï" }, new[] { "ඦ", "`P" }, new[] { "", "" },
        }) Check("FM codes " + p[0], SinglishEngine.UnicodeToFmAbhaya(p[0]), p[1]);

        Check("layout letter", KeyboardHook.CharFor((uint)Keys.Space, 0x39, false).ToString(), " ");

        RemovalTests.Run();

        Console.WriteLine((_run - _bad) + " of " + _run + " passed");
        return _bad == 0 ? 0 : 1;
    }
}
