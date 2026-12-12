using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _ui64toa_s
{
    public static int Call(ulong v, uint buf, uint size, int radix)
    {
        _ui64toa.Call(v, buf, radix);
        return 0;
    }
}
