using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class ExtEscape { public static int Call(uint hdc, int esc, int cbIn, uint lpszIn, int cbOut, uint lpszOut) => 0; }
