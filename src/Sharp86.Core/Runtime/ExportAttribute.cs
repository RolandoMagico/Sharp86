namespace Sharp86.Runtime;

/// <summary>
/// Marks a method of a <see cref="DllAttribute"/> class as an exported function. The export is named after the method
/// unless other name(s) are given (e.g. C++ names).
/// </summary>
/// <param name="name">Export name; null = name of the method.</param>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ExportAttribute(string? name = null) : Attribute
{
    /// <summary>Gets the export name; null = name of the method.</summary>
    public string? Name { get; } = name;
}
