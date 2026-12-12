using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _atodbl
{
    public static int Call(uint pd, uint s)
    {
        M.Write64(pd, BitConverter.DoubleToUInt64Bits(atof.Call(s)));
        return 0;
    }
}
