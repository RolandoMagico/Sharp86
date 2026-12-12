using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("terminate"), Export("?terminate@@YAXXZ"), Export("__std_terminate")]
public static class terminate
{
    public static void Call() => abort.Call();
}
