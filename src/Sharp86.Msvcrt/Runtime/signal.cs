using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class signal
{
    public static uint Call(int sig, uint handler)
    {
        uint old = Signals.GetValueOrDefault(sig);
        Signals[sig] = handler;
        return old;
    }
}
