namespace Sharp86.Runtime;

/// <summary>
/// State of a COM object implemented in .NET. One object can be exposed through several interfaces
/// (e.g. a sound buffer as IDirectSoundBuffer, IDirectSoundNotify and IDirectSound3DBuffer); each interface
/// gets its own small guest object with its own vtable, all sharing this state and the reference count.
/// </summary>
public abstract class ComObject
{
    /// <summary>Reference count shared by all interfaces of the object.</summary>
    public int RefCount = 1;

    /// <summary>Guest pointers per interface name.</summary>
    public readonly Dictionary<string, uint> Pointers = new();

    /// <summary>Determines the interface name for an IID.</summary>
    /// <param name="iid">The interface ID.</param>
    /// <returns>Name of the interface, or null if the object does not support it.</returns>
    public abstract string? InterfaceFor(Guid iid);

    /// <summary>Called when the last reference is released.</summary>
    public virtual void OnFinalRelease()
    {
    }
}
