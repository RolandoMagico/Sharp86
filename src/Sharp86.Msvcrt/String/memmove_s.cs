using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class memmove_s
{
    public static int Call(uint d, uint size, uint s, uint n)
    {
        if (n > size)
            return 34;
        M.Copy(d, s, n);
        return 0;
    }
}
