using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class raise
{
    public static int Call(int sig)
    {
        uint h = Signals.GetValueOrDefault(sig);
        if (h > 1)
        {
            Signals[sig] = 0;
            E.CallGuest(h, (uint)sig);
            return 0;
        }

        if (h == 1)
            return 0; // SIG_IGN
        if (sig == 22)
            abort.Call();
        throw new ProcessExitException(3);
    }
}
