using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _fseek_nolock
{
    public static int Call(uint f, int off, int origin) => SeekCore(f, off, origin);
}
