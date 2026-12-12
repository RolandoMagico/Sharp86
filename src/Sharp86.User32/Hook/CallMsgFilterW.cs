using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Passes a message to the WH_SYSMSGFILTER and WH_MSGFILTER hooks; TRUE if one processed it.</summary>
[Dll("user32.dll")]
public static class CallMsgFilterW
{
    public static bool Call(uint pMsg, int code) => MsgFilter(pMsg, code);
}
