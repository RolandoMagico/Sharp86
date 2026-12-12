using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _dtest
{
    public static int Call(uint p) => _dclass.Call(BitConverter.UInt64BitsToDouble(M.Read64(p)));
}
