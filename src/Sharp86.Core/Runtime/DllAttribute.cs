namespace Sharp86.Runtime;

/// <summary>
/// Marks a static class as the simulation of the given DLL. Its exported functions are the public static
/// methods marked with <see cref="ExportAttribute"/>, <see cref="ExportAnsiAndWideAttribute"/> or
/// <see cref="ComMethodAttribute"/>; everything else in the class is state and helpers. Large DLLs are split into partial classes by topic.
/// </summary>
/// <param name="name">File name of the DLL, e.g. "kernel32.dll".</param>
[AttributeUsage(AttributeTargets.Class)]
public sealed class DllAttribute(string name) : Attribute
{
    /// <summary>Gets the file name of the DLL.</summary>
    public string Name { get; } = name;

    /// <summary>Gets or initializes a value indicating whether the functions are cdecl by default (C runtime) instead of stdcall (WINAPI).</summary>
    public bool Cdecl { get; init; }
}
