using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _strlwr_s
{
    public static int Call(uint s, uint n)
    {
        _strlwr.Call(s);
        return 0;
    }
}
