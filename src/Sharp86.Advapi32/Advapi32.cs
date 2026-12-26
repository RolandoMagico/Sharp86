using System.Security.Cryptography;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>advapi32.dll (registry, security, cryptography): tokens, SIDs, user names and random numbers.</summary>
[Dll("advapi32.dll")]
public static partial class Advapi32
{
    /// <summary>Enables or disables privileges of a token (there are none).</summary>
    [Export]
    public static bool AdjustTokenPrivileges(uint token, bool disableAll, uint state, uint length, uint previous, uint pLength)
    {
        E.LastError = 0;
        return true;
    }

    [Export]
    public static bool AllocateAndInitializeSid(uint auth, uint count, uint a, uint b, uint c, uint d, uint e, uint f, uint g, uint h, uint psid)
    {
        M.Write32(psid, E.ProcessHeap.Alloc(32, true));
        return true;
    }

    [Export]
    public static bool CheckTokenMembership(uint token, uint sid, uint pIs)
    {
        M.Write32(pIs, 0);
        return true;
    }

    [Export]
    public static bool CloseServiceHandle(uint h) => E.Handles.Close(h) || FailB(ERROR_INVALID_HANDLE);

    /// <summary>CryptAcquireContextA, CryptAcquireContextW: returns a handle of a cryptographic provider.</summary>
    [ExportAnsiAndWide]
    public static bool CryptAcquireContext(uint ph, uint c, uint p, uint t, uint f)
    {
        M.Write32(ph, 0x5000);
        return true;
    }

    [Export]
    public static bool CryptGenRandom(uint h, uint len, uint buf) => RtlGenRandom(buf, len);

    [Export]
    public static bool CryptReleaseContext(uint h, uint f) => true;

    [Export]
    public static uint FreeSid(uint sid) => 0;

    [Export]
    public static bool GetTokenInformation(uint h, uint cls, uint info, uint len, uint ret) => FailB(ERROR_INVALID_HANDLE);

    /// <summary>GetUserNameA, GetUserNameW: returns the name of the user.</summary>
    [ExportAnsiAndWide]
    public static bool GetUserName(uint buf, uint pSize, bool wide) => Kernel32.NameOut(Environment.UserName, buf, pSize, wide, true);

    /// <summary>LookupPrivilegeValueA, LookupPrivilegeValueW: returns the LUID of a privilege (the same for all).</summary>
    [ExportAnsiAndWide]
    public static bool LookupPrivilegeValue(uint system, uint name, uint pLuid, bool wide)
    {
        M.Write64(pLuid, 1);
        return true;
    }

    [Export]
    public static bool OpenProcessToken(uint h, uint access, uint ph) => FailB(ERROR_ACCESS_DENIED);

    [Export]
    public static bool OpenThreadToken(uint h, uint access, bool self, uint ph) => FailB(1008);

    /// <summary>
    /// OpenSCManagerA, OpenSCManagerW: opens the service manager. There are no services, but setup programs check this way
    /// whether the user is an administrator, so it succeeds.
    /// </summary>
    [ExportAnsiAndWide]
    public static uint OpenSCManager(uint machine, uint database, uint access, bool wide) => E.Handles.Add(new object());

    [Export("SystemFunction036")]
    public static bool RtlGenRandom(uint buf, uint len)
    {
        var b = new byte[len];
        RandomNumberGenerator.Fill(b);
        M.Write(buf, b);
        return true;
    }
}
