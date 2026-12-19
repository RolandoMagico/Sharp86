namespace Sharp86.Runtime;

/// <summary>
/// Marks a method of a DLL class as the implementation of a COM interface method (e.g. "IDirectSound", "CreateSoundBuffer").
/// The method is called through the object's vtable with the interface pointer ("this") as first argument
/// (stdcall). One C# method may implement the same method for several interfaces (IDirectSound and IDirectSound8).
/// </summary>
/// <param name="iface">Name of the interface.</param>
/// <param name="method">Name of the interface method.</param>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ComMethodAttribute(string iface, string method) : Attribute
{
    /// <summary>Gets the name of the interface.</summary>
    public string Interface { get; } = iface;

    /// <summary>Gets the name of the interface method.</summary>
    public string Method { get; } = method;

    /// <summary>Gets the name under which the method is registered ("interface::method").</summary>
    public string ExportName => this.Interface + "::" + this.Method;
}
