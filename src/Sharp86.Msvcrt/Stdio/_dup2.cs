using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _dup2
{
    public static int Call(int a, int b)
    {
        EnsureInit();
        if (!Fds.TryGetValue(a, out var d))
            return -1;
        Fds[b] = d;
        return 0;
    }
}
