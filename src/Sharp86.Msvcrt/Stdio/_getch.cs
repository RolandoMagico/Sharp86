using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _getch
{
    public static int Call()
    {
        E.Console.Flush();
        if (!Console.IsInputRedirected)
        {
            var k = Console.ReadKey(true);
            return k.KeyChar == '\n' ? '\r' : k.KeyChar;
        }

        int c = FileGetc(Iob);
        return c == '\n' ? '\r' : c;
    }
}
