using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetStringTypeA
{
    public static bool Call(uint lcid, uint type, uint src, int len, uint dst)
    {
        string s = len < 0 ? A(src) + "\0" : Emulator.Ansi.GetString(M.ReadBytes(src, len));
        for (int i = 0; i < s.Length; i++)
            M.Write16(dst + (uint)i * 2, type == 1 ? CType1(s[i]) : (ushort)0);
        return true;
    }
}
