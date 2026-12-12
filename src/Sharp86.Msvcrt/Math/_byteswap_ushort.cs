using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _byteswap_ushort
{
    public static uint Call(uint v) => ((v & 0xFF) << 8) | ((v >> 8) & 0xFF);
}
