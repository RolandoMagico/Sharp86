namespace Sharp86.Runtime;

/// <summary>
/// Marks a method of a DLL class as the implementation of a COM interface method.
/// The C# method is named after the interface and the interface method, e.g. "IDirectDraw_GetCaps". The version of the
/// interface does not matter ("IDirectDraw_GetCaps" also implements "IDirectDraw7"), and the interface may be omitted.
/// The method is called through the object's vtable with the interface pointer ("this") as first argument
/// (stdcall). One C# method may implement the same method for several interfaces (IDirectSound and IDirectSound8).
/// </summary>
/// <param name="interfaces">Names of the interfaces.</param>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ComMethodAttribute(params string[] interfaces) : Attribute
{
    /// <summary>Returns the names under which the method is registered ("interface::method").</summary>
    /// <param name="methodName">Name of the C# method.</param>
    /// <returns>One name for each interface.</returns>
    /// <exception cref="InvalidOperationException">The name of the C# method does not fit an interface.</exception>
    public IEnumerable<string> ExportNames(string methodName)
    {
        int separator = methodName.IndexOf('_');
        string family = methodName[..Math.Max(separator, 0)].TrimEnd([.. "0123456789"]);
        string method = methodName[(separator + 1)..];
        return interfaces.Select(i => i.StartsWith(family)
            ? i + "::" + method
            : throw new InvalidOperationException($"COM method {methodName} does not fit the interface {i}"));
    }
}
