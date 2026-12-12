using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _getche
{
    public static int Call()
    {
        int c = _getch.Call();
        if (c > 0)
            putchar.Call(c);
        return c;
    }
}
