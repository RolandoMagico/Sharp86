using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strstr
{
    public static uint Call(uint h, uint n)
    {
        var hs = M.ReadBytes(h, M.StrLen(h));
        var ns = M.ReadBytes(n, M.StrLen(n));
        int i = hs.AsSpan().IndexOf(ns);
        return i < 0 ? 0 : h + (uint)i;
    }
}
