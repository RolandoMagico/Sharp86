using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class qsort
{
    public static void Call(uint @base, uint n, uint size, uint cmp)
    {
        if (n < 2)
            return;
        // Read the elements, sort them with the guest comparison function (stable merge sort) and write them back
        var items = new byte[n][];
        for (uint i = 0; i < n; i++)
            items[i] = M.ReadBytes(@base + i * size, (int)size);
        uint ta = E.ProcessHeap.Alloc(size), tb = E.ProcessHeap.Alloc(size);
        int Compare(byte[] x, byte[] y)
        {
            M.Write(ta, x);
            M.Write(tb, y);
            return (int)E.CallGuest(cmp, ta, tb);
        }

        var sorted = MergeSort(items, Compare);
        for (uint i = 0; i < n; i++)
            M.Write(@base + i * size, sorted[i]);
        E.ProcessHeap.Free(ta);
        E.ProcessHeap.Free(tb);
    }
}
