using static Sharp86.Api.W;

namespace Sharp86.Runtime;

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

    /// <summary>Pseudo DLL under which the generic IUnknown methods are registered.</summary>
    public const string ComDll = "sharp86-com.dll";

    private readonly Dictionary<string, ComInterface> interfaces = new();
    private readonly Dictionary<string, uint> vtables = new();
    private readonly Dictionary<uint, (ComObject Obj, string Iface)> objects = new();

    /// <summary>Reads a GUID from guest memory.</summary>
    /// <param name="p">Guest address of the GUID.</param>
    /// <returns>The GUID.</returns>
    public static Guid ReadGuid(uint p) => new(M.ReadBytes(p, 16));

    /// <summary>Writes a GUID to guest memory.</summary>
    /// <param name="p">Guest address that receives the GUID.</param>
    /// <param name="g">The GUID.</param>
    public static void WriteGuid(uint p, Guid g) => M.Write(p, g.ToByteArray());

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
        => this.objects.TryGetValue(self, out var e) ? e.Obj as T : null;

    /// <summary>Finds the object behind a guest interface pointer.</summary>
    /// <param name="self">Guest interface pointer.</param>
    /// <returns>The object, or null if it is unknown.</returns>
    public ComObject? Get(uint self) => this.objects.TryGetValue(self, out var e) ? e.Obj : null;

    /// <summary>Determines the interface through which a guest pointer exposes its object (e.g. "IDirectDrawSurface7").</summary>
    /// <param name="self">Guest interface pointer.</param>
    /// <returns>Name of the interface, or null if the pointer is unknown.</returns>
    public string? InterfaceOf(uint self) => this.objects.TryGetValue(self, out var e) ? e.Iface : null;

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
}
