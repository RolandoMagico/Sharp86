namespace Sharp86.Runtime;

/// <summary>Windows handles (files, console, events, threads …) as .NET objects.</summary>
public sealed class HandleTable
{
    private readonly Dictionary<uint, object> map = new();
    private uint next = 0x100;

    /// <summary>Stores an object under a new handle.</summary>
    /// <param name="o">The object.</param>
    /// <returns>The new handle.</returns>
    public uint Add(object o)
    {
        uint h = this.next;
        this.next += 4;
        this.map[h] = o;
        return h;
    }

    /// <summary>Finds the object behind a handle.</summary>
    /// <param name="h">The handle.</param>
    /// <returns>The object, or null if the handle is unknown.</returns>
    public object? Get(uint h) => this.map.TryGetValue(h, out var o) ? o : null;

    /// <summary>Finds the object behind a handle.</summary>
    /// <typeparam name="T">Expected class of the object.</typeparam>
    /// <param name="h">The handle.</param>
    /// <returns>The object, or null if the handle is unknown or of another type.</returns>
    public T? Get<T>(uint h)
        where T : class
        => this.Get(h) as T;

    /// <summary>Closes a handle (and the stream of a file).</summary>
    /// <param name="h">The handle.</param>
    /// <returns>False if the handle is unknown.</returns>
    public bool Close(uint h)
    {
        if (!this.map.Remove(h, out var o))
        {
            return false;
        }

        if (o is FileObject f && f.Console == null)
        {
            f.Stream?.Dispose();
        }

        return true;
    }
}
