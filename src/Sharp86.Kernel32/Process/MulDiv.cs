using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class MulDiv
{
    public static int Call(int a, int b, int c)
    {
        if (c == 0)
            return -1;
        long prod = (long)a * b;
        long half = Math.Abs((long)c) / 2;
        long r = ((prod < 0) ^ (c < 0)) ? (prod - (prod < 0 ? half : -half)) / c : (prod + (prod < 0 ? -half : half)) / c;
        return r > int.MaxValue || r < int.MinValue ? -1 : (int)r;
    }
}
