namespace Sharp86.Runtime;

/// <summary>The program called a Windows function that Sharp86 does not implement; this ends the program.</summary>
/// <param name="api">Full name of the function ("dll!name").</param>
/// <param name="caller">Guest address to which the call would return.</param>
public sealed class UnimplementedApiException(string api, uint caller)
    : Exception($"Unimplemented Windows API called: {api} (caller 0x{caller:X8})")
{
    /// <summary>Gets the full name of the function ("dll!name").</summary>
    public string Api { get; } = api;
}
