using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Initializes WinSock. Succeeds (reports version up to 2.2) so that programs can start; the network itself is not available.</summary>
[Dll("ws2_32.dll"), Ordinal(115)]
public static class WSAStartup
{
    public static int Call(uint versionRequested, uint data)
    {
        byte major = (byte)versionRequested, minor = (byte)(versionRequested >> 8);
        if (major < 1 || (major == 1 && minor < 1)) return (int)WSAVERNOTSUPPORTED;
        ushort version = major > 2 || (major == 2 && minor > 2) ? (ushort)0x0202 : (ushort)versionRequested;
        if (data != 0)
        {
            M.Fill(data, 0, WSADataSize);
            M.Write16(data, version);
            M.Write16(data + 2, 0x0202);
            E.WriteAnsiString(data + 4, "Sharp86 WinSock 2.0 (stub)");
            E.WriteAnsiString(data + 261, "Network not available");
            M.Write16(data + 390, 0xFFFF);
            M.Write16(data + 392, 65467);
        }
        StartupCount++;
        E.LastError = 0;
        return 0;
    }
}
