using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _ui64toa
{
    public static uint Call(ulong v, uint buf, int radix) => ItoaOut(ToRadix(v, radix), buf);
}
