using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class Escape { public static int Call(uint hdc, int esc, int cIn, uint pvIn, uint pvOut) => 0; }
