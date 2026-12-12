using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class SetSystemPaletteUse { public static uint Call(uint hdc, uint use) => 1; }
