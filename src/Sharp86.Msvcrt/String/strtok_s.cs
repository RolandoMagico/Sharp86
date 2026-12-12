using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strtok_s
{
    public static uint Call(uint s, uint delim, uint ctx)
    {
        uint st = M.Read32(ctx);
        uint r = StrTok(s, delim, ref st);
        M.Write32(ctx, st);
        return r;
    }
}
