using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fsetpos
{
    public static int Call(uint f, uint pos) => SeekCore(f, (long)M.Read64(pos), 0);
}
