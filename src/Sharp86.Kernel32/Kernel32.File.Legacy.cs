using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>
/// kernel32.dll: the file functions of 16-bit Windows (_lopen, _lread …). They use the same handles as CreateFile and
/// return HFILE_ERROR if something fails.
/// </content>
public static partial class Kernel32
{
    private const uint HFILE_ERROR = 0xFFFFFFFF;

    private delegate bool Transfer(uint h, uint buf, uint n, uint pDone, uint overlapped);

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint _hread(uint h, uint buf, uint n) => LegacyTransfer(ReadFile, h, buf, n);

    [Export]
    public static uint _hwrite(uint h, uint buf, uint n) => _lwrite(h, buf, n);

    [Export]
    public static uint _lclose(uint h) => CloseHandle(h) ? 0 : HFILE_ERROR;

    /// <summary>Creates a file or empties an existing one (attributes are ignored).</summary>
    [Export]
    public static uint _lcreat(uint name, uint attributes) => CreateFileCore(A(name), GENERIC_READ | GENERIC_WRITE, 2, 0x80);

    [Export]
    public static uint _llseek(uint h, int offset, uint origin) => SetFilePointer(h, offset, 0, origin);

    /// <summary>Opens an existing file (0 = read, 1 = write, 2 = both).</summary>
    [Export]
    public static uint _lopen(uint name, uint mode) => CreateFileCore(A(name), (mode & 3) switch { 0 => GENERIC_READ, 1 => GENERIC_WRITE, _ => GENERIC_READ | GENERIC_WRITE }, 3, 0x80);

    [Export]
    public static uint _lread(uint h, uint buf, uint n) => LegacyTransfer(ReadFile, h, buf, n);

    /// <summary>Writes to a file; writing 0 bytes cuts the file off at the current position.</summary>
    [Export]
    public static uint _lwrite(uint h, uint buf, uint n) => n == 0 ? (SetEndOfFile(h) ? 0 : HFILE_ERROR) : LegacyTransfer(WriteFile, h, buf, n);

    // ------------------------------------------------------------------ private helpers

    private static uint LegacyTransfer(Transfer transfer, uint h, uint buf, uint n)
    {
        uint pDone = E.ProcessHeap.Alloc(4, true);
        uint r = transfer(h, buf, n, pDone, 0) ? M.Read32(pDone) : HFILE_ERROR;
        E.ProcessHeap.Free(pDone);
        return r;
    }
}
