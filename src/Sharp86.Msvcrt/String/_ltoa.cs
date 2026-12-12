using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _ltoa
{
    public static uint Call(int v, uint buf, int radix) => _itoa.Call(v, buf, radix);
}
