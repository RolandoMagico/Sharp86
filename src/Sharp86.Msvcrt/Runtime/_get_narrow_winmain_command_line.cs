using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _get_narrow_winmain_command_line
{
    public static uint Call()
    {
        // command line without the program name
        string args = string.Join(' ', E.Options.Args.Select(a => a.Contains(' ') ? "\"" + a + "\"" : a));
        return Kernel32.Kernel32Shared.AllocAnsiCp(args);
    }
}
