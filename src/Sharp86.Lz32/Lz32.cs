using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>
/// lz32.dll: reads files compressed with Microsoft's COMPRESS.EXE (SZDD format, e.g. "setup.ex_"). LZInit replaces the
/// stream behind a file handle with the decompressed content, so LZ handles are ordinary file handles.
/// </summary>
[Dll("lz32.dll")]
public static class Lz32
{
    private const int LZERROR_BADINHANDLE = -1;
    private const int LZERROR_BADOUTHANDLE = -2;
    private const int LZERROR_READ = -3;
    private const int LZERROR_WRITE = -4;
    private const int LZERROR_BADVALUE = -7;
    private const int LZERROR_UNKNOWNALG = -8;

    private const uint HFILE_ERROR = 0xFFFFFFFF;

    // "SZDD" signature, algorithm ('A'), last character of the original name, size of the original file
    private const int HeaderSize = 14;

    private static ReadOnlySpan<byte> Signature => [0x53, 0x5A, 0x44, 0x44, 0x88, 0xF0, 0x27, 0x33];

    // ------------------------------------------------------------------ exported functions

    /// <summary>Old name of LZCopy.</summary>
    [Export]
    public static int CopyLZFile(uint src, uint dst) => LZCopy(src, dst);

    /// <summary>GetExpandedNameA, GetExpandedNameW: returns the original name of a compressed file ("setup.ex_" -> "setup.exe").</summary>
    [ExportAnsiAndWide]
    public static int GetExpandedName(uint source, uint buf, bool wide)
    {
        string name = Utf16OrAnsi(source, wide);
        var header = new byte[HeaderSize];
        try
        {
            using var file = File.OpenRead(E.Paths.ToHost(name));
            if (IsCompressed(header.AsSpan(0, file.ReadAtLeast(header, HeaderSize, false))) && name.EndsWith('_'))
            {
                char last = (char)header[9];
                last = name.Skip(name.LastIndexOfAny(['\\', '/']) + 1).Any(char.IsUpper) ? char.ToUpperInvariant(last) : char.ToLowerInvariant(last);
                name = (last == 0 ? name[..^1] : name[..^1] + last).TrimEnd('.');
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return LZERROR_BADINHANDLE;
        }

        Out(name, buf, 260, wide); // MAX_PATH
        return 1;
    }

    [Export]
    public static void LZClose(uint h) => Kernel32.CloseHandle(h);

    /// <summary>Copies a file and decompresses it if necessary; returns the size of the copy or an error (negative).</summary>
    [Export]
    public static int LZCopy(uint src, uint dst)
    {
        int r = LZInit(src);
        if (r < 0)
        {
            return r;
        }

        var from = E.Handles.Get<FileObject>(src)!;
        if (E.Handles.Get<FileObject>(dst) is not { Stream: { } target } to)
        {
            return LZERROR_BADOUTHANDLE;
        }

        try
        {
            from.Stream!.CopyTo(target);
            target.Flush();
            if (File.Exists(from.HostPath) && File.Exists(to.HostPath))
            {
                File.SetLastWriteTimeUtc(to.HostPath, File.GetLastWriteTimeUtc(from.HostPath));
            }
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or UnauthorizedAccessException)
        {
            return LZERROR_WRITE;
        }

        return (int)from.Stream.Length;
    }

    [Export]
    public static void LZDone()
    {
    }

    /// <summary>Prepares a file for LZRead, LZSeek and LZCopy; files that are not compressed stay as they are.</summary>
    [Export]
    public static int LZInit(uint h)
    {
        if (E.Handles.Get<FileObject>(h) is not { Stream: { CanSeek: true } stream } file)
        {
            return LZERROR_BADINHANDLE;
        }

        try
        {
            stream.Position = 0;
            var header = new byte[HeaderSize];
            if (stream is FileStream && IsCompressed(header.AsSpan(0, stream.ReadAtLeast(header, HeaderSize, false))))
            {
                if (header[8] != 'A')
                {
                    return LZERROR_UNKNOWNALG;
                }

                var data = new byte[stream.Length - HeaderSize];
                stream.ReadExactly(data);
                if (Decompress(data, BitConverter.ToUInt32(header, 10)) is not { } content)
                {
                    return LZERROR_READ;
                }

                file.Stream = content;
                stream.Dispose();
            }

            file.Stream!.Position = 0;
            return (int)h;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException)
        {
            return LZERROR_READ;
        }
    }

    /// <summary>LZOpenFileA, LZOpenFileW: like OpenFile, but also finds the compressed file ("setup.ex_" for "setup.exe") and decompresses it.</summary>
    [ExportAnsiAndWide]
    public static int LZOpenFile(uint name, uint ofs, uint style, bool wide)
    {
        const uint OF_READWRITE = 0x3, OF_DELETE = 0x200, OF_CREATE = 0x1000, OF_SHARE_MASK = 0x70;
        string file = Utf16OrAnsi(name, wide);
        uint h = Kernel32.OpenFileCore(file, ofs, style);
        if (h == HFILE_ERROR && (style & (OF_READWRITE | OF_DELETE | OF_CREATE)) == 0)
        {
            h = Kernel32.OpenFileCore(CompressedName(file), ofs, style);
        }

        // only files opened for reading are decompressed
        if (h == HFILE_ERROR || (style & ~OF_SHARE_MASK) != 0)
        {
            return (int)h;
        }

        int r = LZInit(h);
        if (r < 0)
        {
            Kernel32.CloseHandle(h);
        }

        return r;
    }

    [Export]
    public static int LZRead(uint h, uint buf, int count)
    {
        if (E.Handles.Get<FileObject>(h)?.Stream is not { } stream)
        {
            return LZERROR_BADINHANDLE;
        }

        if (count < 0)
        {
            return LZERROR_BADVALUE;
        }

        try
        {
            var data = new byte[count];
            int got = stream.ReadAtLeast(data, count, false);
            M.Write(buf, data.AsSpan(0, got));
            return got;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException)
        {
            return LZERROR_READ;
        }
    }

    [Export]
    public static int LZSeek(uint h, int offset, uint origin)
    {
        if (E.Handles.Get<FileObject>(h)?.Stream == null)
        {
            return LZERROR_BADINHANDLE;
        }

        uint position = origin > 2 ? HFILE_ERROR : Kernel32.SetFilePointer(h, offset, 0, origin);
        return position == HFILE_ERROR ? LZERROR_BADVALUE : (int)position;
    }

    [Export]
    public static bool LZStart() => true;

    // ------------------------------------------------------------------ private helpers

    /// <summary>The name COMPRESS.EXE gives a file: "setup.exe" -> "setup.ex_", "read.me" -> "read.me_", "setup" -> "setup._".</summary>
    private static string CompressedName(string name)
    {
        int dot = name.LastIndexOf('.');
        if (dot <= name.LastIndexOfAny(['\\', '/']))
        {
            return name + "._";
        }

        return (name.Length - dot > 3 ? name[..^1] : name) + "_";
    }

    /// <summary>
    /// LZSS with a window of 4096 bytes: a flag byte describes the next 8 items, lowest bit first. 1 = one byte as it is,
    /// 0 = a copy from the window (12 bits position, 4 bits length - 3). Returns null if the data ends too early.
    /// </summary>
    private static MemoryStream? Decompress(byte[] data, uint size)
    {
        var window = new byte[4096];
        Array.Fill(window, (byte)' ');
        int write = window.Length - 16, pos = 0;
        var result = new MemoryStream();

        void Put(byte b)
        {
            result.WriteByte(b);
            window[write] = b;
            write = (write + 1) % window.Length;
        }

        while (result.Length < size && pos < data.Length)
        {
            int flags = data[pos++];
            for (int bit = 0; bit < 8 && result.Length < size; bit++)
            {
                if ((flags & (1 << bit)) != 0 && pos < data.Length)
                {
                    Put(data[pos++]);
                }
                else if ((flags & (1 << bit)) == 0 && pos + 1 < data.Length)
                {
                    int from = data[pos] | ((data[pos + 1] & 0xF0) << 4), length = (data[pos + 1] & 0x0F) + 3;
                    pos += 2;
                    for (int i = 0; i < length && result.Length < size; i++)
                    {
                        Put(window[(from + i) % window.Length]);
                    }
                }
                else
                {
                    return null;
                }
            }
        }

        return result.Length == size ? result : null;
    }

    private static bool IsCompressed(ReadOnlySpan<byte> header) => header.Length == HeaderSize && header.StartsWith(Signature);
}
