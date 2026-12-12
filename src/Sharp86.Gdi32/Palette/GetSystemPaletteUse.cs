using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class GetSystemPaletteUse { public static uint Call(uint hdc) => 1; }
