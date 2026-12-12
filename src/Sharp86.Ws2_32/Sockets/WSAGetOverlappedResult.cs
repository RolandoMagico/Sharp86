using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Ws2_32;

/// <summary>Returns the result of an overlapped operation. Stub: returns FALSE.</summary>
[Dll("ws2_32.dll")]
public static class WSAGetOverlappedResult
{
    public static bool Call(uint s, uint overlapped, uint pTransfer, bool wait, uint pFlags) => FailB(WSAENOTSOCK);
}
