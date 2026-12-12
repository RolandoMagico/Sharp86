using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _byteswap_uint64
{
    public static ulong Call(ulong v) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(v);
}
