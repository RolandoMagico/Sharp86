namespace Sharp86.Runtime;

/// <summary>Data export: the method (with one ApiCall parameter) returns the guest address of the variable (e.g. msvcrt!_iob).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class DataExportAttribute : Attribute;
