using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Versioning;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;

[assembly: TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyTitle("Pixel Puppet Editor")]
[assembly: AssemblyDescription("预生成像素剪影木偶编辑器")]
[assembly: AssemblyProduct("Pixel Puppet Editor (27a46e9)")]
[assembly: AssemblyVersion("2026.11.18.0")]
[assembly: AssemblyFileVersion("2026.11.18.1")]

internal static class PortableEditor
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern uint GetShortPathName(string path, StringBuilder output, uint capacity);

    private static string CompactPath(string path)
    {
        var buf = new StringBuilder(32768);
        uint count = GetShortPathName(path, buf, (uint)buf.Capacity);
        return count > 0 && count < buf.Capacity && count < path.Length ? buf.ToString() : path;
    }

    private static string ExtendedPath(string path)
    {
        if (path.StartsWith(@"\\?\")) return path;
        return path.StartsWith(@"\\") ? @"\\?\UNC\" + path.Substring(2) : @"\\?\" + path;
    }

    private static void CleanSession(string directory)
    {
        if (directory == null) return;
        try { Directory.Delete(directory.Length > 170 ? ExtendedPath(directory) : directory, true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static string Unpack(Assembly assembly, string parent)
    {
        string directory = Path.Combine(CompactPath(parent), "pp" + Path.GetRandomFileName().Replace(".", ""));
        if (Directory.Exists(directory)) throw new IOException("临时目录已存在。");
        Directory.CreateDirectory(directory);
        try
        {
            using (var stream = assembly.GetManifestResourceStream("EditorPayload"))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                foreach (var entry in archive.Entries)
                {
                    var path = Path.Combine(directory, entry.FullName.Replace('/', '\\'));
                    if (path.Length >= 240) path = ExtendedPath(path);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using (var input = entry.Open())
                    using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                        input.CopyTo(output);
                }
            }
            return directory;
        }
        catch
        {
            CleanSession(directory);
            throw;
        }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        string temporary = null;
        bool diagnostic = Array.IndexOf(args, "--diagnose") >= 0;
        AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling", false);
        AppContext.SetSwitch("Switch.System.IO.BlockLongPaths", false);
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            var parent = Environment.GetEnvironmentVariable("TEMP");
            if (String.IsNullOrWhiteSpace(parent) || !Path.IsPathRooted(parent))
                parent = Path.GetTempPath();
            string besideExe = CompactPath(Path.GetDirectoryName(assembly.Location));
            var parents = new List<string> { parent, besideExe };
            string userTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Local", "Temp");
            if (Directory.Exists(userTemp)) parents.Add(userTemp);
            var ancestor = Directory.GetParent(besideExe);
            while (ancestor != null && ancestor.FullName.Length > 125) ancestor = ancestor.Parent;
            if (ancestor != null && ancestor.Parent != null) parents.Add(ancestor.FullName);
            var failures = new List<Exception>();
            foreach (var candidate in parents)
            {
                // The Windows JDK 17 launcher and native graphics libraries require a short physical path.
                if (candidate.Length > 145) continue;
                try { temporary = Unpack(assembly, candidate); break; }
                catch (IOException error) { failures.Add(error); }
                catch (UnauthorizedAccessException error) { failures.Add(error); }
            }
            if (temporary == null) throw new IOException("无法展开编辑器运行环境。", new AggregateException(failures));
            string javaTemp = Path.Combine(temporary, "tmp");
            Directory.CreateDirectory(javaTemp);
            var java = Path.Combine(temporary, @"runtime\bin\java.exe");
            var classPath = Path.Combine(temporary, @"app\*");
            var info = new ProcessStartInfo {
                FileName = java,
                Arguments = "-Dfile.encoding=UTF-8 \"-Djava.io.tmpdir=" + javaTemp + "\" -cp \"" + classPath + "\" com.Hecate.puppet.newmode.NewModePuppetEditorApp",
                WorkingDirectory = besideExe,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var editor = Process.Start(info))
            {
                editor.WaitForExit();
                if (editor.ExitCode != 0 && !diagnostic)
                    MessageBox.Show("编辑器已退出，返回代码 " + editor.ExitCode, "像素木偶编辑器", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return editor.ExitCode;
            }
        }
        catch (Exception problem)
        {
            if (diagnostic) Console.Error.WriteLine(problem + "\n" + temporary);
            else MessageBox.Show(problem.Message, "像素木偶编辑器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
        finally
        {
            CleanSession(temporary);
        }
    }
}
