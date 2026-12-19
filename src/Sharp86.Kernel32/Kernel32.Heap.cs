using Sharp86.Core;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: process heaps and Global/Local memory.</content>
public static partial class Kernel32
{
    public static Heap HeapOf(uint h) => E.Heaps.TryGetValue(h, out var heap) ? heap : E.ProcessHeap;

    public static Heap? OwnerHeap(uint p) => E.Heaps.Values.FirstOrDefault(x => x.Owns(p));

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint GetProcessHeap() => E.ProcessHeapHandle;

    [Export]
    public static uint GetProcessHeaps(uint n, uint p)
    {
        var hs = E.Heaps.Keys.ToList();
        for (int i = 0; i < Math.Min(n, hs.Count); i++)
        {
            M.Write32(p + ((uint)i * 4), hs[i]);
        }

        return (uint)hs.Count;
    }

    [Export]
    public static uint GlobalAlloc(uint flags, uint size) => E.ProcessHeap.Alloc(size, (flags & 0x40) != 0);

    [Export]
    public static uint GlobalFlags(uint p) => 0;

    [Export]
    public static uint GlobalFree(uint p) => LocalFree(p);

    [Export]
    public static uint GlobalHandle(uint p) => p;

    [Export]
    public static uint GlobalLock(uint p) => p;

    [Export]
    public static uint GlobalReAlloc(uint p, uint size, uint flags) => E.ProcessHeap.ReAlloc(p, size, (flags & 0x40) != 0);

    [Export]
    public static uint GlobalSize(uint p) => E.ProcessHeap.Size(p);

    [Export]
    public static bool GlobalUnlock(uint p) => true;

    [Export]
    public static uint HeapAlloc(uint h, uint flags, uint size)
    {
        uint p = HeapOf(h).Alloc(size, (flags & 8) != 0);
        if (p == 0)
        {
            E.LastError = ERROR_NOT_ENOUGH_MEMORY;
        }

        return p;
    }

    [Export]
    public static uint HeapCompact(uint h, uint flags) => 0x100000;

    [Export]
    public static uint HeapCreate(uint options, uint initial, uint max)
    {
        uint h = E.Space.Allocate(0, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "heap-handle");
        E.Heaps[h] = new Heap(E.Space, "heap" + h.ToString("X"));
        return h;
    }

    [Export]
    public static bool HeapDestroy(uint h)
    {
        E.Heaps.Remove(h);
        return true;
    }

    [Export]
    public static bool HeapFree(uint h, uint flags, uint p)
    {
        if (p == 0)
        {
            return true;
        }

        var heap = HeapOf(h);
        if (heap.Free(p))
        {
            return true;
        }

        var owner = OwnerHeap(p);
        if (owner != null)
        {
            return owner.Free(p);
        }

        if (E.Options.Trace)
        {
            E.Log($"[heap] HeapFree: unknown pointer 0x{p:X8}");
        }

        return FailB(ERROR_INVALID_PARAMETER);
    }

    [Export]
    public static bool HeapLock(uint h) => true;

    [Export]
    public static bool HeapQueryInformation(uint h, uint cls, uint info, uint len, uint ret)
    {
        if (info != 0)
        {
            M.Write32(info, 2);
        }

        return true;
    }

    [Export]
    public static uint HeapReAlloc(uint h, uint flags, uint p, uint size)
    {
        var heap = OwnerHeap(p) ?? HeapOf(h);
        if ((flags & 0x10) != 0 && heap.Size(p) < size)
        {
            return Fail(ERROR_NOT_ENOUGH_MEMORY); // REALLOC_IN_PLACE_ONLY
        }

        return heap.ReAlloc(p, size, (flags & 8) != 0);
    }

    [Export]
    public static bool HeapSetInformation(uint h, uint cls, uint info, uint len) => true;

    [Export]
    public static uint HeapSize(uint h, uint flags, uint p) => (OwnerHeap(p) ?? HeapOf(h)).Size(p);

    [Export]
    public static bool HeapUnlock(uint h) => true;

    [Export]
    public static bool HeapValidate(uint h, uint flags, uint p) => true;

    [Export]
    public static bool HeapWalk(uint h, uint entry) => FailB(ERROR_NO_MORE_ITEMS);

    [Export]
    public static uint LocalAlloc(uint flags, uint size) => E.ProcessHeap.Alloc(size, (flags & 0x40) != 0);

    [Export]
    public static uint LocalFlags(uint p) => 0;

    [Export]
    public static uint LocalFree(uint p) => p == 0 || E.ProcessHeap.Free(p) || OwnerHeap(p)?.Free(p) == true ? 0 : p;

    [Export]
    public static uint LocalHandle(uint p) => p;

    [Export]
    public static uint LocalLock(uint p) => p;

    [Export]
    public static uint LocalReAlloc(uint p, uint size, uint flags) => E.ProcessHeap.ReAlloc(p, size, (flags & 0x40) != 0);

    [Export]
    public static uint LocalSize(uint p) => E.ProcessHeap.Size(p);

    [Export]
    public static bool LocalUnlock(uint p) => true;
}
