using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

static class PatchTest
{
    static string Digest(string text)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
    }

    static void Add(ZipArchive archive, string name, string value)
    {
        using (var writer = new StreamWriter(archive.CreateEntry(name).Open(), new UTF8Encoding(false))) writer.Write(value);
    }

    static void Main()
    {
        const string loc = "EngineData/Localisation/localisation.loc8";
        var temp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var bundle = Path.Combine(temp, "Bundle_PC.ipk");
        var text = Path.Combine(temp, loc);
        Directory.CreateDirectory(Path.GetDirectoryName(text));
        try {
            var stream = new MemoryStream();
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true)) {
                Add(zip, "plan.txt", Digest("abc") + " " + Digest("old") + "\n" +
                    Digest("ab!") + " " + Digest("制作人员") + "\n" + Digest("legacy") + "\n0 2\n-1 1\n");
                Add(zip, "literal.bin", "!");
                Add(zip, loc, "制作人员");
            }
            var package = stream.ToArray();
            Action<bool> run = undo => Patch.Run(temp, undo, new MemoryStream(package), () => {
                throw new Exception("Unexpected Steam fallback");
            });
            Action<string, string> check = (b, t) => {
                if (File.ReadAllText(bundle) != b || File.ReadAllText(text) != t)
                    throw new Exception("Unexpected files");
            };
            File.WriteAllText(bundle, "abc"); File.WriteAllText(text, "old");
            run(false); check("ab!", "制作人员");
            run(false); check("ab!", "制作人员");
            run(true); check("abc", "old");
            run(true); check("abc", "old");
            Directory.Delete(Path.Combine(temp, ".valiant-hearts-original"), true);
            File.WriteAllText(bundle, "ab!"); File.WriteAllText(text, "legacy");
            run(false); check("ab!", "制作人员");
            bool steam = false;
            Patch.Run(temp, true, new MemoryStream(package), () => steam = true);
            if (!steam) throw new Exception("Did not route manual installation to Steam");
            check("ab!", "制作人员");
            File.WriteAllText(bundle, "unrelated");
            try { run(false); throw new Exception("Unexpectedly patched a different version"); }
            catch (InvalidOperationException) { check("unrelated", "制作人员"); }
            if (Directory.GetDirectories(temp).Any(path => Path.GetFileName(path).StartsWith(".vh-")))
                throw new Exception("Temporary files remained");
            Console.WriteLine("PASS: install, restore, legacy update, idempotence, Steam fallback, wrong version");
        } finally { Directory.Delete(temp, true); }
    }
}
