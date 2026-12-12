using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fflush
{
    public static int Call(uint f)
    {
        if (f == 0)
        {
            E.Console.Flush();
            foreach (var fd in Fds.Values)
                fd.Stream?.Flush();
            return 0;
        }

        var d = FdOf(f);
        if (d?.Console != null)
            E.Console.Flush();
        else
            d?.Stream?.Flush();
        return 0;
    }
}
