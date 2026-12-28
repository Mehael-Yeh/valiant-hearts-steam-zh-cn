using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

static class Patch
{
    internal const string GameExe = "Valiant Hearts.exe";
    const string SteamVerify = "steam://validate/260230";
    static readonly string[] Paths = { "Bundle_PC.ipk", "EngineData/Localisation/localisation.loc8" };

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var window = new Form { Text = "勇敢的心 · 简体中文", ClientSize = new Size(370, 150),
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, AutoScaleMode = AutoScaleMode.Dpi, Font = new Font("Microsoft YaHei UI", 10) };
        var install = new Button { Text = "一键汉化", Left = 20, Top = 26, Width = 156, Height = 46 };
        var restore = new Button { Text = "一键还原", Left = 194, Top = 26, Width = 156, Height = 46 };
        var status = new Label { Text = "适用于 Steam 版。操作前请退出游戏。", Left = 20, Top = 88, Width = 330, Height = 52 };
        window.Controls.AddRange(new Control[] { install, restore, status });
        window.AcceptButton = install;
        Action<bool> run = async undo => {
            var root = FindGame(window);
            if (root == null) return;
            install.Enabled = restore.Enabled = false;
            status.Text = undo ? "正在还原…" : "正在汉化…";
            try {
                status.Text = await Task.Run(() => {
                    if (Process.GetProcessesByName("Valiant Hearts").Length != 0)
                        throw new InvalidOperationException("请先退出游戏。");
                    using (var data = Assembly.GetExecutingAssembly().GetManifestResourceStream("patch-data.zip"))
                        return Run(root, undo, data);
                });
            } catch (Exception error) {
                status.Text = "未完成。";
                MessageBox.Show(window, error.Message, window.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            } finally { install.Enabled = restore.Enabled = true; }
        };
        install.Click += (sender, args) => run(false);
        restore.Click += (sender, args) => run(true);
        window.FormClosing += (sender, args) => { if (!install.Enabled) args.Cancel = true; };
        Application.Run(window);
    }

    static string FindGame(IWin32Window owner)
    {
        var adjacent = AppDomain.CurrentDomain.BaseDirectory;
        if (File.Exists(Path.Combine(adjacent, GameExe))) return adjacent;
        var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", "") as string;
        if (!String.IsNullOrEmpty(steam)) {
            var standard = Path.Combine(steam, "steamapps", "common", "Valiant Hearts");
            if (File.Exists(Path.Combine(standard, GameExe))) return standard;
        }
        using (var picker = new FolderBrowserDialog { Description = "选择含 Valiant Hearts.exe 的游戏目录", ShowNewFolderButton = false }) {
            if (picker.ShowDialog(owner) != DialogResult.OK) return null;
            if (File.Exists(Path.Combine(picker.SelectedPath, GameExe))) return picker.SelectedPath;
            MessageBox.Show(owner, "没有找到 Valiant Hearts.exe，请重新选择游戏目录。", "勇敢的心");
            return null;
        }
    }

    internal static string Run(string root, bool undo, Stream data, Action verifySteam = null)
    {
        using (var zip = new ZipArchive(data, ZipArchiveMode.Read)) {
            string[] plan;
            using (var reader = new StreamReader(zip.GetEntry("plan.txt").Open()))
                plan = reader.ReadToEnd().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var source = plan[0].Split(' ');
            var target = plan[1].Split(' ');
            var files = Paths.Select(path => Path.Combine(root, path)).ToArray();
            var current = files.Select(Hash).ToArray();
            var backup = Path.Combine(root, ".valiant-hearts-original");
            var saved = Paths.Select(path => Path.Combine(backup, path)).ToArray();
            if (undo && current.SequenceEqual(source)) return "已是原版。";
            if (!undo && current.SequenceEqual(target)) return "已是简体中文版。";
            bool original = current.SequenceEqual(source);
            bool legacy = current[0] == target[0] && current[1] == plan[2];
            if (undo && !saved.Select(Hash).SequenceEqual(source)) {
                if (verifySteam == null) Process.Start(new ProcessStartInfo(SteamVerify) { UseShellExecute = true });
                else verifySteam();
                return "已打开 Steam，请完成文件完整性验证。";
            }
            if (!undo && !original && !legacy)
                throw new InvalidOperationException("当前文件不匹配。请先一键还原，再一键汉化。");
            var temp = Path.Combine(root, ".vh-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            bool keep = false;
            try {
                if (!undo && original && !Directory.Exists(backup)) {
                    var stagedBackup = Path.Combine(temp, "original");
                    for (var i = 0; i < files.Length; i++) {
                        var path = Path.Combine(stagedBackup, Paths[i]);
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        File.Copy(files[i], path);
                    }
                    Directory.Move(stagedBackup, backup);
                }
                if (!undo && original && !saved.Select(Hash).SequenceEqual(source))
                    throw new IOException("原版备份不完整：" + backup);
                var staged = new[] { Path.Combine(temp, "bundle"), Path.Combine(temp, "text") };
                if (undo) {
                    for (var i = 0; i < files.Length; i++) File.Copy(saved[i], staged[i]);
                } else {
                    if (!legacy) {
                        using (var input = File.OpenRead(files[0]))
                        using (var literal = zip.GetEntry("literal.bin").Open())
                        using (var output = File.Create(staged[0])) {
                            var buffer = new byte[1024 * 1024];
                            foreach (var line in plan.Skip(3)) {
                                var segment = line.Split(' ');
                                var offset = Int64.Parse(segment[0]);
                                var size = Int64.Parse(segment[1]);
                                if (offset >= 0) input.Position = offset;
                                Copy(offset < 0 ? literal : input, output, size, buffer);
                            }
                            if (literal.ReadByte() != -1) throw new InvalidDataException("补丁数据长度不匹配。");
                        }
                    }
                    using (var text = zip.GetEntry(Paths[1]).Open())
                    using (var output = File.Create(staged[1])) text.CopyTo(output);
                }
                var expected = undo ? source : target;
                var first = !undo && legacy ? 1 : 0;
                for (var i = first; i < files.Length; i++)
                    if (Hash(staged[i]) != expected[i]) throw new InvalidDataException("补丁文件校验失败。");
                var replaced = first;
                try {
                    for (; replaced < files.Length; replaced++)
                        File.Replace(staged[replaced], files[replaced], Path.Combine(temp, "previous" + replaced));
                } catch {
                    for (var i = replaced - 1; i >= first; i--) {
                        try { File.Replace(Path.Combine(temp, "previous" + i), files[i], null); }
                        catch (IOException) { keep = true; }
                        catch (UnauthorizedAccessException) { keep = true; }
                    }
                    if (keep) throw new IOException("文件未能复原。原文件保留在：" + temp);
                    throw;
                }
                return undo ? "已还原原版。" : "汉化完成，可以从 Steam 启动游戏。";
            } finally { if (!keep) Directory.Delete(temp, true); }
        }
    }

    static string Hash(string path)
    {
        if (!File.Exists(path)) return "";
        using (var stream = File.OpenRead(path))
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
    }

    static void Copy(Stream src, Stream dst, long remaining, byte[] buffer)
    {
        while (remaining > 0) {
            var read = src.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
            if (read == 0) throw new EndOfStreamException();
            dst.Write(buffer, 0, read);
            remaining -= read;
        }
    }
}
