using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class atof
{
    public static double Call(uint s) => CFormat.ParseDoublePrefix(AnsiAt(s)).value;
}
