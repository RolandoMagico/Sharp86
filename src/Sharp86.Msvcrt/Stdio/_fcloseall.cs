using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _fcloseall
{
    public static int Call()
    {
        int n = 0;
        foreach (var f in Files.Keys.ToList())
            if (Files[f].fd > 2)
            {
                fclose.Call(f);
                n++;
            }

        return n;
    }
}
