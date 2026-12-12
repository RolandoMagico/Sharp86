using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _cgets
{
    public static uint Call(uint buf)
    {
        int max = M.Read8(buf);
        fgets.Call(buf + 2, max, Iob);
        int n = M.StrLen(buf + 2);
        M.Write8(buf + 1, (byte)n);
        return buf + 2;
    }
}
