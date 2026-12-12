using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Sets the language of the common controls.</summary>
[Dll("comctl32.dll")]
public static class InitMUILanguage
{
    public static void Call(uint lang) { }
}
