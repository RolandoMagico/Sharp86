using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class RemoveFontResourceW { public static bool Call(uint pFileName) => true; }
