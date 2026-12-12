using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Version.VersionShared;

namespace Sharp86.Version;

/// <summary>Returns the buffer size needed for the version resource of a file.</summary>
[Dll("version.dll")]
public static class GetFileVersionInfoSizeW
{
    public static uint Call(uint file, uint pHandle)
    {
        if (pHandle != 0) M.Write32(pHandle, 0);
        var res = ReadVersionResource(U(file));
        if (res == null) return Fail(1813); // ERROR_RESOURCE_TYPE_NOT_FOUND
        // twice the size, as on Windows: room for the ANSI copies made by VerQueryValueA
        return (uint)res.Length * 2;
    }
}
