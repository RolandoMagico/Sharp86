using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strcpy
{
    public static uint Call(uint d, uint s)
    {
        M.Write(d, M.ReadBytes(s, M.StrLen(s) + 1));
        return d;
    }
}
