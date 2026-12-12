using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class SetColorAdjustment { public static bool Call(uint hdc, uint pca) => true; }
