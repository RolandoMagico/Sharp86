using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strncpy_s
{
    public static int Call(uint d, uint size, uint s, uint count)
    {
        uint n = Math.Min(strnlen.Call(s, count == 0xFFFFFFFF ? size - 1 : count), size - 1);
        M.Copy(d, s, n);
        M.Write8(d + n, 0);
        return 0;
    }
}
