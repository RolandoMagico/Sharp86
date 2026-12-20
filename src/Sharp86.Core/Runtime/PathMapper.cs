namespace Sharp86.Runtime;

/// <summary>
/// Translates Windows paths to macOS (like Wine): Z:\ = file system root "/",
/// C:\ = configurable directory (default ~/.sharp86/drive_c).
/// </summary>
public sealed class PathMapper
{
    /// <summary>Initializes a new instance of the <see cref="PathMapper"/> class and creates the usual Windows directories on drive C:\.</summary>
    /// <param name="cDrive">Host directory for drive C:\; it is created if necessary.</param>
    public PathMapper(string cDrive)
    {
        this.CDrive = Path.GetFullPath(cDrive);
        Directory.CreateDirectory(this.CDrive);
        foreach (var d in new[] { "windows/system32", "windows/temp", "users/public", "Program Files" })
        {
            Directory.CreateDirectory(Path.Combine(this.CDrive, d));
        }
    }

    /// <summary>Gets the host directory that stands for drive C:\.</summary>
    public string CDrive { get; }

    /// <summary>Converts a Windows path to a host path; device names such as CON and NUL are returned in upper case.</summary>
    /// <param name="win">Windows path, absolute or relative.</param>
    /// <returns>The host path.</returns>
    public string ToHost(string win)
    {
        if (string.IsNullOrEmpty(win))
        {
            return win;
        }

        string s = win.Replace('\\', '/');
        if (s.StartsWith("//?/") || s.StartsWith("//./"))
        {
            s = s[4..];
        }

        string upper = s.ToUpperInvariant();
        if (upper is "CON" or "CONOUT$" or "CONIN$" or "NUL")
        {
            return upper;
        }

        if (s.Length >= 2 && s[1] == ':')
        {
            char drive = char.ToUpperInvariant(s[0]);
            string rest = s[2..].TrimStart('/');
            string root = drive == 'Z' ? "/" : this.CDrive;
            return FixCase(Path.Combine(root, rest));
        }

        if (s.StartsWith('/'))
        {
            // "\foo" = root of the current drive
            string cwdWin = this.ToWin(Directory.GetCurrentDirectory());
            return this.ToHost(cwdWin[..2] + s);
        }

        return FixCase(s);
    }

    /// <summary>Converts a host path to a Windows path on drive C:\ or Z:\.</summary>
    /// <param name="host">Host path.</param>
    /// <returns>The Windows path.</returns>
    public string ToWin(string host)
    {
        string full = Path.GetFullPath(host);
        if (full.StartsWith(this.CDrive, StringComparison.Ordinal))
        {
            string rel = full[this.CDrive.Length..].TrimStart('/');
            return "C:\\" + rel.Replace('/', '\\');
        }

        return "Z:" + full.Replace('/', '\\');
    }

    /// <summary>Windows is case-insensitive; on case-sensitive volumes the existing name is looked up.</summary>
    private static string FixCase(string path)
    {
        if (File.Exists(path) || Directory.Exists(path))
        {
            return path;
        }

        string? dir = Path.GetDirectoryName(path);
        string name = Path.GetFileName(path);
        if (string.IsNullOrEmpty(name))
        {
            return path;
        }

        // a relative path with a single component ("Graphics") is looked up in the current directory
        bool relativeTop = string.IsNullOrEmpty(dir);
        if (!relativeTop)
        {
            dir = FixCase(dir!);
        }

        string searchDir = relativeTop ? "." : dir!;
        if (Directory.Exists(searchDir))
        {
            try
            {
                var match = Directory.EnumerateFileSystemEntries(searchDir)
                    .Select(Path.GetFileName)
                    .FirstOrDefault(e => string.Equals(e, name, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    return relativeTop ? match : Path.Combine(dir!, match);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        return relativeTop ? path : Path.Combine(dir!, name);
    }
}
