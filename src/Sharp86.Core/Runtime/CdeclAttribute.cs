namespace Sharp86.Runtime;

/// <summary>Marks an exported function as cdecl (the caller removes the arguments), overriding the default of its DLL.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CdeclAttribute : Attribute;
