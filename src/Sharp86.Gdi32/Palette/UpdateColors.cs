using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class UpdateColors { public static bool Call(uint hdc) => true; }
