using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("??2@YAPAXI@Z"), Export("??_U@YAPAXI@Z"), Export("??2@YAPAXIABUnothrow_t@std@@@Z"), Export("??_U@YAPAXIABUnothrow_t@std@@@Z")]
public static class operator_new
{
    public static uint Call(uint size) => E.ProcessHeap.Alloc(Math.Max(size, 1));
}
