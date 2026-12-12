using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class rand
{
    public static int Call()
    {
        _randState = _randState * 214013 + 2531011;
        return (int)((_randState >> 16) & 0x7FFF);
    }
}
