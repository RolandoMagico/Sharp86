namespace Sharp86.Runtime;

/// <summary>Export ordinal, for DLLs whose functions are often imported by number only (e.g. wsock32.dll).</summary>
/// <param name="ordinal">The export ordinal.</param>
[AttributeUsage(AttributeTargets.Method)]
public sealed class OrdinalAttribute(ushort ordinal) : Attribute
{
    /// <summary>Gets the export ordinal.</summary>
    public ushort Ordinal { get; } = ordinal;
}
