using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns a unique message number for a name.</summary>
[Dll("user32.dll")]
public static class RegisterWindowMessageA
{
    public static uint Call(uint name)
    {
        string n = ReadText(name, false);
        var ui = Ui;
        if (!ui.RegisteredMessages.TryGetValue(n, out uint id)) ui.RegisteredMessages[n] = id = ui.NextMessage++;
        return id;
    }
}
