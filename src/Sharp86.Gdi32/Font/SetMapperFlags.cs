using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class SetMapperFlags { public static uint Call(uint hdc, uint flags) => 0; }
