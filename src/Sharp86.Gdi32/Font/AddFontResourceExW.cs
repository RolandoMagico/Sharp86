using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class AddFontResourceExW { public static int Call(uint name, uint fl, uint res) => 1; }
