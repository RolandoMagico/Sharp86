using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <summary>kernel32.dll (+ kernelbase, api-ms-win-core-*): miscellaneous functions.</summary>
[Dll("kernel32.dll")]
public static partial class Kernel32
{
    [Export]
    public static uint DecodePointer(uint p) => p;

    [Export]
    public static uint DecodeSystemPointer(uint p) => p;

    [Export]
    public static uint EncodePointer(uint p) => p;

    [Export]
    public static uint EncodeSystemPointer(uint p) => p;

    [Export]
    public static int MulDiv(int a, int b, int c)
    {
        if (c == 0)
        {
            return -1;
        }

        long prod = (long)a * b;
        long half = Math.Abs((long)c) / 2;
        long r = ((prod < 0) ^ (c < 0)) ? (prod - (prod < 0 ? half : -half)) / c : (prod + (prod < 0 ? -half : half)) / c;
        return r > int.MaxValue || r < int.MinValue ? -1 : (int)r;
    }
}
