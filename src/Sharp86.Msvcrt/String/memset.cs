using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class memset
{
    public static uint Call(uint d, int c, uint n)
    {
        M.Fill(d, (byte)c, n);
        return d;
    }
}
