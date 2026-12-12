using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Ws2_32;

/// <summary>
/// Shared constants and helpers of the WinSock implementation in ws2_32.dll (no exports; wsock32.dll uses them too).
/// The stubs let programs that use WinSock start up (WSAStartup succeeds, host name and
/// address conversions work), but every real network operation fails with a WinSock error.
/// </summary>
public static partial class Ws2_32Shared
{
    public const uint INVALID_SOCKET = 0xFFFFFFFF;
    public const int SOCKET_ERROR = -1;
    public const uint INADDR_NONE = 0xFFFFFFFF;
    public const uint WSADataSize = 400;

    public const uint WSAEACCES = 10013, WSAEFAULT = 10014, WSAEINVAL = 10022, WSAENOTSOCK = 10038,
        WSAENETDOWN = 10050, WSAVERNOTSUPPORTED = 10092, WSANOTINITIALISED = 10093,
        WSAHOST_NOT_FOUND = 11001, WSANO_DATA = 11004;

    /// <summary>Number of successful WSAStartup calls not yet balanced by WSACleanup.</summary>
    public static int StartupCount;

    /// <summary>Sets the WinSock error and returns SOCKET_ERROR.</summary>
    public static int SocketError(uint error) { E.LastError = error; return SOCKET_ERROR; }

    /// <summary>Sets the WinSock error and returns INVALID_SOCKET.</summary>
    public static uint FailSocket(uint error) { E.LastError = error; return INVALID_SOCKET; }

    /// <summary>Sets the WinSock error and returns NULL.</summary>
    public static uint FailNull(uint error) { E.LastError = error; return 0; }

    /// <summary>Writes a line to the API trace (only with --trace).</summary>
    public static void Trace(string message) { if (E.Options.Trace) E.Log("[winsock] " + message); }

    /// <summary>Per-function static buffer in guest memory (like the CRT's static result buffers).</summary>
    public static uint StaticBuffer(string key, uint size)
    {
        if (!E.State.TryGetValue("winsock:" + key, out var p)) E.State["winsock:" + key] = p = E.ProcessHeap.Alloc(size, true);
        return (uint)p;
    }

    /// <summary>Parses "a.b.c.d" (also the short forms a, a.b, a.b.c and hex/octal parts) into network byte order.</summary>
    public static uint? ParseIPv4(string s)
    {
        s = s.Trim();
        if (s.Length == 0) return null;
        var parts = s.Split('.');
        if (parts.Length > 4) return null;
        var values = new ulong[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            if (p.Length == 0) return null;
            try
            {
                values[i] = p.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToUInt64(p[2..], 16)
                    : p.Length > 1 && p[0] == '0' ? Convert.ToUInt64(p, 8) : ulong.Parse(p);
            }
            catch { return null; }
        }
        ulong host = parts.Length switch
        {
            1 => values[0],
            2 => values[0] << 24 | values[1],
            3 => values[0] << 24 | values[1] << 16 | values[2],
            _ => values[0] << 24 | values[1] << 16 | values[2] << 8 | values[3],
        };
        for (int i = 0; i < parts.Length - 1; i++) if (values[i] > 255) return null;
        if (host > uint.MaxValue) return null;
        return System.Buffers.Binary.BinaryPrimitives.ReverseEndianness((uint)host);
    }
}
