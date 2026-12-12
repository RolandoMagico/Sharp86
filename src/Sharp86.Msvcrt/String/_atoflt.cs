using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _atoflt
{
    public static int Call(uint pf, uint s)
    {
        M.Write32(pf, BitConverter.SingleToUInt32Bits((float)atof.Call(s)));
        return 0;
    }
}
