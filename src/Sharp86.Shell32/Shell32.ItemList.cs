using System.Diagnostics;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>
/// shell32.dll: item lists (PIDLs), the dialog to choose a folder and the allocator that frees item lists. An item list
/// has a single item with the path: size (2 bytes), path (UTF-16 with NUL), then the end mark (2 zero bytes).
/// </content>
public static partial class Shell32
{
    private const uint E_POINTER = 0x80004003;

    private static readonly ComInterface IMalloc = new(
        "IMalloc",
        "shell32.dll",
        new("00000002-0000-0000-C000-000000000046"),
        ["QueryInterface", "AddRef", "Release", "Alloc", "Realloc", "Free", "GetSize", "DidAlloc", "HeapMinimize"]);

    public static uint CreateItemList(string path)
    {
        uint size = 2 + ((uint)(path.Length + 1) * 2);
        uint pidl = E.ProcessHeap.Alloc(size + 2, true);
        M.Write16(pidl, (ushort)size);
        M.WriteUtf16(pidl + 2, path);
        return pidl;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>SHBrowseForFolderA, SHBrowseForFolderW: lets the user choose a folder; returns an item list, or 0 if cancelled.</summary>
    [ExportAnsiAndWide]
    public static uint SHBrowseForFolder(uint info, bool wide)
    {
        // BROWSEINFO: hwndOwner, pidlRoot, pszDisplayName, lpszTitle, ulFlags, lpfn, lParam, iImage
        string? folder = ChooseFolder(Utf16OrAnsi(M.Read32(info + 12), wide));
        if (folder == null)
        {
            return 0;
        }

        string path = E.Paths.ToWin(folder);
        uint name = M.Read32(info + 8);
        if (name != 0)
        {
            Out(path[(path.TrimEnd('\\').LastIndexOf('\\') + 1)..], name, 260, wide);
        }

        return CreateItemList(path);
    }

    /// <summary>Tells the shell that something has changed (there is no shell).</summary>
    [Export]
    public static void SHChangeNotify(int eventId, uint flags, uint item1, uint item2)
    {
    }

    /// <summary>Returns the allocator for item lists.</summary>
    [Export]
    public static uint SHGetMalloc(uint ppMalloc)
    {
        if (ppMalloc == 0)
        {
            return E_POINTER;
        }

        E.Com.Define(IMalloc);
        M.Write32(ppMalloc, E.Com.Expose(new Malloc(), IMalloc.Name));
        return 0;
    }

    /// <summary>SHGetPathFromIDListA, SHGetPathFromIDListW: returns the path of an item list.</summary>
    [ExportAnsiAndWide]
    public static bool SHGetPathFromIDList(uint pidl, uint path, bool wide)
    {
        if (pidl == 0 || path == 0 || M.Read16(pidl) == 0)
        {
            return false;
        }

        Out(M.ReadUtf16(pidl + 2), path, 260, wide); // MAX_PATH
        return true;
    }

    /// <summary>Returns the item list of a special folder.</summary>
    [Export]
    public static uint SHGetSpecialFolderLocation(uint hwnd, uint csidl, uint ppidl)
    {
        string folder = FolderFor(csidl);
        EnsureExists(folder);
        M.Write32(ppidl, CreateItemList(folder));
        return 0;
    }

    // ------------------------------------------------------------------ IMalloc

    [ComMethod("IMalloc")]
    public static uint IMalloc_Alloc(uint self, uint size) => E.ProcessHeap.Alloc(Math.Max(size, 1));

    /// <summary>Tells whether the allocator owns a block (-1 = unknown).</summary>
    [ComMethod("IMalloc")]
    public static int IMalloc_DidAlloc(uint self, uint p) => -1;

    [ComMethod("IMalloc")]
    public static void IMalloc_Free(uint self, uint p)
    {
        if (p != 0)
        {
            E.ProcessHeap.Free(p);
        }
    }

    [ComMethod("IMalloc")]
    public static uint IMalloc_GetSize(uint self, uint p) => E.ProcessHeap.Size(p);

    [ComMethod("IMalloc")]
    public static void IMalloc_HeapMinimize(uint self)
    {
    }

    [ComMethod("IMalloc")]
    public static uint IMalloc_Realloc(uint self, uint p, uint size) => p == 0 ? IMalloc_Alloc(self, size) : E.ProcessHeap.ReAlloc(p, Math.Max(size, 1));

    // ------------------------------------------------------------------ private helpers

    /// <summary>Shows the folder dialog of macOS. Returns the path on the host, or null if cancelled or not available.</summary>
    private static string? ChooseFolder(string prompt)
    {
        if (!OperatingSystem.IsMacOS() || E.Options.NoGui)
        {
            return null;
        }

        string text = prompt.Replace("\\", "\\\\").Replace("\"", "\\\"");
        var start = new ProcessStartInfo("osascript", ["-e", $"POSIX path of (choose folder with prompt \"{text}\")"]) { RedirectStandardOutput = true, RedirectStandardError = true };
        try
        {
            using var p = Process.Start(start)!;
            string folder = p.StandardOutput.ReadToEnd().Trim();
            p.WaitForExit();
            return folder.Length == 0 ? null : folder.Length > 1 ? folder.TrimEnd('/') : folder;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    private sealed class Malloc : ComObject
    {
        public override string? InterfaceFor(Guid iid) => iid == IMalloc.Iid ? IMalloc.Name : null;
    }
}
