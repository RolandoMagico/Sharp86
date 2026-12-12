using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class feof
{
    public static int Call(uint f) => (M.Read32(f + 12) & IOEOF) != 0 ? 1 : 0;
}
