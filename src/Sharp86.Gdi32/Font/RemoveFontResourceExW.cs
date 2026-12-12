using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class RemoveFontResourceExW { public static bool Call(uint name, uint fl, uint res) => true; }
