using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Version.VersionShared;

namespace Sharp86.Version;

/// <summary>Copies the version resource (VS_VERSIONINFO) of a file.</summary>
[Dll("version.dll")]
public static class GetFileVersionInfoW
{
    public static bool Call(uint file, uint handle, uint length, uint data)
    {
        var res = ReadVersionResource(U(file));
        if (res == null) return FailB(1813);
        if (data == 0 || length == 0) return FailB(122);
        M.Write(data, res.AsSpan(0, (int)Math.Min(length, (uint)res.Length)));
        return true;
    }
}
