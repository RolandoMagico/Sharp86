using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: sorting and searching.</summary>
public static partial class Msvcrt
{
    public static byte[][] MergeSort(byte[][] a, Func<byte[], byte[], int> cmp)
    {
        if (a.Length <= 1)
        {
            return a;
        }

        var l = MergeSort(a[..(a.Length / 2)], cmp);
        var r = MergeSort(a[(a.Length / 2)..], cmp);
        var res = new byte[a.Length][];
        int i = 0, j = 0, k = 0;
        while (i < l.Length && j < r.Length)
        {
            res[k++] = cmp(l[i], r[j]) <= 0 ? l[i++] : r[j++];
        }

        while (i < l.Length)
        {
            res[k++] = l[i++];
        }

        while (j < r.Length)
        {
            res[k++] = r[j++];
        }

        return res;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint bsearch(uint key, uint @base, uint n, uint size, uint cmp)
    {
        int lo = 0, hi = (int)n - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            uint p = @base + ((uint)mid * size);
            int c = (int)E.CallGuest(cmp, key, p);
            if (c == 0)
            {
                return p;
            }

            if (c < 0)
            {
                hi = mid - 1;
            }
            else
            {
                lo = mid + 1;
            }
        }

        return 0;
    }

    [Export]
    public static void qsort(uint @base, uint n, uint size, uint cmp)
    {
        if (n < 2)
        {
            return;
        }

        // Read the elements, sort them with the guest comparison function (stable merge sort) and write them back
        var items = new byte[n][];
        for (uint i = 0; i < n; i++)
        {
            items[i] = M.ReadBytes(@base + (i * size), (int)size);
        }

        uint ta = E.ProcessHeap.Alloc(size), tb = E.ProcessHeap.Alloc(size);
        int Compare(byte[] x, byte[] y)
        {
            M.Write(ta, x);
            M.Write(tb, y);
            return (int)E.CallGuest(cmp, ta, tb);
        }

        var sorted = MergeSort(items, Compare);
        for (uint i = 0; i < n; i++)
        {
            M.Write(@base + (i * size), sorted[i]);
        }

        E.ProcessHeap.Free(ta);
        E.ProcessHeap.Free(tb);
    }

    [Export]
    public static void qsort_s(uint @base, uint n, uint size, uint cmp, uint ctx)
    {
        if (n < 2)
        {
            return;
        }

        var items = new byte[n][];
        for (uint i = 0; i < n; i++)
        {
            items[i] = M.ReadBytes(@base + (i * size), (int)size);
        }

        uint ta = E.ProcessHeap.Alloc(size), tb = E.ProcessHeap.Alloc(size);
        var sorted = MergeSort(items, (x, y) =>
        {
            M.Write(ta, x);
            M.Write(tb, y);
            return (int)E.CallGuest(cmp, ctx, ta, tb);
        });
        for (uint i = 0; i < n; i++)
        {
            M.Write(@base + (i * size), sorted[i]);
        }

        E.ProcessHeap.Free(ta);
        E.ProcessHeap.Free(tb);
    }

    [Export]
    public static uint _lfind(uint key, uint @base, uint pn, uint size, uint cmp)
    {
        uint n = M.Read32(pn);
        for (uint i = 0; i < n; i++)
        {
            if (E.CallGuest(cmp, key, @base + (i * size)) == 0)
            {
                return @base + (i * size);
            }
        }

        return 0;
    }
}
