using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wmemmove
{
    public static uint Call(uint d, uint s, uint n)
    {
        M.Copy(d, s, n * 2);
        return d;
    }
}
