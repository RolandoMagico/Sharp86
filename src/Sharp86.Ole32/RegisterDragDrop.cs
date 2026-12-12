using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Registers a window as drop target (there is no drag and drop headless).</summary>
[Dll("ole32.dll")]
public static class RegisterDragDrop
{
    public static uint Call(uint hwnd, uint target) => S_OK;
}
