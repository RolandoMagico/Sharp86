using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strftime
{
    public static uint Call(uint buf, uint max, uint fmt, uint tm) => StrFTime(buf, max, M.ReadAnsi(fmt), tm, false);
}
