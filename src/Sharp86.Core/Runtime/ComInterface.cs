namespace Sharp86.Runtime;

/// <summary>A COM interface definition: method names in vtable order (IUnknown methods first).</summary>
/// <param name="Name">Name of the interface, e.g. "IDirectSound".</param>
/// <param name="Dll">DLL whose class implements the methods.</param>
/// <param name="Iid">Interface ID.</param>
/// <param name="Methods">Method names in vtable order.</param>
public sealed record ComInterface(string Name, string Dll, Guid Iid, string[] Methods);
