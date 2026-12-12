using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetConsoleTextAttribute
{
    public static bool Call(uint h, uint attr)
    {
        E.Console.SetAttributes((ushort)attr);
        return true;
    }
}
