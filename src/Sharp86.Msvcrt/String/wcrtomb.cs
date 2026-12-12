using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcrtomb
{
    public static uint Call(uint s, uint wc, uint state) => s == 0 ? 1 : (uint)wctomb.Call(s, wc);
}
