using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Closes an internet handle.</summary>
[Dll("wininet.dll")]
public static class InternetCloseHandle
{
    public static bool Call(uint handle) => E.Handles.Get(handle) is InternetHandle && E.Handles.Close(handle);
}
