using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strxfrm
{
    public static uint Call(uint d, uint s, uint n)
    {
        uint len = strlen.Call(s);
        if (n > len)
            strcpy.Call(d, s);
        return len;
    }
}
