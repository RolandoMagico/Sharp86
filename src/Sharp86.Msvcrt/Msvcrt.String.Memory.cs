using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: memory blocks.</summary>
public static partial class Msvcrt
{
    [Export]
    public static uint memchr(uint p, int c, uint n)
    {
        for (uint i = 0; i < n; i++)
        {
            if (M.Read8(p + i) == (byte)c)
            {
                return p + i;
            }
        }

        return 0;
    }

    [Export]
    public static int memcmp(uint a, uint b, uint n)
    {
        for (uint i = 0; i < n; i++)
        {
            int x = M.Read8(a + i), y = M.Read8(b + i);
            if (x != y)
            {
                return x - y;
            }
        }

        return 0;
    }

    [Export]
    public static uint memcpy(uint d, uint s, uint n)
    {
        M.Copy(d, s, n);
        return d;
    }

    [Export]
    public static int memcpy_s(uint d, uint size, uint s, uint n)
    {
        if (n > size)
        {
            M.Fill(d, 0, size);
            return 34;
        }

        M.Copy(d, s, n);
        return 0;
    }

    [Export]
    public static uint memmove(uint d, uint s, uint n)
    {
        M.Copy(d, s, n);
        return d;
    }

    [Export]
    public static int memmove_s(uint d, uint size, uint s, uint n)
    {
        if (n > size)
        {
            return 34;
        }

        M.Copy(d, s, n);
        return 0;
    }

    [Export]
    public static uint memset(uint d, int c, uint n)
    {
        M.Fill(d, (byte)c, n);
        return d;
    }

    [Export]
    public static uint _memccpy(uint d, uint s, int c, uint n)
    {
        for (uint i = 0; i < n; i++)
        {
            byte b = M.Read8(s + i);
            M.Write8(d + i, b);
            if (b == (byte)c)
            {
                return d + i + 1;
            }
        }

        return 0;
    }

    [Export]
    public static int _memicmp(uint a, uint b, uint n)
    {
        for (uint i = 0; i < n; i++)
        {
            int x = ToLowerC(M.Read8(a + i)), y = ToLowerC(M.Read8(b + i));
            if (x != y)
            {
                return x - y;
            }
        }

        return 0;
    }
}
