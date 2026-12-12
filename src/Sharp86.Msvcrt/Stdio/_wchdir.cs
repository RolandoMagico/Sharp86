using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wchdir
{
    public static int Call(uint p) => Kernel32.SetCurrentDirectoryW.Call(p) ? 0 : -1;
}
