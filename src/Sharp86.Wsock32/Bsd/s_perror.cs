using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ws2_32.Ws2_32Shared;

namespace Sharp86.Wsock32;

/// <summary>Prints the last WinSock error to stderr.</summary>
[Dll("wsock32.dll"), Ordinal(1108)]
public static class s_perror
{
    public static void Call(uint msg) => E.Console.WriteText(true, (msg != 0 ? A(msg) + ": " : "") + $"WinSock error {E.LastError}\n");
}
