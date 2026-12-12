using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Registers the common control window classes.</summary>
[Dll("comctl32.dll"), Ordinal(17)]
public static class InitCommonControls
{
    public static void Call() { Initialize(); }
}
