using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcstok
{
    public static uint Call(uint s, uint delim, uint ctx)
    {
        // UCRT signature with context (3rd parameter); msvcrt ignores it
        uint state = ctx != 0 && M.IsMapped(ctx) ? M.Read32(ctx) : _wcstokState;
        if (s == 0)
            s = state;
        if (s == 0)
            return 0;
        string d = U(delim);
        while (M.Read16(s) != 0 && d.Contains((char)M.Read16(s)))
            s += 2;
        if (M.Read16(s) == 0)
        {
            state = 0;
        }
        else
        {
            uint e = s;
            while (M.Read16(e) != 0 && !d.Contains((char)M.Read16(e)))
                e += 2;
            if (M.Read16(e) == 0)
                state = 0;
            else
            {
                M.Write16(e, 0);
                state = e + 2;
            }
        }

        if (ctx != 0 && M.IsMapped(ctx))
            M.Write32(ctx, state);
        else
            _wcstokState = state;
        return M.Read16(s) == 0 ? 0 : s;
    }
}
