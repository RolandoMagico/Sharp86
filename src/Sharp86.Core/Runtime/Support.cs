using System.Text;

namespace Sharp86.Runtime;

/// <summary>The standard streams of the console.</summary>
public enum ConsoleKind
{
    In,
    Out,
    Err,
}

/// <summary>Windows handles (files, console, events, threads …) as .NET objects.</summary>
public sealed class HandleTable
{
    private readonly Dictionary<uint, object> map = new();
    private uint next = 0x100;

    /// <summary>Stores an object under a new handle.</summary>
    /// <param name="o">The object.</param>
    /// <returns>The new handle.</returns>
    public uint Add(object o)
    {
        uint h = this.next;
        this.next += 4;
        this.map[h] = o;
        return h;
    }

    /// <summary>Finds the object behind a handle.</summary>
    /// <param name="h">The handle.</param>
    /// <returns>The object, or null if the handle is unknown.</returns>
    public object? Get(uint h) => this.map.TryGetValue(h, out var o) ? o : null;

    /// <summary>Finds the object behind a handle.</summary>
    /// <typeparam name="T">Expected class of the object.</typeparam>
    /// <param name="h">The handle.</param>
    /// <returns>The object, or null if the handle is unknown or of another type.</returns>
    public T? Get<T>(uint h)
        where T : class
        => this.Get(h) as T;

    /// <summary>Closes a handle (and the stream of a file).</summary>
    /// <param name="h">The handle.</param>
    /// <returns>False if the handle is unknown.</returns>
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

/// <summary>Object behind a file or console handle.</summary>
public sealed class FileObject
{
    /// <summary>The open file; null for the console.</summary>
    public Stream? Stream;

    /// <summary>Path of the file on the host.</summary>
    public string HostPath = string.Empty;

    /// <summary>The console stream this handle stands for; null = a file.</summary>
    public ConsoleKind? Console;

    /// <summary>The handle refers to a directory.</summary>
    public bool IsDirectory;

    /// <summary>Delete the file when the handle is closed.</summary>
    public bool DeleteOnClose;
}

/// <summary>Object behind an event handle.</summary>
public sealed class EventObject
{
    /// <summary>The event is signaled.</summary>
    public bool Signaled;

    /// <summary>The event stays signaled until it is reset; otherwise one wait resets it.</summary>
    public bool ManualReset;

    /// <summary>Name of the event; null = unnamed.</summary>
    public string? Name;
}

/// <summary>Object behind a mutex handle.</summary>
public sealed class MutexObject
{
    /// <summary>How many times the mutex is held.</summary>
    public int Count;

    /// <summary>Name of the mutex; null = unnamed.</summary>
    public string? Name;
}

/// <summary>Object behind a semaphore handle.</summary>
public sealed class SemaphoreObject
{
    /// <summary>Current count.</summary>
    public int Count;

    /// <summary>Maximum count.</summary>
    public int Max;
}

/// <summary>Object behind a thread handle.</summary>
public sealed class ThreadObject
{
    /// <summary>Thread ID.</summary>
    public uint Id;

    /// <summary>Exit code; 259 (STILL_ACTIVE) while the thread runs.</summary>
    public uint ExitCode = 259;

    /// <summary>The thread has ended.</summary>
    public bool Finished;
}

/// <summary>Object behind a process handle.</summary>
public sealed class ProcessObject
{
    /// <summary>Process ID.</summary>
    public uint Id;
}

/// <summary>State of a file search (FindFirstFile, FindNextFile).</summary>
public sealed class FindObject
{
    /// <summary>The remaining entries of the search.</summary>
    public required IEnumerator<string> Entries;

    /// <summary>The host directory that is searched.</summary>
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

    /// <summary>Current text attributes (colours) as set with SetConsoleTextAttribute.</summary>
    public ushort Attributes = 0x07;

    /// <summary>Initializes a new instance of the <see cref="ConsoleIO"/> class.</summary>
    public ConsoleIO()
    {
        this.decOut = Enc(this.outputCp).GetDecoder();
        this.decErr = Enc(this.outputCp).GetDecoder();
    }

    /// <summary>Gets a value indicating whether the end of the standard input was reached.</summary>
    public bool InputEof { get; private set; }

    /// <summary>Gets or sets the code page in which the program writes.</summary>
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

    /// <summary>Gets or sets the code page in which the program reads.</summary>
    public uint InputCodePage { get => this.inputCp; set => this.inputCp = value; }

    /// <summary>Determines the encoding for a Windows code page.</summary>
    /// <param name="cp">Number of the code page.</param>
    /// <returns>The encoding; Latin-1 if the code page is unknown.</returns>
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

    /// <summary>Writes bytes in the output code page to the standard output or error output.</summary>
    /// <param name="err">Write to the standard error output.</param>
    /// <param name="data">The bytes to write.</param>
    public void Write(bool err, ReadOnlySpan<byte> data)
    {
        var dec = err ? this.decErr : this.decOut;
        var chars = new char[dec.GetCharCount(data, false)];
        dec.GetChars(data, chars, false);
        this.WriteText(err, new string(chars));
    }

    /// <summary>Writes text to the standard output (buffered up to the end of a line) or error output.</summary>
    /// <param name="err">Write to the standard error output.</param>
    /// <param name="s">The text to write.</param>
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

    /// <summary>Writes out the buffered standard output.</summary>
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
    /// <param name="buffer">Receives the bytes.</param>
    /// <param name="crlf">Convert the line end to \r\n.</param>
    /// <returns>Number of bytes read; 0 at the end of the input.</returns>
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

    /// <summary>Sets the text attributes; on a terminal this changes the colours.</summary>
    /// <param name="attr">Windows attributes: text colour in the low four bits, background colour in the next four.</param>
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
}
