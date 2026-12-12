using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _local_unwind4
{
    public static void Call(uint cookiePtr, uint frame, int level) => LocalUnwind(frame, (uint)level, (M.Read32(frame + 8) ^ M.Read32(cookiePtr)) + 16, frame + 16);
}
