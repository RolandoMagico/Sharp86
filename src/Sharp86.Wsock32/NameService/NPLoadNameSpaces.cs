using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Loads the name space providers. Stub: none, returns 0.</summary>
[Dll("wsock32.dll"), Ordinal(1130)]
public static class NPLoadNameSpaces
{
    public static int Call(uint version, uint buffer, uint bufferLength)
    {
        if (bufferLength != 0) M.Write32(bufferLength, 0);
        return 0;
    }
}
