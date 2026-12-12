using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Sends a message to the I/O procedure. Custom I/O procedures are not supported.</summary>
[Dll("winmm.dll")]
public static class mmioSendMessage
{
    public static uint Call(uint h, uint msg, uint p1, uint p2) => 0;
}
