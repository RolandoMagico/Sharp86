using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class iswpunct
{
    public static int Call(uint c) => char.IsPunctuation((char)c) || char.IsSymbol((char)c) ? 0x10 : 0;
}
