using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class mbrtowc
{
    public static uint Call(uint pwc, uint s, uint n, uint state) => s == 0 ? 0 : (uint)mbtowc.Call(pwc, s, n);
}
