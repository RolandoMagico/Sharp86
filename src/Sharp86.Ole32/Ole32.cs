using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>ole32.dll (COM runtime, no registered servers).</summary>
[Dll("ole32.dll")]
public static partial class Ole32
{
    public const uint S_OK = 0;
    public const uint S_FALSE = 1;
    public const uint E_NOTIMPL = 0x80004001;
    public const uint E_NOINTERFACE = 0x80004002;
    public const uint E_POINTER = 0x80004003;
    public const uint E_FAIL = 0x80004005;
    public const uint E_INVALIDARG = 0x80070057;
    public const uint E_OUTOFMEMORY = 0x8007000E;
    public const uint REGDB_E_CLASSNOTREG = 0x80040154;
    public const uint CO_E_CLASSSTRING = 0x800401F3;

    public static Guid ReadGuid(uint p) => new(M.ReadBytes(p, 16));

    public static void WriteGuid(uint p, Guid g) => M.Write(p, g.ToByteArray());

    public static string GuidText(Guid g) => "{" + g.ToString("D").ToUpperInvariant() + "}";

    /// <summary>True while COM is initialized (CoInitialize returns S_FALSE when called again).</summary>
    public static int InitCount;

    // ------------------------------------------------------------------ exported functions

    /// <summary>Parses a CLSID string.</summary>
    [Export]
    public static uint CLSIDFromString(uint text, uint clsid)
    {
        if (!Guid.TryParse(U(text), out var g))
        {
            return CO_E_CLASSSTRING;
        }

        WriteGuid(clsid, g);
        return S_OK;
    }

    /// <summary>Creates a new GUID.</summary>
    [Export]
    public static uint CoCreateGuid(uint p)
    {
        WriteGuid(p, Guid.NewGuid());
        return S_OK;
    }

    /// <summary>Creates a COM object. No COM servers are registered: REGDB_E_CLASSNOTREG.</summary>
    [Export]
    public static uint CoCreateInstance(uint clsid, uint outer, uint context, uint iid, uint ppv)
    {
        if (ppv != 0)
        {
            M.Write32(ppv, 0);
        }

        if (clsid != 0 && E.Options.Trace)
        {
            E.Log($"[ole32] CoCreateInstance({GuidText(ReadGuid(clsid))}) -> REGDB_E_CLASSNOTREG");
        }

        return REGDB_E_CLASSNOTREG;
    }

    /// <summary>Unloads COM DLLs that are no longer in use.</summary>
    [Export]
    public static void CoFreeUnusedLibraries()
    {
    }

    /// <summary>Unloads COM DLLs that are no longer in use.</summary>
    [Export]
    public static void CoFreeUnusedLibrariesEx(uint delay, uint reserved)
    {
    }

    /// <summary>Returns the class factory of a COM class (none are registered).</summary>
    [Export]
    public static uint CoGetClassObject(uint clsid, uint context, uint serverInfo, uint iid, uint ppv)
    {
        if (ppv != 0)
        {
            M.Write32(ppv, 0);
        }

        return REGDB_E_CLASSNOTREG;
    }

    /// <summary>Initializes COM for the thread.</summary>
    [Export]
    public static uint CoInitialize(uint reserved) => InitCount++ == 0 ? S_OK : S_FALSE;

    /// <summary>Initializes COM for the thread.</summary>
    [Export]
    public static uint CoInitializeEx(uint reserved, uint model) => InitCount++ == 0 ? S_OK : S_FALSE;

    /// <summary>Keeps an object alive for external references.</summary>
    [Export]
    public static uint CoLockObjectExternal(uint unk, bool fLock, bool lastUnlock) => S_OK;

    /// <summary>Registers a class factory of the program.</summary>
    [Export]
    public static uint CoRegisterClassObject(uint clsid, uint unk, uint context, uint flags, uint pCookie)
    {
        if (pCookie != 0)
        {
            M.Write32(pCookie, 1);
        }

        return S_OK;
    }

    /// <summary>Registers an IMessageFilter (it is never called: there are no other apartments).</summary>
    [Export]
    public static uint CoRegisterMessageFilter(uint filter, uint ppOld)
    {
        if (ppOld != 0)
        {
            M.Write32(ppOld, 0);
        }

        return S_OK;
    }

    /// <summary>Revokes a registered class factory.</summary>
    [Export]
    public static uint CoRevokeClassObject(uint cookie) => S_OK;

    /// <summary>Allocates COM task memory.</summary>
    [Export]
    public static uint CoTaskMemAlloc(uint size) => E.ProcessHeap.Alloc(Math.Max(size, 1));

    /// <summary>Frees COM task memory.</summary>
    [Export]
    public static void CoTaskMemFree(uint p)
    {
        if (p != 0)
        {
            E.ProcessHeap.Free(p);
        }

        ;
    }

    /// <summary>Resizes COM task memory.</summary>
    [Export]
    public static uint CoTaskMemRealloc(uint p, uint size) => p == 0 ? E.ProcessHeap.Alloc(Math.Max(size, 1)) : E.ProcessHeap.ReAlloc(p, Math.Max(size, 1));

    /// <summary>Uninitializes COM for the thread.</summary>
    [Export]
    public static void CoUninitialize()
    {
        if (InitCount > 0)
        {
            InitCount--;
        }

        ;
    }

    /// <summary>Parses an IID string.</summary>
    [Export]
    public static uint IIDFromString(uint text, uint iid) => CLSIDFromString(text, iid);

    /// <summary>Compares two GUIDs.</summary>
    [Export]
    public static bool IsEqualGUID(uint a, uint b) => ReadGuid(a) == ReadGuid(b);

    /// <summary>Renders the OLE clipboard data and releases the data object.</summary>
    [Export]
    public static uint OleFlushClipboard() => S_OK;

    /// <summary>Returns the data object on the OLE clipboard (none).</summary>
    [Export]
    public static uint OleGetClipboard(uint ppDataObject)
    {
        if (ppDataObject != 0)
        {
            M.Write32(ppDataObject, 0);
        }

        return E_FAIL;
    }

    /// <summary>Initializes OLE (COM, clipboard, drag and drop).</summary>
    [Export]
    public static uint OleInitialize(uint reserved) => InitCount++ == 0 ? S_OK : S_FALSE;

    /// <summary>Checks whether a data object is on the clipboard (never).</summary>
    [Export]
    public static uint OleIsCurrentClipboard(uint dataObject) => S_FALSE;

    /// <summary>Puts a data object on the OLE clipboard (accepted).</summary>
    [Export]
    public static uint OleSetClipboard(uint dataObject) => S_OK;

    /// <summary>Uninitializes OLE.</summary>
    [Export]
    public static void OleUninitialize()
    {
        if (InitCount > 0)
        {
            InitCount--;
        }

        ;
    }

    /// <summary>Registers a window as drop target (there is no drag and drop headless).</summary>
    [Export]
    public static uint RegisterDragDrop(uint hwnd, uint target) => S_OK;

    /// <summary>Revokes a drop target.</summary>
    [Export]
    public static uint RevokeDragDrop(uint hwnd) => S_OK;

    /// <summary>Formats a CLSID as a string allocated with CoTaskMemAlloc.</summary>
    [Export]
    public static uint StringFromCLSID(uint clsid, uint pp)
    {
        M.Write32(pp, E.AllocUtf16(GuidText(ReadGuid(clsid))));
        return S_OK;
    }

    /// <summary>Formats a GUID as "{XXXXXXXX-XXXX-…}".</summary>
    [Export]
    public static int StringFromGUID2(uint guid, uint buf, int max)
    {
        string s = GuidText(ReadGuid(guid));
        if (max < s.Length + 1)
        {
            return 0;
        }

        M.WriteUtf16(buf, s);
        return s.Length + 1;
    }
}
