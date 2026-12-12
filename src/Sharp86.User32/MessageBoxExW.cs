using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

[Dll("user32.dll")]
public static class MessageBoxExW
{
    public static int Call(uint hwnd, uint text, uint caption, uint type, uint lang) => MessageBoxW.Call(hwnd, text, caption, type);
}
