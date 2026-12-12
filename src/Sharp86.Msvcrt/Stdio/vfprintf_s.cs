using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class vfprintf_s
{
    public static int Call(uint f, uint fmt, uint va) => vfprintf.Call(f, fmt, va);
}
