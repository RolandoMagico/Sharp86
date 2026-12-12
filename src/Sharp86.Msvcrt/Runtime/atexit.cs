using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

// atexit / onexit
[Dll("msvcrt.dll", Cdecl = true)]
public static class atexit
{
    public static int Call(uint fn)
    {
        E.AtExit.Add(fn);
        return 0;
    }
}
