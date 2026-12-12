using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _controlfp
{
    public static uint Call(uint value, uint mask)
    {
        _fpcw = (_fpcw & ~mask) | (value & mask);
        return _fpcw;
    }
}
