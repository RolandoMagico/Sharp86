using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strncat_s
{
    public static int Call(uint d, uint size, uint s, uint count)
    {
        strncat.Call(d, s, count == 0xFFFFFFFF ? size : count);
        return 0;
    }
}
