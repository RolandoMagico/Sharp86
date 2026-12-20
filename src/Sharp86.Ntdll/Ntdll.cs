using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>ntdll.dll.</summary>
[Dll("ntdll.dll")]
public static partial class Ntdll
{
    [Export]
    public static uint NtClose(uint h)
    {
        E.Handles.Close(h);
        return 0;
    }

    [Export]
    public static uint NtQueryInformationProcess(uint h, uint cls, uint info, uint len, uint ret) => 0xC0000003;

    [Export]
    public static uint NtQuerySystemInformation(uint cls, uint info, uint len, uint ret) => 0xC0000003;

    [Export]
    public static uint NtSetInformationThread(uint h, uint cls, uint info, uint len) => 0;

    [Export]
    public static uint RtlAllocateHeap(uint h, uint flags, uint size) => Kernel32.HeapAlloc(h, flags, size);

    [Export]
    public static void RtlCaptureContext(ApiCall c, uint ctx) => Kernel32.RtlCaptureContext(c, ctx);

    [Export]
    public static uint RtlCompareMemory(uint a, uint b, uint n)
    {
        uint i = 0;
        while (i < n && M.Read8(a + i) == M.Read8(b + i))
        {
            i++;
        }

        return i;
    }

    [Export]
    public static void RtlFillMemory(uint d, uint n, uint v) => M.Fill(d, (byte)v, n);

    [Export]
    public static bool RtlFreeHeap(uint h, uint flags, uint p) => Kernel32.HeapFree(h, flags, p);

    [Export]
    public static uint RtlGetLastWin32Error() => E.LastError;

    [Export]
    public static uint RtlGetVersion(uint p)
    {
        uint size = M.Read32(p);
        M.Write32(p + 4, 10);
        M.Write32(p + 8, 0);
        M.Write32(p + 12, 19045);
        M.Write32(p + 16, 2);
        M.Fill(p + 20, 0, 256);
        if (size >= 284)
        {
            M.Fill(p + 276, 0, 8);
            M.Write8(p + 282, 1);
        }

        return 0;
    }

    [Export]
    public static void RtlInitAnsiString(uint a, uint s)
    {
        int len = s == 0 ? 0 : M.StrLen(s);
        M.Write16(a, (ushort)len);
        M.Write16(a + 2, (ushort)(s == 0 ? 0 : len + 1));
        M.Write32(a + 4, s);
    }

    [Export]
    public static void RtlInitUnicodeString(uint us, uint s)
    {
        int len = s == 0 ? 0 : M.WcsLen(s) * 2;
        M.Write16(us, (ushort)len);
        M.Write16(us + 2, (ushort)(s == 0 ? 0 : len + 2));
        M.Write32(us + 4, s);
    }

    [Export]
    public static void RtlMoveMemory(uint d, uint s, uint n) => M.Copy(d, s, n);

    [Export]
    public static uint RtlNtStatusToDosError(uint status) => status switch
    {
        0 => 0,
        0xC0000034 => 2,
        0xC0000022 => 5,
        0xC0000017 => 8,
        _ => 317,
    };

    [Export]
    public static uint RtlRandom(uint seed)
    {
        uint s = (M.Read32(seed) * 1103515245) + 12345;
        M.Write32(seed, s);
        return s & 0x7FFFFFFF;
    }

    [Export]
    public static uint RtlRandomEx(uint seed) => RtlRandom(seed);

    [Export]
    public static uint RtlReAllocateHeap(uint h, uint flags, uint p, uint size) => Kernel32.HeapReAlloc(h, flags, p, size);

    [Export]
    public static void RtlSetLastWin32Error(uint e) => E.LastError = e;

    [Export]
    public static uint RtlSizeHeap(uint h, uint flags, uint p) => Kernel32.HeapSize(h, flags, p);

    [Export]
    public static void RtlUnwind(ApiCall c, uint frame, uint ip, uint rec, uint ret) => Kernel32.RtlUnwind(c, frame, ip, rec, ret);

    [Export]
    public static void RtlZeroMemory(uint d, uint n) => M.Fill(d, 0, n);
}
