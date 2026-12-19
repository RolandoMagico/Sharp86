using System.Security.Cryptography;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>advapi32.dll (registry, security, cryptography): tokens, SIDs, user names and random numbers.</summary>
[Dll("advapi32.dll")]
public static partial class Advapi32
{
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
    public static bool CryptAcquireContextA(uint ph, uint c, uint p, uint t, uint f)
    {
        M.Write32(ph, 0x5000);
        return true;
    }

    [Export]
    public static bool CryptAcquireContextW(uint ph, uint c, uint p, uint t, uint f)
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

    [Export]
    public static bool GetUserNameA(uint buf, uint pSize) => Kernel32.NameOut(Environment.UserName, buf, pSize, false, true);

    [Export]
    public static bool GetUserNameW(uint buf, uint pSize) => Kernel32.NameOut(Environment.UserName, buf, pSize, true, true);

    [Export]
    public static bool OpenProcessToken(uint h, uint access, uint ph) => FailB(ERROR_ACCESS_DENIED);

    [Export]
    public static bool OpenThreadToken(uint h, uint access, bool self, uint ph) => FailB(1008);

    [Export("SystemFunction036")]
    public static bool RtlGenRandom(uint buf, uint len)
    {
        var b = new byte[len];
        RandomNumberGenerator.Fill(b);
        M.Write(buf, b);
        return true;
    }
}
