using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strcat
{
    public static uint Call(uint d, uint s)
    {
        strcpy.Call(d + (uint)M.StrLen(d), s);
        return d;
    }
}
