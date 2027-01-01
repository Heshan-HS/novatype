using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NovaTypeInstaller;

/// <summary>Uninstalls from temporary folders. The registry, shortcuts and any real NovaType are not touched.</summary>
public static class RemovalTests
{
    private static string _root;

    private static string Folder(string name, params string[] files)
    {
        string dir = Path.Combine(_root, name);
        Directory.CreateDirectory(dir);
        foreach (string f in files.Concat(new[] { Removal.App, Removal.Icon, Removal.Uninstaller }))
        {
            string path = Path.Combine(dir, f);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, f);
        }
        return dir;
    }

    private static string Left(string dir)
    {
        if (!Directory.Exists(dir)) return "folder gone";
        return string.Join(", ", Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Select(f => f.Substring(dir.Length + 1)).OrderBy(f => f, StringComparer.Ordinal));
    }

    public static void Run()
    {
        _root = Path.Combine(Path.GetTempPath(), "NovaTypeTest-" + Guid.NewGuid().ToString("N"));
        try
        {
            string own = Folder("NovaType"), mixed = Folder("My NovaType", "letter.docx", "photos\\me.jpg");
            string odd = Folder("100% A & B (x) %TEMP% NovaType"), locked = Folder("Locked NovaType"), ro = Folder("Read NovaType");
            string next = Path.Combine(_root, "Neighbour"); Directory.CreateDirectory(next); File.WriteAllText(Path.Combine(next, "keep.txt"), "");
            File.SetAttributes(Path.Combine(ro, Removal.App), FileAttributes.ReadOnly);

            TypingTests.Check("others in own", Removal.DeleteFiles(own).ToString(), "False");
            TypingTests.Check("others in mixed", Removal.DeleteFiles(mixed).ToString(), "True");
            foreach (string d in new[] { odd, locked, ro }) Removal.DeleteFiles(d);
            TypingTests.Check("missing folder", Removal.DeleteFiles(Path.Combine(_root, "none")).ToString(), "False");

            var jobs = new List<Process>();
            // Held open for a while, like the uninstaller while its last message is on screen
            using (new FileStream(Path.Combine(locked, Removal.Uninstaller), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                foreach (string d in new[] { own, mixed, odd, locked, ro }) jobs.Add(Removal.DeleteUninstallerAfterExit(d));
                System.Threading.Thread.Sleep(3500);
                TypingTests.Check("locked, still there", Left(locked), Removal.Uninstaller);
            }
            foreach (Process p in jobs) p.WaitForExit(20000);

            TypingTests.Check("own", Left(own), "folder gone");
            TypingTests.Check("mixed", Left(mixed), "letter.docx, photos\\me.jpg");
            TypingTests.Check("odd name", Left(odd), "folder gone");
            TypingTests.Check("locked, later", Left(locked), "folder gone");
            TypingTests.Check("read-only", Left(ro), "folder gone");
            TypingTests.Check("neighbour", Left(next), "keep.txt");
        }
        finally
        {
            try { Directory.Delete(_root, true); } catch { }
        }
    }
}
