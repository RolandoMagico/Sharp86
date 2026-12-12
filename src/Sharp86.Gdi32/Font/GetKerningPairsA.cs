using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class GetKerningPairsA { public static uint Call(uint hdc, uint nPairs, uint lpKernPair) => 0; }
