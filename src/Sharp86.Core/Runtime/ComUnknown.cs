using static Sharp86.Api.W;

namespace Sharp86.Runtime;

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
