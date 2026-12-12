using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class SetICMMode { public static int Call(uint hdc, int mode) => 1; }
