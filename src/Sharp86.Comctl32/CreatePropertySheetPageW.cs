using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Comctl32.Comctl32Shared;

namespace Sharp86.Comctl32;

/// <summary>Creates a property sheet page.</summary>
[Dll("comctl32.dll")]
public static class CreatePropertySheetPageW
{
    public static uint Call(uint page) => E.Handles.Add(new object());
}
