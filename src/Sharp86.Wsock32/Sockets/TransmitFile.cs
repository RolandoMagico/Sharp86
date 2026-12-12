using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Sends a file over a socket. Stub: returns FALSE.</summary>
[Dll("wsock32.dll"), Ordinal(1140)]
public static class TransmitFile
{
    public static bool Call(uint s, uint file, uint bytes, uint bytesPerSend, uint overlapped, uint buffers, uint flags) => FailB(WSAENOTSOCK);
}
