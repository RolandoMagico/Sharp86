using System.Runtime.InteropServices;

namespace Sharp86.Core;

/// <summary>Reserves, commits and releases host virtual memory (mmap/mprotect on Unix, VirtualAlloc on Windows).</summary>
internal static unsafe partial class HostVm
{
    private const int PROT_NONE = 0;
    private const int PROT_READ_WRITE = 3;
    private const int MAP_PRIVATE = 0x02;
    private const int MAP_FIXED = 0x10;
    private const uint MEM_COMMIT = 0x1000;
    private const uint MEM_RESERVE = 0x2000;
    private const uint MEM_DECOMMIT = 0x4000;
    private const uint MEM_RELEASE = 0x8000;
    private const uint PAGE_NOACCESS = 0x01;
    private const uint PAGE_READWRITE = 0x04;

    private static int MapAnon => OperatingSystem.IsMacOS() || OperatingSystem.IsIOS() || OperatingSystem.IsFreeBSD() ? 0x1000 : 0x20;

    private static int MapNoReserve => OperatingSystem.IsLinux() ? 0x4000 : 0;

    /// <summary>Reserves an inaccessible range.</summary>
    /// <param name="size">Size in bytes.</param>
    /// <returns>Host address of the range.</returns>
    public static void* Reserve(ulong size)
    {
        void* p;
        if (OperatingSystem.IsWindows())
        {
            p = VirtualAlloc(null, (nuint)size, MEM_RESERVE, PAGE_NOACCESS);
        }
        else
        {
            p = mmap(null, (nuint)size, PROT_NONE, MAP_PRIVATE | MapAnon | MapNoReserve, -1, 0);
            if (p == (void*)-1)
            {
                p = null;
            }
        }

        if (p == null)
        {
            throw new OutOfMemoryException($"Cannot reserve {size >> 20} MB of address space for the guest (error {Marshal.GetLastPInvokeError()}).");
        }

        return p;
    }

    /// <summary>Makes a page-aligned part of a reserved range readable and writable.</summary>
    /// <param name="addr">Host address, at the start of a page.</param>
    /// <param name="size">Size in bytes.</param>
    public static void Commit(void* addr, ulong size)
    {
        bool ok = OperatingSystem.IsWindows()
            ? VirtualAlloc(addr, (nuint)size, MEM_COMMIT, PAGE_READWRITE) != null
            : mprotect(addr, (nuint)size, PROT_READ_WRITE) == 0;
        if (!ok)
        {
            throw new OutOfMemoryException($"Cannot commit {size >> 10} KB of guest memory (error {Marshal.GetLastPInvokeError()}).");
        }
    }

    /// <summary>Gives a page-aligned part back to the host; it reads as zero after the next <see cref="Commit"/>.</summary>
    /// <param name="addr">Host address, at the start of a page.</param>
    /// <param name="size">Size in bytes.</param>
    public static void Decommit(void* addr, ulong size)
    {
        if (OperatingSystem.IsWindows())
        {
            VirtualFree(addr, (nuint)size, MEM_DECOMMIT);
        }
        else
        {
            mmap(addr, (nuint)size, PROT_NONE, MAP_PRIVATE | MAP_FIXED | MapAnon | MapNoReserve, -1, 0);
        }
    }

    /// <summary>Gives a complete reserved range back to the host.</summary>
    /// <param name="addr">Host address returned by <see cref="Reserve"/>.</param>
    /// <param name="size">Size of the reserved range in bytes.</param>
    public static void Release(void* addr, ulong size)
    {
        if (OperatingSystem.IsWindows())
        {
            VirtualFree(addr, 0, MEM_RELEASE);
        }
        else
        {
            munmap(addr, (nuint)size);
        }
    }

    [LibraryImport("libc", SetLastError = true)]
    private static partial void* mmap(void* addr, nuint length, int prot, int flags, int fd, nint offset);

    [LibraryImport("libc", SetLastError = true)]
    private static partial int mprotect(void* addr, nuint length, int prot);

    [LibraryImport("libc", SetLastError = true)]
    private static partial int munmap(void* addr, nuint length);

    [LibraryImport("kernel32", SetLastError = true)]
    private static partial void* VirtualAlloc(void* addr, nuint size, uint type, uint protect);

    [LibraryImport("kernel32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool VirtualFree(void* addr, nuint size, uint type);
}
