using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcscspn
{
    public static uint Call(uint s, uint set)
    {
        string t = U(s), st = U(set);
        uint n = 0;
        while (n < t.Length && !st.Contains(t[(int)n]))
            n++;
        return n;
    }
}
