using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class RemoveFontResourceExA { public static bool Call(uint name, uint fl, uint res) => true; }
