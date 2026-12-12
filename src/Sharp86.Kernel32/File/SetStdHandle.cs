using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetStdHandle
{
    public static bool Call(uint n, uint h)
    {
        if (n == 0xFFFFFFF6)
            E.StdIn = h;
        else if (n == 0xFFFFFFF5)
            E.StdOut = h;
        else if (n == 0xFFFFFFF4)
            E.StdErr = h;
        else
            return FailB(ERROR_INVALID_HANDLE);
        return true;
    }
}
