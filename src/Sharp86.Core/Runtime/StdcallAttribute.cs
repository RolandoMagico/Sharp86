namespace Sharp86.Runtime;

/// <summary>Marks an exported function as stdcall (the function removes the arguments), overriding the default of its DLL.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class StdcallAttribute : Attribute;
