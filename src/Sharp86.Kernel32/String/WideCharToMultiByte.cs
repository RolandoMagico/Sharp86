using System.Globalization;
using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WideCharToMultiByte
{
    public static int Call(uint cp, uint flags, uint src, int srcLen, uint dst, int dstLen, uint defChar, uint usedDef)
    {
        string s = srcLen < 0 ? M.ReadUtf16(src) + "\0" : M.ReadUtf16(src, srcLen).PadRight(srcLen, '\0');
        var enc = CpEncoding(cp);
        byte[] bytes;
        bool used = false;
        if (enc is UTF8Encoding)
            bytes = enc.GetBytes(s);
        else
        {
            var e2 = (Encoding)enc.Clone();
            e2.EncoderFallback = new EncoderReplacementFallback(defChar != 0 ? ((char)M.Read8(defChar)).ToString() : "?");
            bytes = e2.GetBytes(s);
            used = e2.GetString(bytes) != s;
        }

        if (usedDef != 0)
            M.Write32(usedDef, used ? 1u : 0u);
        if (dstLen == 0)
            return bytes.Length;
        if (bytes.Length > dstLen)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        M.Write(dst, bytes);
        return bytes.Length;
    }
}
