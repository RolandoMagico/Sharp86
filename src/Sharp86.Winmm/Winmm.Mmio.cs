using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>winmm.dll: RIFF files (mmio).</content>
public static partial class Winmm
{
    /// <summary>An open mmio file (disk file or memory buffer).</summary>
    public sealed class MmioFile
    {
        public required Stream Stream;
        public uint MemoryBuffer;      // guest buffer for MEM files (written back on close)
        public bool Writable;
    }

    public static MmioFile? Mmio(uint h) => E.Handles.Get<MmioFile>(h);

    public static uint MmioOpenCore(string? name, uint info, uint flags, uint nameBuf, bool wide)
    {
        void SetError(uint e)
        {
            if (info != 0)
            {
                M.Write16(info + 12, (ushort)e);
            }
        }

        string? host = name == null ? null : E.Paths.ToHost(name);
        if ((flags & MMIO_PARSE) != 0)
        {
            string full = E.Paths.ToWin(Path.GetFullPath(E.Paths.ToHost(name ?? ".")));
            if (wide)
            {
                M.WriteUtf16(nameBuf, full);
            }
            else
            {
                E.WriteAnsiString(nameBuf, full);
            }

            return 1;
        }

        if ((flags & MMIO_EXIST) != 0)
        {
            return host != null && File.Exists(host) ? 1u : 0u;
        }

        if ((flags & MMIO_DELETE) != 0)
        {
            if (host == null || !File.Exists(host))
            {
                SetError(MMIOERR_FILENOTFOUND);
                return 0;
            }

            try
            {
                File.Delete(host);
                return 1;
            }
            catch
            {
                SetError(MMIOERR_CANNOTOPEN);
                return 0;
            }
        }

        uint mode = flags & MMIO_RWMODE;
        bool write = mode is MMIO_WRITE or MMIO_READWRITE;

        // Memory file: MMIOINFO.fccIOProc = 'MEM ', pchBuffer/cchBuffer describe the data
        if (info != 0 && M.Read32(info + 4) == FOURCC_MEM && M.Read32(info + 24) != 0)
        {
            uint buf = M.Read32(info + 24), len = M.Read32(info + 20);
            var ms = new MemoryStream();
            ms.Write(M.ReadBytes(buf, (int)len));
            ms.Position = 0;
            return E.Handles.Add(new MmioFile { Stream = ms, MemoryBuffer = buf, Writable = write });
        }

        if (host == null)
        {
            SetError(MMIOERR_CANNOTOPEN);
            return 0;
        }

        try
        {
            var fm = (flags & MMIO_CREATE) != 0 ? FileMode.Create : FileMode.Open;
            var fa = (flags & MMIO_CREATE) != 0 || mode == MMIO_READWRITE ? FileAccess.ReadWrite : write ? FileAccess.Write : FileAccess.Read;
            var fs = new FileStream(host, fm, fa, FileShare.ReadWrite);
            return E.Handles.Add(new MmioFile { Stream = fs, Writable = write || (flags & MMIO_CREATE) != 0 });
        }
        catch (FileNotFoundException)
        {
            SetError(MMIOERR_FILENOTFOUND);
            return 0;
        }
        catch (Exception)
        {
            SetError(MMIOERR_CANNOTOPEN);
            return 0;
        }
    }

    public static uint ReadU32(Stream s)
    {
        Span<byte> b = stackalloc byte[4];
        return s.Read(b) == 4 ? BitConverter.ToUInt32(b) : throw new EndOfStreamException();
    }

    public static void WriteU32(Stream s, uint v) => s.Write(BitConverter.GetBytes(v));

    public static uint StringToFourCC(string s, uint flags)
    {
        s = (s + "    ")[..4];
        if ((flags & MMIO_TOUPPER) != 0)
        {
            s = s.ToUpperInvariant();
        }

        return FourCC(s);
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Direct buffer access. Not supported: the file is unbuffered.</summary>
    [Export]
    public static uint mmioAdvance(uint h, uint info, uint flags) => Mmio(h) == null ? MMSYSERR_INVALHANDLE : MMIOERR_UNBUFFERED;

    /// <summary>Ascends out of a chunk (fixing up its size if it was created with mmioCreateChunk).</summary>
    [Export]
    public static uint mmioAscend(uint h, uint pck, uint flags)
    {
        var f = Mmio(h);
        if (f == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        var s = f.Stream;
        long dataOffset = M.Read32(pck + 12);
        uint size = M.Read32(pck + 4);
        if ((M.Read32(pck + 16) & MMIO_DIRTY) != 0)
        {
            // Chunk created with mmioCreateChunk: patch the real size into the header
            size = (uint)(s.Position - dataOffset);
            M.Write32(pck + 4, size);
            M.Write32(pck + 16, M.Read32(pck + 16) & ~MMIO_DIRTY);
            long here = s.Position;
            s.Position = dataOffset - 4;
            WriteU32(s, size);
            s.Position = here;
            if ((size & 1) != 0)
            {
                s.WriteByte(0);
            }
        }

        s.Position = dataOffset + size + (size & 1);
        return MMSYSERR_NOERROR;
    }

    /// <summary>Closes an mmio file.</summary>
    [Export]
    public static uint mmioClose(uint h, uint flags)
    {
        var f = Mmio(h);
        if (f == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        if (f.MemoryBuffer != 0 && f.Writable)
        {
            M.Write(f.MemoryBuffer, ((MemoryStream)f.Stream).ToArray());
        }

        f.Stream.Dispose();
        E.Handles.Close(h);
        return MMSYSERR_NOERROR;
    }

    /// <summary>Creates a chunk (or RIFF form / LIST) at the current position.</summary>
    [Export]
    public static uint mmioCreateChunk(uint h, uint pck, uint flags)
    {
        var f = Mmio(h);
        if (f == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        if (!f.Stream.CanWrite)
        {
            return MMIOERR_CANNOTWRITE;
        }

        var s = f.Stream;
        uint id = (flags & MMIO_CREATERIFF) != 0 ? FOURCC_RIFF : (flags & MMIO_CREATELIST) != 0 ? FOURCC_LIST : M.Read32(pck);
        WriteU32(s, id);
        WriteU32(s, M.Read32(pck + 4));
        M.Write32(pck, id);
        M.Write32(pck + 12, (uint)s.Position);
        M.Write32(pck + 16, MMIO_DIRTY);
        if (id == FOURCC_RIFF || id == FOURCC_LIST)
        {
            WriteU32(s, M.Read32(pck + 8));
        }

        return MMSYSERR_NOERROR;
    }

    /// <summary>Descends into a RIFF chunk, optionally searching for a chunk/RIFF form/LIST of a given type.</summary>
    [Export]
    public static uint mmioDescend(uint h, uint pck, uint pckParent, uint flags)
    {
        var f = Mmio(h);
        if (f == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        var s = f.Stream;
        long end = pckParent != 0 ? M.Read32(pckParent + 12) + (long)M.Read32(pckParent + 4) : s.Length;
        uint wantId = M.Read32(pck), wantType = M.Read32(pck + 8);
        try
        {
            while (s.Position + 8 <= end)
            {
                long start = s.Position;
                uint id = ReadU32(s), size = ReadU32(s);
                long dataOffset = start + 8;
                bool container = id == FOURCC_RIFF || id == FOURCC_LIST;
                uint type = container && dataOffset + 4 <= end ? ReadU32(s) : 0;
                bool match = (flags & (MMIO_FINDCHUNK | MMIO_FINDRIFF | MMIO_FINDLIST)) switch
                {
                    MMIO_FINDCHUNK => id == wantId,
                    MMIO_FINDRIFF => id == FOURCC_RIFF && (wantType == 0 || type == wantType),
                    MMIO_FINDLIST => id == FOURCC_LIST && (wantType == 0 || type == wantType),
                    _ => true,
                };
                if (match)
                {
                    M.Write32(pck, id);
                    M.Write32(pck + 4, size);
                    M.Write32(pck + 8, type);
                    M.Write32(pck + 12, (uint)dataOffset);
                    M.Write32(pck + 16, 0);
                    s.Position = container ? dataOffset + 4 : dataOffset;
                    return MMSYSERR_NOERROR;
                }

                s.Position = dataOffset + size + (size & 1);
            }
        }
        catch (EndOfStreamException) { }
        return MMIOERR_CHUNKNOTFOUND;
    }

    /// <summary>Writes buffered data to disk.</summary>
    [Export]
    public static uint mmioFlush(uint h, uint flags)
    {
        var f = Mmio(h);
        if (f == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        f.Stream.Flush();
        return MMSYSERR_NOERROR;
    }

    /// <summary>Returns MMIOINFO. Direct buffer access is not supported (no I/O buffer is exposed).</summary>
    [Export]
    public static uint mmioGetInfo(uint h, uint info, uint flags)
    {
        var f = Mmio(h);
        if (f == null)
        {
            return MMSYSERR_INVALHANDLE;
        }

        M.Fill(info, 0, 72);
        M.Write32(info + 44, (uint)f.Stream.Position); // lDiskOffset
        M.Write32(info + 68, h);                       // hmmio
        return MMSYSERR_NOERROR;
    }

    /// <summary>Installs a custom I/O procedure. Not supported, returns NULL.</summary>
    [Export]
    public static uint mmioInstallIOProcA(uint fcc, uint proc, uint flags) => 0;

    /// <summary>Installs a custom I/O procedure. Not supported, returns NULL.</summary>
    [Export]
    public static uint mmioInstallIOProcW(uint fcc, uint proc, uint flags) => 0;

    /// <summary>Opens a file (or memory buffer) for buffered RIFF I/O.</summary>
    [Export]
    public static uint mmioOpenA(uint name, uint info, uint flags) => MmioOpenCore(name == 0 ? null : A(name), info, flags, name, false);

    /// <summary>Opens a file (or memory buffer) for buffered RIFF I/O.</summary>
    [Export]
    public static uint mmioOpenW(uint name, uint info, uint flags) => MmioOpenCore(name == 0 ? null : U(name), info, flags, name, true);

    /// <summary>Reads bytes; returns the number read, 0 at the end of file, -1 on error.</summary>
    [Export]
    public static int mmioRead(uint h, uint buf, int count)
    {
        var f = Mmio(h);
        if (f == null || count < 0)
        {
            return -1;
        }

        var data = new byte[count];
        int n = f.Stream.Read(data, 0, count);
        M.Write(buf, data.AsSpan(0, n));
        return n;
    }

    /// <summary>Renames a file.</summary>
    [Export]
    public static uint mmioRenameA(uint oldName, uint newName, uint info, uint flags)
    {
        try
        {
            File.Move(E.Paths.ToHost(A(oldName)), E.Paths.ToHost(A(newName)));
            return MMSYSERR_NOERROR;
        }
        catch (FileNotFoundException)
        {
            return MMIOERR_FILENOTFOUND;
        }
        catch (Exception)
        {
            return MMIOERR_CANNOTWRITE;
        }
    }

    /// <summary>Renames a file.</summary>
    [Export]
    public static uint mmioRenameW(uint oldName, uint newName, uint info, uint flags)
    {
        try
        {
            File.Move(E.Paths.ToHost(U(oldName)), E.Paths.ToHost(U(newName)));
            return MMSYSERR_NOERROR;
        }
        catch (FileNotFoundException)
        {
            return MMIOERR_FILENOTFOUND;
        }
        catch (Exception)
        {
            return MMIOERR_CANNOTWRITE;
        }
    }

    /// <summary>Moves the file position; returns the new position or -1.</summary>
    [Export]
    public static int mmioSeek(uint h, int offset, int origin)
    {
        var f = Mmio(h);
        if (f == null || origin is < 0 or > 2)
        {
            return -1;
        }

        try
        {
            return (int)f.Stream.Seek(offset, (SeekOrigin)origin);
        }
        catch (IOException)
        {
            return -1;
        }
    }

    /// <summary>Sends a message to the I/O procedure. Custom I/O procedures are not supported.</summary>
    [Export]
    public static uint mmioSendMessage(uint h, uint msg, uint p1, uint p2) => 0;

    /// <summary>Changes the I/O buffer (ignored, I/O is unbuffered).</summary>
    [Export]
    public static uint mmioSetBuffer(uint h, uint buf, uint size, uint flags) => Mmio(h) == null ? MMSYSERR_INVALHANDLE : MMSYSERR_NOERROR;

    /// <summary>Updates MMIOINFO after direct buffer access (nothing to do).</summary>
    [Export]
    public static uint mmioSetInfo(uint h, uint info, uint flags) => Mmio(h) == null ? MMSYSERR_INVALHANDLE : MMSYSERR_NOERROR;

    /// <summary>Converts a string into a four-character code.</summary>
    [Export]
    public static uint mmioStringToFOURCCA(uint s, uint flags) => StringToFourCC(A(s), flags);

    /// <summary>Converts a string into a four-character code.</summary>
    [Export]
    public static uint mmioStringToFOURCCW(uint s, uint flags) => StringToFourCC(U(s), flags);

    /// <summary>Writes bytes; returns the number written or -1.</summary>
    [Export]
    public static int mmioWrite(uint h, uint buf, int count)
    {
        var f = Mmio(h);
        if (f == null || count < 0 || !f.Stream.CanWrite)
        {
            return -1;
        }

        f.Stream.Write(M.ReadBytes(buf, count));
        return count;
    }
}
