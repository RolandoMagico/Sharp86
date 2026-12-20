using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: threads.</content>
public static partial class Msvcrt
{
    [Export]
    public static uint _beginthread(uint start, uint stack, uint arg) => Kernel32.StartThread(start, arg, 0, 0, false);

    [Export]
    public static uint _beginthreadex(uint sa, uint stack, uint start, uint arg, uint flags, uint pId) => Kernel32.StartThread(start, arg, flags, pId, true);

    [Export]
    public static void _endthread() => Kernel32.EndThreadFromCrt(0);

    [Export]
    public static void _endthreadex(uint code) => Kernel32.EndThreadFromCrt(code);

    [Export]
    public static void _sleep(uint ms) => Kernel32.Sleep(ms);

    [Export]
    public static uint __threadhandle() => 0xFFFFFFFE;

    [Export]
    public static uint __threadid() => E.ThreadId;
}
