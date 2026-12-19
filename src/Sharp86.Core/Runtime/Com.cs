using static Sharp86.Api.W;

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

/// <summary>A COM interface definition: method names in vtable order (IUnknown methods first).</summary>
/// <param name="Name">Name of the interface, e.g. "IDirectSound".</param>
/// <param name="Dll">DLL whose class implements the methods.</param>
/// <param name="Iid">Interface ID.</param>
/// <param name="Methods">Method names in vtable order.</param>
public sealed record ComInterface(string Name, string Dll, Guid Iid, string[] Methods);

/// <summary>Creates guest-visible COM objects whose vtables point to thunks of .NET methods.</summary>
/// <param name="emu">The emulator.</param>
public sealed class ComRegistry(Emulator emu)
{
    /// <summary>IID of IUnknown.</summary>
    public static readonly Guid IID_IUnknown = new("00000000-0000-0000-C000-000000000046");

    /// <summary>The operation succeeded.</summary>
    public const uint S_OK = 0;

    /// <summary>The object does not support the interface.</summary>
    public const uint E_NOINTERFACE = 0x80004002;

    /// <summary>A pointer is null or invalid.</summary>
    public const uint E_POINTER = 0x80004003;

    /// <summary>The method is not implemented.</summary>
    public const uint E_NOTIMPL = 0x80004001;

    private readonly Dictionary<string, ComInterface> interfaces = new();
    private readonly Dictionary<string, uint> vtables = new();
    private readonly Dictionary<uint, (ComObject obj, string iface)> objects = new();

    /// <summary>Registers an interface definition; an existing one of the same name is kept.</summary>
    /// <param name="iface">The definition.</param>
    public void Define(ComInterface iface) => this.interfaces.TryAdd(iface.Name, iface);

    /// <summary>Finds the definition of an interface.</summary>
    /// <param name="name">Name of the interface.</param>
    /// <returns>The definition, or null if it is unknown.</returns>
    public ComInterface? Interface(string name) => this.interfaces.GetValueOrDefault(name);

    /// <summary>Exposes an object as the given interface (the guest object is created on first use).</summary>
    /// <param name="obj">The object.</param>
    /// <param name="iface">Name of the interface; it must be defined.</param>
    /// <returns>The guest interface pointer.</returns>
    public uint Expose(ComObject obj, string iface)
    {
        if (obj.Pointers.TryGetValue(iface, out uint p))
        {
            return p;
        }

        uint vtbl = this.VTable(iface);
        p = emu.ProcessHeap.Alloc(16, true);
        emu.Mem.Write32(p, vtbl);
        obj.Pointers[iface] = p;
        this.objects[p] = (obj, iface);
        return p;
    }

    /// <summary>Finds the object behind a guest interface pointer.</summary>
    /// <typeparam name="T">Expected class of the object.</typeparam>
    /// <param name="self">Guest interface pointer.</param>
    /// <returns>The object, or null if it is unknown or of another type.</returns>
    public T? Get<T>(uint self)
        where T : ComObject
        => this.objects.TryGetValue(self, out var e) ? e.obj as T : null;

    /// <summary>Finds the object behind a guest interface pointer.</summary>
    /// <param name="self">Guest interface pointer.</param>
    /// <returns>The object, or null if it is unknown.</returns>
    public ComObject? Get(uint self) => this.objects.TryGetValue(self, out var e) ? e.obj : null;

    /// <summary>Determines the interface through which a guest pointer exposes its object (e.g. "IDirectDrawSurface7").</summary>
    /// <param name="self">Guest interface pointer.</param>
    /// <returns>Name of the interface, or null if the pointer is unknown.</returns>
    public string? InterfaceOf(uint self) => this.objects.TryGetValue(self, out var e) ? e.iface : null;

    /// <summary>Releases all guest objects of a COM object (after its last Release).</summary>
    /// <param name="obj">The object.</param>
    public void Destroy(ComObject obj)
    {
        foreach (var p in obj.Pointers.Values)
        {
            this.objects.Remove(p);
            emu.ProcessHeap.Free(p);
        }

        obj.Pointers.Clear();
    }

    private uint VTable(string name)
    {
        if (this.vtables.TryGetValue(name, out uint vt))
        {
            return vt;
        }

        var iface = this.interfaces.GetValueOrDefault(name) ?? throw new InvalidOperationException($"COM interface {name} is not defined");
        vt = emu.ProcessHeap.Alloc((uint)iface.Methods.Length * 4, true);
        for (int i = 0; i < iface.Methods.Length; i++)
        {
            string method = iface.Methods[i];

            // Own implementation, otherwise the generic IUnknown methods, otherwise a stub that reports the missing method
            uint addr = emu.Api.Resolve(iface.Dll, $"{name}::{method}", false);
            if (addr == 0 && i < 3)
            {
                addr = emu.Api.Resolve(ComDll, $"IUnknown::{method}", false);
            }

            if (addr == 0)
            {
                addr = emu.Api.Resolve(iface.Dll, $"{name}::{method}", true);
            }

            emu.Mem.Write32(vt + ((uint)i * 4), addr);
        }

        this.vtables[name] = vt;
        return vt;
    }

    /// <summary>Pseudo DLL under which the generic IUnknown methods are registered.</summary>
    public const string ComDll = "sharp86-com.dll";

    /// <summary>Reads a GUID from guest memory.</summary>
    /// <param name="p">Guest address of the GUID.</param>
    /// <returns>The GUID.</returns>
    public static Guid ReadGuid(uint p) => new(M.ReadBytes(p, 16));

    /// <summary>Writes a GUID to guest memory.</summary>
    /// <param name="p">Guest address that receives the GUID.</param>
    /// <param name="g">The GUID.</param>
    public static void WriteGuid(uint p, Guid g) => M.Write(p, g.ToByteArray());
}

/// <summary>The generic IUnknown methods, used by all COM objects that do not implement their own.</summary>
[Dll(ComRegistry.ComDll)]
public static class ComUnknown
{
    /// <summary>Queries another interface of the same object and adds a reference.</summary>
    /// <param name="self">Guest interface pointer.</param>
    /// <param name="riid">Guest address of the requested interface ID.</param>
    /// <param name="ppv">Guest address that receives the interface pointer.</param>
    /// <returns>S_OK, E_NOINTERFACE or E_POINTER.</returns>
    [ComMethod("IUnknown", "QueryInterface")]
    public static uint QueryInterface(uint self, uint riid, uint ppv)
    {
        if (ppv == 0)
        {
            return ComRegistry.E_POINTER;
        }

        var obj = E.Com.Get(self);
        Guid iid = ComRegistry.ReadGuid(riid);
        string? iface = obj == null ? null : iid == ComRegistry.IID_IUnknown ? obj.Pointers.First().Key : obj.InterfaceFor(iid);
        if (obj == null || iface == null)
        {
            if (E.Options.Trace)
            {
                E.Log($"[com] QueryInterface({iid}) -> E_NOINTERFACE");
            }

            M.Write32(ppv, 0);
            return ComRegistry.E_NOINTERFACE;
        }

        obj.RefCount++;
        M.Write32(ppv, E.Com.Expose(obj, iface));
        return ComRegistry.S_OK;
    }

    /// <summary>Adds a reference.</summary>
    /// <param name="self">Guest interface pointer.</param>
    /// <returns>The new reference count.</returns>
    [ComMethod("IUnknown", "AddRef")]
    public static uint AddRef(uint self)
    {
        var obj = E.Com.Get(self);
        return obj == null ? 0 : (uint)++obj.RefCount;
    }

    /// <summary>Removes a reference; the object is destroyed when the count reaches 0.</summary>
    /// <param name="self">Guest interface pointer.</param>
    /// <returns>The new reference count.</returns>
    [ComMethod("IUnknown", "Release")]
    public static uint Release(uint self)
    {
        var obj = E.Com.Get(self);
        if (obj == null)
        {
            return 0;
        }

        if (--obj.RefCount > 0)
        {
            return (uint)obj.RefCount;
        }

        obj.OnFinalRelease();
        E.Com.Destroy(obj);
        return 0;
    }
}
