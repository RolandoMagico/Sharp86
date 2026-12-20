using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: the C heap.</content>
public static partial class Msvcrt
{
    [Export]
    public static uint calloc(uint n, uint size) => E.ProcessHeap.Alloc(n * size, true);

    [Export]
    public static void free(uint p)
    {
        if (p != 0 && !E.ProcessHeap.Free(p))
        {
            Kernel32.OwnerHeap(p)?.Free(p);
        }
    }

    [Export]
    public static uint malloc(uint size)
    {
        uint p = E.ProcessHeap.Alloc(size);
        if (p == 0)
        {
            SetErrno(12);
        }

        return p;
    }

    [Export]
    public static uint realloc(uint p, uint size)
    {
        if (p != 0 && size == 0)
        {
            free(p);
            return 0;
        }

        return E.ProcessHeap.ReAlloc(p, size);
    }

    [Export]
    public static void _aligned_free(uint p)
    {
        if (p != 0)
        {
            E.ProcessHeap.Free(M.Read32(p - 4));
        }
    }

    [Export]
    public static uint _aligned_malloc(uint size, uint align)
    {
        if (align < 4)
        {
            align = 4;
        }

        uint raw = E.ProcessHeap.Alloc(size + align + 4);
        if (raw == 0)
        {
            return 0;
        }

        uint p = (raw + 4 + align - 1) & ~(align - 1);
        M.Write32(p - 4, raw);
        return p;
    }

    [Export]
    public static uint _aligned_msize(uint p, uint align, uint off) => E.ProcessHeap.Size(M.Read32(p - 4)) - (p - M.Read32(p - 4));

    [Export]
    public static uint _aligned_realloc(uint p, uint size, uint align)
    {
        if (p == 0)
        {
            return _aligned_malloc(size, align);
        }

        uint n = _aligned_malloc(size, align);
        uint raw = M.Read32(p - 4);
        uint old = E.ProcessHeap.Size(raw) - (p - raw);
        M.Copy(n, p, Math.Min(old, size));
        _aligned_free(p);
        return n;
    }

    [Export("_alloca_probe_16")]
    [Export("_alloca_probe_8")]
    public static void _alloca_probe_16(ApiCall c)
    {
        uint size = CPU.R[X86Cpu.EAX];
        uint target = (c.ArgBase - size) & ~15u;
        CPU.R[X86Cpu.ESP] = target;
        CPU.Eip = c.ReturnAddress;
        c.ControlTransferred = true;
    }

    [Export]
    public static uint _calloc_base(uint n, uint size) => calloc(n, size);

    // _chkstk/_alloca_probe: EAX = size; reserves stack for the caller
    [Export("_chkstk")]
    [Export("_alloca_probe")]
    public static void _chkstk(ApiCall c)
    {
        uint size = CPU.R[X86Cpu.EAX];
        CPU.R[X86Cpu.ESP] = c.ArgBase - size;
        CPU.Eip = c.ReturnAddress;
        c.ControlTransferred = true;
    }

    [Export]
    public static uint _expand(uint p, uint size) => E.ProcessHeap.Size(p) >= size ? p : 0;

    [Export]
    public static void _free_base(uint p) => free(p);

    [Export]
    public static uint _get_heap_handle() => E.ProcessHeapHandle;

    [Export]
    public static int _heapchk() => -2;

    [Export]
    public static int _heapmin() => 0;

    [Export]
    public static uint _heapwalk(uint p) => 0xFFFFFFFE;

    [Export]
    public static uint _malloc_base(uint size) => malloc(size);

    [Export]
    public static uint _msize(uint p) => E.ProcessHeap.Size(p);

    [Export]
    public static uint _msize_base(uint p) => _msize(p);

    [Export]
    public static int _query_new_mode() => 0;

    [Export]
    public static uint _realloc_base(uint p, uint size) => realloc(p, size);

    [Export]
    public static uint _recalloc(uint p, uint n, uint size) => E.ProcessHeap.ReAlloc(p, n * size, true);

    [Export]
    public static int _set_new_mode(int m) => 0;
}
