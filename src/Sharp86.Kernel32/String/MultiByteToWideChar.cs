using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class MultiByteToWideChar
{
    public static int Call(uint cp, uint flags, uint src, int srcLen, uint dst, int dstLen)
    {
        byte[] bytes;
        if (srcLen < 0)
        {
            int n = M.StrLen(src);
            bytes = M.ReadBytes(src, n + 1);
        }
        else
            bytes = M.ReadBytes(src, srcLen);
        string s = CpEncoding(cp).GetString(bytes);
        if (dstLen == 0)
            return s.Length;
        if (s.Length > dstLen)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        M.WriteUtf16(dst, s, false);
        return s.Length;
    }
}
