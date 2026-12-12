using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class GetFontData { public static uint Call(uint hdc, uint dwTable, uint dwOffset, uint pvBuffer, uint cjBuffer) => 0xFFFFFFFF; }
