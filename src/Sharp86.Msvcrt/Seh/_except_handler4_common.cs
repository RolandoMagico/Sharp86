using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _except_handler4_common
{
    public static int Call(ApiCall c, uint cookiePtr, uint cookieCheck, uint rec, uint frame, uint ctx, uint disp)
    {
        uint table = M.Read32(frame + 8) ^ M.Read32(cookiePtr);
        return ExceptHandlerCore(rec, frame, ctx, new ScopeInfo(table + 16, 0xFFFFFFFE), c);
    }
}
