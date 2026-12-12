using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class qsort_s
{
    public static void Call(uint @base, uint n, uint size, uint cmp, uint ctx)
    {
        if (n < 2)
            return;
        var items = new byte[n][];
        for (uint i = 0; i < n; i++)
            items[i] = M.ReadBytes(@base + i * size, (int)size);
        uint ta = E.ProcessHeap.Alloc(size), tb = E.ProcessHeap.Alloc(size);
        var sorted = MergeSort(items, (x, y) =>
        {
            M.Write(ta, x);
            M.Write(tb, y);
            return (int)E.CallGuest(cmp, ctx, ta, tb);
        });
        for (uint i = 0; i < n; i++)
            M.Write(@base + i * size, sorted[i]);
        E.ProcessHeap.Free(ta);
        E.ProcessHeap.Free(tb);
    }
}
