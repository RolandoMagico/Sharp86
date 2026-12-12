using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _ecvt
{
    public static uint Call(double v, int digits, uint pDec, uint pSign) => CvtCore(v, digits, pDec, pSign, false);
}
