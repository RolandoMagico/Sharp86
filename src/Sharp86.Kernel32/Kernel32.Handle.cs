using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: object handles and standard handles.</content>
public static partial class Kernel32
{
    public static uint FailHandle(uint err)
    {
        E.LastError = err;
        return INVALID_HANDLE_VALUE;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static bool CloseHandle(uint h)
    {
        var o = E.Handles.Get(h);
        if (o is FileObject f && f.DeleteOnClose)
        {
            f.Stream?.Dispose();
            try
            {
                File.Delete(f.HostPath);
            }
            catch
            {
            }
        }

        if (h == 0xFFFFFFFF || h == 0xFFFFFFFE)
        {
            return true;
        }

        return E.Handles.Close(h) || FailB(ERROR_INVALID_HANDLE);
    }

    [Export]
    public static bool DuplicateHandle(uint sp, uint src, uint dp, uint pDst, uint access, bool inherit, uint options)
    {
        if (pDst != 0)
        {
            M.Write32(pDst, src);
        }

        return true;
    }

    [Export]
    public static bool GetHandleInformation(uint h, uint p)
    {
        if (p != 0)
        {
            M.Write32(p, 0);
        }

        return true;
    }

    [Export]
    public static uint GetStdHandle(uint n) => n switch
    {
        0xFFFFFFF6 => E.StdIn,
        0xFFFFFFF5 => E.StdOut,
        0xFFFFFFF4 => E.StdErr,
        _ => INVALID_HANDLE_VALUE,
    };

    [Export]
    public static uint SetHandleCount(uint n) => n;

    [Export]
    public static bool SetHandleInformation(uint h, uint mask, uint flags) => true;

    [Export]
    public static bool SetStdHandle(uint n, uint h)
    {
        if (n == 0xFFFFFFF6)
        {
            E.StdIn = h;
        }
        else if (n == 0xFFFFFFF5)
        {
            E.StdOut = h;
        }
        else if (n == 0xFFFFFFF4)
        {
            E.StdErr = h;
        }
        else
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        return true;
    }
}
