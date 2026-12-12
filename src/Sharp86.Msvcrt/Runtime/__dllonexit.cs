using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __dllonexit
{
    public static uint Call(uint fn, uint pBegin, uint pEnd)
    {
        E.AtExit.Add(fn);
        return fn;
    }
}
