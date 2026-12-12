using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _kbhit
{
    public static int Call()
    {
        try
        {
            return !Console.IsInputRedirected && Console.KeyAvailable ? 1 : 0;
        }
        catch
        {
            return 0;
        }
    }
}
