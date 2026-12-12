using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _except_handler3
{
    public static int Call(ApiCall c, uint rec, uint frame, uint ctx, uint disp) => ExceptHandlerCore(rec, frame, ctx, new ScopeInfo(M.Read32(frame + 8), 0xFFFFFFFF), c);
}
