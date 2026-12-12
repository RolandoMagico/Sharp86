using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class AddFontResourceW { public static int Call(uint pFileName) => 1; }
