using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_wstat"), Export("_wstat32")]
public static class _wstat
{
    public static int Call(uint p, uint buf) => StatCore(U(p), null, buf, 0);
}
