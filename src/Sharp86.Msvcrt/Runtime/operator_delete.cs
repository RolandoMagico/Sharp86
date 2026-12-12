using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("??3@YAXPAX@Z"), Export("??_V@YAXPAX@Z"), Export("??3@YAXPAXI@Z"), Export("??_V@YAXPAXI@Z")]
public static class operator_delete
{
    public static void Call(uint p) => free.Call(p);
}
