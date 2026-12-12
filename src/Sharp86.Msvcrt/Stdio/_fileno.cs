using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _fileno
{
    public static int Call(uint f) => Files.TryGetValue(f, out var e) ? e.fd : (int)M.Read32(f + 16);
}
