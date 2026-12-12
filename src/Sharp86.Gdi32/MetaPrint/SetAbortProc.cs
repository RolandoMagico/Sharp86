using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")] public static class SetAbortProc { public static int Call(uint hdc, uint proc) => GetDc(hdc) != null ? 1 : -1; }
