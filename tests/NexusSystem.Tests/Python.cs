using System.Diagnostics;
using Microsoft.Win32;

namespace NexusSystem.Tests;

/// <summary>
/// The real Python interpreter, whatever the session's PATH says. "python" alone may start the Microsoft Store's
/// app execution alias (%LOCALAPPDATA%\Microsoft\WindowsApps\python.exe, which opens the Store or fails) when it comes
/// first in PATH, or be missing from a PATH read before Python was installed (Python 3.15, 2026-12-16). In order: the
/// interpreters Python's installers register (PEP 514, newest first), the py launcher's choice, then PATH without the
/// Store's aliases.
/// </summary>
public static class Python
{
    public sealed record Sources(string? Path, Func<IEnumerable<(Version Version, string Executable)>> Registered, Func<string?> Launcher, Func<string, bool> Exists);

    static readonly Lazy<string?> Found = new(() => Find(new Sources(
        Environment.GetEnvironmentVariable("PATH"), Registered, Launcher, File.Exists)));

    /// <summary>The interpreter to start; the test fails, naming what was searched, when there is none.</summary>
    public static string Executable => Found.Value ?? throw new InvalidOperationException(
        "No Python interpreter: none registered by an installer (HKCU/HKLM\\Software\\Python), no py launcher, none in PATH outside the Microsoft Store's aliases.");

    public static string? Find(Sources sources)
    {
        foreach (var (_, executable) in sources.Registered().OrderByDescending(r => r.Version))
            if (sources.Exists(executable) && !IsStoreAlias(executable)) return executable;
        if (sources.Launcher() is { Length: > 0 } chosen && sources.Exists(chosen) && !IsStoreAlias(chosen)) return chosen;
        foreach (var folder in (sources.Path ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var candidate = System.IO.Path.Combine(folder, "python.exe");
            if (!IsStoreAlias(candidate) && sources.Exists(candidate)) return candidate;
        }
        return null;
    }

    /// <summary>The Microsoft Store's app execution aliases live in %LOCALAPPDATA%\Microsoft\WindowsApps.</summary>
    public static bool IsStoreAlias(string executable) =>
        executable.Replace('/', '\\').Contains(@"\Microsoft\WindowsApps\", StringComparison.OrdinalIgnoreCase);

    /// <summary>PEP 514: Software\Python\PythonCore\&lt;tag&gt;\InstallPath (ExecutablePath, else its folder's python.exe), per user then machine.</summary>
    static List<(Version, string)> Registered()
    {
        var found = new List<(Version, string)>();
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var core = hive.OpenSubKey(@"Software\Python\PythonCore");
            if (core is null) continue;
            foreach (var tag in core.GetSubKeyNames())
            {
                using var install = core.OpenSubKey(tag + @"\InstallPath");
                var executable = install?.GetValue("ExecutablePath") as string
                    ?? (install?.GetValue(null) is string folder ? System.IO.Path.Combine(folder, "python.exe") : null);
                using var key = core.OpenSubKey(tag);
                var version = key?.GetValue("Version") as string ?? new string(tag.TakeWhile(c => char.IsDigit(c) || c == '.').ToArray());
                if (executable is not null && Version.TryParse(version, out var parsed)) found.Add((parsed, executable));
            }
        }
        return found;
    }

    /// <summary>The interpreter the py launcher picks (its own folder or Windows'), as that interpreter names itself.</summary>
    static string? Launcher()
    {
        var launchers = new[]
        {
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Python", "Launcher", "py.exe"),
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "py.exe"),
        };
        if (launchers.FirstOrDefault(File.Exists) is not { } py) return null;
        var start = new ProcessStartInfo(py) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in new[] { "-3", "-I", "-c", "import sys; print(sys.executable)" }) start.ArgumentList.Add(argument);
        using var process = Process.Start(start);
        if (process is null) return null;
        var output = process.StandardOutput.ReadToEnd().Trim();
        if (!process.WaitForExit(30_000)) { process.Kill(entireProcessTree: true); return null; }
        return process.ExitCode == 0 ? output : null;
    }
}
