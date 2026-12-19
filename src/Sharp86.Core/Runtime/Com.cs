using static Sharp86.Api.W;

namespace Sharp86.Runtime;

/// <summary>
/// Marks a method of a DLL class as the implementation of a COM interface method (e.g. "IDirectSound", "CreateSoundBuffer").
/// The method is called through the object's vtable with the interface pointer ("this") as first argument
/// (stdcall). One C# method may implement the same method for several interfaces (IDirectSound and IDirectSound8).
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ComMethodAttribute(string iface, string method) : Attribute
{
    public string Interface { get; } = iface;
    public string Method { get; } = method;
    public string ExportName => this.Interface + "::" + this.Method;
}

/// <summary>
/// State of a COM object implemented in .NET. One object can be exposed through several interfaces
/// (e.g. a sound buffer as IDirectSoundBuffer, IDirectSoundNotify and IDirectSound3DBuffer); each interface
/// gets its own small guest object with its own vtable, all sharing this state and the reference count.
/// </summary>
public abstract class ComObject
{
    public int RefCount = 1;

    /// <summary>Guest pointers per interface name.</summary>
    public readonly Dictionary<string, uint> Pointers = new();

    /// <summary>Returns the interface name for an IID, or null if the object does not support it.</summary>
    public abstract string? InterfaceFor(Guid iid);

    /// <summary>Called when the last reference is released.</summary>
    public virtual void OnFinalRelease()
    {
    }
}

/// <summary>A COM interface definition: method names in vtable order (IUnknown methods first).</summary>
public sealed record ComInterface(string Name, string Dll, Guid Iid, string[] Methods);

/// <summary>Creates guest-visible COM objects whose vtables point to thunks of .NET methods.</summary>
public sealed class ComRegistry(Emulator emu)
{
    public static readonly Guid IID_IUnknown = new("00000000-0000-0000-C000-000000000046");
    public const uint S_OK = 0;
    public const uint E_NOINTERFACE = 0x80004002;
    public const uint E_POINTER = 0x80004003;
    public const uint E_NOTIMPL = 0x80004001;

    private readonly Dictionary<string, ComInterface> interfaces = new();
    private readonly Dictionary<string, uint> vtables = new();
    private readonly Dictionary<uint, (ComObject obj, string iface)> objects = new();

    public void Define(ComInterface iface) => this.interfaces.TryAdd(iface.Name, iface);

    public ComInterface? Interface(string name) => this.interfaces.GetValueOrDefault(name);

    /// <summary>Returns a guest pointer for the object exposed as the given interface (creating it on first use).</summary>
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

    public T? Get<T>(uint self)
        where T : ComObject
        => this.objects.TryGetValue(self, out var e) ? e.obj as T : null;

    public ComObject? Get(uint self) => this.objects.TryGetValue(self, out var e) ? e.obj : null;

    /// <summary>The interface name through which a guest pointer exposes its object (e.g. "IDirectDrawSurface7").</summary>
    public string? InterfaceOf(uint self) => this.objects.TryGetValue(self, out var e) ? e.iface : null;

    /// <summary>Releases all guest objects of a COM object (after its last Release).</summary>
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

    public static Guid ReadGuid(uint p) => new(M.ReadBytes(p, 16));

    public static void WriteGuid(uint p, Guid g) => M.Write(p, g.ToByteArray());
}

/// <summary>The generic IUnknown methods, used by all COM objects that do not implement their own.</summary>
[Dll(ComRegistry.ComDll)]
public static class ComUnknown
{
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

    [ComMethod("IUnknown", "AddRef")]
    public static uint AddRef(uint self)
    {
        var obj = E.Com.Get(self);
        return obj == null ? 0 : (uint)++obj.RefCount;
    }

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
