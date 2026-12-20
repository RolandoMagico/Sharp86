using System.Reflection;

namespace Sharp86.Runtime;

/// <summary>
/// Marks a method of a <see cref="DllAttribute"/> class as the implementation of both the ANSI and the Unicode version of a
/// Windows function. The method RegOpenKey is exported as RegOpenKeyA and RegOpenKeyW. If its last parameter is
/// "bool wide", it is not read from the guest stack: it is true for calls of the W version.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ExportAnsiAndWideAttribute : Attribute
{
    /// <summary>Name of the parameter that tells the versions apart.</summary>
    public const string WideParameter = "wide";

    /// <summary>Checks whether an export name is the Unicode version of a method with this attribute.</summary>
    /// <param name="m">The implementing method.</param>
    /// <param name="exportName">The export name.</param>
    /// <returns>True for the W version; false for the A version and for all other methods.</returns>
    public static bool IsWide(MethodInfo m, string exportName) =>
        m.IsDefined(typeof(ExportAnsiAndWideAttribute)) && exportName == m.Name + "W";
}
