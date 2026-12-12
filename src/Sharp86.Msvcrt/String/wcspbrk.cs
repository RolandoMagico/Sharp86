using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcspbrk
{
    public static uint Call(uint s, uint set)
    {
        string t = U(s), st = U(set);
        int i = t.IndexOfAny(st.ToCharArray());
        return i < 0 ? 0 : s + (uint)i * 2;
    }
}
