using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wmemset
{
    public static uint Call(uint d, uint c, uint n)
    {
        for (uint i = 0; i < n; i++)
            M.Write16(d + i * 2, (ushort)c);
        return d;
    }
}
