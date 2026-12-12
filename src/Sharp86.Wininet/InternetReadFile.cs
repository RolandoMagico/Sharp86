using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Wininet.WininetShared;

namespace Sharp86.Wininet;

/// <summary>Reads response data (there is never a response).</summary>
[Dll("wininet.dll")]
public static class InternetReadFile
{
    public static bool Call(uint handle, uint buf, uint size, uint pRead)
    {
        if (pRead != 0) M.Write32(pRead, 0);
        return FailB(ERROR_INTERNET_INCORRECT_HANDLE_TYPE);
    }
}
