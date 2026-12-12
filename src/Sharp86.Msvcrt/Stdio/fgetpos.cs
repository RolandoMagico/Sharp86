using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fgetpos
{
    public static int Call(uint f, uint pos)
    {
        M.Write64(pos, (ulong)TellCore(f));
        return 0;
    }
}
