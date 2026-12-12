using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetConsoleTitleW
{
    public static bool Call(uint p)
    {
        if (!Console.IsOutputRedirected)
            E.Console.WriteText(false, $"\u001b]0;{U(p)}\u0007");
        return true;
    }
}
