using System.Text;

namespace Sharp86.Runtime;

/// <summary>Windows handles (files, console, events, threads …) as .NET objects.</summary>
public sealed class HandleTable
{
    private readonly Dictionary<uint, object> map = new();
    private uint next = 0x100;

    public uint Add(object o)
    {
        uint h = this.next;
        this.next += 4;
        this.map[h] = o;
        return h;
    }

    public object? Get(uint h) => this.map.TryGetValue(h, out var o) ? o : null;

    public T? Get<T>(uint h)
        where T : class
        => this.Get(h) as T;

    public bool Close(uint h)
    {
        if (!this.map.Remove(h, out var o))
        {
            return false;
        }

        if (o is FileObject f && f.Console == null)
        {
            f.Stream?.Dispose();
        }

        return true;
    }
}

public enum ConsoleKind
{
    In,
    Out,
    Err,
}

public sealed class FileObject
{
    public Stream? Stream;
    public string HostPath = string.Empty;
    public ConsoleKind? Console;
    public bool IsDirectory;
    public bool DeleteOnClose;
}

public sealed class EventObject
{
    public bool Signaled;
    public bool ManualReset;
    public string? Name;
}

public sealed class MutexObject
{
    public int Count;
    public string? Name;
}

public sealed class SemaphoreObject
{
    public int Count;
    public int Max;
}

public sealed class ThreadObject
{
    public uint Id;
    public uint ExitCode = 259;
    public bool Finished;
}

public sealed class ProcessObject
{
    public uint Id;
}

public sealed class FindObject
{
    public required IEnumerator<string> Entries;
    public required string Dir;
}

/// <summary>
/// Console: converts the Windows code page (default 1252) to UTF-8 for the macOS terminal and
/// translates SetConsoleTextAttribute into ANSI colour sequences.
/// </summary>
public sealed class ConsoleIO
{
    private readonly Stream @out = Console.OpenStandardOutput();
    private readonly Stream err = Console.OpenStandardError();
    private readonly Stream @in = Console.OpenStandardInput();
    private readonly MemoryStream outBuf = new();
    private uint outputCp = 1252;
    private uint inputCp = 1252;
    private Decoder decOut;
    private Decoder decErr;
    private readonly Queue<byte> pendingInput = new();

    public bool InputEof { get; private set; }

    public ushort Attributes = 0x07;

    public ConsoleIO()
    {
        this.decOut = Enc(this.outputCp).GetDecoder();
        this.decErr = Enc(this.outputCp).GetDecoder();
    }

    public static Encoding Enc(uint cp)
    {
        try
        {
            return cp == 65001 ? new UTF8Encoding(false) : Encoding.GetEncoding((int)cp);
        }
        catch
        {
            return Encoding.Latin1;
        }
    }

    public uint OutputCodePage
    {
        get
        {
            return this.outputCp;
        }

        set
        {
            this.outputCp = value;
            this.decOut = Enc(value).GetDecoder();
            this.decErr = Enc(value).GetDecoder();
        }
    }

    public uint InputCodePage { get => this.inputCp; set => this.inputCp = value; }

    public void Write(bool err, ReadOnlySpan<byte> data)
    {
        var dec = err ? this.decErr : this.decOut;
        var chars = new char[dec.GetCharCount(data, false)];
        dec.GetChars(data, chars, false);
        this.WriteText(err, new string(chars));
    }

    public void WriteText(bool err, string s)
    {
        s = s.Replace("\r\n", "\n");
        var bytes = Encoding.UTF8.GetBytes(s);
        if (err)
        {
            this.Flush();
            this.err.Write(bytes);
            this.err.Flush();
            return;
        }

        this.outBuf.Write(bytes);
        if (s.Contains('\n') || this.outBuf.Length > 8192)
        {
            this.Flush();
        }
    }

    public void Flush()
    {
        if (this.outBuf.Length == 0)
        {
            return;
        }

        this.@out.Write(this.outBuf.GetBuffer(), 0, (int)this.outBuf.Length);
        this.@out.Flush();
        this.outBuf.SetLength(0);
    }

    /// <summary>Reads up to count bytes (line by line, in the input code page, line end as \r\n as on Windows).</summary>
    public int Read(Span<byte> buffer, bool crlf = true)
    {
        this.Flush();
        if (this.pendingInput.Count == 0 && !this.InputEof)
        {
            var line = new List<byte>();
            int b;
            while ((b = this.@in.ReadByte()) >= 0)
            {
                line.Add((byte)b);
                if (b == '\n')
                {
                    break;
                }
            }

            if (b < 0 && line.Count == 0)
            {
                this.InputEof = true;
            }
            else
            {
                string text = Encoding.UTF8.GetString(line.ToArray());
                if (crlf && text.EndsWith('\n') && !text.EndsWith("\r\n"))
                {
                    text = text[..^1] + "\r\n";
                }

                foreach (var x in Enc(this.inputCp).GetBytes(text))
                {
                    this.pendingInput.Enqueue(x);
                }
            }
        }

        int n = 0;
        while (n < buffer.Length && this.pendingInput.Count > 0)
        {
            buffer[n++] = this.pendingInput.Dequeue();
        }

        return n;
    }

    public void SetAttributes(ushort attr)
    {
        this.Attributes = attr;
        if (Console.IsOutputRedirected)
        {
            return;
        }

        int[] map = [0, 4, 2, 6, 1, 5, 3, 7]; // Windows BGR -> ANSI RGB
        int fg = map[attr & 7], bg = map[(attr >> 4) & 7];
        bool bright = (attr & 8) != 0, bgBright = (attr & 0x80) != 0;
        this.WriteText(false, $"\u001b[0;{(bright ? 90 : 30) + fg};{(bgBright ? 100 : 40) + bg}m");
        if (attr == 0x07)
        {
            this.WriteText(false, "\u001b[0m");
        }
    }
}

/// <summary>
/// Translates Windows paths to macOS (like Wine): Z:\ = file system root "/",
/// C:\ = configurable directory (default ~/.sharp86/drive_c).
/// </summary>
public sealed class PathMapper
{
    public string CDrive { get; }

    public PathMapper(string cDrive)
    {
        this.CDrive = Path.GetFullPath(cDrive);
        Directory.CreateDirectory(this.CDrive);
        foreach (var d in new[] { "windows/system32", "windows/temp", "users/public", "Program Files" })
        {
            Directory.CreateDirectory(Path.Combine(this.CDrive, d));
        }
    }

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
}
