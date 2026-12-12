using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class system
{
    public static int Call(uint cmd)
    {
        if (cmd == 0)
            return 1;
        string c = A(cmd).Trim();
        E.Console.Flush();
        switch (c.ToLowerInvariant())
        {
            case "cls":
                if (!Console.IsOutputRedirected)
                    E.Console.WriteText(false, "\u001b[2J\u001b[H");
                return 0;
            case "pause":
                E.Console.WriteText(false, "Press any key to continue . . . ");
                E.Console.Flush();
                if (!Console.IsInputRedirected)
                    Console.ReadKey(true);
                else
                    Console.In.Read();
                E.Console.WriteText(false, "\n");
                return 0;
        }

        if (c.StartsWith("echo ", StringComparison.OrdinalIgnoreCase))
        {
            E.Console.WriteText(false, c[5..] + "\n");
            return 0;
        }

        if (c.StartsWith("title ", StringComparison.OrdinalIgnoreCase) || c.StartsWith("color ", StringComparison.OrdinalIgnoreCase) || c.StartsWith("chcp", StringComparison.OrdinalIgnoreCase))
            return 0;
        E.Log($"sharp86: system(\"{c}\") – Windows commands are not executed.");
        SetErrno(2);
        return -1;
    }
}
