using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetConsoleCursorPosition
{
    public static bool Call(uint h, uint coord)
    {
        int x = (short)(coord & 0xFFFF), y = (short)(coord >> 16);
        if (!Console.IsOutputRedirected)
            E.Console.WriteText(false, $"\u001b[{y + 1};{x + 1}H");
        return true;
    }
}
