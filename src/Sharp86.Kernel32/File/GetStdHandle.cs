using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetStdHandle
{
    public static uint Call(uint n) => n switch
    {
        0xFFFFFFF6 => E.StdIn,
        0xFFFFFFF5 => E.StdOut,
        0xFFFFFFF4 => E.StdErr,
        _ => INVALID_HANDLE_VALUE,
    };
}
